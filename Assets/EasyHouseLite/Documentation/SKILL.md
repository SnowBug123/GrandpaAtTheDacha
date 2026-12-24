---
name: easy-house-lite
description: Build simple Unity houses and villages with Easy House Lite from a tiny JSON recipe (rect/L/T footprint, floors, Flat/Gable/Hip roof, 3 styles) and a batch command. Use when asked to make houses, a street or a village with Easy House Lite.
---

# Easy House Lite

1. Read `AGENTS.md` next to this file for the recipe fields and rules.
2. Write a JSON array of recipes. Give each house a `name`, a footprint (`width`, `depth`, optional `wings`), `floors`, `roof`, `style` (optional `roofColor`), and `x`, `z`, `rotation` for a village.
3. Run the batch build with `-shots` (see `AGENTS.md`, section 2).
4. Read `summary.md` and the notes, look at `village.png`, and fix the recipe if a value was clamped or a house looks wrong.

Keep it to what Lite has: rectangles with up to 2 wings, any number of floors, Flat/Gable/Hip roofs, auto windows, one front door, and the styles Cottage, Stone and Modern.
