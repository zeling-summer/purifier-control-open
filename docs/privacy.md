# 隐私说明 / Privacy

## 中文

### 程序处理的数据

- `%LOCALAPPDATA%\PurifierControlOpen\config.json`：与设备无关的控制、生命周期和日志设置。
- `%LOCALAPPDATA%\PurifierControlOpen\credentials.dat`：当前绑定设备的地址、设备标识、可获得的型号标识和令牌，整条记录使用 Windows DPAPI 的当前用户范围加密。
- `%LOCALAPPDATA%\PurifierControlOpen\logs\`：用于排查问题的脱敏日志。

程序不收集小米账号、密码、手机号、姓名、位置或联系人，也不保存 OAuth 访问令牌或刷新令牌。程序没有遥测、崩溃上报、使用统计或自动更新服务器。

### 网络访问

控制与发现只面向用户输入的或局域网发现的净化器地址和 UDP 54321。若用户主动选择“风扇桥接”温控策略，程序还会连接本机回环地址 `127.0.0.1:13688` 上的 GCUBridge MQTT 服务：订阅 `System/FanInfo` 读取风扇数据，并在连接期间向 `System/Control` 发布 `system_on`/`system_off` 生命周期消息；未选择该策略时不会启动。该通道只走本机回环接口，不连接项目自建服务器或外部云服务。唯一常规的外部动作是用户通过浏览器从 GitHub 下载发布文件。

### 日志与截图

日志写入前不会包含完整或部分设备令牌、设备标识、序列号、原始局域网地址或个人目录。会话关机日志只记录事件和结果。公开 issue 或文档中只允许出现测试占位数据或脱敏截图；真实 `config.json`、`credentials.dat`、设备地址和令牌不要上传。

### 凭据边界

- 连接记录只对当前 Windows 用户可解密；复制到其他用户或电脑后无法解密是预期结果。
- 解除绑定会删除 `credentials.dat`，不会移除米家 App 中的设备。
- 用户数据目录不可用时程序直接报错退出，不回退到程序目录或明文保存。
- 使用兼容设备的令牌属于用户已有的设备授权信息；本项目不提供从账号提取令牌、账号登录或绕过授权的方法，也不下载、启动或调用第三方取令牌工具。文档链接只作说明，访问外部工具由用户自行决定，并受该工具自己的隐私规则约束。

### 删除数据

卸载默认只移除程序文件和快捷方式，保留 `%LOCALAPPDATA%\PurifierControlOpen\`。若要在卸载时删除用户数据，请明确使用 `uninstall.ps1 -RemoveUserData`，并按提示确认；无人值守时还必须同时传入 `-ConfirmRemoveUserData`。也可以手动删除该目录中的 `config.json`、`credentials.dat` 和 `logs\`。

---

## English

### Data handled

- `%LOCALAPPDATA%\PurifierControlOpen\config.json`: device-independent control, lifecycle, and logging settings.
- `%LOCALAPPDATA%\PurifierControlOpen\credentials.dat`: the bound device's address, device identifier, optional model identifier, and token, encrypted as one record with Windows DPAPI for the current user.
- `%LOCALAPPDATA%\PurifierControlOpen\logs\`: sanitized diagnostic logs.

The application does not collect Xiaomi accounts, passwords, phone numbers, names, location, or contacts. It does not store OAuth access or refresh tokens. It has no telemetry, crash reporting, usage analytics, or update server.

### Network use

Discovery and control target only user-entered or LAN-discovered purifier addresses on UDP 54321. If the user explicitly selects the "fan bridge" temperature strategy, the application also connects to the localhost GCUBridge MQTT service at `127.0.0.1:13688`: it subscribes to `System/FanInfo` for fan data and publishes `system_on`/`system_off` lifecycle messages to `System/Control` while connected. This channel is not started for other strategies and uses only the loopback interface; it does not contact any project-operated server or external cloud service. The only routine external action is downloading release files from GitHub in the user's browser.

### Logs and screenshots

Logs never contain complete or partial device tokens, device identifiers, serial numbers, raw LAN addresses, or personal directories. Session-shutdown logs contain only events and results. Public issues and documentation may contain only test placeholders or sanitized screenshots. Do not upload real `config.json`, `credentials.dat`, device addresses, or tokens.

### Credential boundary

- The connection record is decryptable only by the current Windows user. It is expected to be unreadable after copying to another user or PC.
- Unbinding deletes `credentials.dat` without removing the device from Mi Home.
- If the user data directory is unavailable, the application reports an error instead of falling back to the application directory or saving plaintext.
- A compatible device token is authorization data the user already holds. This project does not extract tokens from an account, log in to an account, or bypass authorization, and it does not download, launch, or call third-party token tools. A documentation link is informational only; visiting an external tool is the user's own choice and is governed by that tool's privacy practices.

### Deleting data

By default, uninstall removes application files and shortcuts but preserves `%LOCALAPPDATA%\PurifierControlOpen\`. To delete user data during uninstall, explicitly use `uninstall.ps1 -RemoveUserData` and confirm the prompt; non-interactive use also requires `-ConfirmRemoveUserData`. You can also delete `config.json`, `credentials.dat`, and `logs\` from that directory manually.
