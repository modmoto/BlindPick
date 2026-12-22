# BlindPick

BlindPick: two players each write two lists, lock in one blindly, both chosen lists are revealed once both have chosen.

Design, decisions and open points: [docs/design.md](docs/design.md). Running and release: [README.md](README.md).

## Working style (requested by the user)

- Talk to the user in German, short and concise, no AI fluff. Everything written in the repo (routes, code, comments,
  UI texts, docs, domain terms) is in English.
- Few comments in code: only a short comment above a type or function whose name does not say enough, none inside
  function bodies unless the reason cannot be seen from the code.
- Strict DDD + hexagonal: logic only in domain/application, UI replaceable, UI without its own logic.
- Mobile first: check every UI change at 375px.
- Record decisions in the design doc (table "Decisions"), open work in its section "Open points".

## Architecture

- `Domain`: business rules, no dependencies. Also runs in the browser.
- `Application`: use cases and ports (`Ports/`), depends on `Domain`.
- `Adapters.*`: implement or drive the ports. `Rest` serves the API and hosts the Blazor WebAssembly app, `Sync` runs
  the Hangfire jobs, `Mongo` stores data and jobs. Each external system gets its own adapter project.
- `Web`: Blazor WebAssembly PWA, depends on `Contracts` and `Domain` only.
- Sign-in (OpenID Connect) is optional: everything works anonymously, only "My picks" needs it. No admin area; the
  Hangfire dashboard only runs in the sync process (local access).
- `Contracts`: DTOs shared by API and app.

## Configuration and secrets

- Settings in `appsettings.json`, overridden by env vars (`Section__Key`). Every new variable also goes into
  `docker-compose.yml`: settings into `deploy/test.env` and `deploy/prod.env`, secrets into the variable groups
  `blindpick-test`/`blindpick-prod` and as `export` into `deploy/deploy-stage.yml`.
- Local secrets in user secrets, on servers env vars. Never print, log or commit them.

## Pitfalls

- Mac: `/usr/local/share/dotnet` must come first in the PATH (otherwise `~/.dotnet/dotnet`).
- `wwwroot/index.html` loads `_framework/blazor.webassembly.js` without a fingerprint placeholder – otherwise the
  published PWA hangs on "Loading".
- The service worker only works in the publish build.
- Signing in needs the client at the identity provider (repo `modmoto/IdentityServer`), also for `http://localhost:5180`.
- Calls that must not go out without the token of a signed-in user are listed in `BearerWhenSignedIn.NeedsSignIn`.
- Hangfire.Mongo needs `CheckQueuedJobsStrategy.TailNotificationsCollection` (standalone mongod without a replica set).
- A new project must be added to the `Dockerfile` (`COPY` of its csproj) and to the solution file.
- UI checks without touching local data: run with `Mongo__Database=blindpick_uitest`.
