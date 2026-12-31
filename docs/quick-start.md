# 快速开始 / Quick Start

## 中文

### 1. 安装或直接运行

从 GitHub Releases 下载 ZIP。可以直接运行 `净控开源版.exe`；也可以运行 `install.cmd` 安装到当前用户目录。安装不需要管理员权限。

### 2. 打开连接向导

首次启动或连接信息不可用时，程序显示连接向导：

![连接向导](images/connection-wizard.png)

程序会向局域网发送 UDP 54321 发现探测，并列出有响应的候选地址。发现不到设备时，直接在“设备地址”中填写 IPv4 地址。

### 3. 选择设备并录入令牌

- 单击列表中的地址，或手动修改“设备地址”。
- 在“设备令牌”中输入 32 个十六进制字符。它不是小米账号密码。
- 如果已有令牌，直接粘贴即可。没有令牌时，请先阅读[获取设备令牌](getting-token.md)：其中说明了可自行选择的第三方工具，以及“非官方、未集成、可能失效”的限制；本项目不登录账号，也不自动提取或绕过授权。
- 令牌输入框会遮蔽内容，程序不会在错误提示、日志或界面中回显完整令牌。

### 4. 测试并连接

点击“测试并连接”。程序会尝试读取一次设备状态；只有连接成功后才保存，错误会在字段下方或状态区说明。

![错误提示示例](images/connection-wizard-error.png)

### 5. 使用与设置

进入主窗口后，常用操作直接可见；点击“设置”打开连接页和高级设置页。

![连接设置](images/settings-connection.png)

![高级设置](images/settings-advanced.png)

- 连接页：测试当前连接、连接或更换设备、解除本机绑定。
- 高级设置：温控策略、升高/回落阈值、Windows 关机时关闭净化器、重连间隔、日志保留天数。
- 策略和日志保留天数的改动重启后生效；连接数据在解除绑定后从本机删除，但米家 App 中的设备不会被移除。

---

## English

### 1. Install or run directly

Download the ZIP from GitHub Releases. Run `净控开源版.exe` directly, or run `install.cmd` for a current-user installation. Administrator rights are not required.

### 2. Open the connection wizard

The wizard appears on first launch or when stored connection data is unavailable:

![Connection wizard](images/connection-wizard.png)

The application sends a UDP 54321 discovery probe on the local network and lists responding addresses. If no device is found, enter an IPv4 address in "Device address" manually.

### 3. Select a device and enter the token

- Click an address in the list or edit "Device address" manually.
- Enter a 32-character hexadecimal token in "Device token". It is not a Xiaomi password.
- Use a token you already have if available. Otherwise see [Getting the device token](getting-token.md) for an optional third-party tool and the "unofficial, not integrated, may stop working" limits. This project does not log in to an account, extract tokens automatically, or bypass authorization.
- The token field is masked. The application never echoes the complete token in UI errors, logs, or status messages.

### 4. Test and connect

Select "Test and connect". The application attempts one real device state read and saves only after success. Validation and connection errors appear under the field or in the status area.

![Validation example](images/connection-wizard-error.png)

### 5. Use the app and settings

The main window keeps common controls visible. Select "Settings" for connection management and advanced options.

![Connection settings](images/settings-connection.png)

![Advanced settings](images/settings-advanced.png)

- Connection: test the current connection, connect or replace a device, or remove the local binding.
- Advanced: temperature strategy, increase/decrease thresholds, power-off on Windows shutdown, reconnect interval, and log retention.
- A strategy change and log-retention change take effect after restart. Unbinding removes local connection data only; it does not remove the device from Mi Home.
