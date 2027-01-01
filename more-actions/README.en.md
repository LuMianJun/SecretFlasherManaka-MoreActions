# More Actions configuration guide

[简体中文](README.zh-CN.md) | English | [External API](API.en.md) | [action.json structure](#actionjson-structure)

Use Unity animation bundles to add radial-menu actions or replace native animations. Edit an action's `action.json` to add music or adjust its camera and stamina effects.

## Quick start

### What you can do

- Import Unity animation bundles, play new actions from the native radial menu, and save an action to each number-key slot.
- Add [prop tracks](#prop-tracks) to standalone Unity actions. Props can follow bones or use the starting position, with separate visibility options for the body and face cameras.
- Play custom actions from the radial menu while the game's Time Stop skill is active.
- Apply replacement packs in bulk or choose a separate source for each native animation.
- Adjust music, expression overlays, and camera options in game. Install MMD to play VMD motions.

### Add animation bundles

Install BepInEx 6 IL2CPP and exit the game. Extract the archive into the folder containing `SecretFlasherManaka.exe` and merge the `BepInEx` folders. Place Unity animation bundles under `BepInEx/plugins/SFMMoreActions/Actions/`. Use a separate subfolder for each pack:

```text
Actions/
├─ MyPack/
│  ├─ MyPose.bundle
│  └─ Walk.bundle
└─ OtherPack/
   └─ MyPose.bundle
```

While the game is open, add the files and select **Settings → More Actions → Reload actions**. Select new actions from the radial menu. Select clips with native animation names in **Manage animation replacements**.

### Reload actions

Wait for the initial action load to finish, then select **Reload actions**. The plugin finds every added, changed, or removed pack before loading the affected files. Unchanged actions keep their cached assets. Actions that share a Unity bundle update together. Changing music, a camera, expressions, or lyrics also marks the relevant pack for reload.

If validation fails, the previous action remains available. The settings page shows the results, and the BepInEx log gives the specific error. A playing action stops and restores the character pose if it is successfully replaced or removed. Radial shortcuts remain bound when the action ID stays the same.

### Play from the radial menu

Select an imported action. To play an installed seated action, sit in a native chair and open the common radial menu.

1. Enter a scene, stand up, and stop moving.
2. Hold any number key from **1–8** to open its native radial menu.
3. Keep holding the key and use **Z / X** to switch pages until you find the imported action.
4. Point the mouse toward the action and release the number key to play it, or confirm with the left mouse button.

These are the default bindings; use your own bindings if you changed them. Each slot remembers its selection. A short press of its number key later executes the saved action.

Resources prepare in the background. If an action has not appeared yet, reopen the menu later. Selecting an action that is still loading queues it until ready. Select it again to cancel the pending request, or select another action to replace the request.

### Stop, switch, and open menus

By default, move or select the same action again to stop it. When you select another action, the current one keeps playing if the new action is unavailable or its assets are still loading. Switching to a native operation or entering a restricted state also stops playback.

When switching from a native pose that allows transitions, the player prepares the resources first, exits the native action, and starts the custom action. Handcuffs, crouching, sitting, and special interactions still follow native restrictions.

Opening a menu with Tab or Esc preserves the current action. If the menu pauses the game, the action, music, and camera pause together and resume when it closes.

Actions with movement use the game's character controller and retain collision. By default, an obstruction stops playback, and the character stays at the position actually reached. Hair, skirt, and other secondary physics remain under game control.

More Actions 1.10.0 supports moving during standalone Unity and MMD actions. For VMD playback, update the MMD plugin to 1.8.0 as well.

By default, auto-follow and auto-run prevent standalone actions from starting and interrupt active playback, regardless of the MMD collision setting.

For auto-follow or auto-run, enable the mode before selecting the action. Using a native radial shortcut to change modes during playback still interrupts the action.

Set `"allowMovement": true` at the top level of the action’s `action.json` to start or continue playback during manual movement, auto-follow or auto-run. The game controls horizontal movement and turning. Select the action again to stop it. Full-body actions are supported, but overriding leg bones can cause foot sliding. A supplied camera may lose framing. Seated actions keep their chair restrictions.

To keep the native walking motion, set `"bodyMask": "HeadAndArms"` and `"allowMovement": true` at the top level of `action.json`. Omit `bonePaths` to use the entire preset. The mask alone does not enable movement.

Enable **Continue when blocked** under **Settings → More Actions → MMD** for the next MMD playback. Collisions still apply. Movement resumes from the actual position without making up lost distance, so the supplied camera may lose framing. External position changes no longer cancel playback, but movement input still does.

### Seated actions

Set `requirements.posture` to require a chair. This upper-body example keeps the native seated hips and legs.

```json
{
  "requirements": { "posture": "NativeChair" },
  "bodyMask": "UpperBody"
}
```

Use the game's chair interaction and hold the common radial-menu key (**1** by default). The seated menu lists the new actions after the native commands as soon as it opens. Once the character is seated, select an action to play it. Use **Z / X** to change pages. Clips named after native animations can also be imported as standalone seated actions.

`NativeChair` sets the playback requirement. Use `FullBody` (default) for a clip that animates the hips and legs, or narrow the selection with `LowerBody` or `bonePaths`. The player stays bound to the native seat. Standing up, changing seats, using a native seat interaction, or entering native climax ends the action. A one-shot ends with the clip. Select a looping action again to stop it.

Once playback starts, the action can apply its configured effects while the player remains in the same chair. For example, `stats.ecstasyPerSecond` adds arousal during the seated action. Pausing the game or opening a game menu suspends these effects. They stop when the action ends. The game continues to absorb any bladder refill already queued.

The player controller stays at the seat, and playback skips embedded clip events. If `bodyMask` and `bonePaths` include the hips and `writeHipTranslation` is on, Humanoid poses apply vertical hip movement to the model. Explicit Generic clips apply the sampled local hip offset on the game skeleton.

Set `requirements.frontExposure` to `true` to use the native clothing and costume check. The game shows its usual message when the condition prevents playback. Covering up during playback ends the action.

### Switch animation clips and apply expressions

The example uses Nipple Play. Press F to switch between its two clips.

```json
{
  "loop": true,
  "variants": {
    "alternateClips": ["assets/clips/eroaction_chikubilinearmiddle.anim"]
  }
}
```

With an explicit Unity `bundle` and `clipAsset`, press the native interaction key (**F** by default) to cycle from the main clip through its `variants.alternateClips` and back. Switching preserves the current normalized phase, then uses the cycle duration of the selected clip or size group. F switching requires `loop: true`. Choose either an IKU sub-clip or F switching for each action. Clips reserved for IKU anywhere in the same bundle cannot be used as alternates. Use clips with the same animation type. If the action controls the hips, set `writeHipTranslation` to `false` to keep switching from jumping to another motion trajectory.

For explicit Humanoid actions, each key under `variants.breastSize` must match the main or an alternate clip reference. That clip supplies the middle pose. Supply the small and big clips from the same bundle.

```json
{
  "clipAsset": "PoseMiddle",
  "variants": {
    "breastSize": {
      "PoseMiddle": { "smallClip": "PoseSmall", "bigClip": "PoseBig", "thresholds": [-100, 0, 700] }
    }
  }
}
```

The live Animator's `BreastSize` linearly blends adjacent sizes and clamps at either end. All three clips share the same normalized phase. The cycle duration is the weighted mean of the clip lengths divided by the playback rate. Each group requires three finite, strictly increasing `thresholds` in small, middle and big order. In the seated pack, Nipple Play uses `[-100, 1, 700]` for its `ChikubiRotate` clips and `[-100, 0, 700]` for its `ChikubiLinear` clips. Hand Bra (`Tebura`) uses `[-100, 100, 700]`. F switches the entire group. Omit `breastSize` to play single clips as usual.

Set `stateSpeed` and `useMotionSpeedScale` at the top of `action.json` for a single clip, F-switchable clips, or size blends. The seated pack uses 1.3 and enables speed scaling for Nipple Play. Hand Bra uses the defaults. At a breast size of 350, Nipple Play's linear motion mixes the medium and large clips equally. At game speed 1 the result is about `(0.25 + 0.3667) / 2 / 1.3 = 0.2372` seconds per cycle.

The player reads `expression.json` in the action folder automatically. To use a different filename, set `expressionFile` in `action.json`. See the [expression configuration guide](EXPRESSIONS.en.md).

### Replace native animations

1. Add animation bundles, select **Reload actions**, and open **Settings → More Actions → Manage animation replacements**.
2. Choose a view: select items or apply a whole pack in **By pack**, or choose sources per native animation in **By animation**.
3. Turn on **Enable replacements**.
4. Close settings and return to standing idle to apply the selections. Trigger the animation through its normal game controls afterward.

The manager supports mouse and keyboard navigation. Both views share the same configuration; switching views preserves selections.

- **By pack:** choose a pack on the left, then select individual entries, **Apply pack**, or **Clear pack** on the right.
- **By animation:** hides the pack sidebar and uses the full width for native animations. Click the source on the right and choose **Original** or a pack.
- **Selected only:** shows entries with a valid saved selection.
- **Enable replacements:** off by default. Selected resources apply only while enabled; turning it off preserves the selections.
- **Back or Esc:** closes a source picker first, then returns from the manager to More Actions settings. Further back navigation follows the native settings behavior.

Each native animation uses one source; different animations can use different packs. **Apply pack** updates animations covered by that pack. **Clear pack** removes selections currently supplied by that pack and preserves other selections.

Selections apply with menus closed while the character is standing and performing no action. Application is deferred during crouching, sitting, playback, or transitions.

Replaced animations still use native triggers, state machines, movement, collision, and event receivers. Bundles supply the body animation; the main view retains the original clip's camera tracks.

Native animations display their localized game names. External action and pack names use their authors' names.

### In-game settings

Open **Settings → More Actions**:

- **Action music volume:** scales custom action music, together with the game's master and BGM volumes.
- **Overlay game expressions:** on by default. Adds motion expressions to the game's expressions; turn it off to use only the motion's expressions.
- **Face camera tracking:** lets the native face camera track the head during playback. Its visibility still follows the game's settings.
- **Use supplied camera:** available with MMD installed. Enables or disables the motion's supplied camera.
- **Manage animation replacements:** opens the replacement manager described above.

The page supports Japanese, English, Simplified Chinese, Traditional Chinese, and Korean. NPC spectator options are under **Settings → Game System**.

Expression overlay preserves the character's customized face shape and returns expression control to the game when playback stops.

## Advanced use

### Bundle compatibility and import rules

Use subdirectories to keep packs separate. Files with the same name in different directories import independently. If a clip fails to load or register, for example because its action ID is already in use, the importer logs the clip and continues with the remaining clips in the bundle. If the bundle itself cannot be opened, the importer moves on to the next bundle. Unknown top-level Unity configuration fields produce an `ACTION_PACK_UNKNOWN_FIELD` warning and import continues. Known fields still undergo type, value, and duplicate checks.

Place Unity AssetBundles containing AnimationClip (.anim) assets in the action directory and select **Reload actions** to import their clips. Animation bundles supplied for AnimReplacer are compatible. Bundled controllers and OverrideController templates are not imported; only the animation bundles are needed. The original AnimReplacer DLL and hotkey configuration are optional. Ordinary `.anim` or FBX files must first be bundled for the game's skeleton.

Humanoid animations play through the game character's Avatar. Generic animations match game bone paths. Skeletons, expressions, and animation events each have compatibility requirements; successful import still requires checking the resulting playback.

More Actions and MMD share the packaged `BepInEx/plugins/SFMMoreActions/body-bones.json`, which lists supported game bone paths, required bones, and MMD mappings. The preset loads once on first use and is validated at startup; it is supplied with the plugin rather than generated by scanning the avatar. Keep it with the DLLs, replace it when updating, and restart after editing it.

- A clip whose name matches a native clip becomes a replacement resource and appears only in replacement settings.
- Other clips become new radial-menu actions and loop by default when automatically imported.
- Native clip-name matching is case-sensitive and independent of bundle filenames or asset paths.
- When multiple packs supply the same native animation, choose one source in settings.

### Replacement storage and expression priority

If a pack contains several candidates for the same native animation, bulk application keeps an already selected candidate when possible; otherwise, it uses the first listed source. Loading a save automatically binds the new character.

Selections are stored in `[Replacements] Enabled/Selections` in the plugin configuration, independently of game saves. The original AnimReplacer `CheckedReplacements.json` is maintained separately. See **Upgrade compatibility** for migration details.

An action's `"keepGameExpressions": false` forces expression overlay off; the in-game switch cannot override it. Omit the field or set it to `true` to follow the switch. `"writeFaceMorphs": false` means the action does not take control of expressions at all.

### JSON is optional

Unity AssetBundle clips and their IDs are imported automatically. MMD also supplies defaults. Add JSON when you need to change the default behavior.

| Import mode | Configuration | Default behavior |
| --- | --- | --- |
| Automatic Unity import | No JSON | Imports every clip, loops silently, and generates IDs. |
| Automatic Unity import with overrides | `action.json` beside a single automatically imported bundle, or a bundle-matched `.action.json` | The settings apply to all clips in the bundle. Omitted fields retain their automatic import values. |
| Unity explicit clip | `action.json` in the action folder, with `bundle` and `clipAsset`. Legacy `name.action.json` is also supported. | Imports only the named clip. |
| MMD import | Optional action.json | Uses motion.vmd and any available BGM.wav/BGM.mp3 and camera.vmd. See the [MMD manual](../mmd/README.en.md). |

Unity and MMD share playback, music, expression, body-scope, event, and native attribute settings. Resource fields differ: Unity uses bundle and clipAsset; MMD uses vmdFile, referencePose, and camera.

### Default IDs

Unity actions use **relative folder path + clip name**, such as MyPack/Pose. Subdirectories are part of the path. Clips directly in the Actions root use Actions/Pose.

```text
Actions/
├─ MyPack/
│  └─ pose.bundle       clip Pose → MyPack/Pose
└─ OtherPack/
   └─ pose.bundle       clip Pose → OtherPack/Pose
```

Automatic import and matching minimal configurations use the actual clip name. Explicit configurations use the last component of clipAsset with the .anim extension removed. Identically named clips in the same directory produce duplicate IDs; separate them into directories or assign explicit unique id values. Renaming a folder or clip changes its default ID. Set id when you need a stable identifier.

Legacy auto-generated IDs remain resolvable. Shortcut and replacement-source records migrate when resources are identified again.

### Configure JSON

If a folder has one automatically imported bundle, put its overrides directly in `action.json`. For several bundles in one folder, use a matching filename for each bundle, such as `pose.bundle.action.json` or `pose.action.json`. A matching file takes priority over the folder shorthand. The full bundle filename takes priority over its stem. If multiple automatically imported bundles share a folder with a shorthand `action.json`, bundles with their own matching file use it. The importer skips the others because the shorthand target is ambiguous. Give each bundle a matching file or its own directory. A shorthand file with no automatically imported bundle logs `ACTION_BUNDLE_OPTIONS_UNBOUND`.

For example, CatPose only needs:

```json
{ "poseMission": true, "stats": { "ecstasyPerSecond": 0.1 } }
```

A shorthand configuration applies to every clip in its bundle. Each clip keeps its own imported name and ID and loops by default. To import a specific clip, supply `bundle` and `clipAsset`.

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose"
}
```

Inside MyPack, omitting id produces MyPack/Pose and omitting displayName displays Pose.

Once bundle and clipAsset are specified, that bundle uses explicit configuration. Create one configuration per desired clip and keep their IDs unique.

Select **Reload actions** after editing. Field names are case-insensitive. Write each field once. The importer reports unknown or duplicate top-level fields. Use double quotes for strings, numbers for numeric fields, and `true` or `false` for switches. **The tables below describe explicit-resource defaults; automatic import and matching minimal configurations default loop to true.**

### Prop tracks

Set `bundle` and the character's `clipAsset` in `action.json`. Include the character clip, prop prefabs, models, materials and prop clips in the same bundle. Each entry in `propTracks` creates one instance. In this example the right hand carries the fan, `FanMotion.anim` opens its ribs, and the stand stays at the starting position.

```json
{
  "bundle": "FanDance.bundle",
  "clipAsset": "FanDanceBody",
  "propTracks": [
    {
      "prefabAsset": "Fan.prefab",
      "clipAsset": "FanMotion.anim",
      "bonePath": "Armature/Hips/Spine/Chest/Shoulder_R/UpperArm_R/LowerArm_R/Hand_R",
      "showInBodyCamera": true,
      "showInFaceCamera": true
    },
    {
      "prefabAsset": "Stand.prefab"
    }
  ]
}
```

| Track field | Default | Usage |
| --- | --- | --- |
| `prefabAsset` | Required | Unique asset name or full path in the bundle. Multiple tracks can share a prefab. |
| `clipAsset` | Omitted | Optional non-Humanoid animation clip with curves relative to the prefab root. Omit it for a static pose. |
| `bonePath` | Omitted | Full path from `body-bones.json`. The prop follows the bone's position and rotation. Author the model and bone-local offsets at the default height of 160 cm. Playback scales both by the current height in cm divided by 160. Omit this field to anchor the prop at the character's starting position and orientation with no height scaling. |
| `showInBodyCamera` | `false` | Include the prop in the body camera. |
| `showInFaceCamera` | `false` | Include the prop in the face camera, independently of the `followFaceCamera` tracking option. |

Props share the action's pause, speed and loop timing. A shorter clip holds its final pose until the next action cycle. Stopping or switching actions releases the instances and temporary camera layers. The inset cameras support MeshRenderer and SkinnedMeshRenderer. With either switch off, normal layer visibility applies. Author props on the Default layer for separate control of the two insets.

### action.json structure

Defaults are shown for an explicit Unity manifest with `nativeKind` set to `"None"`. The example uses clip `Pose` in `MyPose/MyPose.bundle`. Omitting `id` and `displayName` generates the values shown. Omit `expressionFile` to discover the default file if present.

```json
{
  "id": "MyPose/Pose",
  "displayName": "Pose",
  "description": "",
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "variants": {
    "ikuClipAsset": "",
    "alternateClips": [],
    "breastSize": {}
  },
  "audioAsset": "",
  "audioFile": "",
  "audioDelaySeconds": 0,
  "volume": 1,
  "stateSpeed": 1,
  "useMotionSpeedScale": false,
  "loop": false,
  "requirements": {
    "posture": "Standing",
    "requiresHands": true,
    "frontExposure": false
  },
  "bodyMask": "FullBody",
  "bonePaths": [],
  "propTracks": [],
  "writeHipTranslation": true,
  "writeFaceMorphs": true,
  "keepGameExpressions": true,
  "expressionFile": "expression.json",
  "followFaceCamera": true,
  "showInRing": true,
  "nativeKind": "None",
  "stats": {
    "ecstasyPerSecond": 0,
    "dokidokiAdd": 0,
    "moisturePerSecond": 0,
    "staminaPerSecond": 0,
    "strange": 0,
    "strangenessScale": 1,
    "discomfort": 0,
    "canStartPee": false
  },
  "poseMission": false,
  "useClipEvents": true,
  "events": [],
  "onStart": [],
  "onFinish": [],
  "onCancel": []
}
```

### All action parameters

#### Identity and resources

| Parameter | Default | Meaning and limits |
| --- | --- | --- |
| `id` | Folder + clip name | Unique internal identifier for shortcuts and replacement sources; normally omit it. Explicit values must be nonempty and unique, with no ASCII commas or control characters. It does not determine which native animation is replaced. |
| `displayName` | Imported name; clipAsset's clip name in explicit mode | Radial-menu label. Does not change the ID or replacement target. Native animations retain localized game names in the manager. |
| `description` | Empty string | Action note with no effect on playback; currently not displayed as a radial-menu description. |
| `bundle` | Omitted for automatic import; required in explicit mode | AssetBundle path relative to this JSON. Any extension is accepted; ordinary .anim and FBX files cannot be used directly. |
| `clipAsset` | Omitted for automatic import; required in explicit mode | AnimationClip asset name within the bundle: a resolvable short name or full asset path, such as Pose or assets/animations/pose.anim. Not a filesystem path. |
| `propTracks` | `[]` | A standalone Unity action with an explicit manifest can include multiple [prop tracks](#prop-tracks). |
| `variants.ikuClipAsset` | Omitted | IKU clip for the current standalone Unity action. Use a unique clip name or a full asset path within the same AssetBundle. |

Use `variants.ikuClipAsset` in new packs. The top-level `ikuClipAsset` still works for existing packs. An omitted or empty nested value uses the top-level value. Conflicting nonempty references reject the action.

The radial menu and global replacement browser hide successfully resolved IKU clips. Actions in the same bundle can share a clip. A minimal bundle configuration applies it to the bundle's other clips.

When the game starts a standing or regular crouching IKU, the mod pauses the main action and its music. The sub-clip follows native playback progress and transitions and uses the main action's `bodyMask` and `bonePaths`. The game continues to control expressions, sounds, stats and completion. After normal completion, an eligible action resumes from its paused time. If the clip is omitted or unavailable, the game plays its native IKU and interrupts the main action as usual.

External file paths are relative to the JSON and restricted to its directory and subdirectories. Replacement slots match the loaded clip's actual name, case-sensitively. Bundle filenames and IDs locate resources and store selections.

#### Music and timing

The player scans decoded samples in blocks while loading. It reserves 1 dB of sample headroom at maximum game master and BGM gain. It attenuates high peaks across the whole track without boosting quiet tracks. The trim stays constant during playback. Both the action’s `volume` and the Action music volume slider still apply. The original mixer and audio files are unchanged.

When samples are unavailable, the player applies a conservative trim and logs `ACTION_MUSIC_PEAK_FALLBACK`. Protection applies to one track. Other sounds playing at the same time can still clip the combined output.

| Parameter | Default | Meaning and limits |
| --- | --- | --- |
| `audioFile` | Empty string | External WAV or MP3 path. WAV supports mono/stereo PCM16 or float32; MP3 uses native game decoding. Omitted or empty means no external music. Unity actions do not automatically search for BGM files. |
| `audioAsset` | Empty string | Bundled AudioClip, available only with explicit bundle and clipAsset. Cannot coexist with a nonempty audioFile. For minimal configurations, use audioFile and set loop=false. |
| `audioDelaySeconds` | 0 | Nonnegative delay, in seconds, before music starts after the character motion. Does not shift the motion or events; has no effect without music. |
| `volume` | 1 | Per-action music multiplier, from 0 to 1, also affected by plugin and game volumes. A value of 0 mutes configured music; it does not remove it. |
| `stateSpeed` | `1` | Base motion rate. Use a positive finite number such as `1.5` for 1.5× playback. Timed events use motion time. Music plays at its original speed and `audioDelaySeconds` remains in real seconds. |
| `useMotionSpeedScale` | `false` | Multiplies `stateSpeed` by the live Animator’s `MotionSpeedScale` to follow the game’s motion speed setting. In an external session, the provider controls playback speed. |
| `loop` | false | Whether character motion loops. Explicit-resource actions play once by default; automatic import and matching parameter-only configurations loop by default. Music currently cannot loop: with true, omit audioFile/audioAsset. volume=0 does not bypass this restriction. |

Play once with music:

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "audioFile": "BGM.wav",
  "audioDelaySeconds": 1,
  "volume": 0.7
}
```

MP3 also works with a minimal configuration beside its Unity bundle:

```json
{ "audioFile": "音乐.mp3", "loop": false }
```

Paths are relative to the configuration. MP3 is decoded asynchronously by the game's native API and cached once ready. Delay, volume, pause, and synchronization use the shared playback pipeline. WAV and MP3 accompany single playback; set loop=false when adding music to a minimal configuration. ACTION_ASSETS_READY records mp3, wav, or bundled audio in audioFormat.

#### Body scope and movement

| Parameter | Default | Meaning and limits |
| --- | --- | --- |
| `bodyMask` | "FullBody" | FullBody controls the whole body; UpperBody excludes hips and legs; LowerBody controls only the left/right leg chains and also excludes hips. `HeadAndArms` animates the neck, head, shoulders, arms and fingers while preserving native chest, spine, hip and leg motion. |
| `bonePaths` | [] | Controls only the specified full game bone paths. Empty selects from the 49 main bones within bodyMask, leaving secondary bones under native control. Explicit paths can select additional bones from the shared fixed character preset. Paths must be unique, inside the chosen scope, present on the target, and game paths rather than Japanese MMD bone names. |
| `writeHipTranslation` | true | Applies hip translation only when the scope includes Armature/Hips. Humanoid horizontal movement uses the collision controller; vertical motion applies to the hips. Generic clips sample game-skeleton local translation. false disables hip translation while retaining rotation. |

Play only the head bone:

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "bodyMask": "UpperBody",
  "writeFaceMorphs": false,
  "bonePaths": [
    "Armature/Hips/Spine/Chest/Neck/Head"
  ]
}
```

#### Availability, menu visibility, and cameras

| Parameter | Default | Meaning and limits |
| --- | --- | --- |
| `allowMovement` | `false` | Use native horizontal movement and allow playback while moving. Independent of `bodyMask`. Ignored for seated actions. |
| `requirements.requiresHands` | true | Requires usable hands. `false` is allowed only with `bodyMask: "LowerBody"` and `writeFaceMorphs: false`. |
| `requirements.posture` | `Standing` | `Standing` requires standing. `Any` relaxes the posture requirement. `NativeChair` requires sitting in a native chair. |
| `requirements.frontExposure` | false | Requires front exposure according to the native clothing and costume check. |
| `showInRing` | true | Shows a new action in the radial menu. Native replacement resources remain managed through the replacement page even if true. |
| `followFaceCamera` | true | Allows native face-camera tracking, also requiring its global settings switch. Does not control MMD's supplied main camera or native replacement camera tracks. |

Top-level `requiresHands`, `requiresStanding`, `requiresSitting`, and `requiresFrontExposure` remain supported. When combined with `requirements`, overlapping conditions must agree. External sessions use the caller's `TryBeginAction` requirements.

A silent leg-only loop:

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "loop": true,
  "bodyMask": "LowerBody",
  "requirements": { "requiresHands": false },
  "writeFaceMorphs": false
}
```

