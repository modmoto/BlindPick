<h1 align="center">BlindPick</h1>

<p align="center"><b>Two lists. One pick. No peeking.</b><br>
A tiny web app for a StarCraft-style blind pick: both players write two lists, each picks one in secret,
and the picks are revealed only when both have chosen.</p>

<p align="center"><img src="docs/screenshots/home.png" alt="Start page" width="720"></p>

## How it works

1. **Start a blind pick.** One click creates a game and a unique link. No sign-up needed.
2. **Invite your opponent.** Tap *Invite* and let them scan the QR code, or switch to the link and copy it (on a computer the link is shown first). The overlay closes by itself as soon as they are there. The first person who opens it takes the second seat, anyone after that sees that the game is full.
   Your browser remembers your seat, so closing the tab by accident is fine: just open the link again.
3. **Write two lists** (A and B) and **pick one**. You can switch the pick or edit the lists as often as you like, as
   long as your opponent has not picked as well. Editing a list takes your pick back. On a phone, tap a list to open and edit it.
4. **Reveal.** As soon as both players have picked, the picked lists are shown to both. Picks are then locked.

| Invite your opponent | Write lists, pick one | Reveal |
|---|---|---|
| <img src="docs/screenshots/invite.png" alt="Invite link and two lists"> | <img src="docs/screenshots/pick.png" alt="Pick list B"> | <img src="docs/screenshots/reveal.png" alt="Both picks revealed"> |

<p align="center"><img src="docs/screenshots/reveal-mobile.png" alt="Reveal on a phone" width="320"><br>
<sub>Mobile first: it works the same on a phone.</sub></p>

## Good to know

- **Blind for real.** Your opponent only ever gets the list you picked, and only once both of you have picked.
- **Nothing gets lost.** Both lists and your pick are saved while you type, so closing the tab is fine. Your lists are the
  default in your next game.
- **No text needed.** A name is enough, and even an empty list can be picked.
- **Sign-in is optional.** Anonymously, a random key in the browser's local storage proves your seat. Signed in, the picks
  you start or join are kept under *My picks* and open on every device, including those made anonymously in the same
  browser before signing in. No tracking.
- **Throwaway.** A daily Hangfire job deletes anonymous games older than 30 days.
- **PWA.** Installable and works offline for the app shell; playing needs a connection.

## Under the hood

.NET 11, ASP.NET API hosting a Blazor WebAssembly PWA, MongoDB, and a separate Hangfire process for the cleanup.
Hexagonal architecture (`Domain`, `Application`, `Adapters.*`, `Web`), see [docs/design.md](docs/design.md).

## Run locally

Requirements: .NET 11.0 SDK, MongoDB on `localhost:27017`.

App and API (http://localhost:5180):

```bash
dotnet run --project src/BlindPick.Adapters.Rest --launch-profile http
```

Sync process (http://localhost:5181, jobs at `/hangfire`, local access only):

```bash
dotnet run --project src/BlindPick.Adapters.Sync --launch-profile http
```

Tests:

```bash
dotnet test
```

In Rider: use the shared run configs from `.run/`.

## Sign-in

OpenID Connect with `modmoto/IdentityServer`; the app is a public client (`blindpick`, code flow with PKCE), no secret
anywhere.

| Setting (env: `Auth__…`) | Default |
|---|---|
| `Auth:Authority` | `https://identity.modmoto.dev`; in Development `https://test.identity.modmoto.dev` |
| `Auth:ClientId` | `blindpick` |
| `Auth:Audience` | `blindpick-api` |

## PWA

The service worker only caches in the published build. Test offline:

```bash
dotnet publish src/BlindPick.Adapters.Rest -c Release -o artifacts/app
```

```bash
dotnet artifacts/app/BlindPick.Adapters.Rest.dll --contentRoot artifacts/app --urls http://localhost:5180
```

Open the page once, stop the server, reload.

## Release (Azure DevOps)

One Docker image for the app (port 80) and the sync process. The sync only listens inside the container (`SYNC_URLS`).

```bash
docker build -t blindpick .
```

Everything runs in one pipeline (`azure-pipelines.yml`): `build/build-stage.yml` tests and pushes `modmoto/blindpick`
to Docker Hub (service connection `official-docker-modmoto`), `deploy/deploy-stage.yml` copies `docker-compose.yml`
and the env file to `/usr/local/release-compose/blindpick/Test|Prod` and starts it (service connection
`HetziPrivate`). Deploys run for `main` only; Prod waits for the approval on the environment `blindpick-prod`.

1. New pipeline → GitHub → this repo → "Existing Azure Pipelines YAML file" → `/azure-pipelines.yml`.
2. Settings per stage are in `deploy/test.env` and `deploy/prod.env`. Secrets are in the variable groups
   `blindpick-test` and `blindpick-prod`:

| Secret | Value |
|---|---|
| `DB_SECRET` | letters and digits only; password of `admin`, applied on the first start only |

3. Domain (https://blindpick.modmoto.dev, test https://test.blindpick.modmoto.dev) and database backup: repo `modmoto/host-bootstrap`.
4. Sign-in: client `blindpick` in the repo `modmoto/IdentityServer`.
