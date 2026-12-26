# Changelog

All notable changes to this module are documented here. Versions follow semantic versioning.

## [0.1.0] - Unreleased

### Added
- Initial module structure.
- Templates: `PhanTemplate` and `PhanTemplateDatabase` hold the Template of a class and its variants.
- Entities: `PhanEntity` has its own values and a link to its template, `PhanEntityDatabase` restores the link when
  loading and falls back to the default Template.
- IDs: every free ID is used again, the smallest one first. Fixed IDs are possible.
- Binary saving and loading of whole databases through streams.
- `PhanData.Duplicate` for presets, variants and copies.
- References: `PhanValueReference` saves an ID and finds its object on demand, `PhanObjectReference` can be shared.
- Texts: `GetText` searches the entity, its variant and the default Template in `PhanLocalization`.
- Events: `PhanEntityCreated` and `PhanEntityDeleted`, sent by the project.
- `module.json`: depends on `PhanCore` and `PhanLocalization`.
