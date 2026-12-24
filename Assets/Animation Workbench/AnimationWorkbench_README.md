# MotionLabs Animation Workbench

Professional animation browser, keyframe editor and pose editing toolkit for Unity.

**📖 Full documentation: https://docs.playmations.com**

This file is the short version. Everything below has a longer, current chapter on
the documentation site - that is the one place kept up to date.

---

## Requirements

- Unity **2021.3 LTS or newer**
- A humanoid character prefab, for previews and pose editing
- Three Unity packages, offered automatically on first launch:
  - Animation Rigging (`com.unity.animation.rigging`) - IK
  - FBX Exporter (`com.unity.formats.fbx`) - skeleton & clip export
  - Editor Coroutines (`com.unity.editorcoroutines`) - async scanning

## Installation

1. Import the `.unitypackage` (**Assets → Import Package → Custom Package**).
   Upgrading, or moving from Lite to Pro? Import straight over the top - the
   assemblies keep their GUIDs, so nothing duplicates and your settings survive.
2. Accept the **Dependency Installer** prompt on first launch.
3. Open the tool: **Tools → Animation Workbench → Open** (`Ctrl+Shift+W`).
4. **Set up a preview character** - the one step you cannot skip. Open
   **Characters** and mark a humanoid prefab as default.
   Without it there is nothing to render previews on.

→ https://docs.playmations.com/docs/getting-started/installation

## What's in the box

| Area | What it does |
|---|---|
| **Animation Browser** | Animated thumbnails, scored search, stacking filters, multi-clip compare with ghost mode |
| **Keyframe Editor** | Timeline and curves, retiming, mirroring, onion skinning, clip versioning, event track |
| **Animation Layers** | Author a clip in stacked passes - weight, additive/override, masks, mute & solo |
| **Pose Editing** | Pose in the Scene view with FK and IK, pinned effectors, mirroring, motion trails |
| **Events & SFX** | Audio and spawn events on the timeline, audio library with variations and channels, runtime pipeline for builds |
| **Palettes & Rulesets** | Colour and group the library by rules instead of by hand |
| **Integration & Export** | Asset Inventory bridge, FBX skeleton export, humanoid bone mapping |

## Menu

Everything lives under **Tools → Animation Workbench**:

| Item | Shortcut |
|---|---|
| Open | `Ctrl+Shift+W` |
| Keyframe Editor | `Ctrl+Shift+K` |
| Characters | - |
| Audio Library | `Ctrl+Shift+X` |
| Settings, Profiler, Character Diagnostics, Documentation, Report a Bug | - |

Right-click in the Project window → **Animation Workbench** for **New Animation
Clip**, **Reveal**, **New Keyframe Editor** and **Export Skeleton Definition**.

→ https://docs.playmations.com/docs/getting-started/quick-start

## Where it puts things

| Location | Contents | Commit it? |
|---|---|---|
| `Assets/Settings/AnimationWorkbench/` | Settings, libraries, channels, rulesets, palettes, baked audio database, version history | **Yes** |
| `Library/AWAnimationPreviewCache/` | Rendered thumbnails | No - machine-local |

## Does my game depend on this?

Only if you use audio events - that ships one runtime component plus the baked
audio database. Everything else is editor-only, and clips stay ordinary `.anim`
files, so removing the tool leaves your animations working exactly as before.

→ https://docs.playmations.com/docs/audio-integration

## Lite and Pro

Consuming your library is free; producing with it has volume limits in Lite
(layers, versions, events per clip, custom rules, external folders). Content
authored in Pro always opens and previews correctly in Lite.

The exact numbers: https://docs.playmations.com/docs/editions

## Help

- **Documentation:** https://docs.playmations.com
- **Discord:** https://discord.gg/KzUqppKfTH
- **Bug reports:** in-editor Feedback Hub (*Tools → Animation Workbench → Help → Report
  a Bug*) or `#bug-reports` on Discord
- **Feature requests:** `#feature-requests` · **Showcase:** `#showcase`

---

© 2026 PH Productions · Licensed under the Unity Asset Store EULA.

Redistribution, resale, reverse engineering, decompilation, or reuse of source
code or algorithms is prohibited.
