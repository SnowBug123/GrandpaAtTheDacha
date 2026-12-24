# Easy House Lite: User Guide

**Version:** 1.0.0
**Publisher:** Marko Aleric
**Unity:** 2022.3 LTS or newer (Unity 6 included)

---

## Table of Contents

1. [Overview](#1-overview)
2. [Requirements and installation](#2-requirements-and-installation)
3. [Tutorial: your first house in 2 minutes](#3-tutorial-your-first-house-in-2-minutes)
4. [The Easy House Lite window](#4-the-easy-house-lite-window)
5. [Placing doors and windows](#5-placing-doors-and-windows)
6. [Many houses: villages and variations](#6-many-houses-villages-and-variations)
7. [Saving prefabs and exporting OBJ](#7-saving-prefabs-and-exporting-obj)
8. [Demo scenes](#8-demo-scenes)
9. [Render pipelines](#9-render-pipelines)
10. [Script reference](#10-script-reference)
11. [Recipes and batch builds](#11-recipes-and-batch-builds)
12. [Troubleshooting and FAQ](#12-troubleshooting-and-faq)
13. [Changelog](#13-changelog)
14. [Support](#14-support)

---

## 1. Overview

Easy House Lite builds simple, game-ready houses inside the Unity Editor. You set the size, the floors and the roof, add doors and windows by clicking a wall, and save the result as a prefab or an OBJ file. You do not need to model anything or set up textures.

**What you can build**

- **Footprints:** a rectangle, or a main block with up to two wings (L and T shapes).
- **Floors:** any number of floors.
- **Roofs:** Flat (with a parapet), Gable or Hip. Wing roofs meet the main roof in a valley.
- **Doors and windows:** six types (door, double door, garage door, window, tall window, small window), placed by hand or spaced automatically.
- **Styles:** Cottage, Stone and Modern, plus five roof colours.

Each house is one mesh with one material per surface (about 9,000 triangles), so it is light enough for large scenes.

Easy House Lite ships as two compiled assemblies (Runtime and Editor). It contains no C# source code.

---

## 2. Requirements and installation

**Requirements**

- Unity 2022.3 LTS or newer, including Unity 6.
- Built-in Render Pipeline, URP or HDRP.
- No other packages. Nothing connects to the internet.

**Install**

1. In Unity, open **Window > Package Manager**.
2. Select **My Assets** and find **Easy House Lite**.
3. Click **Download**, then **Import**, and import every file.

Everything goes into `Assets/EasyHouseLite`. The Easy House Lite window opens once by itself after the import. Open this guide at any time with **Tools > Easy House Lite > User Guide**.

**Remove**

Delete the `Assets/EasyHouseLite` folder. Houses you saved as prefabs keep their meshes; Lite House components in your scenes will show as missing scripts.

---

## 3. Tutorial: your first house in 2 minutes

1. Open any scene, or create a new one with **File > New Scene**.
2. Choose **GameObject > Easy House Lite > House**. A two-floor gable house appears at the centre of the Scene view and is selected.
3. In the Inspector, click **Open Editor**. The Easy House Lite window opens.
4. On the **Footprint** page, set **Width** to 12 and **Depth** to 9. Click **L** to add a wing at the back.
5. Set **Floors** to 3.
6. On the **Roof** page, choose **Hip**.
7. On the **Openings** page, turn on **Place in Scene view** (the button then reads **Placing in Scene view: on**). In the Scene view, move the mouse over the front wall and click it, then click **+ Door** in the Scene panel. Drag the new door along the wall to where you want it.
8. On the **Style** page, choose **Stone** and pick a roof colour.
9. On the **Output** page, click **Save Prefab**, then choose a name and folder (the default folder is `Assets/EasyHouse Lite Prefabs/`).

You can now drag the prefab into any scene. Every step can be undone with **Ctrl+Z** (**Cmd+Z** on macOS).

---

## 4. The Easy House Lite window

Open it with **Window > Easy House Lite**, or with **Open Editor** on a selected house. It edits the selected house. Use the **m / ft** switch at the top to change units.

| Page | What it does |
|---|---|
| **Overview** | 8 starter houses: click one to replace the selected house (Ctrl+Z undoes it), or, with no house selected, to create a new house on the ground. **Make a village** and **Make 10 variations**. For the selected house: **Randomize**, **Place doors & windows** and **Drop to ground**. |
| **Footprint** | Width, depth, Rect / L / T buttons, up to 2 wings (side, offset, width, depth), floors, storey height. You can also drag the edge handles in the Scene view. |
| **Roof** | Flat, Gable or Hip; pitch; overhang. |
| **Openings** | **Place in Scene view** on or off, **Auto window spacing** and **Auto front door**, then one card per wall with its doors and windows (type, floor, position, width, height). On a wall card, **+ Door** and **+ Window** add an opening, **Auto windows** turns the automatic windows into openings you can edit, and **Reset** returns that wall to automatic. |
| **Style** | Cottage, Stone or Modern, and the roof colour. |
| **Output** | **Mesh Collider** on or off, **Save Prefab**, **Export OBJ** and **Copy recipe JSON**. The triangle count is shown at the bottom of the window. |

The Inspector of a Lite House shows a short summary and the buttons **Open Editor**, **Place doors & windows** and **Rebuild**.

---

## 5. Placing doors and windows

Walls you do not touch get windows automatically, spaced by the **Auto window spacing** value, plus one front door placed by **Auto front door** (both on the Openings page).

To place openings by hand:

1. On the **Openings** page, turn on **Place in Scene view** (or click **Place doors & windows** in the Inspector or on the Overview page).
2. In the Scene view, move the mouse over a wall. It is highlighted.
3. Click the wall, then click **+ Door** or **+ Window** in the Scene panel.
4. Drag the opening along the wall. It snaps every 0.1 m and keeps 0.3 m from corners and other openings.
5. Press **Delete** (or **Backspace**) to remove the selected opening.

On the **Openings** page you can change each opening's type, width, height and floor (one floor or all floors). Once you place an opening on a wall, that wall stops adding automatic windows.

---

## 6. Many houses: villages and variations

- **Make a village** (on the Overview page, or **GameObject > Easy House Lite > Village**) builds 8 houses in matching styles along a street, at the centre of the Scene view.
- **Make 10 variations** builds 10 houses similar to the selected one, next to it.
- **Drop to ground** puts the selected house on the collider or terrain under it. New houses land on the ground by themselves.

---

## 7. Saving prefabs and exporting OBJ

- **Save Prefab** (Output page) asks for a name and folder (default `Assets/EasyHouse Lite Prefabs/`) and saves the house as a prefab, with its mesh and materials stored as assets in a "<name> Assets" folder next to it. The prefab works without the Lite House component, so it can be used in any project.
- **Export OBJ** writes an `.obj` file with its `.mtl` next to it, for use in other tools.
- **Mesh Collider** adds or removes a mesh collider that matches the house.

---

## 8. Demo scenes

Both scenes are in `Assets/EasyHouseLite/Demo/`.

| Scene | What it shows |
|---|---|
| `LiteDemo.unity` | 6 houses in the three styles, with all three roof types (Flat, Gable, Hip). |
| `LiteShowcase.unity` | A 12-house village square, built from `Documentation/examples/village-square.json`. |

Select any house in a demo scene and click **Open Editor** to change it.

---

## 9. Render pipelines

Easy House Lite picks the right shader for the active pipeline by itself: Standard (Built-in), URP Lit (URP) or HDRP Lit (HDRP). Houses never need manual material setup, and player builds keep the shader.

The demo scenes are lit for Built-in and URP. In HDRP, add a Sky and Fog Volume with exposure, and set the directional light to daylight (about 100,000 lux).

---

## 10. Script reference

You do not need any code to use Easy House Lite. This section is for building houses from your own scripts, in the Editor or at run time (Mono, IL2CPP and WebGL players). Namespace: `maleric.EasyHouseLite`.

### 10.1 LiteHouse (component)

| Member | Description |
|---|---|
| `LiteRecipe Recipe { get; set; }` | Gets a copy of the house's recipe. Setting it rebuilds the house. Change the copy, then assign it back. |
| `string RecipeJson { get; }` | The recipe as JSON text. |
| `bool AddCollider { get; set; }` | Adds or removes a matching MeshCollider and rebuilds. |
| `Mesh Mesh { get; }` | The generated mesh. |
| `void Rebuild()` | Builds the mesh again from the current recipe. |

Example, building a house at run time:

```csharp
using UnityEngine;
using maleric.EasyHouseLite;

public class SpawnHouse : MonoBehaviour
{
    void Start()
    {
        var go = new GameObject("My House");
        var house = go.AddComponent<LiteHouse>();
        house.Recipe = new LiteRecipe
        {
            width = 10, depth = 8, floors = 2,
            roof = "Hip", style = "Stone"
        };
    }
}
```

### 10.2 LiteRecipe (data)

A plain serializable class. Every field is optional and is clamped to a valid range when the house is built.

| Field | Type | Default | Range / values |
|---|---|---|---|
| `name` | string | "Lite House" | |
| `width`, `depth` | float | 10, 8 | 3 to 40 m |
| `wings` | List of LiteWing | empty | up to 2 |
| `floors` | int | 2 | 1 or more (capped at 60) |
| `storeyHeight` | float | 2.8 | 2.2 to 5 m |
| `roof` | string | "Gable" | Flat, Gable, Hip |
| `pitch` | float | 35 | 10 to 60 degrees |
| `overhang` | float | 0.4 | 0 to 1.5 m |
| `style` | string | "Cottage" | Cottage, Stone, Modern |
| `roofColor` | string | "" | empty (style colour), Red, Brown, Slate, Green, Charcoal |
| `windowSpacing` | float | 2.6 | 1.4 to 12 m |
| `doorPosition` | float | 0.5 | 0 (left) to 1 (right) |
| `walls` | List of LiteWallOpenings | empty | hand-placed openings |

Methods: `string ToJson(bool pretty)`, `static LiteRecipe FromJson(string json)`, `LiteRecipe Clone()`, `static LiteRecipe Random(int seed)`.

### 10.3 LiteWing

| Field | Type | Description |
|---|---|---|
| `side` | string | Back, Left or Right |
| `offset` | float | -1 = start of the wall, 0 = centred, 1 = end |
| `width` | float | along the wall, in metres |
| `depth` | float | outwards from the wall, in metres |

### 10.4 LiteWallOpenings and LiteOpening

`LiteWallOpenings` has `wall` (a wall id such as `Front`, `Back`, `Left`, `Right`) and a list of `openings`. Each `LiteOpening` has `type` (Door, DoubleDoor, GarageDoor, Window, TallWindow, SmallWindow), `at` (distance along the wall in metres), `floor` (-1 = every floor) and optional `width` and `height`.

### 10.5 LiteBuilder

`static Mesh LiteBuilder.Build(LiteRecipe recipe, Mesh target = null, List<string> notes = null)` builds a mesh from a recipe without a GameObject. `notes` collects any values that were clamped.

---

## 11. Recipes and batch builds

Every house is a small JSON recipe, so you can write many houses in one file and build them with no clicking:

- **In the Editor:** **Tools > Easy House Lite > Build From Recipes...** and pick a JSON file.
- **From the command line:**

```
Unity.exe -batchmode -projectPath <project> -executeMethod maleric.EasyHouseLite.Editor.LiteBatch.Run -input <recipes.json> -out <folder>
```

The full recipe format, with examples for AI agents, is in `Documentation/AGENTS.md`. `Documentation/SKILL.md` is an optional skill file for AI coding agents. Two example files are in `Documentation/examples/`.

---

## 12. Troubleshooting and FAQ

**The house is pink.**
The active render pipeline changed after the house was built. Select the house and click **Rebuild** (or reopen the project: every house rebuilds when it loads); its materials are created again for the current pipeline.

**The demo scene is dark in HDRP.**
See section 9: add a sky and exposure volume and raise the sun to daylight.

**I changed a value and the house did not update.**
The recipe is rebuilt when the Editor is idle. Click **Rebuild** if it does not update.

**Can I edit the mesh by hand?**
Save the house as a prefab first. The prefab's mesh is a normal mesh asset you can edit or replace.

**Can I use the houses in a commercial game?**
Yes. See `LICENSE.md`.

**Can I get the source code?**
No. Easy House Lite is free and ships as compiled assemblies; the source code is not included.

---

## 13. Changelog

**1.0.0** First release.

---

## 14. Support

Publisher page: https://assetstore.unity.com/publishers/40273 (support contact details are on that page).

For questions and bug reports, please include your Unity version, render pipeline and, if possible, the house's recipe (Output page > **Copy recipe JSON**).
