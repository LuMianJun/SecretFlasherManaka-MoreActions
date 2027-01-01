# MMD manual

[简体中文](README.zh-CN.md) | English | [action.json structure](#actionjson-structure)

## Quick start

### What you can do

Put VMD motions in a folder and play them on the game character from the native radial menu. Supports accompanying music, supplied camera tracks, movement, and standard base-model expressions. With NPC Spectators installed, ordinary pedestrians can approach and watch.

Install BepInEx 6 IL2CPP and exit the game. Extract the archive into the folder containing `SecretFlasherManaka.exe` and merge the `BepInEx` folders. Keep both `SFMMoreActions` and `SFMVmdProbe` for MMD playback.

### Add a motion

Play installed motions from the radial menu. Follow these steps to add new ones.

1. Open `BepInEx/plugins/SFMVmdProbe/Motions`.
2. Create a folder. Its name becomes the action's in-game display name.
3. Put the motion files inside and use the filenames below.
4. Select **Settings → More Actions → Reload actions**, then play the action as described in the next section.

| Filename | Purpose | Required |
| --- | --- | --- |
| `motion.vmd` | Character motion | Yes |
| `face.vmd` | Separate expressions, overriding matching main-motion channels | No |
| `lip.vmd` | Separate lip motion, overriding matching mouth channels last | No |
| `camera.vmd` | Supplied camera track | No |
| `BGM.wav` or `BGM.mp3` | Accompanying music | No |
| `lyrics.lrc` | Line-timed lyrics for the music | No |

When expressions and lips are supplied separately, name them `face.vmd` and `lip.vmd` and put them in the motion folder. Layers apply in order: main motion → separate expressions → separate lips. Each later layer overrides matching channels and retains unmentioned channels. The lip file only applies supported mouth morphs. Body bones, eye bones, and camera data in either companion file are ignored.

Both companions start at motion time zero and share its timeline, holding their last frame if shorter and stopping at the main motion's duration if longer. Explicitly selected files that are missing, damaged, or unusable log `MMD_FACE_REJECTED` or `MMD_LIP_REJECTED` and retain the preceding layer; other valid layers still apply. An omitted field with no default file is skipped silently. The existing native expression overlay setting still applies.

Save UTF-8 lyrics as `lyrics.lrc` beside `motion.vmd`, or use `lyricsFile` for a different filename. A timestamp such as `[00:17.90]` shows that line at the bottom of the screen 17.90 seconds after the music starts. Lyrics pause and resume with the music and clear when it ends.

Example:

```text
Motions/
  MyDance/
    motion.vmd
    face.vmd
    lip.vmd
    camera.vmd
    BGM.wav
    lyrics.lrc
```

### Play from the radial menu

1. Enter a scene, stand up, and stop moving.
2. Hold any number key from **1–8** to open its native radial menu.
3. Keep holding it and use **Z / X** to switch pages until you find the imported action.
4. Point the mouse toward the action and release the number key to play it, or confirm with the left mouse button.

These are the default bindings; use your own if you changed them. Each slot remembers its selection. A short press of its number key later executes the saved action.

Resources prepare in the background. If an action has not appeared, reopen the menu later. Selecting an action that is still loading queues it until ready. Select it again to cancel the pending request, or select another action to replace the request.

### Stop, switch, and open menus

By default, move or select the same action again to stop it. When you select another action, the current one keeps playing if the new action is unavailable or its assets are still loading. Switching to a native operation or entering a restricted state also stops playback.

When switching from a native pose that allows transitions, resources prepare first, then the native action exits and the custom action starts. Handcuffs, crouching, sitting, and special interactions still follow native rules.

Opening a menu with Tab or Esc preserves the action. If the menu pauses the game, motion, music, and camera pause together and resume when it closes.

Actions with movement use the game's character controller and retain collision. By default, an obstruction stops playback, and the character stays at the position actually reached. Hair, skirt, and other secondary physics remain under game control.

More Actions 1.10.0 supports moving during standalone Unity and MMD actions. For VMD playback, update the MMD plugin to 1.8.0 as well.

By default, auto-follow and auto-run prevent standalone actions from starting and interrupt active playback, regardless of the MMD collision setting.

For auto-follow or auto-run, enable the mode before selecting the action. Using a native radial shortcut to change modes during playback still interrupts the action.

Set `"allowMovement": true` at the top level of the action’s `action.json` to start or continue playback during manual movement, auto-follow or auto-run. The game controls horizontal movement and turning. Select the action again to stop it. Full-body actions are supported, but overriding leg bones can cause foot sliding. A supplied camera may lose framing. Seated actions keep their chair restrictions.

To keep the native walking motion, set `"bodyMask": "HeadAndArms"` and `"allowMovement": true` at the top level of `action.json`. Omit `bonePaths` to use the entire preset. The mask alone does not enable movement.

Enable **Continue when blocked** under **Settings → More Actions → MMD** for the next MMD playback. Collisions still apply. Movement resumes from the actual position without making up lost distance, so the supplied camera may lose framing. External position changes no longer cancel playback, but movement input still does.

Leg and toe IK retain UnityVMDPlayer's architecture with confirmed corrections to target accuracy, native reference axes and sampling state. The solve uses the character's actual bone segments and preserves authored crouching, raised feet, jumps, kneeling and hip motion. The plugin adds no leg stretching or floor snapping.

In MMD 1.9.0 or later, if the motion author asks you to turn off IK, add `"disableLegIK": true` at the top level of that motion’s `action.json` and reload actions. The player uses the leg rotations in the VMD directly. Keep the default for motions that rely on foot IK for placement.

The game adapter keeps separate center, groove, waist, upper-body and lower-body controls. It reads explicit zero foot translations and samples foot and toe IK switches at the playback time. Contact positions can still differ between models, and some sitting or hand/foot contact poses may clip through the floor. Character movement collision does not provide limb avoidance.

### In-game settings

Open **Settings → More Actions**:

- **Action music volume:** adjusts the action's accompanying music.
- **Overlay game expressions:** on by default. Adds motion expressions to the game's expressions; turn it off to use only the motion's expressions.
- **Face camera tracking:** lets the native face camera track the head during playback. Visibility still follows the game's settings.
- **Use supplied camera:** enables or disables the motion's supplied camera.

For an audience, install NPC Spectators, open **Settings → Game System**, enable spectators, **MMD actions**, and **All MMD actions**, then close settings and play a motion.

## Advanced use

### Resources and loading

Name music BGM.wav or BGM.mp3. If both exist, BGM.wav takes priority. Use audioFile in action.json for other filenames.

Supported audio is MP3 or mono/stereo PCM16 or float32 WAV. MP3 is decoded asynchronously by the game's native API. Give every motion folder a unique name and avoid ASCII commas.

### Bones and helper tracks

Body playback uses UnityVMDPlayer's standard humanoid solve, including parent/center/groove, upper and lower body, arms and fingers, legs, and independent foot/toe IK. The sampling avatar uses the game's native bone axes, height and leg lengths. Each action can still select an A/T reference. A separate input adapter handles NUL padding and common bone-name spellings.

Version 1.5.0 keeps the pinned UnityVMDPlayer FK, sampling stages and knee hinge constraints, with game-specific controls and foot keyframe fixes. A separate game layer supports authored eye, arm/wrist twist, waist/cancellation, shoulder P/C, upper-body 3, D-chain and forefoot EX tracks.

Version 1.5.1 restores left and right foot IK parent tracks. Foot and toe IK inherit the parent track's translation and rotation. Direct toe FK tracks drive the native toe bones, and trailing half-width or full-width spaces are removed when matching VMD bone names.

Version 1.5.2 preserves toe IK position targets when the foot IK rotation is neutral. When a toe position track is present, the solved ankle position is retained and the toe target determines its orientation.

An explicit `親指０` track selects 0/1/2 numbering for that side's three native thumb joints. Without it, the standard upstream finger mapping remains active. Other native bones in the shared catalog accept matching motion deltas over their native baseline, preserving game dimensions. Eye-bone tracks and eye morphs are separate channels.

The 80 catalog paths define available character bindings; the 51 standard Humanoid outputs are not the total support limit. Additional tracks still obey body scope, `bonePaths` masks and actual target bindings. Unity actions and MMD share the fixed path catalog. Model-specific hair, clothing and accessory tracks are not bound by approximate names.

Bone paths and mappings come from the shared `BepInEx/plugins/SFMMoreActions/body-bones.json` supplied with More Actions. It loads once on first use and is validated at startup. Keep this file with the DLLs and replace it when updating. The plugin does not scan the avatar to generate or save a catalog. Reference rigs still use the current character's height, limb dimensions, neck length, shoulder width, leg spacing and bind data, then reuse them for matching targets and customization; these dynamic measurements are not written to the JSON file.

`MMD_BONES_BOUND` lists unmatched tracks with meaningful animation. Model-specific hair, clothing and accessory bones are not assigned by approximate name. Replacing the base avatar requires corresponding adaptation.

Authored raised feet, jumps, crouches and hip trajectories are preserved. Playback does not snap feet to the floor or avoid scene walls.

The pinned path is compared offline against unmodified upstream sources. Separate compatibility checks cover changes in the game adapter. VMD does not contain the source PMX skeleton or skinning, so playback on the game character does not reproduce the author's original model. Native dimensions, authored displacement and scene contact can still affect poses.

### Playback logs

When playback ends early, `ACTION_CANCEL_DIAGNOSTIC` records the cancellation reason, current input, and the three-dimensional difference in player position. A general Cancel value is a record of input at that moment.

Motion loading failures, unmatched tracks and cancellation reasons remain in `BepInEx/LogOutput.log`. When reporting clipping, include the action name, playback time and scene.

### When to use JSON

`action.json` is optional and customizes names, filenames, and playback settings.

Default filenames work directly. To change settings, add `action.json` inside the motion folder and specify only the fields you need. Omitted fields use their defaults.

You can edit the file in a text editor and copy the examples below. Save it as `action.json`; if it appears as `action.json.txt`, remove the final .txt. Put comments outside the JSON file.

#### Start music one second later

```json
{
  "audioDelaySeconds": 1
}
```

#### Lower this action's music volume

```json
{
  "volume": 0.7
}
```

The default is 1; 0 mutes music. The in-game action music volume also applies.

The player scans decoded samples in blocks while loading. It reserves 1 dB of sample headroom at maximum game master and BGM gain. It attenuates high peaks across the whole track without boosting quiet tracks. The trim stays constant during playback. Both the action’s `volume` and the Action music volume slider still apply. The original mixer and audio files are unchanged.

When samples are unavailable, the player applies a conservative trim and logs `ACTION_MUSIC_PEAK_FALLBACK`. Protection applies to one track. Other sounds playing at the same time can still clip the combined output.

#### Keep the downloaded filenames

```json
{
  "vmdFile": "动作.vmd",
  "audioFile": "音乐.wav",
  "faceVmdFile": "表情.vmd",
  "lipVmdFile": "口型.vmd",
  "cameraVmdFile": "镜头.vmd",
  "lyricsFile": "歌词.lrc"
}
```

Place resources beside action.json and specify only files you use. Omitting an optional file field searches the default filenames above; `""` disables that companion file. A disabled expression or lip layer leaves the preceding layer's channels intact.

Existing `"camera": { "vmdFile": "camera-custom.vmd" }` configurations remain supported. When both forms are present, top-level `cameraVmdFile` wins and logs `MMD_CAMERA_FILE_OVERRIDE`. `camera.enabled: false` still disables the camera.

#### Use a differently named MP3

BGM.mp3 is detected automatically. For another filename, specify:

```json
{ "audioFile": "音乐.mp3" }
```

Paths are relative to action.json. An explicitly specified MP3 takes priority over BGM.wav. A missing explicit file is an error.

#### Change the display name and adjust camera height

```json
{
  "displayName": "我的舞蹈特别版",
  "camera": {
    "heightOffset": 0.1
  }
}
```

The camera still uses camera.vmd automatically. Height offset defaults to 0; positive values raise it and negative values lower it.

#### Disable music and the supplied camera even when files exist

```json
{
  "audioFile": "",
  "camera": {
    "enabled": false
  }
}
```

Examples can be combined in one JSON object. Use one action.json per motion folder and reload actions from More Actions settings after editing.

### action.json structure

This overview uses the folder `MyDance` and shows the filenames used by automatic discovery. A filename written in JSON selects that specific file. For a folder containing only `motion.vmd` and `BGM.mp3`, omit the manifest or use `{}` to discover the MP3. Setting `"audioFile": "BGM.wav"` would reject this motion because the specified WAV is missing.

```json
{
  "id": "MyDance",
  "displayName": "MyDance",
  "description": "",
  "vmdFile": "motion.vmd",
  "referencePose": "A",
  "disableLegIK": false,
  "audioFile": "BGM.wav",
  "faceVmdFile": "face.vmd",
  "lipVmdFile": "lip.vmd",
  "cameraVmdFile": "camera.vmd",
  "lyricsFile": "lyrics.lrc",
  "camera": {
    "enabled": true,
    "timeOffsetSeconds": 0,
    "scale": 0.08,
    "heightOffset": 0
  },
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

### JSON parameters

All fields have defaults; specify only what you need. Quote filenames and text with double quotes, use numbers for numeric settings, and `true` or `false` for switches. `null` values and misspelled field names produce errors in the BepInEx log.

#### Names and files

| Parameter | Default | Purpose and examples |
| --- | --- | --- |
| `id` | Folder name | Stable action identifier, unique and without ASCII commas. Example: `"id": "mydance"`. Normally omit it. Changing it does not change the default display name. Renaming a folder changes the default ID; set this field if you need a stable one. |
| `displayName` | Folder name | Radial-menu display name, such as `"displayName": "MyDance"`. |
| `description` | Empty | Action note with no playback effect; currently not displayed in game. |
| `vmdFile` | `motion.vmd` | Motion filename, such as `"vmdFile": "dance.vmd"`. The file must exist. |
| `audioFile` | `BGM.wav` if present, otherwise `BGM.mp3` | WAV or MP3 music file, such as `"audioFile": "music.mp3"`. An empty string `""` disables music. Omission searches in the stated order; a missing explicitly specified file does not fall back. |
| `faceVmdFile` | `face.vmd` if present | Separate expression VMD, such as `"faceVmdFile": "expressions.vmd"`. Supports expression-only files and overrides matching main-motion morph channels. Empty disables this layer. Missing, damaged, or expression-free files warn and retain the main expressions; a valid lip layer still applies. |
| `lipVmdFile` | `lip.vmd` if present | Separate lip VMD, such as `"lipVmdFile": "lips.vmd"`. Only supported mouth channels apply, overriding matching main and expression channels last. Empty disables this layer. A file error or lack of supported mouth tracks warns and retains preceding layers. |
| `cameraVmdFile` | `camera.vmd` if present | Supplied camera VMD, such as `"cameraVmdFile": "camera-custom.vmd"`. Empty disables it. File errors warn and skip the camera while motion and music continue. Takes priority over legacy `camera.vmdFile`. |
| `lyricsFile` | `lyrics.lrc` if present | UTF-8 lyrics, such as `"lyricsFile": "song.lrc"`. Empty disables lyrics. Loaded only with music; file errors warn and skip lyrics. |
| `disableLegIK` | `false` | Disables foot and toe IK on both sides for the entire motion, overriding VMD switches. By default, playback follows the VMD switches and starts with IK on when no switch is recorded. |
| `referencePose` | `"A"` | Reference pose for the generated skeleton. `"A"` calibrates upper arms roughly 30° downward; `"T"` retains the game's bind reference. Field and value are case-insensitive; only A/T strings are accepted. Affects the virtual skeleton, not the game mesh's bind data. |

Resource paths are relative to action.json and restricted to the motion folder and its subdirectories, such as `"music/BGM.wav"`.

#### Playback, volume, and body scope

| Parameter | Default | Purpose and conditions |
| --- | --- | --- |
| `audioDelaySeconds` | `0` | Nonnegative seconds before music starts after the motion, such as `1.5`. |
| `volume` | `1` | Music multiplier for this action, from `0` to `1`. In-game action volume also applies. |
| `stateSpeed` | `1` | Base motion rate. Use a positive finite number such as `1.5` for 1.5× playback. Morphs, lip sync, the companion camera and timed events use motion time. LRC lyrics follow the audio. Music plays at its original speed and `audioDelaySeconds` remains in real seconds. |
| `useMotionSpeedScale` | `false` | Multiplies `stateSpeed` by the live Animator’s `MotionSpeedScale` to follow the game’s motion speed setting. |
| `loop` | `false` | Loops character motion. Currently only silent actions can loop; disable music when using `true`. |
| `allowMovement` | `false` | Use native horizontal movement and allow playback while moving. Independent of `bodyMask`. Ignored for seated actions. |
| `requirements.requiresHands` | `true` | Requires usable hands. `false` is allowed only with `LowerBody` and `writeFaceMorphs` disabled. |
| `requirements.posture` | `"Standing"` | `Standing` requires standing. `Any` relaxes the posture requirement. `NativeChair` requires sitting in a native chair. Set `bodyMask` and `bonePaths` separately to choose which bones to animate. |
| `requirements.frontExposure` | `false` | Uses the native clothing and costume check for front exposure. |
| `expressionFile` | `expression.json` | Loads a fixed expression from the action folder. Use a different filename to override the default or an empty string to skip it. See the [expression configuration guide](../more-actions/EXPRESSIONS.en.md). |
| `bodyMask` | `"FullBody"` | `"FullBody"` controls the whole body; `"UpperBody"` excludes the hips; `"LowerBody"` controls only the legs. `HeadAndArms` animates the neck, head, shoulders, arms and fingers while preserving native chest, spine, hip and leg motion. |
| `writeHipTranslation` | `true` | With `Armature/Hips` selected, the character controller normally handles horizontal travel and the hips receive vertical motion. In a native chair the hips receive height only and the player controller stays at the seat. Set to `false` to keep hip rotation alone. |
| `keepGameExpressions` | `true` | Retains native expression overlay. false takes priority over the in-game switch. |
| `writeFaceMorphs` | `true` | Uses supported VMD expressions, such as blinking and mouth shapes. Not all MMD expressions have a matching game effect. |
| `followFaceCamera` | `true` | Allows the native face camera to follow this action, subject to the settings switch. Independent of the supplied main camera. |
| `showInRing` | `true` | Shows the action in the radial menu. false makes it unavailable for menu selection; normally keep the default. |
| `bonePaths` | `[]` | Advanced option: control only the specified bones. When empty, the player selects bones from bodyMask and the motion tracks. Use full game bone paths from the shared character preset, not MMD bone names. Paths must be unique, inside the chosen body scope, and present on the target. |

A leg-only loop without music or expressions:

```json
{
  "audioFile": "",
  "loop": true,
  "bodyMask": "LowerBody",
  "requirements": { "requiresHands": false },
  "writeFaceMorphs": false
}
```

An advanced example using only the head bone:

```json
{
  "bodyMask": "UpperBody",
  "writeFaceMorphs": false,
  "bonePaths": [
    "Armature/Hips/Spine/Chest/Neck/Head"
  ]
}
```

#### Camera settings

Put camera settings inside a `"camera": { ... }` object. Specify changed fields only; others retain their defaults.

| Parameter | Default | Purpose and examples |
| --- | --- | --- |
| `camera.vmdFile` | `camera.vmd` if present | Supported legacy filename inside `camera`. Prefer top-level `cameraVmdFile` for new configurations; the top-level field wins when both are supplied. |
| `camera.enabled` | `true` | Uses this action's supplied camera. The global MMD camera switch must also be enabled. |
| `camera.timeOffsetSeconds` | `0` | Camera timing relative to motion. Positive starts the camera later; negative starts further into its track. Independent of music delay. |
| `camera.scale` | `0.08` | Camera position and distance scale. Use to adjust framing; normally leave unchanged. Must be greater than 0 and no greater than 100. |
| `camera.heightOffset` | `0` | Overall camera height offset in game meters. Positive raises it, negative lowers it; for example, `0.1`. |

Camera position and distance use a fixed conversion, defaulting to 0.08 game units per MMD unit. If character height or leg length changes, adjust `camera.scale` and `camera.heightOffset` manually as needed.

Starting with MMD 1.5.3, the supplied camera interpolates the angles recorded in the VMD, preserving the direction and number of turns.

For example, start the camera half a second later and raise it slightly:

```json
{
  "camera": {
    "timeOffsetSeconds": 0.5,
    "heightOffset": 0.1
  }
}
```

The updated plugin continues to read old JSON. New `faceVmdFile`, `lipVmdFile`, `cameraVmdFile`, and `lyricsFile` fields are for the updated plugin. schemaVersion, bundle, clipAsset, audioAsset, and showInTab are outside the supported MMD configuration and fail validation.

### Action events

Events can play native sound effects or footsteps at specified times, or gather NPC spectators. They are optional, like music delays and camera settings; omission retains normal playback behavior.

| Parameter | Default | Purpose |
| --- | --- | --- |
| `events` | `[]` | Timed events. Each entry uses time and event, with optional args and repeat. |
| `onStart` | `[]` | Runs when playback actually starts. Each entry uses event and optional args. |
| `onFinish` | `[]` | Runs after motion and music finish normally. |
| `onCancel` | `[]` | Runs when an action that has started is interrupted. Temporary requests still clean up automatically. |
| `useClipEvents` | `true` | Only applies to embedded Unity animation events; has no effect on VMD. |

For example, trigger spectators only for this action:

```json
{
  "onStart": [
    { "event": "npc.spectators" }
  ]
}
```

Requires NPC Spectators with its global switch enabled. Stopping the action releases this request automatically. Full event parameters and sound/footstep examples are in the shared [action events guide — Chinese](../shared/动作事件说明.zh-CN.md).

### Reference poses

motion.vmd is the only required file; add other resources as needed. Without music, playback is silent. Without a supplied camera, the game camera is used. The virtual MMD skeleton is generated from the game character's mesh bind pose; `referencePose` selects an A/T reference.

By default, the plugin generates an A-pose skeleton using the character's existing bone lengths and body proportions. For a motion using a T-pose reference, set:

```json
{
  "referencePose": "T"
}
```

Use `"A"` or omit the field for the default reference, then reload actions from More Actions settings. This is a general A-pose reference and may differ from the author's model in pose and proportions. Joined hands, face touching, hand holding, kneeling, and similar contacts can still be offset; the plugin does not automatically adapt contact points.

Motion movement is retained by default. Horizontal movement starts from the player’s position at playback start and includes the VMD’s opening offset. The game character controller handles collisions. By default, playback stops when blocked and the character stays at the position reached. Vertical motion is relative to the reference pose and retains first-frame crouching or lifting, so feet may leave the floor as part of the motion. The supplied camera and character movement follow their original tracks independently.

The game handles hair, skirt, and other secondary physics. The plugin automatically prepares resources, warms the skeleton cache, and rebinds the character after loading saves or changing scenes.

### Expression overlay

Motion expressions overlay native expressions by default, preserving customized face shape. Turn off **Settings → More Actions → Overlay game expressions** to use only motion expressions. Stopping playback restores native expression control.

An action can force overlay off:

```json
{
  "keepGameExpressions": false
}
```

The UI cannot override false. Omit the field or set it to `true` to follow the UI setting. `writeFaceMorphs: false` leaves all expression control to the game.

Supported base-model channels include smiles, eyebrows, one-eye blinking, and vowel mouth shapes. Only mapped tracks present in the VMD are played. Music provides audio; mouth movement comes from VMD data. The base model supplies a shared channel mapping that motions can reuse. Verify the expression layout if you replace the model.

### Native attributes and pose missions

Set only the attributes you want to change in the motion folder's `action.json`. This example adds arousal and makes the action eligible for pose missions.

```json
{ "poseMission": true, "stats": { "ecstasyPerSecond": 0.1 } }
```

| Parameter | Default | Meaning |
| --- | --- | --- |
| `nativeKind` | "None" | Reads a preset from a representative native action below; does not change the actual action type. |
| `poseMission` | false | Counts toward native pose missions, still subject to exposure and mission-area conditions. |
| `stats` | {} | Overrides individual preset fields. Omitted fields inherit the preset. An explicit zero disables that contribution. |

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

Presets read current master data for one representative native action; actions in the same category may differ. Urination permission, pose missions, bladder replenishment, and stamina consumption have separate fields.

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

With no fields or nativeKind preset, additional contributions default to 0, suspicion scale to 1, and urination/pose-mission switches to false. Specify only needed fields; displayName is optional.

Numbers must be finite and nonnegative; dokidokiAdd is limited to 0–1. Attributes may be at the root or inside stats. Numeric strings, null, and unknown or duplicate fields inside stats fail validation.

Full arousal is 1 (100%). ecstasyPerSecond=0.1 gives a base gain of 10% per second, affected by native action-speed, heart-rate, and enhancement multipliers. dokidokiAdd is a tension contribution, not a per-second increase.

When native climax conditions are reached, MMD stops and the game handles its climax animation and completion. Urination requires liquid in the bladder and follows native urination restrictions and liquid-visibility settings. Once started, it ends on native timing. Stamina exhaustion also stops playback.

Contributions start with actual playback, pause with it, and end on stop, switching, or loading a save. Loading waits and previews retain native calculations. Already queued bladder replenishment continues through native absorption. Each start logs one ACTION_STATS entry with resolved values.

### Global plugin configuration

Global options are stored in BepInEx/config/local.sfm.vmdprobe.cfg, separately from per-action JSON.

| Setting | Default | Meaning |
| --- | --- | --- |
| `[Actions] Directory` | . | MMD search root relative to the MMD DLL. Subfolders are searched, so the default discovers packs under Motions. |
| `[Actions] ContinueWhenBlocked` | false | Continue MMD playback after collisions. The supplied camera may lose framing. Applies from the next playback. |
| `[Camera] EnableDistribution` | true | Uses supplied camera tracks; adjustable in game. Turning it off retains the game camera. |

More Actions supplies global music volume, expression overlay, and face-camera switches. See [More Actions configuration defaults](../more-actions/README.en.md#plugin-configuration-defaults).

### Troubleshooting

- **Action missing:** check the motion.vmd filename, folder, and JSON. Wait for preparation and reopen the radial menu. Reload actions from More Actions settings after editing files.
- **Specified file does not load:** check paths relative to action.json. A missing explicit file does not select the default file. Expression and lip layers retain preceding results; camera and lyrics are skipped. Check the log for the cause. vmdFile cannot be empty.
- **No music:** check BGM.wav, BGM.mp3, or audioFile, plus game and plugin volumes.
- If lyrics do not appear, check that the `lyricsFile` path or default `lyrics.lrc` contains UTF-8 timed lines and that the motion is playing music. Reload actions from More Actions settings after editing files.
- **No supplied camera:** check camera.vmd and enable **Use supplied camera**.
- **Expressions still overlay or do not move:** check keepGameExpressions, writeFaceMorphs, and whether the VMD contains supported expression tracks.
- **Playback stops without input:** some actions can stop early at certain shopping-mall locations, a known issue.
- **Clipping while sitting or touching the floor, or unnatural foot turns:** these poses still have retargeting errors. Collision for character movement does not make hands, feet or legs avoid scene floors or walls. Playback does not provide limb avoidance or forced floor snapping. Report the motion, time and scene; reaching the foot goal or matching the adapted skeleton does not establish that the whole limb pose is correct.

Include `BepInEx/LogOutput.log`, the action name, and approximate playback time when reporting a problem.

### Upgrade compatibility

- Separate expressions, lips, and the new top-level file fields require MMD 1.4.0 or later. This version reads old JSON; older plugins do not accept the new fields.
- When upgrading from a Seleka2-prefixed version, back up your settings and actions, migrate the files you want to keep to the corresponding SFM locations, and move the old DLLs out of the plugin directory before starting the game.
- Update More Actions and MMD DLLs together.
- If an action used a companion PMD model configuration, remove modelFile from action.json. source.pmd is not imported; existing model files are not needed by this plugin.

See [THIRD_PARTY_NOTICES](../THIRD_PARTY_NOTICES.md) for open-source references and licenses.
