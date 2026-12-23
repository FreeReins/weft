# Contributing to Weft

This page covers how the code is organized and what a change needs. [The roadmap](../docs/developers/roadmap.md)
says what is being built and the design decisions behind the board.

## Build and run

With the .NET 10 SDK and Podman or Docker installed:

```sh
scripts/dev.sh        # dev database in a container, app on this machine with hot reload, page with live reload
scripts/dev.sh test   # rerun the tests on every save
scripts/dev.sh fresh  # like scripts/dev.sh, but deletes the dev database first
scripts/dev.sh help   # the other commands
scripts/check.sh      # build + all tests, printing only what needs attention
```

`dev.sh` uses Podman when it is installed, otherwise Docker; `WEFT_ENGINE=docker` picks Docker. The dev copy uses
its own database (`weft-dev-db`, on port 5433) and runs on <http://localhost:8080> and <https://localhost:8443>
with its own self-signed certificate, or on 5080 and 5443 when those ports are taken. The page also runs on
<http://localhost:5173>, where it reloads as you save: use that address while working on the page.

To run Weft the way it ships, as one container built from this checkout:

```sh
docker compose -f deploy/compose/compose.yaml up -d --build      # or podman compose
docker build --target test .                                     # restore, build and run the tests in a container
```

Weft ships as one container running its own PostgreSQL (`Weft.Api/Database/BundledDatabase.cs`). Anything Weft
writes goes under `Data:Root` (`CoreRegistration.StoragePath`), never in a new volume.

## Where things go

Project references only point down, so the compiler refuses a call in the wrong direction, and `ArchitectureTests`
checks the rest.

```
Weft.Api            endpoints, message handlers, live updates: each endpoint or handler calls one manager
   ▼
Weft.Core           composition only: CoreRegistration calls each project's Add…(), Wolverine setup, error policies
   ▼
Weft.Accounts   Weft.Boards   Weft.Operations       subsystems: managers + their engines
   ▼                  (a subsystem never references another; managers react to each other through messages)
Weft.ResourceAccess accessors, EF Core entities, migrations, backups
   ▼
Weft.Contracts, Weft.Utilities
```

