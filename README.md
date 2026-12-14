# BlindPick

Two players each write two lists, lock in one blindly, and both chosen lists are revealed once both have chosen.
Open a game, send the link to the opponent; the first person who opens it takes the second seat.

Design: [docs/design.md](docs/design.md).

## Run locally

Requirements: .NET 11.0 SDK, MongoDB on `localhost:27017`.

App and API (http://localhost:5180):

```bash
dotnet run --project src/BlindPick.Adapters.Rest --launch-profile http
```

Sync process (http://localhost:5181, jobs at `/hangfire`):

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

The provider needs the client with the redirect URIs `{app}/authentication/login-callback` and
`{app}/authentication/logout-callback` (local: `http://localhost:5180`). Admins carry the role `admin-blindpick` and
get `/admin` (sync, job dashboard).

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
4. Sign-in: client `blindpick` in the repo `modmoto/IdentityServer`; give admins the role `admin-blindpick` in the
   admin UI of each stage (`/admin` of the identity provider).
