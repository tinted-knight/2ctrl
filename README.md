# 2ctrl

Inspired by [tonatoz/2cmd](https://github.com/tonatoz/2cmd).

This project was developed with the assistance of LLMs, including ChatGPT and Codex.

Windows tray prototype: assign a keyboard layout to each Ctrl key, then tap left or right Ctrl on its own to select that layout. Each key selects a specific installed layout, rather than cycling through languages. This is an independent Windows implementation.

## Download

Download `2ctrl-windows.zip` from [GitHub Releases](https://github.com/tinted-knight/2ctrl/releases), extract it, and run `2ctrl.exe`. You can also download `2ctrl.exe` and `2ctrl.exe.config` separately into the same folder. Requires Windows 10 or later with .NET Framework 4.8.

## Build and run

Windows 10 with .NET Framework 4.8 or later. No NuGet packages or .NET SDK required; the build script uses the .NET Framework compiler shipped with Windows.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
.\bin\2ctrl.exe
```

Right-click the notification-area icon to assign any installed keyboard layout to each Ctrl key, pause, toggle **Run on startup**, or exit. Expand the hidden tray icons if necessary. Install additional layouts through Windows settings, then choose them in the menu. Settings are saved to `%LOCALAPPDATA%\2ctrl\settings.xml`.

On first launch, the app preselects the first installed English layout for left Ctrl and Russian layout for right Ctrl, if available. A key remains unconfigured if its default language is missing. You can change either assignment in the tray menu.

**Run on startup** is off by default. Enabling it registers the current executable for the current user's Windows sign-in, without administrator rights; disabling it removes that registration. Keep the application in a permanent folder. If you move it, enable the option again from the new location. The checkbox reflects this copy's registration in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`2ctrl`); Windows Task Manager can separately disable startup execution.

## Publish a release

The version tag is the release version's source of truth: `v1.2.3` embeds file/assembly version `1.2.3.0` and product version `1.2.3` in the EXE. Prerelease tags such as `v1.2.3-beta.1` retain the suffix in the product version. Each numeric component must be between 0 and 65534. Unsupported tags fail the build before publication. Versions are selected when creating tags, not automatically incremented by CI.

Local builds default to product version `0.0.0-dev`; use `./build.ps1 -Test -Version 1.2.3` to specify a version. Build-generated assembly metadata stays in `bin/` and is not committed. The build verifies that the resulting EXE contains the requested version.

After the release workflow and desired changes are pushed to GitHub, push a version tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

The `Release` GitHub Actions workflow builds the tagged source on Windows, runs the tests and a startup check, then publishes a GitHub release with `2ctrl.exe`, `2ctrl.exe.config`, and `2ctrl-windows.zip`. Tags containing a hyphen (for example `v1.0.0-beta.1`) create prereleases. Use a new version tag for each release. Publication uses the built-in `GITHUB_TOKEN`; no additional secret is needed.

If a release already exists for the tag, the workflow uploads the built files to it, replacing assets with the same names while preserving the release title and notes. To publish an existing tag using the current workflow, open **Actions → Release → Run workflow** on the default branch and enter the tag (for example `v0.4.0`). This uses the current workflow to build the source at that tag; rerunning an old failed job still uses its original workflow.

## Behavior

- Switch on release, only when Ctrl was pressed alone.
- Win+Left / Win+Right switch to the virtual desktop on the left / right, replacing window snapping with Ctrl+Win+Left / Right. Either Win key works. Each press switches once; release the arrow before switching again. Pause disables this remapping too.
- Win+Up opens Task View, like Win+Tab, instead of maximizing the window. Either Win key works; holding Up triggers once per press. Pause restores normal behavior. Combinations with Shift, Alt or Ctrl pass through unchanged.
- **Mouse Task View** in the tray menu assigns Win+Tab to **Button 4 (Back)** or **Button 5 (Forward)**, or disables the assignment (the default). The selected button's normal action is replaced with Task View; the other button stays unchanged. Pause and holding Shift, Ctrl or Alt preserve normal mouse behavior. The selection is saved with the layout settings.
- Win+Shift+Left / Right, Win+Alt+Left / Right and existing Ctrl+Win+Left / Right pass through unchanged.
- Other keys, modifier combinations, mouse buttons and wheel activity cancel the pending tap. Pointer movement does not.
- Ctrl+C/V/Z, Ctrl+click and other shortcuts pass through unchanged. Win+Left / Up / Right and the configured side mouse button are suppressed and replaced with a synthesized desktop shortcut.
- Both Ctrl keys together do not switch. A long solo hold still switches on release.
- Injected keyboard events cancel recognition; this also avoids treating AltGr's synthetic Ctrl as a tap.
- A switch request is discarded if the foreground window changed between the Ctrl press and dispatch.
- A second instance exits without installing duplicate hooks.

## Architecture and limits

`TapDetector.cs` and `DesktopShortcut.cs` contain independently tested state machines. `Program.cs` installs low-level keyboard/mouse hooks, provides the tray UI and requests a concrete HKL via `WM_INPUTLANGCHANGEREQUEST` on the foreground application's focused window. Layout work is queued outside the hook callback. A delayed check reports whether the target thread's layout matches the request; posting a message alone is not considered proof of success. Desktop shortcuts use SendInput while Win is held; injected events bypass remapping and cancel solo-Ctrl recognition.

This is a prototype for ordinary desktop applications using installed Windows keyboard layouts. Compatibility with different layouts and applications needs interactive testing; an application may ignore the request. Elevated applications, UWP/IME input, remote desktops, games and secure desktops are not guaranteed. It does not change layouts on the lock/login screen. No administrator rights are requested. Hooks run on the UI thread; a stalled message loop can cause Windows to remove a low-level hook. Recovery from desktop/session transitions and hook timeouts needs hardening before calling this production-ready.

The tests cover recognition, cancellation, shortcut ordering, repeats, both Ctrl keys, startup state and AltGr/injected input. Real input and layout switching still require interactive Windows checks.

## Manual acceptance checks

1. Assign different installed layouts to left and right Ctrl in the tray menu. In Notepad, tap each Ctrl on its own, type after each tap, and inspect the tray status.
2. Repeat in the browser and the editor used daily, including more than two installed layouts.
3. Check Ctrl+C/V/Z, Ctrl+Shift combinations and Ctrl+click without accidental layout switches.
4. Check both Ctrl keys, wheel activity, long holds, rapid taps and AltGr if available.
5. Check pause/resume, settings persistence after restart and exit (Ctrl should remain normal).
6. Check focus changes, sleep/resume and elevated apps separately; record any incompatibility.
7. Create two virtual desktops. Check Win+Left / Right with either Win key, repeated presses, holding the arrow, and releasing Win before the arrow. Check that no window snapping, Start menu opening or layout switch occurs. Check Win+Shift+Left / Right and Ctrl+Win+Left / Right, and verify that Pause restores normal Win+arrow snapping.
8. Check Win+Up opens Task View with either Win key, including holding Up and releasing Win first. Check that Win+Shift+Up is unchanged and Pause restores Win+Up maximizing the window.
9. Under Mouse Task View, try Disabled, Button 4 and Button 5. Check the selected button opens Task View without browser navigation, the other button keeps its normal action, and Pause restores both. Restart to verify persistence, and check holding Ctrl, Shift or Alt keeps the normal mouse action. Check clicking with Win held does not release that key.

## Icon

The icon artwork was generated with ChatGPT and is in src/app-icon.png. src/app.ico contains 16–256 px variants and is embedded in both the executable and the tray resource. To regenerate it after changing the PNG, run node tools/make-icon.cjs with sharp installed (or pass the path to the sharp package as the first argument). Ordinary builds use the existing ICO and need no Node.js.

## License

Copyright 2026 tinted-knight.

Licensed under the [Apache License, Version 2.0](LICENSE).