| Project | Holds | Visibility |
|---|---|---|
| `Weft.Contracts` | The manager interfaces (`Services/I*Manager`), their requests and responses (the HTTP JSON bodies) and the commands and events sent through the message bus (`Messages/`), `WeftException` and the exceptions built on it, `ContractJsonContext`, `MessageQueues` | public |
| `Weft.Utilities` | `Rule` (guard clauses that throw Weft's exceptions), password hashing, and extension methods for plain values | public |
| `Weft.ResourceAccess` | The accessor interfaces (`Contracts/Services/`) and the plain data they take and return (`Contracts/Messages/`); the accessors, EF Core entities, `WeftDbContext` and migrations (`Persistence/`) | contracts public, the rest internal |
| `Weft.Accounts` | Setup, sign-in, people, workspaces and members | internal |
| `Weft.Boards` | Boards, lists, cards, ranks, labels, checklists, board access | internal |
| `Weft.Operations` | Backups, card activity, later notifications | internal |
| `Weft.Core` | `CoreRegistration` | internal apart from it |
| `Weft.Api` | Wolverine HTTP endpoints (`Endpoints/`), message handlers (`Messaging/`), the live updates stream (`Live/`), HTTPS (`Https/`), the bundled PostgreSQL (`Database/`), the log viewer (`Logging/`); serves the web page. References only `Weft.Contracts` and `Weft.Core` | |
| `Weft.Web` | The web page: Svelte 5 components built with Vite into `Weft.Web/dist`, which `Weft.Api` serves | |

Each project exposes one `public static Add<Project>(this IServiceCollection)` in `<Project>Registration.cs`, and
`src/Directory.Build.props` lets the test project see every project's internals.

Inside a subsystem project:

| Folder | Holds | Rules |
|---|---|---|
| `Managers/` | The manager classes, one per area of use | Orchestrate a use case: load through accessors, hand the data to engines, save, and commit once through `IMessageAccess.CommitAsync`, which also sends what they published. Never call another manager |
| `Engines/` | The engines (`RankEngine`, ...), the subsystem's `<Area>ValidationEngine`s, and classes only engines use | Never call a manager or another engine. An engine has no non-private static members: managers inject it. Only `*ValidationEngine`s read through accessors; the others take everything as arguments and are tested without a database |
| `Engines/Contracts/` | The records engines take and return | |
| `Extensions/` | `<Type>Extensions`: logic on data that holds no business rule | |
| `Mapping/` | `<Subsystem>Mapping`: static extension methods from data contracts to responses | |

Placement and rules of thumb:

- **A type lives in the lowest project all its users can reference, and no lower.** A business rule stays in the
  subsystem that owns it; another subsystem gets its result through a message.
- **A class is either data or a part of the architecture.** Data is a record with no logic. Logic about data with no
  business rule goes in a static `<Type>Extensions` class. A business rule (a decision about boards, cards, people or
  access) goes in an engine.
- **Validation:** each subsystem's checks, including load-or-throw lookups, live in its own `<Area>ValidationEngine`.
  Throw through `Rule` (`Rule.Require`, `Rule.Found`, `.OrNotFound()`), never `throw new …Exception` directly.
- **Mapping** between entities and data contracts is generated at build time by Castaway: `[MapsTo(typeof(<Contract>))]`
  on the entity. Accessors call what it generates (`rows.ToContractList()`, `contract.ToEntity(tracked)`,
  `ProjectToContract()` in an `AsNoTracking()` query). No entity is mapped by hand.
- **Messages:** managers publish events (facts that already happened) through `IMessageAccess.PublishAsync`. They are
  kept in PostgreSQL (the `wolverine` schema) and sent only once the transaction commits. Each handler runs on its
  own queue (`[StickyHandler(MessageQueues.…)]`), must be safe to run twice, logs expected problems instead of
  throwing, and never retries by hand: `CoreRegistration` has the retry policies. Each message has
  `[MessageIdentity("weft.<name>.v1")]` and a line in `ContractJsonContext`, and only gains fields.
- **One process per database:** `LiveUpdates`, `HttpsPolicy` and `SetupLock` keep state in memory. A second server
  would need PostgreSQL LISTEN/NOTIFY, a broadcast and an advisory lock; don't add more such state without listing it here.
- **No hand-written `partial`.** A class over 400 lines (`FileSizeTests`) is split by responsibility into a new class.
- **Something new to store:** the entity in `Weft.ResourceAccess/Persistence/`, the data contract in
  `Weft.ResourceAccess/Contracts/Messages/`, `[MapsTo]` on the entity, a migration (below), and a line in
  `BackupTables.All` once backups exist (M6).

## Tests

Tests use [TUnit](https://tunit.dev), in one project, `src/Weft.Core.Tests/`, with a folder per subsystem
(`Accounts/`, `Boards/`, `Operations/`), `Shared/` for architecture and other cross-cutting checks, and `Support/`
(`TestCore`, fakes). Assertions are awaited: `await Assert.That(actual).IsEqualTo(expected);`.

- Engines are tested directly.
- Managers are tested with in-memory accessors (`Fake*`), wired up by `TestCore`. They hand out copies the way the
  real ones do.

## Database changes

The schema comes from EF Core migrations in `src/Weft.ResourceAccess/Persistence/Migrations/`, applied at startup
by `DatabaseUpgrade` (from `WeftStartup`, before the message bus creates its own tables). After changing an entity:

```sh
cd src
dotnet tool restore            # once
dotnet ef migrations add <WhatChanged> --project Weft.ResourceAccess --output-dir Persistence/Migrations
```

Then change the new migration class from `public` to `internal`. `MigrationTests` fails while the model has changes
no migration covers. Never edit, rename or delete a migration that has been released: fix it with a new one.

## Code made at build time

Weft doesn't use reflection-based JSON or compile code while running.

- **JSON:** `ContractJsonContext` covers the records in `Weft.Contracts/Messages/`; `ApiJsonContext` covers the
  bodies defined in the API project. A new request, response, command or event needs a `[JsonSerializable]` line.
  Prefer positional records: with `init` properties, a field the JSON leaves out loses its default.
- **Wolverine's generated code:** Debug builds generate and compile it at startup. Release builds compile in code
  written beforehand to `src/Weft.Api/Internal/Generated/` (not in git; the image build writes it). To run a
  Release build locally:

  ```sh
  rm -rf src/Weft.Api/Internal/Generated
  dotnet run --project src/Weft.Api -- codegen write
  dotnet build src/Weft.slnx -c Release
  ```

## The web page

`src/Weft.Web` is a [Svelte 5](https://svelte.dev) page in plain JavaScript, built with Vite. Node is only needed to
build it: `scripts/dev.sh` and the image build use Node from a container when this machine has none.

- `src/App.svelte` is the frame. Each screen is a component in `src/screens/`; pieces used in more than one place go
  in `src/components/`; API calls and state go in `src/lib/`.
- `src/styles.css` holds the design tokens (colour, spacing, radius) for light and dark, and the shared building
  blocks. Use the tokens rather than new hex values. Styles only one component uses go in its `<style>` block.
- Every view has its own address (`/boards/{id}`, `/boards/{id}/cards/{cardId}`) so it can be bookmarked; the server
  answers any path that isn't a file or `/api` with `index.html`.
- `src/lib/live.js` listens to `/api/live` and tells the page which part to load again.
- `scripts/dev.sh web` builds the page once into `src/Weft.Web/dist` (build output, not in git).

### Accessibility tests

`scripts/dev.sh web-test` checks every screen with [axe](https://github.com/dequelabs/axe-core) in real Chromium, in
light mode, dark mode and at phone width. `scripts/dev.sh web-shot /` screenshots one address into
`src/Weft.Web/shots/`.

- Tests are in `src/Weft.Web/tests/`. `fixtures.js` answers the API from stubs, so no Weft or database runs; when the
  page calls a new endpoint, add a default answer there.
- Colour contrast is checked, so fade things with the muted colours, not `opacity`. Don't turn axe rules off.
- The tests run in Playwright's container, whose version must match the exact `@playwright/test` version pinned in
  `package.json`. Bump both together.

## Repository settings

Pull requests are squash merged with their title as the commit message, so a title must be a
[Conventional Commit](https://www.conventionalcommits.org) (`feat:`, `fix(web):`, `chore:`, ...): the **PR title**
check says how when one isn't. Dependabot's minor and patch updates turn on auto-merge and merge once the checks pass.

One-time setup on GitHub:

1. **Settings → General → Pull Requests**: allow only **squash merging**, with **Default commit message** set to
   **Pull request title and description**; tick **Allow auto-merge** and **Automatically delete head branches**.
2. **Settings → Rules → Rulesets → New branch ruleset** for `main`: **Restrict deletions**, **Block force pushes**,
   **Require a pull request before merging** (0 approvals, so Dependabot's updates can merge) and **Require status
   checks to pass** with `checks` and `title` (they can be picked once each has run on a pull request).
3. A fine-grained personal access token with access to this repository and **Contents** and **Pull requests** read
   and write, saved under **Settings → Secrets and variables → Dependabot** as `AUTOMERGE_TOKEN`.

`scripts/dev.sh links` runs the same link check as the **Links** workflow (`.github/lychee.toml`).

## Style

- File-scoped namespaces, nullable reference types on, `var` where the type is obvious.
- One top-level type per file, named after the type (StyleCop SA1402 and SA1649 are errors).
- Public types get an XML summary that says what they are for, not how they work.
- A ternary picks between plain values. When a branch would `await`, return a `Task`, take a lambda or chain calls,
  write an `if`.
- User-facing messages are plain sentences that say what happened and what to do next.
