# LumiZoom RC6 Test 1 · Windows x64

Experimental mouse-only build based on RC5 (53c0d77). The test EXE uses asInvoker with uiAccess disabled. The MSIX has a separate lab identity and declares only runFullTrust. This branch is for experiments. Do not use the inherited RC5 Inno Setup or Prepare-LumiZoom.ps1 on this branch.

## Build and try

1. Publish with `dotnet publish LumiZoom.csproj -c Release -r win-x64 --self-contained true`. The output is a standalone LumiZoom.exe. The packaging workflow also generates a test MSIX using an ephemeral lab certificate confined to the hosted VM.
2. Exit earlier LumiZoom instances and any other full-screen magnifier. Use a standard account and one monitor first. Start the EXE without elevation, or launch the deployed test MSIX from Start. Expect a visible test window at 100%.
3. Enable 200% with the button or Ctrl+Alt+Shift+9. Click A, C, E, B, D slowly, then at normal speed. Compare the letter you intended to click with the last selection. Check edges and return to 100% with Esc. Closing the window exits the app. Minimize to keep working.
4. Try 125%, 150% and 300% and different display scaling. Avoid sensitive actions during testing. The desktop image can lag behind a moving mouse. Pen and touch are unsupported. No input redirection is performed, so the physical target area is unchanged.
5. The test uses separate settings in HKCU\Software\LumiZoom.RC6.CursorTest and does not configure Windows startup. Settings and profiles are saved only on user actions.

## Checks

Run `./packaging/Test-Anchor.ps1` with PowerShell 7 to check offset bounds, monotonicity and rounding. The Windows workflow additionally checks the registered process, UIAccess token, desktop scale and offsets, button clicks, Esc and clean shutdown. Only the disposable GitHub runner runs the desktop automation. It cannot certify Windows 11 behavior, frame latency, or visual alignment as perceived by a person.
