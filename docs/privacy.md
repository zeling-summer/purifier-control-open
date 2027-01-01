# 隐私说明

## 程序处理的数据

- `%LOCALAPPDATA%\PurifierControlOpen\config.json`：与设备无关的控制、生命周期和日志设置。
- `%LOCALAPPDATA%\PurifierControlOpen\credentials.dat`：仅当用户勾选“在本机记住此连接”并测试成功时创建或更新，保存当前绑定设备的地址、设备标识、可获得的型号标识和令牌，整条记录使用 Windows DPAPI 的当前用户范围加密。取消勾选时只在本次进程内存中保留连接，不写新凭据，也不覆盖已有 `credentials.dat`。
- `%LOCALAPPDATA%\PurifierControlOpen\logs\`：用于排查问题的脱敏日志。

程序不收集小米账号、密码、手机号、姓名、位置或联系人，也不保存 OAuth 访问令牌或刷新令牌。程序没有遥测、崩溃上报、使用统计或自动更新服务器。

## 网络访问

控制与发现只面向用户输入的或局域网发现的净化器地址和 UDP 54321。

- 检查更新：启动约 15 秒后（可在 `config.json` 中把 `update.autoCheck` 设为 `false` 关闭）以及手动点「检查更新」时，会向 GitHub 的发布页 `github.com/zeling-summer/purifier-control-open/releases/latest` 发一次 HTTPS 请求（只看 302 跳转到的版本号，不下载页面），只带程序名与版本号作为 User-Agent，不包含设备、账号或使用数据。
- 下载新版本时由用户自己的浏览器打开 GitHub 发布页；程序本身不下载、不安装更新。

## 日志与截图

日志写入前不会包含完整或部分设备令牌、设备标识、序列号、原始局域网地址或个人目录。会话关机日志只记录事件和结果。公开 issue 或文档中只允许出现测试占位数据或脱敏截图；真实 `config.json`、`credentials.dat`、设备地址和令牌不要上传。

## 凭据边界

- 连接记录只对当前 Windows 用户可解密；复制到其他用户或电脑后无法解密是预期结果。
- 取消“在本机记住此连接”后，本次重连和地址重发现也只更新内存，不会把临时连接写回磁盘。
- 解除绑定会删除 `credentials.dat`，不会移除米家 App 中的设备。
- 用户数据目录不可用时程序直接报错退出，不回退到程序目录或明文保存。
- 使用兼容设备的令牌属于用户已有的设备授权信息；本项目不提供从账号提取令牌、账号登录或绕过授权的方法，也不下载、启动或调用第三方取令牌工具。文档链接只作说明，访问外部工具由用户自行决定，并受该工具自己的隐私规则约束。

## 删除数据

卸载默认只移除程序文件和快捷方式，保留 `%LOCALAPPDATA%\PurifierControlOpen\`。若要在卸载时删除用户数据，请明确使用 `uninstall.ps1 -RemoveUserData`，并按提示确认；无人值守时还必须同时传入 `-ConfirmRemoveUserData`。也可以手动删除该目录中的 `config.json`、`credentials.dat` 和 `logs\`。
