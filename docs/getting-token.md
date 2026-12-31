# 获取设备令牌 / Getting the Device Token

## 中文

### 先记住三件事

- 设备令牌是 **32 个十六进制字符**，不是小米账号密码、短信验证码或 Wi-Fi 密码。
- `净控开源版` 不登录小米账号，不提供账号密码输入框，也没有二维码登录或自动取令牌功能。程序不会读取原程序的 `config.json`、日志、备份或凭据。
- 如果你已经从自己的设备设置、原程序或可靠记录中得到令牌，可以直接粘贴到连接向导的“设备令牌”框。不要使用网上他人的令牌。

### 没有令牌时：可自行选择的第三方工具

部分开源项目可以登录用户自己的小米账号，并列出账号下设备的令牌。它们不是本项目的依赖，也不会随本项目下载、启动或调用。

一个常见例子是 [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor)：

- 该项目是独立的开源工具，不是小米官方产品，也不受本项目控制或背书。其当前 GitHub 许可证为 MIT，但这不构成安全审计。
- 小米云端接口、登录方式或工具本身都可能变化，因此它可能随时失效。它可能需要访问账号下的全部设备信息，使用前请阅读其 README、许可证和网络安全说明。
- 只从其[官方 GitHub Releases 页面](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest)获取程序，不从仿冒站点、网盘或群聊文件下载。
- 如果不想向第三方工具提供账号密码，可查看该工具 README 是否提供二维码登录；不要向本项目维护者发送账号、密码、短信验证码、二维码登录会话或令牌。
- 在私密环境中操作，不要录屏或共享屏幕。只复制你自己要控制的净化器对应的 32 位令牌，用完后关闭工具。

工具可能给出账号下多个设备的名称、IP 和令牌。不要把它们发到公开 issue、截图或聊天中。

### 把令牌填入净控开源版

1. 在连接向导中输入净化器 IPv4 地址，或选择自动发现的候选地址。
2. 把令牌粘贴到“设备令牌”框并点击“测试并连接”。
3. 只有实际读取设备状态成功后，程序才使用当前 Windows 用户的 DPAPI 加密保存连接记录。
4. 如果连接失败，请先确认令牌是否对应这台设备，再检查地址、网络和防火墙；不要把令牌贴进反馈内容。

其他同类工具也可能存在，但本项目没有逐一审计。项目只提供说明，不保证外部工具的链接、接口或可用性长期有效。

---

## English

### Three things to know

- A device token is **32 hexadecimal characters**. It is not a Xiaomi password, a verification code, or a Wi-Fi password.
- `Purifier Control Open` does not sign in to a Xiaomi account, has no account-password field, and has no QR login or automatic token extraction. It does not read the original application's `config.json`, logs, backups, or credentials.
- If you already have the token from your own device setup, the original application, or a trusted record, paste it directly into the connection wizard's "Device token" field. Never use someone else's token.

### If you do not have the token: an optional third-party tool

Some open-source projects can sign in to the user's own Xiaomi account and list tokens for devices in that account. They are not dependencies of this project and are not downloaded, launched, or called by this application.

One common example is [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor):

- It is an independent open-source tool, not an official Xiaomi product, and is neither controlled nor endorsed by this project. Its current GitHub license is MIT, which is not a security audit.
- Xiaomi cloud endpoints, login methods, or the tool itself may change, so the tool may stop working at any time. It may need access to information for every device in the account. Read its README, license, and network/security notes before using it.
- Obtain it only from its [official GitHub Releases page](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest), not from lookalike sites, file-sharing links, or chat attachments.
- If you do not want to give a third-party tool your account password, check whether its README offers QR login. Never send your account, password, SMS code, QR login session, or device token to this project's maintainers.
- Use it in private, without screen sharing or recording. Copy only the 32-character token for the purifier you intend to control, then close the tool.

The tool may display names, IP addresses, and tokens for several devices. Do not post them in public issues, screenshots, or chat.

### Enter the token in Purifier Control Open

1. Enter the purifier's IPv4 address in the connection wizard, or select a discovered candidate.
2. Paste the token into "Device token" and select "Test and connect".
3. Only after an actual device-state read succeeds does the application save the connection with DPAPI for the current Windows user.
4. If the connection fails, verify that the token belongs to this device, then check the address, network, and firewall. Do not paste the token into feedback.

Other similar tools may exist, but this project has not audited them individually. The project provides instructions only and does not guarantee that external tools, links, APIs, or availability will remain valid.
