# Roadmap

What is built, what comes next, and the design decisions behind the board. Work one milestone at a time; tick its
boxes as they land.

**v0.1 goal:** Weft runs locally in Docker (`docker compose -f deploy/compose/compose.yaml up -d --build`), a person
can sign in, make boards with lists and cards, and share a board with a team that sees changes live.

## Milestones

### M0: scaffold

- [x] Solution layout: `Weft.Contracts`, `Utilities`, `ResourceAccess`, `Accounts`, `Boards`, `Operations`, `Core`,
      `Api`, `Core.Tests`, `Web`
- [x] Plumbing: bundled PostgreSQL, HTTPS (self-signed by default), security headers, cross-site check, log buffer,
      live updates stream (`/api/live`), Wolverine messaging with Postgres outbox, OpenAPI and `/docs`
- [x] `scripts/dev.sh` (Podman or Docker), `scripts/check.sh`, Dockerfile, compose file, CI
- [x] Architecture, file size, partials, migration and data path tests
- [x] Web shell: Svelte 5 + Vite, design tokens in `styles.css`, Playwright + axe test
- [x] AGENTS.md, CONTRIBUTING.md, this roadmap

### M1: accounts

- [x] Entities: `User`, `Workspace` (personal or team), `WorkspaceMember` (role: Owner, Admin, Member, Viewer)
- [x] First-run setup creates the first user (server admin) and their personal workspace
- [x] Sign-in with a cookie, lockout (fixed: 5 wrong passwords, 15 minutes), known devices, per-address limit,
      sign-out, change password, sign out everywhere
- [x] `RequireAuthorizeOnAll` on endpoints, `/openapi` behind sign-in; `GET /api/workspaces`
- [x] `Fakes/` and `TestCore` in the tests; the `add-stored-entity` and `add-core-operation` skills
- [x] Web: setup and sign-in screens, a workspace page that lists (no) boards

Left for later: lockout rules an admin can change and "always use HTTPS" (a security settings screen), API tokens,
password reset links and a recovery setting, removing people (comes with M5's members).

### M2: boards core (back end)

- [ ] Entities: `Board` (workspace, name, colour, archived), `BoardList` (board, name, rank, archived),
      `Card` (list, title, rank, description, due, archived, version)
- [ ] `RankEngine`: rank between two neighbours, rebalance only when keys get long (never renumber a list on move)
- [ ] `BoardManager`: create, rename, archive boards, lists and cards; `MoveCard(cardId, toListId, afterId, beforeId)`;
      `MoveList`
- [ ] One board-load endpoint: lists + card summaries (title, labels, assignees, due, checklist counts); the full
      card loads on its own address
- [ ] Concurrency: Postgres `xmin` as the card's version; a stale edit answers 409 and the page reloads the card
- [ ] Index `(ListId, Rank)` for cards, `(BoardId, Rank)` for lists

### M3: board UI

- [ ] Board screen: horizontal lists, vertical cards, inline "add a card" and "add a list"
- [ ] Drag and drop by pointer events, plus keyboard: Space picks up, arrow keys move, Space drops, Escape cancels;
      announced through a live region
- [ ] Optimistic moves: the card moves at once; on failure it goes back with a toast
- [ ] Card detail as a panel with its own address (`/boards/{id}/cards/{cardId}`)
- [ ] axe tests for the board and card screens, keyboard tests for moving

### M4: card detail

- [ ] Markdown description (rendered safely, no raw HTML)
- [ ] Labels (per board), due dates, checklists, assignees, archive and restore

### M5: teams and live updates

- [ ] Team workspaces, invite links (no email), roles, leaving and removing members
- [ ] `AccessValidationEngine`: who can see and change a board
- [ ] Live updates per board: topic `board:{id}`, sent only to pages that may read that board

### M6: v0.1 hardening

- [ ] Card activity log (who did what, when)
- [ ] Backups include every new table (`BackupTables.All`)
- [ ] Seed a board with 1,000 cards; board load and card move stay fast
- [ ] README with the Docker quick start; a clean-machine `docker compose up` works

### After v0.1

Filters and search, more views over the same cards (table, calendar, group by label or assignee), custom fields,
board templates, Trello JSON import, automation rules, notifications, an MCP server, releases and a published image,
a docs site.

## Board design decisions

- **Hierarchy:** workspace → board → list → card. Every user has a personal workspace; teams are workspaces with
  members. A board belongs to one workspace.
- **Lists are fixed columns in v0.1.** Cards keep their own fields (labels, assignees, due, archived) rather than
  meaning carried by which list they sit in, so group-by views and a table or calendar can come later without a
  migration.
- **Ordering:** fractional rank strings (sorting by ordinal string comparison). A move writes one row.
- **Loading:** one request for the whole board (summaries only); detail loads on open. The page never polls.
- **Live updates:** the server sends only a topic; the page loads what changed through the normal API with its own
  sign-in, as now.
- **Permissions:** a business rule in `Weft.Boards` (`AccessValidationEngine`), not in endpoints. This differs from
  ChefBot, where managers never check roles.
- **Accessibility:** every screen passes axe in light, dark and phone layouts; drag and drop always has a keyboard way.
