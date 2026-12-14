<h1 align="center">BlindPick</h1>

<p align="center"><b>Two lists. One pick. No peeking.</b><br>
A tiny anonymous web app for a StarCraft-style blind pick: both players write two lists, each picks one in secret,
and the picks are revealed only when both have chosen.</p>

<p align="center"><img src="docs/screenshots/home.png" alt="Start page" width="720"></p>

## How it works

1. **Start a blind pick.** One click creates a game and a unique link. No sign-up, no account.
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
- **Drafts.** The browser keeps pending changes locally when storage is available. If another tab changes
  your pick, review both versions before submitting. Only server-confirmed choices count at reveal.
  Your last lists are the default in your next game.
- **No text needed.** A name is enough, and even an empty list can be picked.
- **Fully anonymous.** No login, no cookies, no tracking. A random key in the browser's local storage proves your seat
  (not shared between devices).
- **Throwaway.** MongoDB automatically expires games after 30 days. Removal is asynchronous.
- **PWA.** Installable and works offline for the app shell; playing needs a connection.

## Under the hood

.NET 11, ASP.NET API hosting a Blazor WebAssembly PWA and MongoDB 5.1+.
Hexagonal architecture (`Domain`, `Application`, `Adapters.*`, `Web`), see [docs/design.md](docs/design.md).

## Run locally

Requirements: .NET 11.0 SDK, MongoDB on `localhost:27017`.

App and API (http://localhost:5180):

```bash
dotnet run --project src/BlindPick.Adapters.Rest --launch-profile http
```

Tests:

```bash
dotnet test
```

To include the MongoDB integration test, run `BLINDPICK_TEST_MONGO=mongodb://localhost:27017 dotnet test`
against a disposable local instance. The test creates and removes a unique database.

In Rider: use the shared run configuration from `.run/`.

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

One Docker image for the app (port 80). On upgrade the database user needs `collMod` to convert the existing CreatedAt index to TTL.
Older PWA clients must reload before submitting changes. PUT requests include the player's last confirmed
`revision`. An unversioned local draft requires review before it can replace the server state.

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
