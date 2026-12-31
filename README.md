# 净控开源版

[English README](README.en.md)

净控开源版是一个面向 Windows 的本地净化器控制工具。它基于原程序“净控”v2.2.3 的代码整理而来，使用独立的名称、运行身份和用户数据目录，可以和原程序同时运行。

> 本项目不是小米或米家的官方项目，与小米集团没有隶属、合作或背书关系。“小米”“米家”等名称仅用于说明兼容对象。

## 界面预览

![主窗口](docs/images/main-window.png)

![连接向导](docs/images/connection-wizard.png)

![连接设置](docs/images/settings-connection.png)

![高级设置](docs/images/settings-advanced.png)

截图使用 `192.0.2.x` 文档保留地址和测试数据，不包含真实设备、令牌或个人路径。

## 当前能力

- 首次启动连接向导：自动发现局域网候选设备，或手动填写 IPv4 地址。
- 用户只需录入一次兼容设备的 32 个十六进制字符令牌；实际读取设备状态成功后才保存。
- 连接信息用 Windows 当前用户范围的 DPAPI 加密保存到 `credentials.dat`；不写入 `config.json`、日志或快捷方式。
- 设备更换 IP 后，根据已保存的设备标识重新匹配，不自动连接其他设备。
- 保留原程序的常用控制、温控策略、游戏规则、游戏锁、关机断电、风扇桥接、托盘动态图标和紧凑窗口。选择“风扇桥接”策略时，会通过本机回环地址 `127.0.0.1:13688` 连接 GCUBridge，读取风扇数据并发送 `system_on`/`system_off` 生命周期消息。
- 设置页提供连接管理，以及温控策略、阈值、关机行为、重连间隔和日志保留天数等高级选项。
- 提供用户级安装、覆盖更新和默认保留数据的卸载脚本。
- 不发送遥测、不访问项目自建服务器、不收集小米账号或密码。

## 首版限制

- 仅支持 Windows 10/11 和 .NET Framework 4.8。
- 每次只管理一台兼容净化器。
- 当前**没有已公布的实机验证型号**，详见[已测试设备](docs/supported-devices.md)。
- 连接需要用户自行提供设备的 32 个十六进制令牌；如果已有令牌可直接录入。没有令牌时可查看[获取设备令牌](docs/getting-token.md)，其中列出的第三方工具属于非官方、未集成、可能失效的外部选择。本项目不会要求小米账号密码，也不会从账号自动提取令牌、读取账号设备列表或把设备从米家 App 转移出去。
- 自动发现只覆盖同一局域网内响应 UDP 54321 的设备；跨网段、AP 隔离、访客网络或防火墙可能阻止发现，此时使用手动地址。
- `v1.0.0` 不包含小米官方 OAuth、账号云端设备列表或云端控制。小米公开文档目前将控制权限限定于具备企业开发者身份并已接入自有硬件产品的应用，且授权码流程要求在服务端保存客户端密钥；本项目不借用第三方 client ID，也不嵌入密钥来伪装成官方桌面应用。未来如获得明确的书面资格和桌面端方案，会另立规格再评审。

## 系统要求

- Windows 10 或 Windows 11
- .NET Framework 4.8
- 与兼容净化器位于同一可互通的 IPv4 局域网
- Windows 防火墙允许程序使用 UDP 54321 进行设备发现和本地控制

## 下载与安装

从 [GitHub Releases](https://github.com/zeling-summer/purifier-control-open/releases) 下载 ZIP 并解压。

可以直接运行 `净控开源版.exe`，也可以安装到当前用户目录：

1. 双击 `install.cmd`，按提示选择是否创建桌面快捷方式和开机自启。
2. 或者在 PowerShell 中执行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. 无人值守安装可以使用：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -NoPrompt -DesktopShortcut -Autostart
   ```

安装位置为 `%LOCALAPPDATA%\Programs\PurifierControlOpen\`，不需要管理员权限。默认创建开始菜单快捷方式；桌面快捷方式和开机自启需要显式选择。更新安装会替换程序文件并保留 `%LOCALAPPDATA%\PurifierControlOpen\` 中的用户数据。

## 首次连接

1. 启动程序，连接向导会通过 UDP 54321 查找同一局域网内的候选设备。
2. 选择设备，或展开地址输入框手动填写 IPv4 地址。
3. 输入兼容设备的 32 个十六进制令牌。它不是小米账号密码；没有令牌时见[获取设备令牌](docs/getting-token.md)。
4. 点击“测试并连接”。只有实际读取到设备状态后，程序才使用 DPAPI 保存连接。
5. 后续启动会自动加载加密连接；凭据无法读取时会重新打开向导。

完整步骤和截图见[快速开始](docs/quick-start.md)。

## 用户数据与隐私

用户数据只保存在 `%LOCALAPPDATA%\PurifierControlOpen\`：

- `config.json`：不包含设备地址、设备标识和令牌的设置。
- `credentials.dat`：当前绑定设备的连接记录，使用当前 Windows 用户的 DPAPI 加密。
- `logs\`：经过脱敏的日志；写入前会移除令牌、设备标识、序列号、地址和个人目录。

当 LocalApplicationData 为空或当前用户目录不可写时，程序会直接报错，不会回退到程序目录。程序不发送遥测，也不提供在线账号登录或二维码授权界面。详见[隐私说明](docs/privacy.md)。

## 高级设置

点击紧凑主窗中的“设置”或托盘菜单中的“设置”：

- **连接页**：测试当前连接、连接或更换设备、解除本机绑定。解除绑定不改变米家 App 中的设备，也不影响原程序。
- **高级设置页**：选择温控策略，调整当前策略的升高/回落阈值、Windows 关机时关闭净化器、断线重连间隔和日志保留天数。

温控策略变更和日志保留天数需要重启程序后生效；其余已保存选项会通过现有配置重载机制应用。

## 构建与测试

需要 Windows 自带的 .NET Framework 4.8 `csc.exe`，不需要安装 SDK 或第三方包。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

测试包含离线 miIO 协议测试、控制器与界面规则测试、DPAPI 凭据测试、UDP 发现报文测试、设置与连接管理测试、图标检查、安装/更新/卸载沙箱测试。真实设备兼容性需要另行验证，不能用离线测试替代。

## 仓库结构

- `src\`：C# WinForms 源码
- `tests\`：PowerShell/C# 测试入口和沙箱测试
- `icons\`、`assets\`：图标及生成脚本
- `install.ps1`、`install.cmd`、`uninstall.ps1`、`uninstall.cmd`：用户级安装与卸载
- `config.example.json`：不含连接信息的配置示例
- `docs\`：快速开始、排障、隐私和支持范围

## 参与贡献

阅读 [CONTRIBUTING.md](CONTRIBUTING.md)。提交问题前请先移除令牌、设备地址、设备标识、序列号、个人路径和未脱敏截图。安全问题请按 [SECURITY.md](SECURITY.md) 私下报告。

## 许可证

MIT License，版权行为 `Copyright (c) 2026 zeling-summer`。许可证全文见 [LICENSE](LICENSE)。
