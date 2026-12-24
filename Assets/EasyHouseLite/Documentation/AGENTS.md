# Easy House Lite for AI agents

Easy House Lite builds simple houses from a tiny JSON recipe. You can write
recipes for one house or a whole village and build them in Unity without
clicking.

## 1. The recipe

```json
{
  "name": "Corner house",
  "width": 11, "depth": 8,
  "wings": [ { "side": "Back", "offset": -1, "width": 4.5, "depth": 5 } ],
  "floors": 2, "storeyHeight": 2.8,
  "roof": "Gable", "pitch": 35, "overhang": 0.4,
  "style": "Cottage", "roofColor": "",
  "windowSpacing": 2.6, "doorPosition": 0.5,
  "x": 0, "z": 0, "rotation": 0
}
```

Every field is optional. A missing field keeps the default shown above.

| Field | Values | Notes |
|---|---|---|
| `width`, `depth` | 3-40 m | The main rectangle. Width runs along the front wall. The front faces -z. |
| `wings` | up to 2, one per side | `side`: `Back`, `Left` or `Right`. `offset`: -1 = at the start of that wall, 0 = centred, 1 = at the end. `width` along the wall, `depth` outwards. |
| `floors` | 1 or more | No limit (the builder caps at 60). |
| `storeyHeight` | 2.2-5 m | |
| `roof` | `Flat`, `Gable`, `Hip` | Flat gets a parapet. |
| `pitch` | 10-60 degrees | Gable and Hip only. |
| `overhang` | 0-1.5 m | |
| `style` | `Cottage`, `Stone`, `Modern` | Cream plaster + red tiles; grey stone + slate; white + charcoal. |
| `roofColor` | empty, `Red`, `Brown`, `Slate`, `Green`, `Charcoal` | Empty = the style's roof colour. Unknown names fall back to it (with a note). |
| `windowSpacing` | 1.4-12 m | Automatic walls: windows spread evenly, every floor. |
| `doorPosition` | 0-1 | The automatic front door, left to right. Ignored once `Front` is hand-placed. |
| `walls` | list | Hand-placed doors and windows, see below. Walls not listed stay automatic. |
| `x`, `z`, `rotation` | metres, degrees | Where the batch build places the house. When every house has x = z = 0, the batch lays them out in a grid. |

Shapes:
- **Rect:** no wings.
- **L:** one `Back` wing with `offset` -1 or 1 (or a `Left` / `Right` wing at an end).
- **T:** one `Back` wing with `offset` 0.

Hand-placed openings: each entry of `walls` names one wall and lists everything on it (an empty list = a blank wall):

```json
"walls": [ { "wall": "Front", "openings": [
  { "type": "GarageDoor", "at": 2.3, "floor": 0 },
  { "type": "DoubleDoor", "at": 6.2, "floor": 0 },
  { "type": "TallWindow", "at": 2.0, "floor": 1, "width": 0.8 },
  { "type": "Window", "at": 9.6, "floor": -1 } ] } ]
```

- `wall`: `Front`, `Right`, `Back`, `Left` (the main block; a wing can cover part of one) or a wing's outer wall `<Side>Wing.<Facing>`, e.g. `BackWing.Back`, `BackWing.Left`, `RightWing.Front`.
- `type`: `Door`, `DoubleDoor`, `GarageDoor` (ground floor only), `Window`, `TallWindow`, `SmallWindow`.
- `at`: the centre in metres from the wall's left end, seen from outside. `floor`: 0 = ground floor, -1 = every floor (windows only). `width`, `height`: 0 or missing = the type's size.
- Keep each opening 0.3 m from the wall ends and 0.3 m from other openings on the same floor. The editor enforces this; the builder drops openings that overlap.

Rules the builder applies (it never fails, it clamps and reports):
- A wing is narrower than the side it stands on (minus 1 m) and than the main roof span (minus 0.5 m). Wider wings are narrowed.
- On a Hip roof, a wing on a hip end is centred.
- Values out of range are clamped. The batch report lists every clamp.

## 2. Build a village

Write a JSON array of recipes (`village.json`), close the Unity editor on the project, then run:

```
Unity.exe -batchmode -projectPath <project> -logFile lite.log -executeMethod maleric.EasyHouseLite.Editor.LiteBatch.Run -input village.json -out <folder> [-prefabDir "Assets/EasyHouse Lite Output"] [-noPrefabs] [-shots] [-shotSize 1280x720]
```

Do not add `-nographics` when you want the PNGs; they need the GPU.

The output:
- `<folder>/<nn>-<name>.json`: the resolved recipe, `ok`, triangle count and notes (what was clamped).
- `<folder>/<nn>-<name>.png` and `<folder>/village.png` with `-shots`.
- `<folder>/summary.md`: one row per house.
- One prefab per house in `-prefabDir` (plain mesh + materials, no Lite component), and the scene `LiteVillage.unity`.

Exit code 0 means every house built. In the editor, **Tools > Easy House Lite > Build From Recipes...** does the same from a file.

Examples: `examples/village.json` (a street of 8) and `examples/village-square.json` (12 houses round a square, with hand-placed doors and windows; it is the `Demo/LiteShowcase.unity` scene).

## 3. Check your work

1. Read `summary.md`. Every row should say `yes`.
2. Read the notes. If a value was clamped, fix the recipe rather than relying on the clamp.
3. Look at `village.png`. Count the floors, check the roof shape, and check that the doors face the street (the front is -z before `rotation`).

## 4. Common mistakes

- Two wings on the same side. Only the first is built.
- A wing as wide as the house. It is narrowed; use a bigger main rectangle instead.
- Hand-placing a wall and forgetting the front door: a hand-placed `Front` has only what you list.
- Asking for dormers, balconies, chimneys or free polygon footprints. Lite does not have them. The full Easy House does.
- Placing houses closer than their size. Leave width + 6 m between centres.
