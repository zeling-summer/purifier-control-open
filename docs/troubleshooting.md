# 故障排查 / Troubleshooting

## 中文

### 自动发现找不到设备

- 确认电脑和净化器在同一局域网，且路由器没有开启 AP 隔离或访客网络隔离。
- 允许 Windows 防火墙放行程序的 UDP 54321。
- 在连接向导中直接填写 IPv4 地址；自动发现失败不影响使用手动地址。
- 跨网段、VLAN、企业网络或防火墙策略可能阻止广播发现。

### 提示令牌格式错误

设备令牌应为 32 个十六进制字符（`0-9`、`a-f`、`A-F`），不是小米账号密码，也不是手机验证码。若你不确定令牌，请看[获取设备令牌](getting-token.md)；其中第三方工具只是非官方、未集成且可能失效的外部说明，本项目不会索取或自动提取小米账号令牌。

### 提示无法连接或无法读取状态

- 检查地址是否正确、设备是否开机并在同一网络。
- 令牌被设备拒绝、设备固件不兼容、脚本策略或网络隔离都会表现为连接失败或超时。
- 程序只有在实际读取到设备状态后才保存连接；失败不会覆盖原有有效连接。

### 设置没有立即生效

- 温控策略变更和日志保留天数需要重启程序。
- 阈值、关机行为和重连间隔在点击“保存”后写入设置并重载。
- 配置保存失败时，对话框会提示检查 `%LOCALAPPDATA%\PurifierControlOpen\` 的写入权限。

### 凭据失效或换了 Windows 用户

`credentials.dat` 使用当前 Windows 用户的 DPAPI 加密，换用户或换电脑后无法解密是预期行为。重新打开连接向导录入令牌即可，不需要原程序。

### 解除绑定

设置 → 连接 → 解除绑定会删除本机保存的连接数据，但不会移除米家 App 中的设备。原程序不受影响。若要彻底删除包括设置和日志在内的数据，请先卸载，再按需要显式使用 `uninstall.ps1 -RemoveUserData`；无人值守时还要加 `-ConfirmRemoveUserData`。

### 安装、更新或卸载

- 默认安装到 `%LOCALAPPDATA%\Programs\PurifierControlOpen\`，不需要管理员权限。
- 更新会保留 `%LOCALAPPDATA%\PurifierControlOpen\`。
- 卸载默认保留用户数据；`-RemoveUserData` 需要明确确认后才会删除，`-NoPrompt` 模式还要求同时提供 `-ConfirmRemoveUserData`。
- 若失败信息提到路径校验，说明传入的目录并非预期的 `PurifierControlOpen` 目录；程序不会对这种路径执行递归删除。

### 反馈问题时

请附程序版本、Windows 版本、复现步骤和脱敏日志。**不要附**令牌、`config.json`、`credentials.dat`、设备 ID、序列号、原始 IP 或未脱敏截图。

---

## English

### Discovery finds no device

- Confirm the PC and purifier are on the same LAN without AP isolation or guest-network isolation.
- Allow the application through Windows Firewall for UDP 54321.
- Enter the IPv4 address manually in the wizard; discovery failure does not block manual entry.
- VLANs, routed networks, guest Wi-Fi, and firewall policies can block broadcast discovery.

### Token format error

The device token must be 32 hexadecimal characters (`0-9`, `a-f`, `A-F`). It is not a Xiaomi password or a phone verification code. If you do not know the token, see [Getting the device token](getting-token.md). Third-party tools there are unofficial, not integrated, and may stop working; this project does not request or extract Xiaomi account tokens.

### Connection or state read fails

- Check the address, device power, and local network.
- A rejected token, incompatible firmware, network isolation, or policy restrictions can appear as a failed connection or timeout.
- The application saves only after an actual device state read. A failed attempt does not overwrite a valid existing connection.

### A setting did not apply immediately

- A temperature-strategy change and log-retention changes require an application restart.
- Thresholds, shutdown behavior, and reconnect interval are written and reloaded after selecting Save.
- If saving fails, the dialog asks you to check write access to `%LOCALAPPDATA%\PurifierControlOpen\`.

### Credentials stopped working or I changed Windows users

`credentials.dat` is encrypted with DPAPI for the current Windows user. It is expected to be unreadable under a different user or on another computer. Re-enter the token in the connection wizard; the original application is not needed.

### Unbinding

Settings → Connection → Unbind removes local connection data but does not remove the device from Mi Home. The original application is unchanged. To remove settings and logs as well, uninstall and explicitly use `uninstall.ps1 -RemoveUserData`; unattended use also requires `-ConfirmRemoveUserData`.

### Install, update, and uninstall

- The default location is `%LOCALAPPDATA%\Programs\PurifierControlOpen\`, with no administrator rights.
- Updates preserve `%LOCALAPPDATA%\PurifierControlOpen\`.
- Uninstall keeps user data by default; `-RemoveUserData` requires explicit confirmation, and `-NoPrompt` also requires `-ConfirmRemoveUserData`.
- If an error mentions path validation, the supplied directory was not the expected `PurifierControlOpen` directory. Recursive deletion is refused for such paths.

### Reporting an issue

Include the application version, Windows version, reproduction steps, and sanitized logs. **Do not include** tokens, `config.json`, `credentials.dat`, device IDs, serial numbers, raw IP addresses, or unredacted screenshots.
