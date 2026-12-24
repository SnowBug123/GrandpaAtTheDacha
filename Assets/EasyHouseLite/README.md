# Easy House Lite 1.0.0

A free procedural house builder for Unity 2022.3 or newer, Unity 6 included.
Render pipelines: Built-in, URP and HDRP (materials use Standard, URP Lit or HDRP Lit,
picked automatically; player builds keep the shader). The demo scene is lit for
Built-in and URP: in HDRP add a sky and exposure volume and raise the sun to daylight
(about 100,000 lux).

**Start with the User Guide:** `Documentation/UserGuide.pdf` (or `UserGuide.md`), a numbered
step-by-step guide with a table of contents and a script reference.

## Start

- **Window > Easy House Lite** (or **Open Editor** on a house): start from one of
  8 houses, then Footprint (size, Rect / L / T, floors), Roof (Flat / Gable / Hip),
  Openings, Style (Cottage, Stone, Modern, plus a roof colour) and Output (Save Prefab, Export OBJ).
  The window opens by itself once after import.
- **Many houses:** **Make a village** (8 houses on a street in matching styles, at the
  centre of the Scene view, also **GameObject > Easy House Lite > Village**) and
  **Make 10 variations** of the selected house. **Drop to ground** puts a house on the
  collider or terrain under it; new houses land on the ground by themselves.
- **Doors and windows:** automatic per wall, or placed by hand. On the Openings page
  (or **Place doors & windows**) hover a wall in the Scene view, click it, then
  **+ Door** / **+ Window** in the Scene panel; drag an opening along its wall, Delete
  removes it. Door, double door, garage door, window, tall window, small window;
  per floor or all floors.
- Demo scenes: `Demo/LiteDemo.unity` (6 houses) and `Demo/LiteShowcase.unity`
  (a 12-house village square, built from `Documentation/examples/village-square.json`),
  in the Asset Store package or the **Lite Demo** sample in the Package Manager (UPM package).

## AI agents and batch builds

`Documentation/AGENTS.md` and `Documentation/SKILL.md` describe the Lite recipe
JSON. Build many houses with no clicking:

```
Unity.exe -batchmode -projectPath <project> -executeMethod maleric.EasyHouseLite.Editor.LiteBatch.Run -input <recipes.json> -out <folder>
```

## Upgrade to Easy House

Import the full Easy House package into the same project, run
**Tools > EasyHouse > Convert Lite Houses**, check the result, then delete the
`EasyHouseLite` folder. Footprint, floors, roof, doors and windows (also hand-placed ones) carry over.

## Building houses at run time

`LiteHouse` and `LiteRecipe` work in players (Mono, IL2CPP, WebGL) without the editor:
add a `LiteHouse` to a GameObject and set `house.Recipe = new LiteRecipe { width = 10, depth = 8, floors = 2 }`.

Easy House Lite ships as compiled assemblies.

Publisher page: https://assetstore.unity.com/publishers/40273 (support contact details are on that page).
