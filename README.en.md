# Purifier Control Open

[中文 README](README.md)

Purifier Control Open is a local Windows utility for controlling compatible Xiaomi air purifiers. It is based on the source of the original "净控" v2.2.3 application, but uses an independent product name, runtime identity, and user data directory so it can run alongside the original application.

> This is not an official Xiaomi or Mi Home project. It has no affiliation with, partnership with, or endorsement from Xiaomi. Xiaomi and Mi Home names are used only to describe the compatibility target.

## Screenshots

![Main window](docs/images/main-window.png)

![Connection wizard](docs/images/connection-wizard.png)

![Connection settings](docs/images/settings-connection.png)

![Advanced settings](docs/images/settings-advanced.png)

The screenshots use documentation-only `192.0.2.x` addresses and test data. They do not contain real devices, tokens, or personal paths.

## Features

- First-run connection wizard with automatic LAN discovery and manual IPv4 entry.
- The user enters a compatible device's 32-character hexadecimal token once. The connection is saved only after a real device state read succeeds.
- Connection data is encrypted for the current Windows user with DPAPI in `credentials.dat`; it is not stored in `config.json`, logs, or shortcuts.
- If a device changes IP address, the application matches the saved device identifier and does not silently switch to another device.
- Keeps the original control features: temperature strategies, game rules and game lock, shutdown power-off, fan bridge, dynamic tray icon, and compact window. Selecting the fan-bridge strategy connects to the localhost GCUBridge at `127.0.0.1:13688`, reads fan data, and publishes `system_on`/`system_off` lifecycle messages.
- Settings provide connection management plus advanced strategy, threshold, shutdown, reconnect, and log-retention options.
- User-level install, in-place update, and an uninstaller that keeps user data by default.
- No telemetry, project-operated server, Xiaomi account login, or password collection.

## Limitations in v1.0.0

- Windows 10/11 and .NET Framework 4.8 only.
- One compatible purifier at a time.
- **No real-device model has been publicly verified yet.** See [Supported devices](docs/supported-devices.md).
- Connection requires the user to provide the device's 32-character hexadecimal token; enter it directly if you already have it. If not, see [Getting the device token](docs/getting-token.md). Any third-party tool listed there is unofficial, not integrated, and may stop working. This project does not ask for a Xiaomi password, extract tokens from an account, read account device lists, or move a device out of Mi Home.
- Automatic discovery only covers devices on the same LAN that answer UDP port 54321. VLANs, AP isolation, guest networks, or firewalls can block discovery; manual address entry remains available.
- `v1.0.0` does not include Xiaomi official OAuth, account cloud device lists, or cloud control. Xiaomi's public documentation currently limits control-app access to enterprise developers with their own connected hardware and requires the OAuth client secret to stay on a server. This project does not borrow another project's client ID or embed a secret to imitate an official desktop client. If Xiaomi later provides written eligibility and a desktop authorization flow, it will require a new specification and review.

## Requirements

- Windows 10 or Windows 11
- .NET Framework 4.8
- A compatible purifier on the same reachable IPv4 LAN
- Windows Firewall must permit UDP 54321 for device discovery and local control

## Download and install

Download and extract the ZIP from [GitHub Releases](https://github.com/zeling-summer/purifier-control-open/releases).

Run `净控开源版.exe` directly, or install for the current user:

1. Double-click `install.cmd` and choose whether to create desktop and autostart shortcuts.
2. Or run PowerShell:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. Unattended install:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -NoPrompt -DesktopShortcut -Autostart
   ```

The program is installed to `%LOCALAPPDATA%\Programs\PurifierControlOpen\` without administrator rights. A Start Menu shortcut is created by default. Desktop and autostart shortcuts are opt-in. Updating replaces application files and preserves user data in `%LOCALAPPDATA%\PurifierControlOpen\`.

## First connection

1. Start the application. The wizard looks for candidate devices on UDP 54321 in the local network.
2. Select a device, or enter an IPv4 address manually.
3. Enter the compatible device's 32-character hexadecimal token. It is not a Xiaomi password; see [Getting the device token](docs/getting-token.md) if you do not have one.
4. Select "Test and connect". The application saves the connection with DPAPI only after it actually reads device state.
5. Later starts load the encrypted connection automatically. If it cannot be read, the wizard opens again.

See [Quick start](docs/quick-start.md) for the full flow and screenshots.

## User data and privacy

User data stays in `%LOCALAPPDATA%\PurifierControlOpen\`:

- `config.json`: settings excluding device address, device identifier, and token.
- `credentials.dat`: the current connection record encrypted with DPAPI for the current Windows user.
- `logs\`: sanitized logs; tokens, device identifiers, serial numbers, addresses, and personal directories are not written.

An empty or unwritable LocalApplicationData directory causes an explicit error instead of falling back to the application directory. There is no telemetry and no account login or QR authorization UI. See [Privacy](docs/privacy.md).

## Advanced settings

Use "Settings" in the compact window or the tray menu:

- **Connection**: test the current connection, connect or replace a device, or remove the local binding. Unbinding does not change the device in Mi Home or affect the original application.
- **Advanced**: choose the temperature strategy, edit the increase/decrease thresholds for the selected strategy, toggle power-off on Windows shutdown, set the reconnect interval, and set the log-retention period.

A strategy change and log-retention change take effect after restart. Other saved options apply through the existing config reload path.

## Build and test

Windows' built-in .NET Framework 4.8 `csc.exe` is sufficient; no SDK or third-party package is required.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

Tests cover the offline miIO protocol, controller and UI rules, DPAPI credentials, UDP discovery packets, settings and connection management, icons, and sandboxed install/update/uninstall. Real-device compatibility must be validated separately; offline tests are not a substitute.

## Repository layout

- `src\`: C# WinForms source
- `tests\`: PowerShell/C# test entry points and sandbox tests
- `icons\`, `assets\`: icons and generation assets
- `install.ps1`, `install.cmd`, `uninstall.ps1`, `uninstall.cmd`: user-level install and removal
- `config.example.json`: example without connection data
- `docs\`: quick start, troubleshooting, privacy, and support scope

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md). Before posting an issue, remove tokens, device addresses, device identifiers, serial numbers, personal paths, and unredacted screenshots. Report security issues privately as described in [SECURITY.md](SECURITY.md).

## License

MIT License, copyright `Copyright (c) 2026 zeling-summer`. See [LICENSE](LICENSE).
