# Translating the Tranga frontend

Translate on [Weblate](https://hosted.weblate.org/projects/tranga/). `i18n/locales/en.json` is the source; the other files
in that folder are written by Weblate and are not edited by hand. Text from the backend (API errors, extension names and
descriptions) is not translated.

- Placeholders like `{count}`, `{name}` or `{url}` are replaced by the app. Keep them unchanged, but move them where the
  sentence needs them. `{query}` and `{id}` in the custom source texts are typed that way in the URL.
- Plurals are written as `one | other`, e.g. `{count} chapter | {count} chapters`. Keep the `|` and give as many forms as
  your language has.
- Texts for buttons, labels and menu entries should stay short, they have to fit into the interface.
- A text without a translation is shown in English, so partially translated languages work. Do not copy the English
  text to "fill the gaps".
