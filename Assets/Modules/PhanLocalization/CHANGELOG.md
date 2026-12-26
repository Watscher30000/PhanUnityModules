# Changelog

All notable changes to this module are documented here. Versions follow semantic versioning.

## [0.1.0] - Unreleased

### Added
- Initial module structure.
- Texts: `PhanLocalizationHub` returns texts in the current language, its base language, the fallback language or
  the default language of the content, and shows the key if there is none. The fallback can be turned off.
  `SetLanguage` broadcasts `PhanLanguageChanged`.
- Language files: one YAML file, a folder of files or both per language, read by `PhanYAMLParser`.
- Placeholders: `PhanTextFormatter` fills in values, words in the right plural form and other texts.
- Contexts: `PhanTextContextHub` registers which values the texts of a type can use and writes a list of them
  for modders.
- Plural forms: `PhanPluralRule` with the rules of 68 language codes.
- Content: `Mount` adds the texts of player-made content under an id. `Set`, `Remove`, `RemoveAll` and `Save`
  let in-game editors change them.
- Unity, optional: editor-only `PhanLocalizationStaticReset` for Play Mode without a domain reload.
- `module.json`: depends on `PhanCore`, `optional` lists the static reset and `config` the settings.
