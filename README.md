# SecretFlasherManaka More Actions

简体中文 | [English](README.en.md)

为《Secret Flasher Manaka》提供自定义动作、Unity 动画包导入、MMD 播放和可选的 NPC 围观，适用于 **BepInEx 6 IL2CPP**。

- **加动作、换动画或改效果**，看[配置指南](more-actions/README.zh-CN.md)。
- **让自己写的模组接入更多动作**，看[外部 API 指南](more-actions/API.zh-CN.md)。

## 插件组成

| 插件 | 当前版本 | 用途 |
| --- | --- | --- |
| 更多动作 | 1.10.0 | 转盘播放、Unity 动画包导入、原动作替换及游戏内设置。 |
| MMD | 1.8.0 | 直接播放 VMD，支持独立表情、口型、配乐、镜头和同步歌词。需要更多动作。 |
| NPC 围观 | 1.0.1 | 让符合条件的普通行人走近围观；可独立使用。 |

独立表情和口型文件需要 MMD 1.4.0 或更新版本。

播放 MMD 使用“更多动作 + MMD”，NPC 围观按需安装。添加动作、模型、镜头或音乐时，请遵守素材作者的使用条款。

动作包可用 `allowMovement` 允许移动时播放，用 `HeadAndArms` 保留原版躯干步态。MMD 可在设置中开启走位受阻时继续播放。

## 安装

安装 BepInEx 6 IL2CPP 后退出游戏，把压缩包中的 `BepInEx` 合并到 `SecretFlasherManaka.exe` 所在目录。更新时配套替换更多动作与 MMD，保留自己的动作、配乐和配置。Seleka2 前缀版本的迁移说明见各插件指南。

## 使用说明

- [更多动作](more-actions/README.md)：试播已导入的动作、使用坐姿轮盘、导入 Unity 动画包。
- [MMD](mmd/README.md)：试播已导入的动作、导入 VMD 和配套资源。
- [NPC 围观](npc-spectators/README.md)：手动召集及按动作触发。
- [外部 API](more-actions/API.zh-CN.md) · [动作事件](shared/动作事件说明.zh-CN.md)

## 已知问题与反馈

- 在商场某些位置播放部分动作时，可能提前退出。
- 适配当前游戏角色后，合掌、摸脸、跪姿等精确接触可能存在偏差。
- 部分坐下或手脚触地动作仍会穿过场景地面，脚部也可能出现不自然翻转；当前不提供肢体的场景避障。

反馈请附 `BepInEx/LogOutput.log`、动作名、大致时间点和场景。

## 开源参考与依赖

### MMD 实现参考

| 项目或资料 | 参考范围 |
| --- | --- |
| [UnityVMDPlayer](https://github.com/hobosore/UnityVMDPlayer/blob/2cee8abd56c68ad3e88bcf4086e33185aa5ca4e8/UnityVMDPlayer.cs) | 参考中心、槽骨骼与全亲位移、0.08 单位比例、默认 A-pose、骨骼插值参数布局及 MorphPlayer 表情绑定。当前位移接入游戏现有角色控制器，表情沿用游戏侧叠加与外观保护。 |
| [three.js r160 — MMDLoader](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/loaders/MMDLoader.js) | VMD 动画、插值、坐标及镜头实现参考。 |
| [three.js r160 — MMDAnimationHelper](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/animation/MMDAnimationHelper.js) | MMD 动画求值与镜头行为参考。 |
| [mmdparser（three.js r160 内附版本）](https://github.com/mrdoob/three.js/blob/r160/examples/jsm/libs/mmdparser.module.js) | VMD 文件结构及数据读取参考。 |
| [blender_mmd_tools 单位说明](https://github.com/powroupi/blender_mmd_tools/wiki/1-MMD-unit-in-real-world-units) | 核对 MMD 单位到米的 0.08 换算约定；运行插件不需要 Blender。 |

上述项目提供算法、格式和行为参考。本仓库使用自己的 C# VMD 求解流程，并实现固定角色骨骼预设、参考骨架准备与复用、后台加载、角色碰撞控制器接入、动作取消、转盘与设置联动。

UnityVMDPlayer 的参考版本和 MIT 许可见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。其他项目与玩家添加的素材各自遵循原许可；重新配布动作、镜头、模型或音乐前，请确认对应作者的条款。

### Unity 动画包参考

[AnimReplacer](https://f95zone.to/threads/secret-flasher-manaka-anim-replacer.299100/)：Unity 动画包导入、动画替换与独立姿势播放参考了该项目及作者提供的源码。本插件使用原版转盘和设置页作为入口，原插件的窗口与快捷键系统由原插件提供。作者及 MIT 许可原文见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

### 运行基础

- [BepInEx](https://github.com/BepInEx/BepInEx)：插件加载与配置。
- [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop)：IL2CPP 互操作。
- [HarmonyX](https://github.com/BepInEx/HarmonyX)：游戏方法补丁。
