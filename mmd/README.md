# MMD 动作

[配置指南](README.zh-CN.md) · [English guide](README.en.md)

1. 安装 BepInEx 6 IL2CPP。退出游戏，把压缩包内的 `BepInEx` 合并到 `SecretFlasherManaka.exe` 所在目录，保留 `SFMMoreActions` 和 `SFMVmdProbe`。
2. 进入场景并站定，按住数字键 **1–8** 打开转盘，用 **Z / X** 找到已导入的 MMD 动作。指向它并松开数字键即可播放。再次选择同一动作可停止。默认情况下，移动也会停止动作。开启 `allowMovement` 的动作可边走边播放。
3. 自行添加动作时，在 `BepInEx/plugins/SFMVmdProbe/Motions/` 下另建文件夹，主动作命名为 `motion.vmd`，配乐可命名为 `BGM.mp3` 或 `BGM.wav`。修改文件后，在 **设置 → 更多动作 → 重新加载动作** 载入。

如果配布说明要求关闭腿部 IK，在该动作目录的 `action.json` 中设置 `"disableLegIK": true`，再重新加载动作。其他动作保留默认设置即可。

[文件命名与配套功能](README.zh-CN.md#添加动作) · [全部配置](README.zh-CN.md#高级使用)
