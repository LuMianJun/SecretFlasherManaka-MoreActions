# 提交规范

本仓库新增提交的标题统一使用 `type: 中文标题`。类型用小写英文，后接一个半角冒号和一个空格。中文标题用一句话说明改动的目的。

按改动的主要目的选类型。新增功能用 `feat`，修复问题用 `fix`，优化性能用 `perf`，重构用 `refactor`，文档用 `docs`，验证用 `test`，构建或打包用 `build`，日常维护用 `chore`。

## 示例

- `perf: 优先异步加载 WAV 以减轻配乐预载卡顿`
- `fix: 修复切换动作替换时镜头高度累加`

## 文档同步

- 改动玩法、配置字段或默认值时，更新对应的中英文 README。
- 改动外部 API 的调用方式、参数或生效时机时，更新 `more-actions/API.zh-CN.md` 和 `more-actions/API.en.md`。涉及一帧内的执行顺序时，同时更新 `more-actions/PLAYBACK-FLOW.zh-CN.md`。
- 以最近一次公开发布包为准，保留其中的对外接口。尚未发布的接口可以调整，文档要注明其适用版本。

## 玩家分发包

ZIP 顶层只放 `BepInEx/`，在 `BepInEx/plugins/` 下保留 `SFMMoreActions/`、`SFMVmdProbe/`、`SFMNpcSpectators/` 三个目录。每个插件在目录根部提供 `README.md` 作为快速开始，详细说明分别使用各插件的 `Docs/Guide.zh-CN.md` 和 `Docs/Guide.en.md`。共用事件、音效名称及依赖许可放在 `SFMMoreActions/Docs/`，MMD 指南使用相对链接。安装说明及本项目的说明链接应能在这三个目录内离线使用。源码、仓库首页和开发用安装脚本留在分发包外。