#### Expressions

| Parameter | Default | Meaning and limits |
| --- | --- | --- |
| `writeFaceMorphs` | true | Uses mapped BlendShape tracks in the action, requiring matching paths and channels. Arbitrary custom expressions are not guaranteed. false leaves all expression control to the game. |
| `keepGameExpressions` | true | Allows native expression overlay. Omitted/true follows settings; false forces overlay off and cannot be overridden in game. Has no effect when writeFaceMorphs=false. |

Expressions come from the animation tracks. Overlay preserves customized face shape and returns control to the game on stop. Music only provides audio; mouth movement comes from expression tracks.

#### Events and lifecycle

| Parameter | Default | Meaning |
| --- | --- | --- |
| `useClipEvents` | true | Plays embedded OnPlaySe, FootL, and FootR events in non-seated Unity actions. Unsupported embedded events reject playback. Set to false to use JSON events only. Seated actions also use JSON events only. |
| `events` | [] | Timed events relative to the character motion's start, independent of music delay. |
| `onStart` | [] | Runs once when playback actually starts, not while waiting for resources. |
| `onFinish` | [] | Runs once after both motion and music finish normally. A looping action does not finish naturally. |
| `onCancel` | [] | Runs when an action that has started is interrupted. Callbacks are skipped if the scene or player is invalid, but requests still clean up. Cancelling before playback starts does not trigger it. |

