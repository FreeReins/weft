---
name: add-core-operation
description: "Add a Weft use case end to end: manager method, request/response records, JSON context, endpoint, TestCore tests, web stub. USE FOR: new endpoint, new API call, new manager method, new query. DO NOT USE FOR: new tables (add-stored-entity), handlers between managers, web screens."
---

# Add a core operation

1. **Where**: pick the subsystem and manager from AGENTS.md's table. The endpoint will call only that manager.
2. **Contracts** in `src/Weft.Contracts/Messages/`: one `public sealed record` per file, positional, with an XML
   `<summary>` and a `<param>` for each field. Enums are written by name (`ContractJsonContext` says so).
3. **JSON**: add the top-level request and response to `src/Weft.Contracts/ContractJsonContext.cs` under its
   `// <area>` comment (a list response as `IReadOnlyList<T>`). Nested records are picked up automatically.
4. **Interface**: add the method to the manager's `src/Weft.Contracts/Services/I*Manager.cs` with a summary and the
   exceptions it throws. A new manager interface also gets a line in `ServiceRegistration.ResolveWeftServicesFromContainer`.
5. **Work** in `src/Weft.<Subsystem>/`: business rules in an engine (`Engines/`, a singleton in
   `<Subsystem>Registration.cs`); load-or-throw checks in the `*ValidationEngine`. The manager loads through
   accessors, calls the engines, saves, and calls `messages.CommitAsync` once. Use the injected `TimeProvider`.
6. **Constructor change**: `TestCore` builds managers by dependency injection, so only a new accessor or engine
   type needs a line in `TestCore.Register` (`src/Weft.Core.Tests/Support/`).
7. **Endpoint** in `src/Weft.Api/Endpoints/<Area>Endpoints.cs`: a static method with `[WolverineGet("/api/...")]`
   (or Post, Put, Delete), the manager as `[FromServices]`, the user from `Sessions.RequireUserId(principal)`. Every
   endpoint needs sign-in unless marked `[AllowAnonymous]`; `[Authorize(Policy = Sessions.AdminPolicy)]` only for
   server-admin operations. Who may touch a board is checked in the manager, never here.
8. **Web stub**: a default answer for the new address in `src/Weft.Web/tests/fixtures.js` once the page calls it.
9. **Tests** in `src/Weft.Core.Tests/<Subsystem>/`: engines directly, managers through
   `new TestCore().<Area>Manager()`. Assertions are awaited. Compare ordered lists as `string.Join(",", ...)`.

## Example

`GET /api/workspaces`: `WorkspaceResponse`, `IAccountManager.ListWorkspacesAsync`, `AccountManager`,
`Endpoints/WorkspaceEndpoints.cs`, `Accounts/AccountTests.cs` (`Workspaces_list_the_personal_one_first_then_teams_by_name`).

## Troubleshooting

- A 500 naming a missing JSON type: a record from step 2 is missing in step 3.
- `ArchitectureTests` fails: something calls sideways. Move the logic down a layer.
- A type from another subsystem isn't visible: move data down to `Weft.ResourceAccess` or `Weft.Utilities`;
  for a business rule, have the owning subsystem publish its result in a message.
