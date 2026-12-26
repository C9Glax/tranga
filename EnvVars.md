# Environment variables

With docker-compose, set the key in the `.env` column in `.env`. Variables without a key there are read by the services
but not passed through by the shipped compose file.

| Variable | `.env` key | Default | Meaning |
|---|---|---|---|
| AllowNSFW | `ALLOWNSFW` | unset | NSFW content in search results. `true` or `false` locks the option; unset means `false` and it can be changed under Settings, Behavior |
| DownloadLanguage | `DOWNLOADLANGUAGE` | `en` | Language of downloaded chapters |
| ChapterNamingScheme | `CHAPTERNAMINGSCHEME` | `?V(Vol. %V ) Ch. %C?T( - %T)` | Chapter file names: `%V` volume, `%C` chapter, `%T` title; `?X(...)` is kept only if `%X` has a value |
| MangaDirectory | `MangaDirectory` | `Manga` | Host directory for downloaded manga (compose only; covers are in a Docker volume). For Komga, mount it at `/tranga` |
| PUID | `PUID` | `1000` | User ID owning the files in `MangaDirectory` (compose only) |
| PGID | `PGID` | `1000` | Group ID owning the files in `MangaDirectory` (compose only) |
| FLARESOLVERR_URL | `FLARESOLVERRURL` | unset | [FlareSolverr](https://github.com/FlareSolverr/FlareSolverr) for requests Cloudflare rejected |
| APPRISE_URL | `APPRISE_URL` | `http://apprise:8000` | [apprise-api](https://github.com/caronc/apprise-api) instance sending notifications. Compose bundles one |
| MAL_CLIENT_ID | `MALCLIENTID` | unset | MyAnimeList client ID from [myanimelist.net/apiconfig](https://myanimelist.net/apiconfig) (App Type "other", any redirect URL). Without it MyAnimeList is not offered |
| ALLOW_PRIVATE_SOURCE_HOSTS | `ALLOWPRIVATESOURCEHOSTS` | `false` | Lets custom sources reach loopback, LAN and link-local addresses, which anyone with access to the UI can then use |
| UseAuth | `USEAUTH` | `false` | Require a login or API key on every request except health checks, API docs, `/auth/status`, `/auth/setup` and `/auth/login`. The frontend asks for an admin password on first use. An empty value is an error |
| AUTH_SIGNING_KEY | `AUTHSIGNINGKEY` | unset | Signs login tokens. Required with `UseAuth`, same value for every service. Changing it ends all login sessions; API keys keep working |
| POSTGRES_USER | `POSTGRESUSER` | `postgres` | Database user |
| POSTGRES_PASSWORD | `POSTGRESPASSWORD` | `postgres` | Database password |

Leave `RABBITMQUSER` and `RABBITMQPASSWORD` in `.env` at `tranga`: they only reach RabbitMQ, the services have `tranga`
written into the compose file.

If `MangaDirectory` does not exist on the host, Docker creates it owned by `root`. Create it first, or `chown` it to
`PUID:PGID`.

Generate `AUTH_SIGNING_KEY` with `openssl rand -base64 32`, or in PowerShell:

```powershell
$b = New-Object byte[] 32; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

## Advanced

| Variable | Default | Meaning |
|---|---|---|
| WORKERS_MIN | `1` | Task workers always running |
| WORKERS_MAX | half the CPU count | Most task workers |
| RABBITMQ_HOST | required | RabbitMQ host |
| RABBITMQ_PORT | required | RabbitMQ port |
| RABBITMQ_USER | required | RabbitMQ user |
| RABBITMQ_PASSWORD | required | RabbitMQ password |
| POSTGRES_HOST | `tranga-pg` | Database host |
| POSTGRES_PORT | `5432` | Database port |
| DBName | `tranga` | Database name |
| DBHost, DBUser, DBPass | unset | Override `POSTGRES_HOST`, `POSTGRES_USER`, `POSTGRES_PASSWORD` |
| DBConnectionLifetime | `60` | Seconds |
| DBConnectionTimeout | `30` | Seconds |
| DBCommandTimeout | `60` | Seconds |
