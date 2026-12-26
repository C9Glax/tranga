# Tranga

Tranga downloads manga and their metadata. It watches sources for new chapters, sends notifications through
[Apprise](https://github.com/caronc/apprise) and works with [Komga](https://komga.org/) and
[Kavita](https://www.kavitareader.com/) libraries. [MangaDex](https://mangadex.org) and
[MANGA Plus](https://mangaplus.shueisha.co.jp) are built in; other websites can be added as custom sources.

![Tranga home page](Screenshots/startpage.png)

## Install

Put [docker-compose.yaml](Tranga.AppHost/aspire-output/docker-compose.yaml) and
[.env](Tranga.AppHost/aspire-output/.env) into one directory. Set `USEAUTH` in `.env` to `true` or `false` (it ships
empty, which the services cannot parse; `true` also needs [`AUTHSIGNINGKEY`](EnvVars.md)), then run:

```bash
docker compose up -d
```

Open <http://localhost:5000>. Change settings in `.env`, not in the compose file.

## Documentation

- [Setup](docs/setup.md): libraries, custom sources, password reset
- [Configuration](EnvVars.md): environment variables
- [Screenshots](docs/screenshots.md)
- [Translating](Frontend/TRANSLATING.md), on [Weblate](https://hosted.weblate.org/projects/tranga/)

Pull requests are welcome.

## License

[GNU GPLv3](LICENSE)

**💙 [Blåhaj](https://www.ikea.com/us/en/p/blahaj-soft-toy-shark-90373590/) 🦈**
