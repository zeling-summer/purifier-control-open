# 参与贡献 / Contributing

## 中文

感谢你愿意改进净控开源版。提交修改前请先阅读本文件和[隐私说明](docs/privacy.md)。

### 适合贡献的内容

- 修复控制逻辑、配置、安装脚本或文档问题。
- 补充可复现的离线测试、协议边界测试和输入校验。
- 在完成真实验证后，按[已测试设备](docs/supported-devices.md)的要求补充型号记录。
- 提升键盘操作、焦点可见性、错误提示和浅色/深色主题对比度。

`v1.0.0` 不接受小米账号登录、借用第三方 client ID、嵌入 OAuth 密钥、账号令牌提取或中转服务器相关改动。此类方向需要先有新的规格和资格确认。

### 开发流程

1. 先提交一个清晰的 issue，说明现象、期望行为和复现步骤；不要粘贴令牌、配置、凭据文件、原始 IP 或未脱敏截图。
2. 在修改中保持最小范围，不顺手重构无关模块。
3. 不添加 NuGet 包、第三方运行库、后台常驻线程或轮询定时器。
4. 修改连接、安全或设置行为时补充自动测试；修改界面时提供浅色和深色截图，使用 `192.0.2.x` 等测试占位地址。
5. 运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
   ```

6. 在拉取请求中写明改动、验证命令和实际结果；未运行的检查标为 `NOT RUN`，不要写成通过。

### 代码约定

- C# WinForms、.NET Framework 4.8、零第三方运行时依赖。
- `.cs` 和 `.ps1` 使用 UTF-8 带 BOM。
- 用户数据只写入 `%LOCALAPPDATA%\PurifierControlOpen\`，连接记录继续使用 DPAPI。
- 可见界面控件和绘制留在主 STA 线程；控制循环、既有隐藏关机监听和一次性网络操作遵守现有线程边界，不得从后台线程访问可见 UI 控件。
- 访问设备状态或凭据失败时保留原有效数据，不静默回退到明文或静默覆盖用户文件。

---

## English

Read this file and the [privacy document](docs/privacy.md) before contributing.

### Good contributions

- Fixes to control logic, configuration, install scripts, or documentation.
- Reproducible offline tests, protocol boundary tests, and input validation.
- Real-device verification records added according to [Supported devices](docs/supported-devices.md).
- Improvements to keyboard operation, visible focus, error messages, and light/dark contrast.

`v1.0.0` does not accept Xiaomi account login, borrowed third-party client IDs, embedded OAuth secrets, account token extraction, or relay-server changes. Those directions need a new specification and confirmed eligibility first.

### Workflow

1. Open a clear issue with the symptom, expected behavior, and reproduction steps. Never include tokens, configuration, credential files, raw IPs, or unredacted screenshots.
2. Keep the change minimal and leave unrelated modules alone.
3. Do not add NuGet packages, third-party runtimes, persistent background threads, or polling timers.
4. Add automated tests for connection, security, or settings behavior. UI changes need light and dark screenshots using placeholder addresses such as `192.0.2.x`.
5. Run:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
   ```

6. State the change, commands, and actual results in the pull request. Mark checks that were not run as `NOT RUN`, not as passing.

### Code conventions

- C# WinForms, .NET Framework 4.8, zero third-party runtime dependencies.
- `.cs` and `.ps1` files use UTF-8 with BOM.
- User data stays in `%LOCALAPPDATA%\PurifierControlOpen\`; connection records keep using DPAPI.
- Visible UI controls and drawing stay on the main STA thread; the control loop, existing hidden shutdown listener, and one-shot network work keep their documented thread boundaries and never touch visible UI controls from background threads.
- Failed device or credential access keeps valid existing data and never silently falls back to plaintext or overwrites user files.
