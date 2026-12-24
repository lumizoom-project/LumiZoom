# LumiZoom RC6 · Windows x64

This test branch uses cursor-anchored magnification without UIAccess. It is separate from the public RC5 release and both RC6 prototypes. The old Inno Setup project and Prepare-LumiZoom.ps1 belong to RC5. Do not use them to install this test build.

Publish with `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true`. The output is a standalone LumiZoom.exe. The workflow also builds a separate lab MSIX (LumiZoom.RC6.Preview, 1.0.4.0). Only the disposable lab package is signed. Neither artifact is a Store submission.

1. Exit other copies and other magnifiers. On first launch the settings dialog shows the active shortcut. Save or close it to continue in the notification area. Right-click the tray icon for the menu. Closing the dialog does not exit the magnifier.
2. Use Ctrl+Alt+Shift+9 to toggle zoom and Esc to restore 100%. The default scale is 200%. The image follows the mouse. Physical targets keep their original size. First check stationary and moving clicks on a harmless window. Touch and pen input are unsupported. Visual lag and multi-monitor alignment need real hardware testing.
3. Exit from the tray and relaunch. The app starts in the tray. Launching the same build again opens settings in the existing process. The test does not enable Windows startup. It keeps preferences and profile data separate from RC5 and earlier tests.
4. The per-user startup log contains milestones, exception types, HRESULTs and stack frames. No typed text, screenshots, settings values or upload. For portable runs see `%LOCALAPPDATA%\LumiZoom\RC6`. For MSIX see `%LOCALAPPDATA%\Packages\<package-family>\LocalState\RC6`. A `settings-shown` file records the first visible settings window. A failure before managed Main requires Windows event logs.

Run `./packaging/Test-Anchor.ps1` in PowerShell 7 to check offset bounds. Desktop checks are confined to GitHub-hosted Windows runners. They check first and later launches, single instance, settings, scale, pointer offsets, Esc, shutdown and local diagnostics. A hosted Windows Server session is a substitute for testing on a standard Windows 11 account.

## Refreshed settings

Use Ctrl+Tab to switch sections and Shift+Ctrl+Tab to go back. Select 125, 150, 200, 300 or 400 percent with one click. Check custom values, highlighting, shortcuts, profiles and larger fonts. Use packaging/rc6-setup/Build-Setup.ps1 for the per-user preview installer. The lab manifest is for automated testing only.
