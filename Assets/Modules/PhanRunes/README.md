# Phan Runes

Original fantasy rune sets as tile-map sprite sheets, drawn to avoid real symbols that hate groups have misused.

Module id: `PhanRunes` - root namespace: `Phan.PhanRunes`

## Rune sets

| Set | Inspired by | Cases | Rule |
|---|---|---|---|
| Stave | Germanic runes | lower + upper | One stave, branches on one side only. Capitals add a second stave. |
| Lapidary | Latin/Greek inscriptions | upper only | Body (column, twin columns, arch, cup, slash, backslash, ring) plus crown on a plinth. |
| Notch | Slavic/Baltic tally marks | lower + upper | Tally frames with a ring above or inside. Capitals get an underline. |
| Japonic | Kanji strokes and tallies | lower only | Two stacked straight components. Digits grow stroke by stroke. |
| Thread | Connected script | lower + upper | Joined on the midline. Capitals thicken the thread. |

Every set covers `a-z`, `0-9` and `. : , = + - * ( ) ?`.

Safety rule: no glyph may form Othala, Sig or double Sig, Algiz/life or death rune, Tyr arrow, Wolfsangel,
six-armed Hagal star, swastika, kolovrat, sun cross or Celtic cross, valknut, triskele, Identitarian lambda
or manji. The asterisk has five arms. Check every new or changed glyph against this list.

## Sheets

`DotUnity/Textures/PhanRunes-<Set>.png`, 2048x1024 px, white strokes on a transparent background (tint in Unity).

- 64 px per unit. A rune is 1x2 units (64x128 px); a cell is 2x2 units (128x128 px).
- The rune sits centred in its cell: x 32-96 px, y 0-128 px.
- 13 columns, 6 rows, cell (0,0) top left. Every sheet has the same layout:

| Row | Cells |
|---|---|
| 0 | `a b c d e f g h i j k l m` |
| 1 | `n o p q r s t u v w x y z` |
| 2 | `A B C D E F G H I J K L M` |
| 3 | `N O P Q R S T U V W X Y Z` |
| 4 | `0 1 2 3 4 5 6 7 8 9` |
| 5 | `. : , = + - * ( ) ?` |

Single-case sets repeat their one form in the other case rows (Lapidary rows 0-1 copy rows 2-3,
Japonic rows 2-3 copy rows 0-1). The cells right of column 12 and below row 5 stay empty.

Thread runes connect when placed 1 unit (64 px) apart.

## Structure

- `DotNet/` - pure C# code with no Unity references (assembly `Phan.PhanRunes.Net`, `noEngineReferences`).
  Targets C# 9 / .NET Standard 2.1 so it also builds outside Unity.
- `DotUnity/` - Unity integration (assembly `Phan.PhanRunes.Unity`).
  - `Textures/` - the rune sheets.
- `Editor/` - editor-only code (assembly `Phan.PhanRunes.Editor`).
- `Development/` - dev tools and tests. Only included in `PhanRunes-x.y.z.dev.zip`.
  - `Tools~/` - sheet renderer (Node, ignored by Unity because of the `~`).
    - `glyphs/*.json` - glyph data, one file per set: SVG paths on a 10x20 grid (the 1x2-unit rune box),
      parts joined with `|`, `.x,y` is a dot. Strokes are 1.25 grid units wide with round ends.
    - `render-runes.mjs` - checks every set (all glyphs present, none outside its cell, no two alike)
      and writes the sheets. Nothing is written if a check fails.

Regenerate the sheets after changing glyph data:

```
cd Development/Tools~
npm install
npm run render
```

`npm run render -- --preview <folder>` also writes copies on a dark background for viewing.

Inside `namespace Phan.PhanRunes.Unity`, a fully qualified `Unity.Something` resolves to this namespace.
Use `using` directives at the top of the file or `global::Unity...` instead.
