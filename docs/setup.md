# Setup

Installation is in the [README](../README.md#install), configuration in [EnvVars.md](../EnvVars.md).

## Komga library

The "Library Root Path" is the path inside the Komga container where Tranga's `Mangas` volume is mounted, not the path on
the host or inside Tranga's containers. Mount the same volume into your Komga container and enter the mount point. A blank
field means `/tranga`.

## Kavita library

1. In Kavita, add a library whose folder is Tranga's `Mangas` volume, mounted into your Kavita container.
2. In Tranga, pick Kavita as the library type and enter the server's base URL and an Auth Key (Kavita 0.9.x or newer:
   User Settings, Manage Auth Keys).
3. Click Test Connection, then choose the Kavita library.

Tranga starts a Kavita library scan when chapters are downloaded or deleted. Kavita reads series metadata from the
`ComicInfo.xml` in each chapter, so Tranga does not push metadata or covers to it.

## Custom sources

Add a website under Settings, Sources, Add custom source. No code is needed; the form explains each step and can test it
against the website.

A custom source picks data out of web pages with CSS selectors or XPath expressions, optionally refined by a regular
expression. For pages that only get their content through JavaScript, it reads the website's JSON API with paths such as
`data` or `manga.title` instead. A source is a JSON document and can be shared.

Examples, also available through "Start from an example" in the form:

- [WeebCentral](../Extensions/Custom/Examples/weebcentral.json)
- [MangaTown](../Extensions/Custom/Examples/mangatown.json)
- [Manga.uno](../Extensions/Custom/Examples/mangauno.json) (JSON API)

The [prompt for AI agents](../Extensions/Custom/Examples/agent-prompt.md) has an agent write a definition for you.

- The data must be in what the server sends. JavaScript is not run; FlareSolverr only helps with Cloudflare challenges.
- Custom sources only reach public websites. For a source on your own network, set `ALLOWPRIVATESOURCEHOSTS=true` in
  `.env`.

## Reset the admin password

With `UseAuth` enabled, if you forgot the password or are locked out after too many failed logins, run:

```bash
docker exec -it <auth-container> /app/reset-password
```

It asks for a new password twice and clears the lockout. An empty password removes it, and the login page shows the
first-run setup again.
