# 已测试设备 / Supported Devices

## 中文

### 当前状态

**当前版本没有已公布的实机验证型号。**

本项目从原程序 v2.2.3 的局域网 miIO 实现整理而来，但协议能通信不等于某一具体型号已经完成项目级验证。发布前或更新支持列表时，只有完成真实设备验证的型号才会写在这里。

### 已验证内容

目前只完成了离线协议、控制器、界面、DPAPI 凭据、发现报文和安装生命周期的自动化验证；这些结果不能替代真实净化器验证。

### 如何报告一台已验证设备

如果你愿意帮助验证，请通过 GitHub Issue 提供：

- 设备型号标识（例如 `vendor.device.xxx` 形式的协议标识，不是商品宣传名）
- Windows 版本
- 完成的步骤：自动发现或手动地址、令牌测试、重启后重连、状态读取、基本控制、解除绑定
- 脱敏后的现象或日志

**不要提供**：设备令牌、小米账号、密码、局域网 IP、设备 ID、序列号、`config.json`、`credentials.dat` 或未脱敏截图。维护者会先在本地复核，再决定是否写入支持列表。

---

## English

### Current status

**No real-device model has been publicly verified for this release.**

The project uses the local miIO implementation from the original v2.2.3 application, but protocol compatibility does not mean a particular model has completed project-level verification. Only models verified on real hardware will be listed here before a release or in an update.

### What has been verified

Automated tests cover the offline protocol, controller, UI, DPAPI credentials, discovery packets, and install lifecycle. They do not replace verification on a real purifier.

### Reporting a verified device

If you want to help verify a device, open a GitHub issue with:

- The protocol model identifier (for example a `vendor.device.xxx` identifier, not a marketing name)
- Windows version
- Steps completed: discovery or manual address, token test, reconnect after restart, state read, basic control, and unbind
- Sanitized observations or logs

**Do not include** the device token, Xiaomi account, password, LAN IP, device ID, serial number, `config.json`, `credentials.dat`, or unredacted screenshots. Maintainers will review locally before adding a model to the supported list.
