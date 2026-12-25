<p align="center">
  <img src="lumizoom-logo-horizontal.svg" alt="LumiZoom" width="520">
</p>

# LumiZoom

[Polski](README.pl.md) · **English**

LumiZoom is a free, open-source live screen magnifier for Windows. It is designed primarily for people with low vision and older computer users who need a simple, comfortable way to magnify the whole desktop without a permanent magnifier window.

## See LumiZoom RC6 in action

https://github.com/user-attachments/assets/5c4e4523-5c1e-471f-ba87-10e46dfc2ab6

**25 seconds · [Polski](README.pl.md#lumizoom-rc6-w-działaniu) · [RC6 release](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.6)**

The desktop zooms to 200% and follows the pointer across a folder of photos. Pressing the same shortcut again brings the whole desktop back into view. The video also shows how to highlight the pointer and switch between light and dark themes.

The video uses a custom **Ctrl + F8** shortcut. RC6 starts with **Ctrl + Alt + Shift + 9**. You can change it in **Controls**.

## A screen magnifier made for everyday accessibility

Some screen-zoom tools are built mainly for presentations. During everyday use, Windows menus can sometimes be magnified a second time, making them difficult to read and use. LumiZoom was created for people with low vision who need a comfortable magnifier for working at the computer. It keeps desktop magnification consistent so the Start menu and other Windows menus remain readable.

## Highlights

- smooth full-screen zoom in and zoom out;
- configurable fixed zoom level;
- mouse pointer tracking with optional centre lock;
- configurable tracking speed and animation duration;
- optional coloured cursor highlight with adjustable colour and opacity;
- configurable global keyboard shortcut;
- optional zoom-in and zoom-out shortcuts that combine keyboard modifiers with the mouse wheel or mouse buttons while magnification is active;
- named zoom profiles, shown at the top of the right-click tray menu;
- light, dark and system themes;
- three interface font sizes;
- multilingual interface;
- tray icon operation and Windows startup enabled by default;
- emergency `Esc` key to leave magnification;
- single-instance protection.

## Screenshots

These screenshots show an earlier English settings layout. RC5 reorganises the settings and adds optional mouse zoom shortcuts.

<p align="center">
  <img src="store-listing/en-US/1366px/01-main.png" alt="Main magnification settings" width="48%">
  <img src="store-listing/en-US/1366px/02-cursor.png" alt="Cursor highlighting settings" width="48%">
</p>
<p align="center">
  <img src="store-listing/en-US/1366px/03-program.png" alt="Startup and program settings" width="48%">
  <img src="store-listing/en-US/1366px/04-appearance.png" alt="Appearance settings" width="48%">
</p>
<p align="center">
  <img src="store-listing/en-US/1366px/05-about.png" alt="About LumiZoom" width="48%">
</p>

## Download

### [LumiZoom 1.0 RC5 for Windows 10/11 (64-bit)](https://github.com/lumizoom-project/LumiZoom/releases/tag/v1.0.0-rc.5)

The recommended installer is self-contained and does not require .NET to be installed separately.

- [Download the RC5 installer (Windows x64)](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.5/LumiZoom-1.0-RC5-x64.exe)
- [All releases and older versions](https://github.com/lumizoom-project/LumiZoom/releases)
- [RC5 SHA-256 checksum](https://github.com/lumizoom-project/LumiZoom/releases/download/v1.0.0-rc.5/SHA256SUMS.txt)
- [Changelog](CHANGELOG.md)

RC5 is a public release candidate. Close LumiZoom before installing. The installer requires administrator approval and has no publicly trusted publisher signature. It asks separately before creating a local certificate and adding its public part to the computer-wide Windows trusted root store for UIAccess. It does not import a certificate from another computer. Keep Windows security protections enabled.

## Code signing policy

Release artifacts are built from the source code and build scripts in this repository. Release tags and checksums are published on GitHub. Until a publicly trusted signing certificate is available, Windows may show a SmartScreen warning for downloaded installers. LumiZoom does not ask users to disable Windows security features. Signing-related questions can be raised in [GitHub Issues](https://github.com/lumizoom-project/LumiZoom/issues).

## System requirements

- Windows 10 or Windows 11, 64-bit;
- administrator permission during installation.

The installer is self-contained and does not require a separate .NET installation.

Windows 7 is not supported by the current application platform and magnification input API.

## Default shortcut

`Ctrl + Alt + Shift + 9`

You can change it in **Settings → Main**.

## Building

1. Check out [the RC5 source](https://github.com/lumizoom-project/LumiZoom/tree/v1.0.0-rc.5) and install the .NET 8 SDK.
2. Run `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true -o app-publish` from the repository root.
3. Compile `LumiZoom.iss` with Inno Setup (7.1.1 was used to build RC5).

## Privacy

LumiZoom has no telemetry, analytics, advertisements or online account requirement. See [Privacy](PRIVACY.md).

## Author and contact

Created by **Łukasz Kuczek**.  
Contact: [lumizoom.project@gmail.com](mailto:lumizoom.project@gmail.com)

## License

LumiZoom is released under the [MIT License](LICENSE).
