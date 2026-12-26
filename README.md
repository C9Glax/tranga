# Tranga

Automatic manga and metadata downloader.

## Features

- Watches sources for new chapters and downloads them
- Fills in manga and chapter metadata from third-party websites
- [MangaDex](https://mangadex.org) and [MANGA Plus](https://mangaplus.shueisha.co.jp) built in
- [Custom sources](docs/setup.md#custom-sources): add a website with CSS/XPath selectors, no code needed
- Notifications through [Apprise](https://github.com/caronc/apprise): Gotify, Telegram, Discord, ntfy.sh and more
- [Komga](https://komga.org/) and [Kavita](https://www.kavitareader.com/) libraries: scans chapters, and syncs metadata
  and covers to Komga
- [FlareSolverr](https://github.com/FlareSolverr/FlareSolverr) support

## Screenshots

Click a screenshot to see it in full size.

### Library

<table>
  <tr>
    <td align="center">
      <a href="Screenshots/startpage.png"><img src="Screenshots/startpage.png" width="400" alt="start page"/></a><br/>
      <b>Home</b>
    </td>
    <td align="center">
      <a href="Screenshots/manga.png"><img src="Screenshots/manga.png" width="400" alt="manga page"/></a><br/>
      <b>Manga page</b>
    </td>
  </tr>
  <tr>
    <td align="center">
      <a href="Screenshots/manga-light.png"><img src="Screenshots/manga-light.png" width="400" alt="light mode manga page"/></a><br/>
      <b>Manga page (light mode)</b>
    </td>
    <td align="center">
      <a href="Screenshots/tasks.png"><img src="Screenshots/tasks.png" width="400" alt="tasks page"/></a><br/>
      <b>Tasks</b>
    </td>
  </tr>
</table>

### Settings

<table>
  <tr>
    <td align="center">
      <a href="Screenshots/settings-sources.png"><img src="Screenshots/settings-sources.png" width="400" alt="settings: sources"/></a><br/>
      <b>Sources</b>
    </td>
    <td align="center">
      <a href="Screenshots/settings-appearance.png"><img src="Screenshots/settings-appearance.png" width="400" alt="settings: appearance"/></a><br/>
      <b>Appearance</b>
    </td>
  </tr>
</table>

### Adding a custom source

<table>
  <tr>
    <td align="center">
      <a href="Screenshots/settings-sources-new.png"><img src="Screenshots/settings-sources-new.png" width="270" alt="settings: the general step of creating a custom source"/></a><br/>
      <b>1. General step</b>
    </td>
    <td align="center">
      <a href="Screenshots/settings-sources-test.png"><img src="Screenshots/settings-sources-test.png" width="270" alt="settings: testing the search step of a custom source, with the results in the sidebar"/></a><br/>
      <b>2. Testing the search step</b>
    </td>
    <td align="center">
      <a href="Screenshots/settings-sources-custom.png"><img src="Screenshots/settings-sources-custom.png" width="270" alt="settings: sources with a custom source"/></a><br/>
      <b>3. The new source in the list</b>
    </td>
  </tr>
</table>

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
- [Translating](Frontend/TRANSLATING.md), on [Weblate](https://hosted.weblate.org/projects/tranga/)

Pull requests are welcome.

## Built With

**💙 [Blåhaj](https://www.ikea.com/us/en/p/blahaj-soft-toy-shark-90373590/) 🦈**
- [ASP.NET](https://dotnet.microsoft.com/en-us/apps/aspnet)
  - [EF Core](https://learn.microsoft.com/en-us/ef/core/)
- [PostgreSQL](https://www.postgresql.org/about/licence/)
  - [Ngpsql](https://github.com/npgsql/npgsql/blob/main/LICENSE)
- [Sixlabors.ImageSharp](https://sixlabors.com/products/imagesharp/)
- [FlareSolverr](https://github.com/FlareSolverr/FlareSolverr)
  - [FlareSolverrSharp](https://github.com/FlareSolverr/FlareSolverrSharp)
- [Apprise](https://github.com/caronc/apprise)
  - [apprise-api](https://github.com/caronc/apprise-api)
- [GitInfo](https://github.com/devlooped/GitInfo)
- [Git-Describe](https://github.com/tvdstaaij/node-git-describe)
- [xUnit](https://xunit.net/index.html?tabs=cs)
- [XmlSchemaClassGenerator](https://github.com/mganss/XmlSchemaClassGenerator)
- [NSwag](https://github.com/RicoSuter/NSwag)
- [Nuxt](https://nuxt.com/)
  - [Nuxt UI](https://ui.nuxt.com/)
  - [TailwindCSS](https://tailwindcss.com/)
  - [Lucide Icons](https://lucide.dev/)

## License

[GNU GPLv3](LICENSE)

## Acknowledgments

* [Choose an Open Source License](https://choosealicense.com)
* [Best-README-Template](https://github.com/othneildrew/Best-README-Template/tree/master)
* [Shields.io](https://shields.io/)

## Star History

<a href="https://star-history.dera.page/#c9glax/tranga&Date">
 <picture>
   <source media="(prefers-color-scheme: dark)" srcset="https://star-history.dera.page/svg?repos=c9glax/tranga&type=Date&theme=dark" />
   <source media="(prefers-color-scheme: light)" srcset="https://star-history.dera.page/svg?repos=c9glax/tranga&type=Date" />
   <img alt="Star History Chart" src="https://star-history.dera.page/svg?repos=c9glax/tranga&type=Date" />
 </picture>
</a>
