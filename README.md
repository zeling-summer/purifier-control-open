# 净控

净控是一个面向中文用户的 Windows 本地净化器控制工具，由作者此前自用的旧版净控（v2.2.3）整理而来（该旧版不随本仓库发布）。

## 免责声明

- 本项目是个人开发的非官方开源工具，与小米集团及米家 App 没有隶属、合作、授权或背书关系；“小米”“米家”仅用于说明兼容对象。
- 本项目不登录或保存小米账号，不提供设备令牌；令牌需你自行取得。程序只通过局域网控制你本人拥有或有权使用的兼容设备，使用后果由你自行判断和承担。
- 文档中提到的第三方取令牌工具由第三方独立开发和维护，不是本项目的一部分，也未经过本项目审计；请自行了解其风险与许可证。第三方工具不可用时，仍可使用“手动填写地址 + 令牌”的路径。
- 本项目按 MIT 许可证“现状”提供，不保证设备兼容性、可用性或数据不丢失。

## 界面预览

![主窗口](docs/images/main-window.png)

![连接向导](docs/images/connection-wizard.png)

![连接设置](docs/images/settings-connection.png)

![高级设置](docs/images/settings-advanced.png)

截图使用 `192.0.2.x` 文档保留地址和测试数据，不包含真实设备、令牌或个人路径。

## 当前能力

- 首次启动连接向导：自动发现局域网候选设备，或手动填写 IPv4 地址；向导内提供“如何获取地址和令牌？”分步帮助，完整说明见[连接指南](docs/connection-guide.md)。
- 用户可选择是否在本机记住兼容设备的 32 个十六进制字符令牌；只有实际连接测试成功且勾选“在本机记住此连接”时才保存，取消勾选则仅本次运行有效。
- 记住的连接信息用 Windows 当前用户范围的 DPAPI 加密保存到 `credentials.dat`；不写入 `config.json`、日志或快捷方式。
- 连接测试先以只读方式读取设备信息（可取得时）和状态，不发送开关、模式或档位写入；型号未知时仍可继续并按“未验证”显示。
- 设备更换 IP 后，根据已保存的设备标识重新匹配，不自动连接其他设备。
- 主窗口按连接状态、常用控制、温度和次要读数分层，常用操作带中文标签；手动控制时可一键“恢复自动”。保留温控策略、游戏规则、游戏锁、关机断电、托盘动态图标和高级设置。
- 设置页提供连接管理，以及温控策略、阈值、关机行为、重连间隔和日志保留天数等高级选项。
- 提供用户级安装、覆盖更新和默认保留数据的卸载脚本。
- 启动约 15 秒后自动检查一次新版本（可在 `config.json` 中把 `update.autoCheck` 设为 `false` 关闭），也可在设置窗口点「检查更新」；只提示并打开 GitHub 发布页，不自动下载或安装。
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

可以直接运行 `净控.exe`，也可以安装到当前用户目录：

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

## 更新

程序不会自动下载或安装更新。启动约 15 秒后会自动检查一次新版本（在 `config.json` 中把 `update.autoCheck` 设为 `false` 可关闭）；也可以在设置窗口左下角点「检查更新」手动检查。发现新版本后，打开 GitHub Releases 下载最新 ZIP，解压后运行 `install.cmd` 或 `install.ps1` 覆盖安装即可；`%LOCALAPPDATA%\PurifierControlOpen\` 中的配置、凭据和日志会保留。

## 首次连接

1. 启动程序，连接向导会通过 UDP 54321 查找同一局域网内的候选设备。
2. 选择设备，或展开地址输入框手动填写 IPv4 地址。
3. 输入兼容设备的 32 个十六进制令牌，并选择是否勾选“在本机记住此连接”。令牌不是小米账号密码；不知道地址或令牌时，点向导里的“如何获取地址和令牌？”，或查看[连接指南](docs/connection-guide.md)与[获取设备令牌](docs/getting-token.md)。
4. 点击“测试并连接”。程序先以只读方式读取设备信息并尝试读取状态；成功后才结束向导。只有勾选记住时，此时才用 DPAPI 保存连接；取消勾选则仅本次运行有效。
5. 后续启动会自动加载已保存的加密连接；没有保存或凭据无法读取时会重新打开向导。

完整步骤和截图见[快速开始](docs/quick-start.md)。

## 用户数据与隐私

用户数据只保存在 `%LOCALAPPDATA%\PurifierControlOpen\`：

- `config.json`：不包含设备地址、设备标识和令牌的设置。
- `credentials.dat`：当前绑定设备的连接记录，使用当前 Windows 用户的 DPAPI 加密。
- `logs\`：经过脱敏的日志；写入前会移除令牌、设备标识、序列号、地址和个人目录。

当 LocalApplicationData 为空或当前用户目录不可写时，程序会直接报错，不会回退到程序目录。程序不发送遥测，也不提供在线账号登录或二维码授权界面。检查更新只向 GitHub 的公开发布页发送程序名和版本号（只看跳转到的版本号）。详见[隐私说明](docs/privacy.md)。

## 高级设置

点击主窗口底部的“连接与设置”，或托盘菜单中的“设置”：

- **连接页**：测试当前连接、连接或更换设备、解除本机绑定。解除绑定不改变米家 App 中的设备，也不影响其他程序。
- **高级设置页**：选择温控策略（两态温控 / 智能温控 / 自定义曲线），调整当前策略的升高/回落阈值或自定义曲线，以及 Windows 关机时关闭净化器、断线重连间隔和日志保留天数。
- **自定义曲线**：点“编辑曲线…”打开曲线图（横轴为档位 0–17，纵轴为 CPU 温度 20–100°C），拖动 4 个圆点调整。温度低于最低点用最低点档位，高于最高点用最高点档位；新档位需要稳定约 5 秒才切换。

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
