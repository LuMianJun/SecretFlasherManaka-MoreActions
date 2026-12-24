# 更多动作

[配置指南](README.zh-CN.md) · [English guide](README.en.md) · [外部 API](API.zh-CN.md)

1. 安装 BepInEx 6 IL2CPP。退出游戏，把压缩包内的 `BepInEx` 合并到 `SecretFlasherManaka.exe` 所在目录。
2. 进入场景并站定，按住数字键 **1–8** 打开转盘。用 **Z / X** 翻页，指向已导入的动作，松开数字键播放。再次选择同一动作可停止。默认情况下，移动也会停止动作。开启 `allowMovement` 的动作可边走边播放。
3. 已安装坐姿动作包时，和原版椅子交互，坐稳后按住 **1** 打开通用轮盘。新增动作排在原版坐姿操作后面。

把 Unity 动画包放到 `BepInEx/plugins/SFMMoreActions/Actions/`，然后点 **设置 → 更多动作 → 重新加载动作**。替换原版片段时，在 **设置 → 更多动作 → 管理动作替换** 选择来源，开启替换总开关。

[动作与替换设置](README.zh-CN.md#快速开始) · [动作事件](../shared/动作事件说明.zh-CN.md)