Each events entry accepts:

| Field | Default | Meaning and limits |
| --- | --- | --- |
| `time` | Required | Seconds after motion start, from 0 through the motion duration. |
| `event` | Required | Registered event name from the table below. |
| `args` | {} | Event arguments object; cannot be null. |
| `repeat` | "EachLoop" | EachLoop runs once per loop; Once runs only once per playback. Replaying resets the count. |

onStart/onFinish/onCancel entries use event and optional args. Their timing follows the lifecycle; time and repeat are only for timed events.

| Event | args | Purpose |
| --- | --- | --- |
| native.playSe | Required type: native sound name | Calls the native player sound method. |
| native.animationSound | Required type: native sound name | Calls the native animation sound callback, retaining its effects branches. Usually native.playSe is sufficient. |
| native.footstep | Optional fields below | Uses native shoe, floor, direction, and state handling for footsteps. |
| npc.spectators | {} | Requires NPC Spectators and its global enable switch. Releases this playback's request when it ends. |

native.footstep args:

| Field | Default | Accepted values |
| --- | --- | --- |
| `foot` | "Left" | Left or Right. |
| `seType` | "FootStepHeel" | Native sound enum name, mainly used by the high-heel branch. |
| `direction` | "Forward" | Forward, Back, Left, Right, ForwardLeft, ForwardRight, BackLeft, BackRight. |
| `isMoveAction` | false | Uses native movement-action footstep handling, affecting sideways direction matching. |

