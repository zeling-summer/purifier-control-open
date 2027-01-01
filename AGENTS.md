# 净控项目约定

本文件补充全局工作约定，适用于独立开源仓库 `purifier-control-open`。

- 本项目由作者此前自用的旧版净控 v2.2.3 整理而来，必须保持独立：不得修改作者本机私有版净控的目录、进程、配置、日志、快捷方式、自启项或卸载脚本，也不得读取或复制其 `config.json` 中的设备 token。
- 运行时用户数据统一放在 `%LOCALAPPDATA%\PurifierControlOpen\`：`config.json` 与 `logs\`。配置与日志不得写入源码仓库。
- 规格、工单与验证记录保存在 `.scratch/<feature>/`；当前为 `.scratch/open-source-release/`。工单规则见 `docs/agents/issue-tracker.md`，领域约定见 `docs/agents/domain.md`，术语见 `GLOSSARY.md`。
- 构建：`powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`
- 测试：`powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1`
- `.cs` / `.ps1` 文件使用 UTF-8 带 BOM；`.gitignore` 必须排除配置、日志、回退备份、构建产物和本地 `.scratch/`。
- 不新增第三方依赖、后台线程或轮询定时器；界面只在主 STA 线程绘制。
- 仅保留 `.NET Framework 4.8` 与 Windows 单文件 exe 基线，不升级框架或做跨平台改造。
- 不自动提交或推送；需要让 Git 状态发生变化前，先确认用户授权。