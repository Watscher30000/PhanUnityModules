# Changelog

All notable changes to this module are documented here. Versions follow semantic versioning.

## [0.1.0] - Unreleased

### Added
- Initial module structure.
- Tiles: `PhanTile` with height, step cost and flags, own tile classes are possible.
- Grids: `PhanTileGrid` with levels of square or hexagon tiles, tile and data layers, ground height and liquids.
- Load order Template, variant, session: each step holds and saves only the cells it changes.
- Maps: `PhanTileMapTemplate`, `PhanTileMap` and `PhanTileMapDatabase` for sessions of several template databases.
- `PhanTilePosition` with `+` and `-`, and the occupants of each cell.
- `PhanTileMath`: neighbours, distance, range and line for all shapes.
- `PhanTileSearch`: paths, connected rooms and line of sight.
- `Fill` for lakes, rivers and seas.
- Versions per chunk for displays and the event `PhanTileChanged`, sent by the project.
- `module.json`: depends on `PhanCore`, `PhanLocalization` and `PhanEntities`.
