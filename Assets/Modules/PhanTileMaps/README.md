# Phan Tile Maps

Tile maps with height, square and hexagon tiles and liquids, for large chunked maps (world maps) and smaller multi-level
maps (buildings with floors).

Module id: `PhanTileMaps` - root namespace: `Phan.PhanTileMaps`

Needs Unity 6000.4 or newer, `PhanCore`, `PhanLocalization` and `PhanEntities` 0.1.0.

| Topic | Types |
|---|---|
| [Overview](#overview) | all |
| [Tiles](#tiles) | `PhanTile`, `PhanTileFlags` |
| [Grids and levels](#grids-and-levels) | `PhanTileGrid`, `PhanTileLevel`, `PhanTileShape` |
| [Height and liquids](#height-and-liquids) | `PhanTileLevel` |
| [Maps](#maps) | `PhanTileMapTemplate`, `PhanTileMap`, `PhanTileMapDatabase` |
| [Saving and loading](#saving-and-loading) | `PhanTileGrid`, `PhanTileMapDatabase` |
| [Editing templates](#editing-templates) | `PhanTileGrid` |
| [Positions and occupants](#positions-and-occupants) | `PhanTilePosition`, `PhanTileMap` |
| [Grid maths](#grid-maths) | `PhanTileMath` |
| [Searches](#searches) | `PhanTileSearch` |
| [Changes](#changes) | `PhanTileLevel`, `PhanTileChanged` |
| [Functions](#functions) | all |
| [Errors](#errors) | all |

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanTileMaps.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/`, `Editor/` - reserved for the display of the maps and editor-only code, empty for now.
- `Development/` - test scenes, dev scripts and tests. Only included in `PhanTileMaps-x.y.z.dev.zip`.
  - `Tests/DotNet` - edit mode tests for the pure C# part (`Phan.PhanTileMaps.Net.Tests`)

## Overview

| Word | Meaning | Example |
|---|---|---|
| Tile | A kind of tile. Cells only store its ID | grass, wall, water |
| Cell | One place of a level: ground height, one tile per layer, a liquid and data | `(12, 40)` |
| Level | Cells of a fixed size, split into chunks of 32 x 32 | ground floor, cellar, dungeon |
| Grid | All levels of a map | |
| Template | The map as it was built | Museum |
| Variant | Changes to the Template | Flora Museum |
| Session | Changes made while playing | the Flora Museum in this savegame |

Template, variant and session lie on top of each other. Each one only holds and saves the cells it changes, everything
else is read from the one before.

The module only provides these abilities. Files, rules, and when something is triggered or sent are up to the project.
The module is not thread-safe: call it from the main thread only.

## Tiles

Tiles are templates of `PhanEntities`:

```csharp
PhanTemplateDatabase<PhanTile> tiles = new("tile");

tiles.Set(new PhanTile());
tiles.Set(new PhanTile { Height = 5, StepCost = -1, Flags = PhanTileFlags.BLOCKS_SIGHT });
```

| Value | Meaning |
|---|---|
| `Height` | Height steps the tile adds to its cell. `0` lies flat, like a road |
| `StepCost` | Cost of a step onto the tile, 1 by default. A negative value blocks it |
| `Flags` | `BLOCKS_SIGHT`: can not be looked through. `ON_LIQUID`: lies on the liquid, like a bridge or ice |

The lower four bits of the flags belong to the module, the upper four are free for projects:

```csharp
public const PhanTileFlags FLAMMABLE = (PhanTileFlags)0b0001_0000;

if (tile.Has(FLAMMABLE)) { }
```

For more values, derive an own class from `PhanTile` and use `PhanTemplateDatabase<MyTile>`.

- Tile IDs go up to 65535. ID `0` (`PhanData.NULL_ID`) means no tile.
- A tile file has no version. After adding a value to an own tile class, older files can no longer be read.

## Grids and levels

```csharp
PhanTileGrid grid = new(PhanTileShape.HEXAGON_POINTED);

grid.SetTiles(tiles.Get);

PhanTileLevel level = grid.AddLevel(64, 64, 2, 1);

level.SetTile(0, 12, 40, GRASS);
level.SetTile(1, 12, 40, WALL);
level.SetGround(12, 40, 3);
level.SetData(0, 12, 40, 255);
```

This level has 64 x 64 cells, two tile layers and one data layer.

- All tile layers use the same tiles. What a layer is for (floor, walls, roofs) is up to the project.
- A data layer holds one byte per cell. The project decides what it means: explored, owner, brightness.
- `y` points up. On hexagon maps, every second row (`HEXAGON_POINTED`) or column (`HEXAGON_FLAT`) is shifted by half a
  tile.
- Check cells with `level.Contains` first, a cell outside of the level throws an exception or reads another cell.

## Height and liquids

The height of a cell is its ground plus the heights of its tiles, from the first layer to the last:

```csharp
level.GetHeight(12, 40);
```

A liquid is a tile with a surface height. Its depth is the surface minus the ground:

```csharp
level.SetLiquid(20, 30, WATER, 6);
level.GetDepth(20, 30);
```

`Fill` sets the liquid in the whole connected area that is lower than the surface. It stops at walls and higher ground,
and runs below tiles with `ON_LIQUID`. Without a tile it drains the area:

```csharp
level.Fill(20, 30, WATER, 6);
level.Fill(20, 30, PhanData.NULL_ID, 6);
```

The ground can not go below 0, so maps with a sea should start their land higher, for example at 50.

## Maps

Each map has its own template database with the Template and its variants. All sessions are in one database, so a map ID
is unique:

```csharp
PhanTemplateDatabase<PhanTileMapTemplate> museum = new("museum");
PhanTileMapDatabase<PhanTileMap, PhanTileMapTemplate> maps = new("map");

maps.AddTemplates(museum);

PhanTileMap map = new(museum.Get(2));
maps.Set(map);
```

A new session starts with the cells of its template, so load those first.

Projects can derive own classes from `PhanTileMapTemplate` and `PhanTileMap`. `Template` then needs a cast to the own
class.

`PhanData.Duplicate` copies a map without its cells.

## Saving and loading

The databases only hold the list of maps. The cells of each map are read and written on their own, so only maps in use
need memory:

```csharp
museum.Write(museum_stream);
museum.Get(1).Grid.Write(template_stream);
museum.Get(2).Grid.Write(variant_stream);

maps.Write(maps_stream);
map.Grid.Write(session_stream);
```

**Load in this order: Template, variant, session.** Call `SetBefore` before `Read`, because a file only holds the
differences to the step before:

```csharp
museum.Read(museum_stream);

PhanTileGrid template = museum.Get(1).Grid;
template.SetTiles(tiles.Get);
template.Read(template_stream);

PhanTileGrid variant = museum.Get(2).Grid;
variant.SetBefore(template);
variant.Read(variant_stream);

maps.Read(maps_stream);

PhanTileMap map = maps.Get(1);
map.Grid.SetBefore(map.Template.Grid);
map.Grid.Read(session_stream);
```

- Load the template databases and add them with `AddTemplates` before `maps.Read`.
- `SetBefore` takes over the shape, the tiles and all levels, and drops all changes of its own.
- `grid.Clear()` drops the changes as well: a session is then like its variant again.
- To free the memory of a map that is not in use, save its cells and call `Grid.Levels.Clear()`.
- The stream stays open, so several grids and databases fit into one stream.

If the variant of a session no longer exists, the session uses the default Template and a warning is logged. If its
whole template database is missing, the session has no Template and an error is logged. It still knows its database
(`TemplateKey`), so it is linked again the next time it is loaded with it.

## Editing templates

A template can be changed while a session on top of it is loaded. The session shows the change at once, except in the
layers of a chunk that the session has already changed: it has its own copy of them.

If such a session is saved afterwards, its old values count as changes and the edit is lost for this chunk. The safe
order is:

1. save the sessions
2. edit and save the template
3. load the sessions again

The size of a level can not be changed later, because variants and sessions would no longer fit to it. A new version of
the Template can have more levels and layers at the end: older files of variants and sessions can still be read.

## Positions and occupants

`PhanTilePosition` holds a map ID, a level and a cell. It is a small struct that entities can store and save:

```csharp
public PhanTilePosition Position;

Position = new(map.ID, 0, 12, 40);
Position += (1, 0);

(int x, int y) way = target.Position - Position;
```

`+` and `-` keep the map and the level. On hexagon maps they only count columns and rows, use
`PhanTileMath.GetNeighbour` for a step to a neighbour.

A map knows who stands on its cells:

```csharp
map.Enter(hero.Position, hero);
map.Leave(hero.Position, hero);

foreach (PhanData occupant in map.GetOccupants(position)) { }
```

- Add the map to its database first, because positions need its ID.
- Call `Enter` and `Leave` once for each cell a large object covers.
- Occupants are not saved. Entities save their position, and the project enters them again after loading.
- Do not call `Enter` or `Leave` for a cell while looping over its occupants.

## Grid maths

`PhanTileMath` only needs the shape. Cells are `(int x, int y)`, `position.Cell` returns the one of a position.

```csharp
(int x, int y) right = PhanTileMath.GetNeighbour(PhanTileShape.SQUARE, (12, 40), 1);

int distance = PhanTileMath.GetDistance(PhanTileShape.SQUARE, (0, 0), (3, 4));
```

Directions are numbered clockwise from the top:

```
Square        Pointed hexagon     Flat hexagon
7  0  4          5   0               0
3  .  1        4   .   1           5   1
6  2  5          3   2               .
                                   4   2
                                     3
```

- On squares, `diagonal` allows the directions 4 to 7. Without it, `(0, 0)` to `(3, 4)` is 7 steps away, with it 4.
- `GetRange` and `GetLine` can return cells outside of a level.

## Searches

### Paths

```csharp
List<(int x, int y)> path = PhanTileSearch.FindPath(level, hero.Position.Cell, door.Cell);

if (path == null) return;
```

The path starts with the first step and ends with the target. It is `null` if there is no way.

Without an own function, a step costs what `level.GetStepCost` returns: a tile with a negative cost blocks the cell,
otherwise the top tile counts. A liquid counts instead, unless a tile with `ON_LIQUID` lies on it. A cell without any
tile is blocked.

A project can use its own rule. It gets both cells and returns the cost, or a negative value if the step is blocked:

```csharp
var path = PhanTileSearch.FindPath(level, start, target, (from, to) =>
    Math.Abs(level.GetHeight(to.x, to.y) - level.GetHeight(from.x, from.y)) > 1 ? -1 : level.GetStepCost(to.x, to.y));
```

- The cheapest step should cost at least 1: use 1 for roads and 2 for grass. With lower values, the path may not be the
  cheapest one.
- With `diagonal`, squares also allow diagonal steps, but never around the corner of a blocked cell. They cost 1.41
  times as much. An own function has to add this itself (`DIAGONAL_COST`).
- If the target can not be reached, the whole reachable area is searched. `max_cost` limits this on large maps.
- A path stays on one level.

### Rooms

```csharp
List<(int x, int y)> room = PhanTileSearch.GetConnected(level, hero.Position.Cell, level.BlocksSight);
```

Returns all cells that are connected to the start until something blocks, followed by the blocking cells around them. A
wall with a hole does not block the sight, so the rule above also runs through it. Use `StepCost` to stop there:

```csharp
PhanTileSearch.GetConnected(level, start, (x, y) => level.GetStepCost(x, y) < 0);
```

### Line of sight

```csharp
foreach (var cell in PhanTileSearch.GetVisible(level, hero.Position.Cell, 12, level.BlocksSight))
    level.SetData(LIGHT_LAYER, cell.x, cell.y, 255);
```

Returns all cells that can be seen from the start, including the blocking ones. An own rule can also compare heights,
for example to look over hills.

## Changes

A display does not need events. It compares the version of each chunk with the one it has drawn:

```csharp
if (level.GetMeshVersion(chunk) != drawn_version) { }
```

`GetMeshVersion` counts changes of tiles, heights and liquids, also those of a neighbour at the edge of the chunk.
`GetDataVersion` counts changes of the data layers.

For everything else there is an event that the project sends itself when it is needed:

```csharp
PhanEventHub.Subscribe<PhanTileChanged>(item => PlaySound(item.Position));

PhanEventHub.Broadcast(new PhanTileChanged { Map = map, Position = position });
```

## Functions

### PhanTileGrid

| Function | Purpose |
|---|---|
| `Shape`, `Levels`, `Before`, `Tiles` | Shape and levels, the step before and the function that finds a tile by its ID. |
| `AddLevel(size_x, size_y, tile_layer_count, [data_layer_count])` | Adds a level at the end. |
| `SetShape(shape)`, `SetTiles(tiles)` | Only needed for the Template, later steps take them over. |
| `SetBefore(before)` | Puts the grid on top of another one. |
| `Clear()` | Drops all changes. |
| `Read(stream)`, `Write(stream)` | Loads or saves the changes. Returns `false` and logs an error if it fails. |

### PhanTileLevel

| Function | Purpose |
|---|---|
| `SizeX`, `SizeY`, `Contains(x, y)` | Size of the level. |
| `GetTile(layer, x, y)`, `SetTile(layer, x, y, tile_id)` | Tile ID of a layer. |
| `GetGround(x, y)`, `SetGround(x, y, height)` | Height of the ground. |
| `GetLiquid(x, y)`, `GetSurface(x, y)`, `SetLiquid(x, y, tile_id, surface)` | Liquid and the height of its surface. |
| `GetData(layer, x, y)`, `SetData(layer, x, y, value)` | Byte of a data layer. |
| `GetHeight(x, y)`, `GetDepth(x, y)` | Height on top of all tiles, depth of the liquid. |
| `BlocksSight(x, y)`, `GetStepCost(x, y)` | Rules made of the values of the tiles. |
| `Fill(x, y, tile_id, surface)` | Fills or drains the connected area. |
| `GetChunk(x, y)`, `GetCell(x, y)` | Number of the chunk and of the cell in it. |
| `GetMeshVersion(chunk)`, `GetDataVersion(chunk)` | Counters of the changes. |

### PhanTileMap, PhanTileMapDatabase

| Function | Purpose |
|---|---|
| `Grid` | The cells of the session. |
| `TemplateKey` | `LocKey` of its template database, for example `museum.template.`. |
| `Enter(position, occupant)`, `Leave(position, occupant)` | `Leave` returns `false` if the occupant was not there. |
| `GetOccupants(position)` | All occupants of a cell, empty if there are none. |
| `AddTemplates(templates)` | Adds the template database of a map. |

Everything else comes from `PhanEntities`.

### PhanTileMath

| Function | Purpose |
|---|---|
| `GetNeighbourCount(shape, [diagonal])` | 4, 6 or 8. |
| `GetNeighbour(shape, cell, direction)` | The cell next to it. |
| `GetDistance(shape, a, b, [diagonal])` | Number of steps between two cells. |
| `GetRange(shape, center, range, [diagonal])` | All cells within a distance, with the center. |
| `GetLine(shape, from, to)` | All cells of a straight line, with both ends. |

### PhanTileSearch

| Function | Purpose |
|---|---|
| `FindPath(level, start, target, [cost], [diagonal], [max_cost])` | Cheapest path, `null` if there is none. |
| `GetConnected(level, start, blocks, [with_border])` | Connected area, with or without the cells that block. |
| `GetVisible(level, start, range, blocks)` | Cells that can be seen. |

## Errors

Like Core, the module logs bad data and keeps running. If a file is damaged, `Read` returns `false` and the grid holds
the cells up to the damaged part, so call `Clear` if they should not be used.
