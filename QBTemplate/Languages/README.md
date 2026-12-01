# QBTemplate language packs

Only English (`en-US`) and Japanese (`ja-JP`) are officially supported. The other
language packs in the `LanguagePacks` folder of the source repository (`de-DE`,
`es-ES`, `fr-FR`, `ko-KR`, `pt-BR`, `zh-CN`, `zh-TW`) are samples produced with AI
translation. Their translation quality and completeness are not guaranteed. Any
missing string is shown in English.

Create one directory per culture code under this directory, for example:

```text
Languages/
  de-DE/
    QBTemplate.Resources.resx
    de.png
    Manual/
      index.html
```

`QBTemplate.Resources.resx` contains UI and message strings. Missing keys fall back
to the built-in resources. Directories without any `.resx` file are ignored. A pack
whose `.resx` files contain no translation data at all is disabled with a warning,
and so is a pack with an invalid `.resx` file. The codes of the built-in languages
(`en-US` and `ja-JP`, case-insensitive) cannot be used for a language pack.

The optional flag image uses the lowercase ISO 3166-1 alpha-2 region code from the
culture name, such as `de.png` for `de-DE`.
