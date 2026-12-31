# 安全策略 / Security Policy

## 中文

### 报告安全问题

请使用 GitHub 仓库 Security 页面的私密漏洞报告功能提交安全问题。如果该功能暂不可用，请只创建一个不含漏洞细节和任何凭据的公开 issue，请求维护者提供私密报告方式。

报告中请包含：受影响版本、Windows 版本、复现步骤、影响和最小脱敏证据。不要在公开 issue、截图或日志中放设备令牌、`config.json`、`credentials.dat`、设备 ID、序列号、原始局域网地址或个人目录。

### 支持范围

- 版本 `1.x` 接受安全报告。
- 关注范围包括：令牌或连接信息泄露、DPAPI 边界绕过、日志未脱敏、安装/卸载脚本越界删除、非预期网络访问、权限提升和本地代码执行。
- 小米账号 OAuth 或第三方应用权限问题不属于首版支持范围；本项目首版不实现该路径，也不会借用第三方 client ID。

### 维护者处理原则

确认报告后会先限制影响范围、补充回归测试，再更新发布。公开说明只会在修复版本发布后进行，并在必要处隐去报告者身份和所有设备/网络信息。

---

## English

### Reporting a vulnerability

Use the private vulnerability-reporting feature on the GitHub repository's Security page. If it is unavailable, open a public issue containing no vulnerability details and no credentials, asking the maintainers for a private reporting channel.

Include the affected version, Windows version, reproduction steps, impact, and minimal sanitized evidence. Never put device tokens, `config.json`, `credentials.dat`, device IDs, serial numbers, raw LAN addresses, or personal directories in public issues, screenshots, or logs.

### Scope

- Version `1.x` is supported for security reports.
- In scope: token or connection-data disclosure, DPAPI boundary bypass, unsanitized logs, installer/uninstaller over-deletion, unexpected network access, privilege escalation, and local code execution.
- Xiaomi account OAuth or third-party application permission issues are outside the v1.0.0 scope. This release does not implement that path and does not borrow another project's client ID.

### Maintainer handling

After confirming a report, maintainers will limit impact, add a regression test, and ship an update. Public details are published only after the fix, with reporter identity and all device/network data omitted where necessary.
