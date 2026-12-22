# Changelog

All notable changes to this module are documented here. Versions follow semantic versioning.

## [0.1.0] - Unreleased

### Added
- Initial module structure.
- Config: `PhanConfigHub` loads shipped `config/**/*.ini` files and a `user.ini` that overrides them,
  with typed `Get`, `TryGet` and `Set` methods, `Save`, `Reset` and `Clear`. `PhanINIParser`,
  `PhanINISection` and `PhanINIEntry` read and write INI text and remember where each value came from.
- Logging: `PhanLogHub` with five levels, exception and source location overloads, a queue until
  `BootUp`, a timestamped log file and `LogEvent`. Level, folder and file count are read from the
  `Logging` section; only the newest `FileCount` log files are kept and lines are written in batches
  of `BatchSize`.
- Events: `PhanEventHub` and `IPhanEvent` for type-safe global events that broadcast without allocating.
- Services: `PhanServiceHub` and `IPhanService` to register and find services by type.
- Random: deterministic `PhanRandom` instances based on SplitMix64, the global `PhanRandomHub` and
  stateless `PhanRandomHash` hashes for text and coordinates.
- Versions: `PhanVersion` to parse, compare and check `Major.Minor.Patch` versions.
- Unity: editor-only `PhanCoreStaticReset` for Play Mode without a domain reload, the optional
  `PhanLogUnityBridge` that forwards log lines to the Unity console and the optional
  `PhanLogFlushOnQuit` that closes the log file when the app quits.
- Errors: Core throws only when it can not work or the calling code is wrong; `Save` returns `false` when
  `user.ini` can not be written, and an unreadable `user.ini` or a broken log file is only logged.
- `module.json`: `optional` lists optional parts, `config` lists the config keys Core needs.
