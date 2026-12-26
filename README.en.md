# SecretFlasherManaka More Actions

[简体中文](README.md) | English

Custom actions, Unity animation bundle import, MMD playback, and optional NPC spectators for **Secret Flasher Manaka**, using **BepInEx 6 IL2CPP**.

- To **add actions, replace animations, or change their effects**, see the [configuration guide](more-actions/README.en.md).
- To **connect your own mod to More Actions**, see the [external API guide](more-actions/API.en.md).

## Plugins

| Plugin | Version | Purpose |
| --- | --- | --- |
| More Actions | 1.10.1 | Radial-menu playback, Unity animation bundle import, native animation replacements, and in-game settings. |
| MMD | 1.8.0 | Direct VMD playback with separate expressions, lips, music, camera tracks, and timed lyrics. Requires More Actions. |
| NPC Spectators | 1.0.1 | Lets eligible ordinary pedestrians approach and watch. Can be used independently. |

Separate expression and lip files require MMD 1.4.0 or later.

Install **More Actions + MMD** for MMD playback. Add NPC Spectators if you want an audience. Follow the authors’ terms when adding motions, models, cameras or music.

Action packs can enable `allowMovement` and use `HeadAndArms` to preserve the native torso motion. MMD can optionally continue playback when movement is blocked.

## Installation

Install BepInEx 6 IL2CPP and exit the game. Merge the archive's `BepInEx` folder into the folder containing `SecretFlasherManaka.exe`. Update More Actions and MMD together, keeping your existing motions, music, and settings. See each plugin's guide for migration from Seleka2-prefixed versions.

## Guides

- [More Actions](more-actions/README.en.md) for custom actions, seated playback, Unity bundle import, and replacements.
- [MMD](mmd/README.en.md) for playing VMD motions and importing VMD motion packs.
- [NPC Spectators](npc-spectators/README.en.md) for manual gathering and action triggers.
- [External API](more-actions/API.en.md) · [Action events, Chinese](shared/动作事件说明.zh-CN.md)

## Known issues and reporting

- Some actions may end early at certain locations in the shopping mall.
- Retargeting to the current game character can leave errors in precise contacts such as joined hands, touching the face, or kneeling.
- Some sitting or hand/foot contact poses still pass through scene floors, and feet can turn unnaturally. Playback does not provide limb avoidance of scene geometry.

When reporting a problem, include `BepInEx/LogOutput.log`, the action name, approximate playback time, and scene.

## Open-source references and dependencies

### MMD references

| Project or resource | Reference scope |
| --- | --- |
| [UnityVMDPlayer](https://github.com/hobosore/UnityVMDPlayer/blob/2cee8abd56c68ad3e88bcf4086e33185aa5ca4e8/UnityVMDPlayer.cs) | Center, groove, and all-parent translation; the 0.08 unit scale; default A-pose; bone interpolation parameter layout; and MorphPlayer expression binding. Movement integrates with the game's character controller, while expressions use the game's overlay and appearance protection. |
| [three.js r160 — MMDLoader](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/loaders/MMDLoader.js) | VMD animation, interpolation, coordinate conversion, and camera implementation. |
| [three.js r160 — MMDAnimationHelper](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/animation/MMDAnimationHelper.js) | MMD animation evaluation and camera behavior. |
| [mmdparser bundled with three.js r160](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/libs/mmdparser.module.js) | VMD file structure and parsing. |
| [blender_mmd_tools unit reference](https://github.com/powroupi/blender_mmd_tools/wiki/1-MMD-unit-in-real-world-units) | Checking the convention of 0.08 meters per MMD unit. Blender is not required to run the plugin. |

These projects serve as algorithm, format, and behavior references. This repository uses its own C# VMD solver and implements a fixed character bone preset, reference rig preparation and reuse, background loading, character controller collision integration, cancellation, and radial-menu/settings integration.

The referenced UnityVMDPlayer revision and MIT license are documented in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Other projects and user-supplied assets retain their own licenses. Check the relevant authors' terms before redistributing motions, cameras, models, or music.

### Unity animation bundle reference

[AnimReplacer](https://f95zone.to/threads/secret-flasher-manaka-anim-replacer.299100/): bundle import, animation replacements, and standalone pose playback reference this project and source code supplied by its author. This plugin uses the game's radial menu and settings page; the original plugin supplies its own window and hotkeys. Author details and the original MIT license are included in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

### Runtime dependencies

- [BepInEx](https://github.com/BepInEx/BepInEx): plugin loading and configuration.
- [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop): IL2CPP interoperability.
- [HarmonyX](https://github.com/BepInEx/HarmonyX): patches to game methods.
