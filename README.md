<p align="center">
  <img src="lumizoom-logo-horizontal.svg" alt="LumiZoom" width="520">
</p>

# LumiZoom

[Polski](README.pl.md) · **English**

LumiZoom is a free, open-source screen magnifier for Windows. Use one shortcut to zoom in, read small text under the pointer and return to the whole desktop. It is designed for people with low vision and older computer users.

**[Download LumiZoom RC6.2 for Windows x64](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/LumiZoom-RC6.2-Setup-x64.exe)** · [Release notes](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.2) · [SHA-256 checksum](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/SHA256SUMS.txt)

Pre-release **1.0.0.18** supports Windows 10 version 1809 or later and Windows 11. Setup includes .NET and installs for the current user without administrator access, UIAccess or certificate installation.

Before updating, right-click the LumiZoom tray icon and choose **Close**. Install RC6.2 over RC6 to keep your saved RC6 shortcuts and profiles.

## What's new in RC6.2

On one monitor, move from the bottom edge to the clock and the date stays in view. Panning starts when the pointer reaches the middle of the magnified view. Each axis moves independently.

In this mode LumiZoom draws a fixed arrow at the click point. Multiple monitors and systems where the arrow is unavailable keep the RC6.1 tracking behaviour. The video below shows the earlier RC6 release.

## See LumiZoom RC6 in action

https://github.com/user-attachments/assets/5c4e4523-5c1e-471f-ba87-10e46dfc2ab6

**25 seconds · [Polski](README.pl.md#lumizoom-rc6-w-działaniu) · [RC6.2 release](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.2)**

The desktop zooms to 200% and follows the pointer across a folder of photos. Pressing the same shortcut again brings the whole desktop back into view. The video also shows how to highlight the pointer and switch between light and dark themes.

The video uses a custom **Ctrl + F8** shortcut. RC6 starts with **Ctrl + Alt + Shift + 9**. You can change it in **Controls**.

## Start with Windows

1. Open LumiZoom from the Start menu. If it is already running, right-click its tray icon and choose **Settings…**.
2. Go to **Controls**, turn on **Start with Windows** and select **Save**.
3. At the next sign-in, look for the tray icon. The desktop stays at its normal scale until you press the shortcut.

Startup is off by default. To turn it off again, switch it back and select **Save**. **Cancel** keeps the previous setting. If Windows blocks startup, check **Settings → Apps → Startup**.

![RC6.2 Controls with the Start with Windows switch off](docs/rc6/controls-en.png)

## Everyday controls

- Zoom starts at 200%. Press **Ctrl + Alt + Shift + 9** to toggle it or **Esc** to return immediately to the full desktop.
- Assign the mouse wheel or mouse buttons to adjust magnification. Choose saved profiles from the tray menu.
- Choose a pointer highlight colour and opacity, a theme and a text size. The interface supports eight languages.

RC6.2 is designed for mouse and keyboard input. Zoom enlarges the image while physical click targets keep their original size. Touch and pen input are unsupported.

## Download and code signing

The installer is unsigned. Windows may show a SmartScreen warning. Keep Windows security protections enabled. Download from [GitHub Releases](https://github.com/lumizoom-project/LumiZoom/releases). In PowerShell, run `Get-FileHash .\LumiZoom-RC6.2-Setup-x64.exe -Algorithm SHA256` and compare the result with [SHA256SUMS.txt](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.6.2/SHA256SUMS.txt).

[Changelog](CHANGELOG.md) · [Previous RC6.1 release](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6.1) · [Report an issue](https://github.com/lumizoom-project/LumiZoom/issues)

## Building RC6.2

1. Check out [the v1.0.0-rc.6.2 source](https://github.com/lumizoom-project/LumiZoom/tree/v1.0.0-rc.6.2). Use .NET SDK 10.0.405, PowerShell 7 and Inno Setup 7.1.1 x64.
2. Run `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true -o app-publish`.
3. Use `packaging/rc6-setup/Build-Setup.ps1` as shown in the [GitHub Actions workflow](https://github.com/lumizoom-project/LumiZoom/blob/v1.0.0-rc.6.2/.github/workflows/rc6-setup-test.yml). The root `LumiZoom.iss` belongs to an older release.

## Privacy

LumiZoom has no telemetry, analytics, advertisements or online account requirement. See [Privacy](PRIVACY.md).

## Author and contact

**Łukasz Kuczek** · [lumizoom.project@gmail.com](mailto:lumizoom.project@gmail.com)

## License

LumiZoom is released under the [MIT License](LICENSE).