Use the exact casing shown for args keys and enum names. Sound names include FootStepSneaker, FootStepHeel, Barefoot, ClothesSound, and UiDecide. The full list is supplied in 原版音效名称.txt. Native sound detection and footstep intervals still apply.

Footstep and spectator example:

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "onStart": [
    { "event": "npc.spectators" }
  ],
  "events": [
    {
      "time": 0.4,
      "event": "native.footstep",
      "args": { "foot": "Left" },
      "repeat": "EachLoop"
    }
  ]
}
```

See the [action events reference — Chinese](../shared/动作事件说明.zh-CN.md) for the full event notes.

### Native attributes and missions

These settings are shared by standalone Unity actions and MMD motions played from the radial menu. Native replacements retain native attributes. Standalone actions add the declared contributions; omitted values preserve the game's existing values and mission eligibility.

| Parameter | Default | Meaning |
| --- | --- | --- |
| `nativeKind` | "None" | Reads an attribute preset from a representative native action below: arousal, heart-rate contribution, suspicion multiplier, and discomfort. Does not switch the native action or modify shared master data. |
| `stats` | {} | Per-field preset overrides. Omitted fields inherit the preset; an explicit 0 disables that action contribution. |
| `poseMission` | false | Makes a standalone action eligible for native pose missions. Native exposure and mission-area conditions still apply; the game handles timing rather than receiving directly added progress. |

nativeKind values are case-sensitive:

| Value | Native action used |
| --- | --- |
| None, Interaction | No additional values. |
| Pose | Butt Wiggle (`HipShake`) |
| Onani | Masturbate (`OnaniNormal`) |
| Dildo | UseDildoWallPussy1 |
| DildoFella | UseDildoWallFella1 |
| DildoWait | UseDildoWallWaitPussy |
| SitDildo | Dildo Masturbation (`SitDildo`) |
| Sex | Standing Doggy Style (`SexStandBack`) |
| Pee | PeeNormal |

Presets read current master-data values for one representative action; other actions in the same category may differ. Urination permission, pose missions, bladder replenishment, and stamina consumption have separate fields.

For new packs, put attribute values and urination permission under `stats`. Keep `nativeKind` and `poseMission` at the root. Existing root-level attributes still work. If a field appears in both places, the root value wins, including `0` and `false`. Different values produce an `ACTION_STAT_OVERRIDE` warning.

All attribute fields:

| Parameter | Default when omitted | Meaning and limits |
| --- | --- | --- |
| `ecstasyPerSecond` | Preset AddEcstasy; 0 for None | Base arousal gain per second. **Full arousal is 1 (100%); 0.1 means a base gain of 10% per second.** Native action-speed, heart-rate, and enhancement multipliers still apply, so the final rate is not guaranteed to equal this number. Native item contributions, natural decrease, and climax thresholds remain active. 0 disables only this action's contribution, not item effects. |
| `dokidokiAdd` | Preset AddDokidoki100 ÷ 100; 0 for None | Action tension contribution, from 0 to 1, still affected by native level multipliers. Not BPM or a per-second accumulation. The game adds it once after each frame's recalculation, clamps to 0–1, and smooths heart rate and breathing. Native heart-rate rules at home are retained. |
| `moisturePerSecond` | 0 | Amount added each second to the bladder's pending absorption queue, in normalized 0–1 units. Native absorption speed is limited to about 0.01/second in current master data; the automatic replenishment skill can override the queue through native rules. Already queued amounts continue absorbing after playback stops. This is not clothing wetness. |
| `staminaPerSecond` | 0 | Native stamina units consumed per second, not a percentage. Uses native consumption, recovery cooldown, and exhaustion flashing. Exhaustion stops the custom action. |
| `strange` | Preset Strange; 0 for None | Base action suspicion after native exposure calculation, still multiplied by native lighting, awareness, and sight factors. Does not directly raise every NPC's suspicion bar. |
| `strangenessScale` | Preset StrangenessScale; 1 for None | Multiplies native directional exposure suspicion before adding strange. 0 disables that visual-exposure contribution, not independent channels such as native hearing. |
| `discomfort` | Preset Discomfort; 0 for None | Action-provided base discomfort limit. Takes the greater of this and native clothing/direction/state values, then follows native sight rules. Does not accumulate into the cache each frame. |
| `canStartPee` | false | Allows the action to start native urination when the bladder contains liquid, retaining timing, particles, flow rate, and completion handling. Does not fill the bladder. false does not block natural urination caused by a full bladder. |

With no fields or nativeKind preset, additional numeric contributions default to 0, suspicion scale to 1, and urination/pose-mission switches to false. Specify only needed fields; displayName is optional.

Numbers must be finite and nonnegative; dokidokiAdd is limited to 0–1. Attributes can be at the root or inside stats. Numeric strings, null values, and unknown or duplicate fields inside stats fail validation.

When native climax conditions are reached, the game handles completion, statistics, and mission counting. Supported standing or regular crouching Unity actions can play a dedicated clip through `variants.ikuClipAsset`, then resume from the paused position. Seated actions stop and return control to the game. Urination respects the game's urination restrictions and liquid-visibility settings. Once started, it continues on native timing after playback stops and changes bladder values normally.

Attribute contributions begin with actual playback, pause with it, and end on stop, switching, or loading a save. Loading waits and previews retain native calculations. One ACTION_STATS entry at each start records resolved values and urination/pose-mission flags.

CatPose adds base arousal at 0.1/second and counts toward pose missions:

```json
{
  "poseMission": true,
  "stats": { "ecstasyPerSecond": 0.1 }
}
```

V-sign permits urination when the bladder contains liquid and counts toward pose missions:

```json
{
  "poseMission": true,
  "stats": { "canStartPee": true }
}
```

If CatPose and V-sign already have `catpose.action.json` and `v-sign.action.json`, merge edits into the existing files to keep other settings such as CatPose’s IKU clip.

### Settings by playback mode

| Setting group | Standalone radial-menu playback | Native animation replacement |
| --- | --- | --- |
| bundle, clipAsset | Specifies playback resources. | Supplies candidates matched to native slots by actual clip name. |
| id, displayName, description | Identifier and display metadata. | id stores the selected source; native animations retain localized names. |
| `stateSpeed`, `useMotionSpeedScale` | Scale motion progress using the top-level settings. | The native state machine sets the playback rate. |
| Music, delay, volume, loop | Uses the JSON settings. | Does not play JSON music separately; native state machines control looping. |
| Body scope, translation, expressions, conditions, face camera | Controls standalone sampling and playback. | Uses native action behavior rather than JSON ownership rules. |
| JSON events, useClipEvents | Handled by the plugin event scheduler. | JSON events do not run; native Animator and receivers handle embedded clip events. |
| Attribute fields, nativeKind, poseMission, stats | Adds attribute contributions, urination permission, and pose-mission eligibility. | Retains native action values without applying these settings again. |
| showInRing | Controls new action entries. | Does not change replacement candidate availability in the manager. |

### Plugin configuration defaults

The action root is specified by `[Actions] Directory` in `BepInEx/config/local.sfm.moreactions.cfg`, relative to the More Actions DLL. Restart after changing the search root. Select **Reload actions** after editing resources or JSON.

Global settings are in BepInEx/config/local.sfm.moreactions.cfg; action JSON stores per-action settings. Common global options are also available in game.

| Setting | Default | Meaning |
| --- | --- | --- |
| [Actions] Directory | Actions | Action root, relative to the More Actions DLL. |
| [Audio] Volume | 1 | Music multiplier for all standalone actions. |
| [Face] KeepGameExpressions | true | Global expression overlay switch; cannot override action keepGameExpressions=false. |
| [Camera] FollowFaceCamera | true | Global face-camera tracking switch; visibility still follows the game. |
| [Replacements] Enabled | false | Applies selected replacements while on; turning it off preserves selections. |
| [Replacements] Selections | {} | Native-clip-to-resource-ID mapping maintained by the manager. |
| [Shortcuts] LastActions | Empty string | Eight radial-menu slot selections maintained by the UI; usually no manual edits are needed. |

### Troubleshooting

- **Action missing:** check paths, JSON, asset names, or duplicate IDs, then select **Reload actions**. Replacement resources appear only in the manager.
- **Replacement not applied immediately:** close menus, exit the current action, stand up, and wait for native standing idle.
- **Loop configuration fails:** check for configured audio. Muted audio still prevents looping.
- **Hands do not meet or feet miss the floor:** skeleton proportions may differ; precise contact is not automatically adapted.
- **Attributes do not change:** select **Reload actions** after JSON edits, check which bundle the configuration applies to and which fields are supported, and inspect resolved values in `ACTION_STATS`. Native replacements use native attribute calculations.
- **Urination or pose missions do not work:** urination requires liquid in the bladder and permission from the game. Pose missions require poseMission plus native exposure and mission-area conditions.
- **Playback ends early:** native climax conditions or stamina exhaustion stop custom playback. Some actions may also stop early at certain shopping-mall locations, a known issue.

Include BepInEx/LogOutput.log, the action name, and approximate time when reporting a problem. Protective cancellation emits one ACTION_CANCEL_DIAGNOSTIC entry, not per-frame logs.

### Known issues

- After a custom action or external session writes its pose, More Actions updates the native breath emitter and dispatches that frame's particle events. Bone-mounted emitters keep their native local offsets and orientation. Extra calibration of emission position and direction is only needed when IK writes to the bones after this step.

These two low-priority cases still need in-game reproduction.

- If an action triggers emission on its last frame and immediately ends, cleanup restores the emitter. Particles first simulated on the next frame may start at a different position or angle from the final pose.
- An external session may drop a queued native call if the provider skips the camera callback that reports the final pose that frame, or if the session ends before dispatch. A dropped urination request can also leave the native state, timer, and sound unstarted.

### Upgrade compatibility

- When upgrading from a Seleka2-prefixed version, back up your settings and actions, migrate the files you want to keep to the corresponding SFM locations, and move the old DLLs out of the plugin directory before starting the game.
- When upgrading from a trial version using `BepInEx/plugins/AnimReplacer/`, move packs into `Actions/` and reselect replacements and radial shortcuts. `[LegacyAnimations] Directory` is inactive.
- Choose replacement sources in this plugin. Original AnimReplacer selections are not imported automatically. A native animation should be replaced by one plugin.

### Open-source reference

Bundle import references [Secret Flasher Manaka Anim Replacer](https://f95zone.to/threads/secret-flasher-manaka-anim-replacer.299100/). Animation replacement and standalone pose playback also reference source code supplied by its author. Author details and license text are in [THIRD_PARTY_NOTICES](../THIRD_PARTY_NOTICES.md).
