# AGENTS.md

Weft is a self-hosted board app (lists and cards) for one person or a team: .NET 10, Wolverine HTTP API, EF Core on
PostgreSQL, and a Svelte 5 page in `src/Weft.Web/`. [CONTRIBUTING.md](.github/CONTRIBUTING.md) is the full guide;
read its "Where things go" before adding a class. [docs/developers/roadmap.md](docs/developers/roadmap.md) says
what is built, what comes next, and the board design decisions: read the milestone you're working on first.

## Check your work

```sh
scripts/check.sh                  # build + all tests: one line when clean, only the problems otherwise
scripts/check.sh BoardTests       # build + one test class
scripts/check.sh Boards           # build + one subsystem's tests
scripts/check.sh --build          # build only
scripts/dev.sh web                # build the web page once (checks it compiles)
scripts/dev.sh web-test           # the page's accessibility tests, in a Playwright container
```

A change is done when the build has no warnings and the tests pass. Don't run `scripts/dev.sh` (run, test, fresh) or
`dotnet watch`: they never exit. Never commit: leave changes for the user to review.

## Where code goes

Project references only point down: subsystem → `Weft.ResourceAccess` → `Weft.Contracts`, `Weft.Utilities`.
`Weft.Core` only composes them; `Weft.Api` holds endpoints, message handlers and the live updates stream.

| Subsystem | Managers | Tests (`src/Weft.Core.Tests/`) |
|---|---|---|
| `src/Weft.Accounts` | Account (setup, sign-in, workspaces, members) | `Accounts/` |
| `src/Weft.Boards` | Board (boards, lists, cards, ranks, labels, checklists) | `Boards/` |
| `src/Weft.Operations` | Maintenance (backups, activity) | `Operations/` |

## Rules the code doesn't make obvious

- An endpoint or handler calls exactly one manager (`Weft.Contracts/Services/I*Manager`). Managers call engines
  and accessors; only `*ValidationEngine`s call accessors. No manager calls a manager, no engine calls an engine.
  Engines have no non-private static members. A subsystem never references another: managers react to each other
  only through messages. `ArchitectureTests` checks all of this from method bodies.
- Who may open or change a board is a business rule: `AccessValidationEngine` in `Weft.Boards` checks it. Endpoints
  only check that someone is signed in; server-wide admin endpoints use `[Authorize(Policy = Sessions.AdminPolicy)]`.
- A class is data (a record, no logic) or a manager, engine, accessor or utility. Logic on data with no business rule
  goes in a `<Type>Extensions` class; business rules go in engines.
- Contracts are `public` with an XML summary; implementations are `internal`. Records in `Weft.Contracts/Messages/`
  are the HTTP JSON: keep their shapes stable.
- No hand-written `partial`: split a class over 400 lines by responsibility into a new class.
- Accessors take and return the contracts in `Weft.ResourceAccess/Contracts/Messages/`, never EF entities (Castaway
  maps them). Managers commit once through `IMessageAccess.CommitAsync`.
- A message is handled in `src/Weft.Api/Messaging/<Message>Handler.cs`, names its queue with
  `[StickyHandler(MessageQueues.…)]`, calls one manager and is safe to run twice. Every message gets a
  `[MessageIdentity("weft.<name>.v1")]`, is listed in `ContractJsonContext`, and only gains fields.
- After changing an entity, add an EF Core migration from `src/`: `dotnet tool restore`, then
  `dotnet ef migrations add <Name> --project Weft.ResourceAccess --output-dir Persistence/Migrations`, and make the
  new class `internal`. Never edit or delete a released migration. A new stored entity also goes in `BackupTables.All`.
- A new manager interface gets a line in `ServiceRegistration.ResolveWeftServicesFromContainer`.
- Weft ships as one container running its own PostgreSQL: never add a second container or volume. Files Weft writes
  go under `Data:Root` via `CoreRegistration.StoragePath`.
- Card and list order are fractional rank strings: moving a card updates that one row. Never renumber a list.
- User-facing messages are plain sentences saying what happened and what to do next.

## Tests and style

TUnit, in the subsystem's test folder: engines directly, managers with `Fake*` accessors through `TestCore`.
Assertions are awaited: `await Assert.That(actual).IsEqualTo(expected);`.

File-scoped namespaces matching folders, one top-level type per file. A ternary branch never awaits, returns a
`Task`, takes a lambda or chains calls: use an `if`. The web page is one component per screen in
`src/Weft.Web/src/screens/`; colours and spacing come from the tokens in `src/styles.css`.

For a new stored table or a new manager operation and endpoint, follow the skill `.claude/skills/add-stored-entity`
or `.claude/skills/add-core-operation`.

## Reference

Weft's structure follows the ChefBot project. A local copy may be at `../chef-bot` (look up how it does something
with grep and targeted reads, never by reading whole folders); never fetch it from GitHub. Keep its names, domain
code and branding out of Weft.
