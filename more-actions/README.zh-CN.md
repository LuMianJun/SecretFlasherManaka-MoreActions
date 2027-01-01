# 更多动作配置指南

简体中文 | [English](README.en.md) | [外部 API](API.zh-CN.md) | [播放流程与时序](PLAYBACK-FLOW.zh-CN.md) | [action.json 结构预览](#actionjson-结构预览)

用 Unity 动画包可以加转盘动作或替换原版动画。要给动作加音乐、调镜头或改体力消耗，编辑对应动作的 `action.json`。

## 快速开始

### 可以做什么

- 导入 Unity 动画包，在原版转盘中播放新增动作，并记住各数字键对应的动作。
- 给独立 Unity 动作添加[道具轨道](#道具轨道)，让道具跟随骨骼或留在动作起点，按需在身体和脸部小窗显示。
- 原版时停技能开启时，可以照常从转盘播放自定义动作。
- 按资源包批量替换原版动作，或为每个原动作单独选择来源。
- 在游戏设置中调整动作音乐、表情叠加和镜头；安装 MMD 插件后还可播放 VMD。

### 添加动画包

先安装 BepInEx 6 IL2CPP。退出游戏，将压缩包内的 `BepInEx` 文件夹合并到游戏根目录（`SecretFlasherManaka.exe` 所在目录）。安装后，将 Unity 动画包放入 `BepInEx/plugins/SFMMoreActions/Actions/`，不同资源包各建一个子文件夹：

```text
Actions/
├─ MyPack/
│  ├─ MyPose.bundle
│  └─ Walk.bundle
└─ OtherPack/
   └─ MyPose.bundle
```

游戏已打开时，放好资源后到 **设置 → 更多动作 → 重新加载动作**。新增动作在转盘里选择。与原版片段同名的动画在“管理动作替换”里选择。

### 重新加载动作

等游戏完成首次动作加载后，点 **重新加载动作**。插件先找出新增、变更和移除的动作包，再加载发生变更的资源。其余动作继续用原缓存。共用一个 Unity Bundle 的动作一起更新，改配乐、镜头、表情或歌词也会触发对应动作包重新加载。

新资源校验失败时，旧版动作仍可使用。按钮旁的说明会显示更新结果，具体失败原因见 BepInEx 日志。正在播放的动作若被成功替换或移除，会停止播放并恢复角色姿势。动作 ID 保持原样时，转盘绑定继续有效。

### 从转盘播放

导入动作后，可从转盘试播。坐姿包从原版椅子的通用轮盘选择。

1. 进入场景，让角色站立并停止移动。
2. 按住数字键 **1–8** 中任意一个，打开对应的原版转盘。
3. 保持按住数字键，用 **Z / X** 切页，找到导入的自定义动作。
4. 移动鼠标指向动作，松开数字键即可播放；也可以按鼠标左键确认。

以上为默认键位，改过游戏按键时以自己的绑定为准。每个转盘会记住所选动作，之后短按对应数字键即可再次执行。

资源在后台准备，动作尚未出现在列表时，稍后重新打开转盘。选中仍在加载的动作后会等待资源就绪；再次选择同一动作可撤销等待，选择其他动作则切换等待目标。

### 停止、切换与菜单

默认情况下，移动或再次选择同一动作可停止播放，选择其他自定义动作时，先检查新动作的播放条件。条件不满足或资源仍在准备时，当前动作继续播放。切换原版操作或进入受限状态也会停止。

从原版允许互切的姿势切换时，播放器先等资源准备好，再退出原动作并接续播放。手铐、蹲下、坐下和特殊交互等状态仍按原版规则处理。

按 Tab、Esc 打开菜单时保留当前动作。菜单使游戏暂停时，动作、音乐和镜头一起暂停，关闭后继续。

支持走位的动作经过游戏角色控制器移动，保留碰撞。默认受阻时停止，结束后留在实际到达的位置。头发、裙摆等物理仍由游戏处理。

从更多动作 1.10.0 起，Unity 和 MMD 独立动作支持移动播放。播放 MMD 需配套更新至 MMD 1.8.0。

默认情况下，追踪或自动跑步会阻止独立动作起播，也会打断正在播放的动作。MMD 的碰撞设置不改变这条规则。

如果要边追踪或自动跑步边播放，请先开启对应模式，再选动作。播放中按原版转盘快捷键切换模式仍会打断动作。

在动作的 `action.json` 顶层设置 `"allowMovement": true`，即可在手动移动、追踪或自动跑步时开始和继续播放。水平移动和转向由游戏控制，不叠加动画走位。再次选择同一动作可以停止播放。全身动作也可开启，但覆盖腿部时可能滑步，配布镜头也可能偏离角色。坐姿动作仍受座椅限制。

需要边走边做动作时，可在 `action.json` 顶层组合 `"bodyMask": "HeadAndArms"` 和 `"allowMovement": true`。省略 `bonePaths` 即可使用完整预设。只设置骨骼范围不会开启移动。

在 **设置 → 更多动作 → MMD** 开启 **走位受阻时继续播放** 后，下次播放 MMD 时，角色会从实际位置继续走位，不补走被挡住的距离。碰撞仍然有效，配布镜头可能与角色错位。外部移动角色也不会因位置偏差自动停播，主动按方向键仍可打断。

### 坐姿动作

坐姿条件写在 `requirements.posture`。下面的上半身示例保留原版坐姿的髋部和双腿。

```json
{
  "requirements": { "posture": "NativeChair" },
  "bodyMask": "UpperBody"
}
```

用原版交互坐到椅子上，长按通用轮盘键（默认 **1**）。切入原版坐姿轮盘时就会列出新增动作，坐稳后可点选播放。它们排在原版坐姿操作后面，可用 **Z / X** 翻页。同名原版片段也可作为独立坐姿动作导入。

`NativeChair` 只指定播放条件。要让片段控制髋部和双腿，可选 `FullBody`（默认），也可用 `LowerBody` 或 `bonePaths` 缩小范围。坐姿会话保持原版座位绑定，起身、换座、切到座椅道具动作或进入原版高潮时结束。一次性动作在片段播完后结束，循环动作可通过再选一次停止。

从动作实际开始播放起，只要玩家仍坐在开播时的椅子上，就会按动作包的配置追加属性。例如，`stats.ecstasyPerSecond` 可让这个坐姿动作持续增加快感。暂停或打开游戏菜单时，额外结算暂停。动作结束时停止追加。已加入膀胱队列的补充量仍由原版吸收。

玩家控制器保持在座位上，播放器跳过片段内置事件。若 `bodyMask` 和 `bonePaths` 选中了髋部，开启 `writeHipTranslation` 后，Humanoid 将髋部的竖直位移写入模型，显式 Generic 动作则按游戏骨架写入髋部局部位置。

需要正面外露时，在 `requirements` 内加 `"frontExposure": true`。开播时检查原版服装和装扮判定，条件不满足会显示原版提示，播放中遮住后会停止。

### 播放中切换动作片段与表情

下面以「玩弄乳头」为例。F 在这个动作的两个片段之间切换。

```json
{
  "loop": true,
  "variants": {
    "alternateClips": ["assets/clips/eroaction_chikubilinearmiddle.anim"]
  }
}
```

`variants.alternateClips` 用于明确填写了 `bundle` 和 `clipAsset` 的 Unity 动作。播放中按原版交互键（默认 **F**），从主片段依序切到同包的备用片段，再回到主片段。换片时保留当前一轮的归一化进度，之后按新片段或新体型组的周期播放。仅支持循环动作（`loop: true`）。同一个动作在 IKU 子片段和 F 换片之间二选一。同包已保留给 IKU 的片段不能用作备用片段。备用片段的动画类型须与主片段一致。动作覆盖髋部时，将 `writeHipTranslation` 设为 `false`，避免换片时跳到另一段走位轨迹。

对显式导入的 Humanoid 动作，`variants.breastSize` 按主片段或备用片段的引用名配置体型混合。中档使用该片段，小档和大档由 `smallClip`、`bigClip` 指定。示例中的三个名字分别对应包内实际片段。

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

播放器读取原版 Animator 的 `BreastSize`，按相邻两档线性混合，超出范围时取端点。三支片段共享同一轮的归一化进度。先按当前权重加权平均片段时长，再除以播放倍率，得到一轮的实际时长。每组必填 `thresholds`，依次对应小、中、大三个片段，三个数须有限且严格递增。坐姿包中，「玩弄乳头」的 `ChikubiRotate` 和 `ChikubiLinear` 两组片段分别用 `[-100, 1, 700]` 和 `[-100, 0, 700]`。「手遮胸」（`Tebura`）用 `[-100, 100, 700]`。按 F 时切换整组片段。配置中省略 `breastSize` 即沿用单片段播放。

在 `action.json` 顶层设置 `stateSpeed` 和 `useMotionSpeedScale`。普通单片段、F 备用片段和体型混合共用这两个字段。坐姿包的「玩弄乳头」使用 1.3 并开启动作速度联动。「手遮胸」沿用默认值。以「玩弄乳头」按压为例，体型参数为 350 时中、大档各占一半。游戏倍率为 1 时，一轮约为 `(0.25 + 0.3667) / 2 / 1.3 = 0.2372` 秒。

播放器会自动读取动作目录里的 `expression.json`。改用其他文件名时，在 `action.json` 设置 `expressionFile`。见[表情配置说明](EXPRESSIONS.zh-CN.md)。

### 原动作替换

1. 放好动画包并点击 **重新加载动作**，打开 **设置 → 更多动作 → 管理动作替换**。
2. 选择浏览方式：按资源包逐项勾选或批量应用，或按原动作选择各自的来源。
3. 打开 **启用动作替换** 总开关。
4. 关闭设置，让角色恢复站立待机，选择便会应用。此后按原版方式执行该动作即可。

管理页支持鼠标与键盘导航。两种浏览方式共用同一份配置，切换视图后选择仍保留。

- **按资源包：** 左侧选择包，右侧显示紧凑勾选列表，可逐项选择、“应用本包”或“清除此包”。
- **按原动作：** 隐藏包列表，以全宽显示全部可替换原动作。点击右侧来源，在列表中选择“原版”或某个资源包。
- **仅已选择：** 只显示已有有效选择的项目。
- **启用动作替换：** 总开关默认关闭，开启后才应用所选资源；关闭保留各项选择。
- **返回或 Esc：** 来源选择列表中先关闭列表，管理页中返回更多动作设置，再次返回可按原版方式离开设置。

每个原动作选择一个来源，不同动作可使用不同包。“应用本包”更新该包覆盖的动作，“清除此包”撤销当前来自该包的选择，其余选择保留。

关闭菜单且角色站立、未执行动作时应用选择；蹲下、坐下、动作播放及过渡期间会延后应用。

替换后，动作仍由原版触发方式、状态机、移动、碰撞和事件接收流程驱动。动画包提供身体动作，主视角继续使用原片段的相机轨道。

原版动画显示游戏中的本地化名称，外部动作和包名沿用作者原名。

### 游戏内设置

打开 **设置 → 更多动作**：

- **动作音乐音量：** 调整自定义动作配乐的音量，同时受游戏主音量和背景音乐音量影响。
- **叠加原游戏表情：** 默认开启，在游戏表情上叠加动作表情；关闭后使用动作表情。
- **面部镜头跟随：** 播放时让原版面部摄像机跟随头部，是否显示由原版设置控制。
- **使用配套镜头：** 安装 MMD 插件后显示，开关动作自带的镜头。
- **管理动作替换：** 打开上节的替换管理页。

页面支持日、英、简中、繁中、韩语；NPC 围观选项在 **设置 → 游戏系统**。

默认在原游戏表情上叠加动作表情，保留捏脸形状，停止后归还原版表情控制。关闭叠加时只显示动作表情。

## 高级使用

### 动画包兼容与导入规则

不同资源包可各建子目录，同名文件在不同目录中分别导入。自动导入时，单个片段加载或注册失败（如动作 ID 重复），日志会标出该片段，导入器会继续读取同包后面的片段。如果资源包本身打不开，导入器会跳过该包，继续处理下一个包。Unity 动作配置遇到未知顶层字段时会记录 `ACTION_PACK_UNKNOWN_FIELD` 并继续读取。已知字段仍校验类型、取值和重复项。

放入包含 AnimationClip（.anim）资源的 Unity AssetBundle 并点击 **重新加载动作**，包内动画会自动导入。兼容 AnimReplacer 的动画资源包；包内控制器或 OverrideController 模板不参与导入，只需复制动画资源包。原 AnimReplacer DLL 和快捷键配置均可省略。普通 `.anim`、FBX 文件需先打成匹配游戏骨架的动画包。

Humanoid 动画通过游戏角色的 Avatar 播放；Generic 动画按游戏骨骼路径匹配。骨骼、表情和动画事件各有兼容要求，导入成功后仍需检查实际播放效果。

更多动作与 MMD 共用安装包中的 `BepInEx/plugins/SFMMoreActions/body-bones.json`，其中列出支持的游戏骨骼路径、必要骨骼和 MMD 映射。插件首次使用时读取并缓存，启动时主动校验；无需扫描角色生成清单。请保留该文件，更新时与 DLL 一起替换，修改骨骼表后重启游戏。

- clip 名与原版片段同名时，作为替换资源，只出现在替换设置中。
- 其余新增动作出现在原版转盘，自动导入时默认循环。
- 原动作匹配区分大小写，与 bundle 文件名或资产路径无关。
- 不同包提供同名原动作时，可在设置中选择其中一个来源。

### 替换配置与表情优先级

包内存在多个同名候选时，批量应用优先保留已选候选，否则取列表中的第一个来源。读档后自动绑定新角色。

替换选择保存在插件配置 `[Replacements] Enabled/Selections`，独立于游戏存档；原插件的 `CheckedReplacements.json` 与本插件选择分别维护，迁移要求见“升级兼容”。

动作 JSON 的 `"keepGameExpressions": false` 强制关闭叠加，界面开关不能覆盖；省略或为 `true` 时遵循界面设置。`"writeFaceMorphs": false` 表示动作完全不接管表情。

### JSON 可以省略

Unity AssetBundle 的片段和 ID 会自动导入；MMD 也有默认配置。要调整默认行为时再添加 JSON。

| 导入方式 | 配置文件 | 默认行为 |
| --- | --- | --- |
| Unity 自动导入 | 不放 JSON | 导入包内全部片段、静音循环、自动生成 ID。 |
| Unity 自动导入参数 | 同目录唯一自动导入包可用 `action.json` 简写，也可用 Bundle 同名 `.action.json` | 包内片段共用配置，省略的字段继承自动导入值。 |
| Unity 显式指定片段 | 动作目录内的 action.json，填写 bundle、clipAsset；仍支持名称.action.json | 仅导入指定片段，其余使用下表默认值。 |
| MMD 导入 | 可选 action.json | 使用 motion.vmd，以及存在的 BGM.wav/BGM.mp3、camera.vmd。完整参数见 [MMD 使用说明](../mmd/README.zh-CN.md)。 |

Unity 和 MMD 共用播放、音乐、表情、范围、事件及原版属性参数。资源部分分别配置：Unity 使用 bundle、clipAsset，MMD 使用 vmdFile、referencePose 和 camera。

### 默认 ID

Unity 动作使用 **相对文件夹路径＋片段名**，例如 MyPack/Pose。子目录计入路径，直接放在 Actions 根目录的片段使用 Actions/Pose。

```text
Actions/
├─ MyPack/
│  └─ pose.bundle       片段 Pose → MyPack/Pose
└─ OtherPack/
   └─ pose.bundle       片段 Pose → OtherPack/Pose
```

自动导入及同名精简配置按实际片段名生成 ID；显式资源配置取 clipAsset 的最后一段，并去掉 .anim 扩展名。同目录的同名片段会产生重复 ID，可分目录存放或显式指定不同 id。修改目录或片段名也会改变默认 ID，需要固定时请填写 id。旧版自动导入 ID 可继续解析，资源重新识别后会迁移快捷槽和替换来源记录。

### 使用 JSON

一个目录内只有一个自动导入的 Bundle 时，可把要覆盖的字段直接写进 `action.json`。同一目录放多个 Bundle 时，用各自的同名配置，例如 `pose.bundle.action.json` 或 `pose.action.json`。同名配置优先于目录简写，带完整 Bundle 文件名的配置优先于去掉扩展名的配置。目录中有多个待自动导入的 Bundle 和一份简写 `action.json` 时，带同名配置的包按各自配置导入，其余包会因目录简写的目标不明确而跳过。可给每个包配同名文件，或把包分到独立目录。若目录简写找不到待自动导入的 Bundle，日志会记录 `ACTION_BUNDLE_OPTIONS_UNBOUND`。

例如 CatPose 只需要：

```json
{ "poseMission": true, "stats": { "ecstasyPerSecond": 0.1 } }
```

简写配置作用于整个 Bundle，包内片段沿用各自的名称和 ID，默认循环。只想导入指定片段时，显式填写 `bundle` 和 `clipAsset`。

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose"
}
```

若位于 MyPack 文件夹，省略 id 会生成 MyPack/Pose，省略 displayName 会显示 Pose。

填写 bundle、clipAsset 后，该 bundle 改为按配置导入。每个需要的片段各建一份配置，并为它们保留唯一 ID。

修改后点击 **重新加载动作**。字段名忽略大小写，每个字段只写一次。加载器会报告未知或重复的顶层字段。字符串使用英文双引号，数字直接填写，开关使用 `true` 或 `false`。**下表按显式资源配置列出默认值；自动导入及同名精简配置的 loop 默认 true。**

### 道具轨道

在 `action.json` 里显式填写 `bundle` 和人物的 `clipAsset`。把人物片段、道具 Prefab、模型、材质和道具片段打进同一个 Bundle。每条 `propTracks` 创建一个实例。下例中的扇子跟随右手，扇骨的开合由 `FanMotion.anim` 控制，支架固定在动作起点。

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

| 每条轨道的字段 | 默认值 | 用法 |
| --- | --- | --- |
| `prefabAsset` | 必填 | 填写包内唯一的资源名或完整路径。多条轨道可以共用一个 Prefab。 |
| `clipAsset` | 省略 | 道具自己的非 Humanoid 片段。曲线路径以 Prefab 根节点为准。省略时保留模型的初始姿势。 |
| `bonePath` | 省略 | 使用 `body-bones.json` 中的完整路径。道具跟随骨骼的位置和旋转。按默认身高 160 厘米制作模型和骨骼局部位移。播放时，模型尺寸和局部位移都乘以当前身高除以 160 的比例。省略时，道具以开播时角色的位置和朝向为基准，大小和位移不随身高变化。 |
| `showInBodyCamera` | `false` | 为身体小窗显示该道具。 |
| `showInFaceCamera` | `false` | 为脸部小窗显示该道具。可独立于镜头跟随选项 `followFaceCamera` 设置。 |

道具随主动作暂停、变速和循环。道具片段较短时会停在末帧，直到主动作进入下一轮。停止或切换动作会清理道具实例和临时渲染层。两个小窗可显示 `MeshRenderer` 和 `SkinnedMeshRenderer`，开关关闭时沿用原图层的可见性。使用默认图层制作道具，便于分别控制两个小窗。

### action.json 结构预览

按显式 Unity 动作包和 `nativeKind: "None"` 的默认值展示。以 `MyPose` 目录中的 `MyPose.bundle`、片段 `Pose` 为例，省略 `id` 和 `displayName` 时会生成下列值。省略 `expressionFile` 时自动查找同名表情文件。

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

### 全部动作参数

#### 标识与资源

| 参数 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `id` | 文件夹＋片段名 | 内部唯一标识，用于快捷槽、替换来源等记录，一般省略即可。显式值不能为空、重复、含英文逗号或控制字符；它不决定替换哪个原动作。 |
| `displayName` | 自动导入的名称；显式资源模式为 clipAsset 的片段名 | 转盘显示名称，不改变 ID 或替换目标；原动作在管理页中仍使用游戏本地化名称。 |
| `description` | 空字符串 | 动作备注，不影响播放，当前不作为转盘说明展示。 |
| `bundle` | 自动导入时省略；显式资源模式必填 | AssetBundle 文件路径，相对于本 JSON。扩展名不限；普通 .anim、FBX 不能直接使用。 |
| `clipAsset` | 自动导入时省略；显式资源模式必填 | 包内 AnimationClip 资源名，可用可解析的短名称或完整包内路径，如 Pose、assets/animations/pose.anim。它不是磁盘路径。 |
| `propTracks` | `[]` | 独立播放的显式 Unity 动作可配置多个[道具轨道](#道具轨道)。 |
| `variants.ikuClipAsset` | 省略 | 当前 Unity 独立动作的 IKU 子片段。填同一个 AssetBundle 中的唯一片段名或完整包内路径。 |

新包用 `variants.ikuClipAsset` 指定 IKU 子片段。旧包的顶层 `ikuClipAsset` 继续生效。嵌套字段省略或写空字符串时沿用顶层值，两处填写不同的非空引用时拒绝注册。

成功加载的 IKU 子片段专供当前动作调用。同包里的多个动作可以共用它，转盘和原版全局替换列表会隐藏它。使用同名精简配置时，包内的其他片段共用这个子片段。

播放独立动作时，如果游戏触发站姿或普通蹲姿 IKU，模组会暂停主动作及配乐，并按原版进度和过渡混合子片段。子片段沿用主动作的 `bodyMask` 和 `bonePaths`，原游戏继续负责表情、音效、数值和结束事件。正常退出且角色仍可执行该动作时，主动作从暂停点继续。资源未配置或无法加载时，游戏照常进入原版 IKU，主动作按原规则中断。

外部文件使用相对于 JSON 的路径，范围限于当前目录及子目录。替换槽位按实际加载的 clip 名区分大小写匹配，bundle 文件名和 id 用于资源定位与记录。

#### 音乐与时间

播放器在加载时分段读取配乐峰值，按原版主音量和背景音乐音量都调到最大时的增益预留 1 dB 余量。峰值较高的曲目会整体降低音量，较轻的曲目不会被放大。保护系数在播放期间保持不变，仍会乘以动作的 `volume` 和设置里的「动作音乐音量」。原版混音器和音乐文件保持原样。

无法读取采样数据时，播放器采用保守衰减并记录 `ACTION_MUSIC_PEAK_FALLBACK`。保护只针对单条配乐，其他声音同时播放时，总输出仍可能削波。

| 参数 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `audioFile` | 空字符串 | 外部 WAV 或 MP3 路径。WAV 支持单/双声道 PCM16 或 float32；MP3 使用游戏原生解码。省略或空字符串表示不使用外部音乐；Unity 动作不会自动查找 BGM。 |
| `audioAsset` | 空字符串 | 仅显式填写 bundle、clipAsset 时可用，指定包内 AudioClip；不能与非空 audioFile 同时使用。精简配置添加音乐请使用 audioFile，并填写 loop=false。 |
| `audioDelaySeconds` | 0 | 音乐比角色动作晚开始的秒数，只能大于或等于 0。不改变动作或事件的开始时间；没有音乐时无效果。 |
| `volume` | 1 | 此动作音乐音量倍率，范围 0～1，还受插件和游戏音量影响。0 只是静音，并非未配置音乐。 |
| `stateSpeed` | `1` | 动作基础倍率，填大于 0 的有限数字。填 `1.5` 表示按 1.5 倍速播放动作。定时事件按动作时间触发，配乐按原速播放，`audioDelaySeconds` 仍以实际秒数计算。 |
| `useMotionSpeedScale` | `false` | 开启后，实际倍率为 `stateSpeed × MotionSpeedScale`，跟随游戏当前动作速度档位。外部会话的播放倍率由调用方控制。 |
| `loop` | false | 是否循环角色动作。显式资源配置默认单次播放；自动导入及仅填写参数的同名配置默认循环。目前带音乐不能循环：true 时不应设置 audioFile/audioAsset，volume=0 也不能绕过限制。 |

单次播放并添加音乐：

```json
{
  "bundle": "MyPose.bundle",
  "clipAsset": "Pose",
  "audioFile": "BGM.wav",
  "audioDelaySeconds": 1,
  "volume": 0.7
}
```

MP3 也可用精简配置；将此文件放在对应 Unity bundle 旁：

```json
{ "audioFile": "音乐.mp3", "loop": false }
```

路径相对于配置所在目录。MP3 由游戏原生接口异步解码，准备完成后复用缓存，延迟、音量、暂停和同步沿用统一播放流程。WAV 和 MP3 配乐均用于单次播放，精简配置添加音乐时请写 loop=false。ACTION_ASSETS_READY 的 audioFormat 会记录 mp3、wav 或包内音频。

#### 身体范围与位移

| 参数 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `bodyMask` | "FullBody" | FullBody 控制全身；UpperBody 控制上半身，不包含髋部和腿；LowerBody 仅控制左右腿链，也不包含髋部。 `HeadAndArms` 控制头颈、双肩、双臂和手指，保留原版胸部、脊椎、骨盆及腿部动作。 |
| `bonePaths` | [] | 仅控制指定的游戏骨骼完整路径。空数组从49条主要骨骼中按 bodyMask 选择，次级骨骼保留原生控制；显式路径可选择公共固定角色预设中的附加骨骼。路径必须在所选范围内、不能重复且在目标角色上实际存在，也不能填 MMD 日文骨名。 |
| `writeHipTranslation` | true | 是否应用髋部位移，仅在控制范围包含 Armature/Hips 时生效。Humanoid 水平走位经过角色控制器处理碰撞，上下起伏应用于髋部；Generic 使用游戏骨架局部位移采样。false 关闭髋部位移但保留旋转。 |

仅播放头部骨骼动作：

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

#### 可用条件、列表与镜头

| 参数 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `allowMovement` | `false` | 允许移动时起播和继续播放，使用原版水平移动。与 `bodyMask` 独立，坐姿动作不生效。 |
| `requirements.requiresHands` | true | 是否要求双手可用。只有 `bodyMask` 为 `LowerBody` 且 `writeFaceMorphs` 为 `false` 时才可设为 `false`。 |
| `requirements.posture` | `Standing` | `Standing` 要求站立，`Any` 放宽姿势限制，`NativeChair` 要求在原版椅子上坐定。 |
| `requirements.frontExposure` | false | 按原版服装和装扮判定要求正面外露。 |
| `showInRing` | true | 是否显示新增动作的转盘入口。替换原动作的资源由管理页选择，不因填写 true 而强制进入转盘。 |
| `followFaceCamera` | true | 是否允许原版面部小摄像机跟随，还需设置页总开关开启。它不控制 MMD 配套主镜头或原动作替换的镜头轨道。 |

旧包的顶层 `requiresHands`、`requiresStanding`、`requiresSitting` 和 `requiresFrontExposure` 继续可用。与 `requirements` 同时填写时，重叠条件需要一致。外部会话沿用调用方传给 `TryBeginAction` 的起播条件。

腿部静音循环：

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

#### 表情

| 参数 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `writeFaceMorphs` | true | 使用动作中已映射的 BlendShape 轨道，要求匹配的路径与通道；不保证任意自定义表情生效。false 完全交还原版表情控制。 |
| `keepGameExpressions` | true | 允许叠加原游戏表情。省略/true 时遵循设置页；false 强制关闭叠加，界面开关不能覆盖。writeFaceMorphs=false 时无作用。 |

表情使用动作里的轨道，叠加时保留捏脸形状，停止后恢复原版控制。音乐只负责播放，口型由表情轨道提供。

#### 事件与生命周期

| 参数 | 默认值 | 含义 |
| --- | --- | --- |
| `useClipEvents` | true | 非坐姿 Unity 动作可读取片段自带的 OnPlaySe、FootL、FootR；不支持的内置事件会拒绝播放。设为 false 时只执行 JSON 事件。坐姿也只执行 JSON 事件。 |
| `events` | [] | 指定时间点事件；时间以角色动作开始为基准，与音乐延迟独立。 |
| `onStart` | [] | 动作实际开始时执行一次，等待加载期间不执行。 |
| `onFinish` | [] | 动作和音乐全部正常结束时执行一次；循环动作不会自然触发。 |
| `onCancel` | [] | 已开始的动作中断时执行。场景或玩家失效时跳过回调，但仍清理请求；尚未开始就取消不会触发。 |

events 每项的字段：

| 字段 | 默认值 | 含义与限制 |
| --- | --- | --- |
| `time` | 无，必填 | 动作开始后的秒数，不能小于 0 或超过动作时长。 |
| `event` | 无，必填 | 已注册的事件名称，见下表。 |
| `args` | {} | 事件参数对象，不能是 null。 |
| `repeat` | "EachLoop" | 循环时每轮执行；Once 为本次播放仅执行一次。重新播放重新计数。 |

onStart/onFinish/onCancel 每项填写 event 和可选 args，执行时机由生命周期决定；time、repeat 仅用于定时事件。

| 事件名 | args | 用途 |
| --- | --- | --- |
| native.playSe | type 必填：原版音效名 | 使用原版玩家音效方法。 |
| native.animationSound | type 必填：原版音效名 | 使用原版动画音效回调，保留其特效分支。一般选 native.playSe 即可。 |
| native.footstep | 见下表，均可省略 | 按原版鞋子、地面、方向与状态处理脚步。 |
| npc.spectators | {} | 需要 NPC 围观插件及其总开关；动作结束时释放本次请求。 |

native.footstep 的 args：

| 字段 | 默认值 | 可填内容 |
| --- | --- | --- |
| `foot` | "Left" | Left 或 Right。 |
| `seType` | "FootStepHeel" | 原版音效枚举名，主要用于高跟鞋分支。 |
| `direction` | "Forward" | Forward、Back、Left、Right、ForwardLeft、ForwardRight、BackLeft、BackRight。 |
| `isMoveAction` | false | 是否按原版移动动作脚步处理，影响侧移方向匹配。 |

args 字段名和枚举名按表中大小写填写。音效名如 FootStepSneaker、FootStepHeel、Barefoot、ClothesSound、UiDecide，完整名单见随包原版音效名称.txt。原版声音检测与脚步间隔仍生效。

音效与围观示例：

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

完整事件注意事项见 [动作事件说明](../shared/动作事件说明.zh-CN.md)。

### 原版属性与任务

以下配置由独立转盘播放的 Unity 动作和 MMD 共用。原动作替换沿用原版属性；独立动作按声明追加效果，省略时保持原版数值与任务资格。

| 参数 | 默认值 | 含义 |
| --- | --- | --- |
| `nativeKind` | "None" | 从下表的原版代表动作读取快感、心跳、可疑度倍率与不适值，作为预设。不会切换原版动作或修改共享主数据。 |
| `stats` | {} | 按字段覆盖预设；未填的字段继承预设，明确填 0 则关闭该项动作贡献。 |
| `poseMission` | false | 是否将独立动作计入原版姿势任务；仍需满足原版暴露与任务区域条件，由原版计时，不直接增加任务进度。 |

`nativeKind` 可填值区分大小写：

| 值 | 读取的原版动作 |
| --- | --- |
| None、Interaction | 无额外数值。 |
| Pose | 扭动屁股（`HipShake`） |
| Onani | 自慰（`OnaniNormal`） |
| Dildo | UseDildoWallPussy1 |
| DildoFella | UseDildoWallFella1 |
| DildoWait | UseDildoWallWaitPussy |
| SitDildo | 假阳具自慰（`SitDildo`） |
| Sex | 站立后入位（`SexStandBack`） |
| Pee | PeeNormal |

预设读取当前游戏主数据中某个代表动作的数值，同类动作之间仍可能有差异。排尿许可、姿势任务、膀胱补充和体力消耗分别由对应字段控制。

新动作包建议把数值和排尿许可写在 `stats` 对象内，`nativeKind` 和 `poseMission` 写在根级。已有配置仍可在根级直接填写属性。同一属性在两处填写时，以根级值为准，包括 `0` 和 `false`。两处取值不同时，日志会记录 `ACTION_STAT_OVERRIDE`。

全部属性字段：

| 参数 | 省略时的默认值 | 含义与限制 |
| --- | --- | --- |
| `ecstasyPerSecond` | 预设 AddEcstasy；None 为 0 | 基础快感增长/秒。**快感满值为 1（100%），0.1 表示基础每秒增加 10%**。继续使用原版动作速度、心跳和强化倍率，因此不保证最终每秒恰好增加该数值。原版仍处理道具贡献、自然回落和高潮阈值；0 只关闭本动作贡献，不阻止原版道具效果。 |
| `dokidokiAdd` | 预设 AddDokidoki100 ÷ 100；None 为 0 | 本动作的紧张度贡献，范围 0～1，仍受原版等级倍率影响。不是 BPM，也不是每秒累加量。原版每帧重算后叠加一次、限制在 0～1，再平滑心率、呼吸等；自宅保留原版心率规则。 |
| `moisturePerSecond` | 0 | 每秒排入膀胱待吸收队列的量，采用 0～1 的归一化单位。实际吸收速度由原版限制，当前主数据约 0.01/秒；自动补充技能会按原版规则覆盖队列。停止动作后，已排入的部分仍继续吸收。不是衣物湿度。 |
| `staminaPerSecond` | 0 | 每秒消耗的原生体力单位，不是百分比。使用原版消耗方法，保留恢复冷却和耗尽闪烁；耗尽时停止自定义动作。 |
| `strange` | 预设 Strange；None 为 0 | 原版暴露计算之后的动作可疑度基础值，之后继续乘原版光照、察觉度和视线系数。不会直接增加全部 NPC 的可疑条。 |
| `strangenessScale` | 预设 StrangenessScale；None 为 1 | 对原版计算出的方向性暴露可疑度乘此倍率，再加 strange。0 可关闭该部分视觉暴露贡献，不会关闭原版听觉等独立渠道。 |
| `discomfort` | 预设 Discomfort；None 为 0 | 动作提供的不适上限基础值，与原版服装、方向和状态的值取较大者，再沿用原版视线规则；不按帧持续加到缓存。 |
| `canStartPee` | false | 有膀胱存量时允许动作调用原版排尿流程，沿用计时、粒子、排出速度和结束处理。不是强制填满膀胱；false 也不会阻止原版满值后的自然排尿。 |

属性未填写且未使用 nativeKind 预设时，各项额外数值默认为 0，可疑度倍率为 1，排尿和姿势任务开关为 false。按需填写字段即可，displayName 可省略。

数值填写有限的非负数字，dokidokiAdd 范围为 0～1。属性可写在根级或 stats 对象中；数值字段中的字符串、null，以及 stats 内未知或重复的字段会被校验拒绝。

快感达到原版高潮条件时，由原版执行结束处理、统计和任务计数。支持的站姿或普通蹲姿 Unity 动作可用 `variants.ikuClipAsset` 播放专属片段，结束后从暂停点继续。坐姿动作停止并交还原版。排尿遵循游戏的禁止排尿与液体显示设置，已启动的排尿在动作停止后继续由原版计时结束，膀胱值按正常流程变化。

属性贡献从动作实际开始后生效，暂停时暂停，停止、切换或读档后结束。加载等待和预览阶段沿用原版属性计算。每次开始记录一条 ACTION_STATS，列出实际数值、排尿与姿势任务开关。

CatPose 增加基础快感 0.1/秒，并计入姿势任务：

```json
{
  "poseMission": true,
  "stats": { "ecstasyPerSecond": 0.1 }
}
```

V-sign 在膀胱有存量时排尿，并计入姿势任务：

```json
{
  "poseMission": true,
  "stats": { "canStartPee": true }
}
```

如果已安装的 CatPose 和 V-sign 带有 `catpose.action.json` 和 `v-sign.action.json`，修改时把属性合并到现有配置，保留 CatPose 的 IKU 等其他设置。


### 参数在不同播放方式中的作用

| 参数类别 | 转盘独立播放 | 原动作替换 |
| --- | --- | --- |
| bundle、clipAsset | 指定播放资源 | 提供候选，按实际 clip 名匹配原版槽位。 |
| id、displayName、description | 标识和显示名称 | id 保存所选来源，原动作仍显示游戏本地化名称。 |
| `stateSpeed`、`useMotionSpeedScale` | 按顶层配置调整动作进度。 | 播放速度由原版状态机控制。 |
| 音乐、延迟、音量、loop | 使用本 JSON 配置 | 不另播 JSON 音乐；循环由原版状态机决定。 |
| 范围、位移、表情、条件、面部镜头 | 控制独立采样与播放 | 使用原版动作流程，不以 JSON 接管规则覆盖原版。 |
| JSON 事件、useClipEvents | 由插件事件调度器处理 | 不执行 JSON 事件；片段内置事件由原生 Animator 与接收器处理。 |
| 原版属性字段、nativeKind、poseMission（或 stats） | 增加独立动作的属性贡献、排尿及姿势任务资格 | 沿用原动作，不重复应用这些配置。 |
| showInRing | 控制新增动作入口 | 不改变替换候选在管理页中的可用性。 |

### 插件配置默认值

目录由 `BepInEx/config/local.sfm.moreactions.cfg` 的 `[Actions] Directory` 指定，路径相对于更多动作 DLL 所在目录。更改搜索根目录后请重启游戏。修改动作资源或 JSON 后，点击 **重新加载动作**。

全局配置保存在 BepInEx/config/local.sfm.moreactions.cfg，动作 JSON 只保存逐动作选项。常用全局选项也可在设置页修改。

| 配置项 | 默认值 | 含义 |
| --- | --- | --- |
| [Actions] Directory | Actions | 动作根目录，相对于更多动作 DLL。 |
| [Audio] Volume | 1 | 全部独立动作音乐的音量倍率。 |
| [Face] KeepGameExpressions | true | 表情叠加总开关，不能覆盖动作 keepGameExpressions=false。 |
| [Camera] FollowFaceCamera | true | 面部镜头跟随总开关，显示仍由原版设置控制。 |
| [Replacements] Enabled | false | 是否应用已选替换；关闭保留选择。 |
| [Replacements] Selections | {} | 原片段到资源 ID 的记录，由管理页维护。 |
| [Shortcuts] LastActions | 空字符串 | 八个转盘槽位记录，由界面维护，一般不用手改。 |

### 常见问题

- **动作未出现：** 检查目录、JSON、资源名或 ID 冲突，修改后点击 **重新加载动作**。替换资源只出现在管理页。
- **替换未立即生效：** 关闭菜单、退出当前动作并站起，等待原版站立待机。
- **循环配置加载失败：** 检查是否仍设置音频。音量为 0 的音频也不允许循环。
- **两手不合拢或脚部不贴地：** 骨架比例可能不同，不保证精确接触自动适配。
- **属性没有变化：** 修改 JSON 后点击 **重新加载动作**，核对配置对应的 Bundle、字段名和 `ACTION_STATS` 中的实际值。原动作替换的数值由原版流程计算。
- **不能排尿或任务没有进度：** 排尿需要膀胱有存量且未禁用排尿；姿势任务需要开启 poseMission，并满足原版暴露和任务区域条件。
- **提前停止：** 快感达到原版高潮条件或体力耗尽时会停止自定义动作；另外，商场某些位置播放部分动作可能提前退出，属于已知问题。

反馈请附 BepInEx/LogOutput.log、动作名和时间点。保护性取消会记录一条 ACTION_CANCEL_DIAGNOSTIC，不逐帧打印。

### 已知问题

- 自定义动作和外部会话写回姿势后，More Actions 会更新原版呼气挂点，再派发该帧的粒子事件。骨骼挂点沿用原版的局部偏移和朝向。只有在此之后继续写回骨骼的 IK 才需要额外校准发射位置和方向。

以下两项为低优先级记录，具体触发场景尚待实机复现。

- 动作末帧触发发射并立即结束时，挂点会在会话清理时恢复。如果 Unity 到下一帧才生成粒子，最后一批粒子的位置和方向可能偏离动作的最终姿势。
- 外部会话中，如果原版事件入队后，当帧没有通过镜头回调上报最终姿势，或会话在派发前退出，待处理的调用可能丢失。若丢失的是一次排尿请求，原版的排尿状态、计时和音效也可能没有启动。

### 升级兼容

- 从 Seleka2 前缀版本升级时，先备份旧配置和动作文件，将需要保留的内容迁移到对应的 SFM 目录或配置文件，再把旧 DLL 移出插件目录后启动游戏。
- 从使用 `BepInEx/plugins/AnimReplacer/` 的试用版升级时，将资源包移至 `Actions/` 并重新选择替换资源和转盘快捷槽。`[LegacyAnimations] Directory` 不生效。
- 替换来源需在本插件中选择，原 AnimReplacer 的勾选记录不会自动导入。同一原动画应由一个插件负责替换。

### 开源参考

动画包导入参考 [Secret Flasher Manaka Anim Replacer](https://f95zone.to/threads/secret-flasher-manaka-anim-replacer.299100/)，动画替换与独立姿势播放也参考了作者提供的源码。作者与许可原文见 [THIRD_PARTY_NOTICES](../THIRD_PARTY_NOTICES.md)。
