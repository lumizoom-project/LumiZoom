# LumiZoom RC6 · Windows x64

RC6.2 uses stationary edges and centre tracking on one monitor. Multiple monitors and unavailable cursor rendering fall back to the RC6.1 cursor mapping. Both modes run without UIAccess. It is separate from the public RC5 release and both RC6 prototypes. The old Inno Setup project and Prepare-LumiZoom.ps1 belong to RC5. Do not use them to install this test build.

Publish with `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true`. The output is a standalone LumiZoom.exe. The workflow also builds a separate lab MSIX (LumiZoom.RC6.Preview, 1.0.5.0). Only the disposable lab package is signed. Neither artifact is a Store submission.

1. Exit other copies and other magnifiers. On first launch the settings dialog shows the active shortcut. Save or close it to continue in the notification area. Right-click the tray icon for the menu. Closing the dialog does not exit the magnifier.
2. Use Ctrl+Alt+Shift+9 to toggle zoom and Esc to restore 100%. The default scale is 200%. The image follows the mouse. Physical targets keep their original size. First check stationary and moving clicks on a harmless window. Touch and pen input are unsupported. Visual lag and multi-monitor alignment need real hardware testing.
3. Exit from the tray and relaunch. The app starts in the tray. Launching the same build again opens settings in the existing process. Windows startup is off by default. RC6 keeps preferences and profile data separate from RC5 and earlier tests.
4. The per-user startup log contains milestones, exception types, HRESULTs and stack frames. No typed text, screenshots, settings values or upload. For portable runs see `%LOCALAPPDATA%\LumiZoom\RC6`. For MSIX see `%LOCALAPPDATA%\Packages\<package-family>\LocalState\RC6`. A `settings-shown` file records the first visible settings window. A failure before managed Main requires Windows event logs.

Run `./packaging/Test-Anchor.ps1` and `./packaging/Test-StableEdges.ps1` in PowerShell 7 to check offset bounds. Desktop checks are confined to GitHub-hosted Windows runners. They check first and later launches, single instance, settings, scale, pointer offsets, Esc, shutdown and local diagnostics. A hosted Windows Server session is a substitute for testing on a standard Windows 11 account.

## Refreshed settings

Use Ctrl+Tab to switch sections and Shift+Ctrl+Tab to go back. Select 125, 150, 200, 300 or 400 percent with one click. Check custom values, highlighting, shortcuts, profiles and larger fonts. Use packaging/rc6-setup/Build-Setup.ps1 for the per-user preview installer. The lab manifest is for automated testing only.

## Optional start at sign-in

From the repository root on Windows run `dotnet run -c Release --project tests/Autostart/Autostart.csproj`. This checks the actual settings form against a fake backend and tests startup commands in memory. It does not register anything at sign-in.

For integration testing use a disposable account. Test Controls → Start with Windows → Cancel and check that registration remains unchanged. Repeat with Save, sign out, sign in and check for one tray icon with no active magnification. Turn the option off, save and verify the next sign-in. Test uninstall while enabled. The EXE uses the current user's Run value “LumiZoom RC6” only for the matching executable. Windows Startup Apps can separately block launch. The uninstaller removes only its own matching command.

MSIX uses the desktop startup task LumiZoomStartup with Enabled=false. Keep this extension when adapting the lab manifest for the Store. Verify that disabling it in Windows locks the switch and that no desktop Run entry is written. Settings unrelated to startup should still be usable.
