# Contributing to MicLock

Thanks for helping out. Bug reports, ideas and pull requests are all welcome.
Reports from real calls (Discord, Teams, Zoom, Chrome) and from unplugging and replugging a mic are especially useful,
because neither has been tested yet.

## Build

You need Windows 10 or 11 and the [.NET SDK](https://dotnet.microsoft.com/download) (6 or newer).
The project targets .NET Framework 4.8, which Windows already has, so there is nothing else to install.

```bat
git clone https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows.git
cd lock-microphone-volume-windows
build.bat
```

`build.bat` runs `dotnet build -c Release` and copies the result to `dist\MicLock.exe`.
Every push and pull request is also built by GitHub Actions (`.github/workflows/build.yml`).

To regenerate the icon: `powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1`.
To regenerate the screenshots in `docs/` with your own mics and activity log: `dist\MicLock.exe --screenshot docs`.

## Code style

- C# with WinForms, all UI owner-drawn (`CanvasForm` and the `*Form.cs` / `Toast.cs` files). Keep it that way rather than adding stock controls.
- No NuGet runtime dependencies. The exe should stay a single small file.
- Four-space indentation, `var` where the type is obvious. Match the file you are editing.
- The lock lives in `src/LockEngine.cs`, Core Audio COM interop in `src/CoreAudio.cs`, app logic in `src/AppController.cs`.
- If something works around a Windows quirk, say so in a short comment so nobody removes it later.
- Keep the wording about "which app did it" honest: it's a guess, so it stays labelled as one.
- Keep the app offline and never open an audio stream: no network calls, no telemetry, no recording.

## Testing

There is no automated test suite. Before opening a pull request, please check by hand:

- The window lists your active microphones with their current level.
- With a mic locked, **Test the lock** brings the level back and adds an activity row.
- A change from outside MicLock is undone, for example from Windows Sound settings or with `tools\test-lock.ps1`.
- *Keep unmuted*, *Keep muted* and *Pause all locks* work.
- Settings changes survive a restart.

`tools\test-lock.ps1` changes your real mic level or mute. Lock the mic in MicLock first, or note the level so you can set it back.

In the pull request, say which microphones and which Windows version you tested with.

## Reporting bugs

Open an issue with the [bug report form](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/issues/new?template=bug_report.yml).
Include your Windows version, the MicLock version (at the bottom of Settings), the steps, and what you expected versus what happened.

**Privacy reminder:** paths such as `C:\Users\yourname\AppData\Roaming\MicLock\settings.ini` contain your Windows username,
and issues are public. Replace your username with `USERNAME` in anything you paste (paths, settings, logs, screenshots).
`activity.log` also lists your microphones and the names of apps that were open.

For security problems, don't open a public issue; see [SECURITY.md](SECURITY.md).
