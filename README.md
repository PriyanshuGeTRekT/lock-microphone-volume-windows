<div align="center">

<img src="docs/icon.png" width="96" alt="MicLock icon">

# MicLock

**Lock your microphone volume on Windows so no app can change it.**<br>
A small tray app that holds each mic at the level you choose. When something moves it, MicLock puts it back within milliseconds and logs it.

**[Download](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases/latest/download/MicLock.exe)** · [Video guide](https://youtu.be/GFwVHY64STI) · [FAQ](#faq) · [Report a bug](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/issues/new?template=bug_report.yml)

[![Latest release](https://img.shields.io/github/v/release/PriyanshuGeTRekT/lock-microphone-volume-windows?style=flat-square&color=22D3C5)](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/PriyanshuGeTRekT/lock-microphone-volume-windows/total?style=flat-square&color=22D3C5)](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases)
[![Stars](https://img.shields.io/github/stars/PriyanshuGeTRekT/lock-microphone-volume-windows?style=flat-square&color=22D3C5)](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/stargazers)
[![Build](https://img.shields.io/github/actions/workflow/status/PriyanshuGeTRekT/lock-microphone-volume-windows/build.yml?branch=main&style=flat-square&label=build)](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/github/license/PriyanshuGeTRekT/lock-microphone-volume-windows?style=flat-square&color=22D3C5)](LICENSE)
<br>
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-22D3C5?style=flat-square&logo=windows)
![Size 346 KB](https://img.shields.io/badge/size-346%20KB-22D3C5?style=flat-square)
![No install](https://img.shields.io/badge/no-install-22D3C5?style=flat-square)
![No admin](https://img.shields.io/badge/no-admin-22D3C5?style=flat-square)

<a href="https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases/latest"><img src="docs/banner.png" width="100%" alt="MicLock: lock your microphone volume on Windows so no app can change it"></a>

</div>

## Why

Your mic volume keeps changing by itself: it jumps to 100% in the middle of a call, or it's down at 20% after a meeting and nobody can hear you. The apps people usually complain about are Discord, Microsoft Teams, Zoom and browser calls in Chrome, because automatic gain control can move the Windows mic level. Hunting for that option in every app is tedious, and not every app has one. MicLock works at the Windows level instead: you set the level once, and any change to it is undone.

## What you get

- **A locked mic level.** Pick a microphone, turn on **Lock** and choose a level. If anything changes it, MicLock sets it straight back.
- **Instant reaction.** MicLock listens for Windows' own volume-change notification on each locked mic instead of waiting for a timer. In testing the fix took about 3 ms.
- **A lock per microphone.** Every capture device has its own level and mute rule.
- **Mute lock too.** Optionally *Keep unmuted* or *Keep muted*, with or without locking the level.
- **An activity log.** What the level was changed to, what it was restored to, when, and how fast. Bursts are merged into one row (×20).
- **Honest about "which app".** Windows usually doesn't reveal which app changed the mic, so MicLock says *likely X* only when it has a clue, and *app unknown* otherwise.
- **A test button.** **Test the lock** moves your mic level on purpose so you can watch it come back.
- **Lives in the tray.** Pause or resume all locks, get an optional rate-limited popup, and start with Windows.

## Install

| System | Get it |
|---|---|
| Windows 10 / 11 (64-bit) | **[MicLock.exe](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases/latest/download/MicLock.exe)** (single ~346 KB file, no installer, no admin rights) |
| Build from source | See [Build from source](#build-from-source) |

It needs the .NET Framework 4.8, which Windows 10 and 11 already include.

> **Windows SmartScreen:** MicLock isn't code-signed, so the first time you run it Windows may show
> *"Windows protected your PC"*. Click **More info**, then **Run anyway**. The full source is in this repo, so you can also build it yourself.

## Watch the guide

<a href="https://youtu.be/GFwVHY64STI"><img src="https://img.youtube.com/vi/GFwVHY64STI/maxresdefault.jpg" width="560" alt="Watch the video guide"></a>

Prefer it short? Watch the Shorts: [Short #1](https://youtube.com/shorts/-1EQr4_oWwM) · [Short #2](https://youtube.com/shorts/2vDQigfE4T8)

## Screenshots

<table>
<tr>
<td align="center" width="50%"><img src="docs/main.png" width="400" alt="MicLock main window with a Razer BlackShark V2 Pro microphone locked at 60% and the activity log"><br><sub>Main window: lock, level, mute rule and activity</sub></td>
<td align="center" width="50%"><img src="docs/settings.png" width="400" alt="MicLock settings for startup, tray click, notifications and the activity log"><br><sub>Settings: startup, tray click, popups, log file</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/tray-menu.png" width="300" alt="MicLock tray menu with a lock toggle for the microphone"><br><sub>Tray menu: lock each mic, pause all locks</sub></td>
<td align="center"><img src="docs/toast.png" width="400" alt="Mic level restored popup"><br><img src="docs/toast-mute.png" width="400" alt="Mic kept unmuted popup"><br><sub>Popups after a level change and after a mute were undone</sub></td>
</tr>
</table>

The changes in these screenshots came from the test script and the test button, not from a real call app. See [What was tested](#what-was-tested).

## Quick start

1. Download `MicLock.exe` and put it somewhere permanent, for example `C:\Tools\MicLock\`.
2. Run it. The window lists every active microphone with its current level.
3. Set the slider to the level you want, then turn on **Lock** for that mic. If you turn on Lock first, it locks at the current level, and you can still drag the slider afterwards.
4. Optionally click the mute chip until it says **Keep unmuted**.
5. Click **Test the lock**. The level jumps and comes straight back, and a row appears under *Activity*.
6. Close the window and MicLock keeps running in the tray. To have your locks apply after every sign-in, turn on **Start with Windows** in Settings or in the tray menu.

## Features

### The lock
- MicLock lists active capture endpoints through the Windows Core Audio (MMDevice) API and shows their real Windows names, plus which one is the default and which one is used for calls (the communications device).
- For each locked mic it registers an `IAudioEndpointVolumeCallback`. Windows calls it when any process changes that mic's level or mute, and MicLock writes the locked value back. So a change isn't prevented; it's undone right after it happens.
- MicLock tags its own changes with a private event-context ID, so it never reacts to itself or fights you when you move its slider.
- A slow safety check runs every 2 seconds. It's there to re-attach after things like a driver reload, and to catch a change if a notification was missed.
- If the level changed while MicLock wasn't running, it's set back when MicLock starts, and that's logged.
- Some mics only support coarse volume steps. MicLock remembers the value the hardware actually accepted, so it doesn't loop trying to reach a level the hardware can't set.
- A lock is kept for a mic that isn't connected, and is meant to apply again when the mic comes back (not tested with a real unplug).

### Mute lock
- **Mute: not locked** (default) leaves muting alone. **Keep unmuted** unmutes the mic whenever something mutes it. **Keep muted** keeps it muted.
- The mute lock works on its own too, so you can keep a mic unmuted without locking its level.
- It covers the Windows mute state of the microphone. It can't see a mute button inside an app that only mutes you in that app.

### Activity log and "which app did it?"
- Each row shows what the level was changed to, what it was restored to, the time, and how long the fix took. Repeats within 10 seconds are merged into one row.
- Windows' volume notification does **not** say which process made the change. MicLock looks at two clues when it happens: the **app in front** and the **apps that were using the mic**. It shows *likely X* only when:
  - the app in front is a volume control (Windows Settings, the Sound control panel, Volume Mixer), or
  - the app in front was using the mic, or
  - other apps were using the mic. With more than one, it says *likely A or B*.

  Otherwise it says *app unknown* and, at most, which app was in front. Treat *likely* as a hint, not proof.
- The log is kept in memory and, unless you turn that off, in `%APPDATA%\MicLock\activity.log` (plain tab-separated text). **Open log** opens the file, and **Clear** deletes it.

### Popups
- A small popup in the bottom-right corner says what was restored. It never takes focus and clicks pass through it, so it won't interrupt a game or a call.
- **Rate limit:** at most one popup per mic every 10 s, 30 s (default), 1 min or 5 min, or *Always* for every change. Changes are still logged when the popup is skipped. You can also turn popups off.

### Tray
- The tooltip shows what's locked and how many changes were blocked today. When locks are paused, the icon turns grey.
- **Left-click** opens the window. You can change this in Settings so left-click pauses or resumes the locks instead.
- **Right-click** opens the menu: lock or unlock each mic, *Pause all locks* / *Resume locks*, *Open MicLock*, *Settings*, *Start with Windows* and *Exit*.
- In the window, the mouse wheel over a slider changes it by 1%.

### Command line
| Argument | Effect |
|---|---|
| `--background` | Start in the tray without opening the window. *Start with Windows* uses this. |
| `--quit` | Close the MicLock that's already running. |
| `--screenshot <folder>` | Render the windows to PNG at 2x using your real mics and activity log, then exit. It doesn't change any level or setting. This is how the screenshots in `docs/` were made. |

Running `MicLock.exe` while it's already running brings up the existing window instead of starting a second copy.

## What was tested

- **One real microphone:** a Razer BlackShark V2 Pro headset. Other mics, and several mics at once, weren't tested.
- **Changes from a separate test process, not from real call apps.** [`tools/test-lock.ps1`](tools/test-lock.ps1) changed the level and mute through the same Windows audio API that apps use. MicLock logged the fix at about 3 ms, and the test process saw the old level back within 5–7 ms. After 20 changes in 1.5 seconds, the level ended exactly where it was locked.
- **Not tested with Discord, Teams, Zoom or Chrome.** MicLock reacts to any change of the Windows mic level, whichever app makes it, but it hasn't been tried in a real call with those apps.
- **Unplugging and replugging a mic wasn't tested.** The code handles it, but nobody has checked it with real hardware yet.

If you use it with one of these apps or replug your mic, a note in [Discussions](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/discussions) about how it went is very welcome.

## FAQ

**Why does my microphone volume keep changing by itself?**
Usually it's an app's automatic gain control: the app turns the Windows mic level up or down to even out your voice. Discord, Microsoft Teams, Zoom and calls in Chrome or Edge are the ones people complain about most. If the app has an option for it, such as Zoom's "Automatically adjust microphone volume", turning it off helps. MicLock covers the rest from the Windows side.

**Does it work with Discord, Teams, Zoom or Chrome?**
It should, because it undoes any change to the Windows mic level no matter which app made it. It hasn't been tested with those apps, though; see [What was tested](#what-was-tested). It also can't affect gain that an app applies to your voice internally, because that never touches the Windows level.

**Can MicLock tell me which app changes my mic?**
Usually not for certain. Windows doesn't reveal it, so MicLock gives a best guess or says *app unknown*.

**Will the app that keeps changing it fight back?**
It may keep trying. Each attempt is undone and shows up in one merged row (for example ×20).

**Does MicLock record or listen to my microphone?**
No. It only reads and sets the volume and mute state. It never opens an audio stream.

**Does it lock speakers or headphones (output volume)?**
No. MicLock only handles recording (capture) devices.

**What happens if I unplug the mic?**
The lock stays saved and the mic shows as *Not connected, lock waits for it*. When Windows reports the mic as active again, MicLock should re-attach and put the level back. This hasn't been tested with a real unplug.

**Does the slider in Windows Sound settings still work?**
It moves, and then MicLock moves it back. To change the level, use MicLock's slider or pause the locks.

**Where are my settings?**
In `%APPDATA%\MicLock\settings.ini`, a plain text file. Settings → *Open settings folder* takes you there.

## Troubleshooting

- **The level still changes.** Check that **Lock** is on for *that* microphone (you may have more than one capture device) and that locks aren't paused. If the tray icon is grey, they're paused, and MicLock remembers that after a restart.
- **The level stays put but I still sound louder or quieter.** The app is probably adjusting your voice internally. Look for automatic gain control or noise suppression in its settings.
- **A mic is missing.** Only *active* microphones are listed. Check that it's enabled in Windows *Settings → System → Sound → Input*.
- **"Likely" shows the wrong app.** It's a best guess. Compare the timestamps with what you were doing.
- **After replugging, the level isn't restored.** Open MicLock and check whether the mic is listed. If it is, toggle its lock off and on, and please [open an issue](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/issues/new?template=bug_report.yml).
- **Something went wrong.** Unexpected errors are written to `%APPDATA%\MicLock\error.log`. Please include it in the issue, with your username replaced by `USERNAME`.
- **"Windows protected your PC".** See the SmartScreen note under [Install](#install).

## Privacy

- **What it changes:** the level and mute state of the microphones *you* lock or adjust in its window, its own files in `%APPDATA%\MicLock\` (settings, the optional activity log and an error log), and the `MicLock` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, but only if you turn on *Start with Windows*.
- **What it reads to guess the app:** the name of the app in front and the names of apps with an open mic stream, only when a change is undone. These names go into the activity log on your PC. It doesn't read window titles.
- **What it doesn't touch:** the network (it makes no connections at all), telemetry, audio content (it never records), speakers and other output devices, or any other system setting.

## Build from source

You need the [.NET SDK](https://dotnet.microsoft.com/download) (6 or newer). It builds a .NET Framework 4.8 exe with no NuGet runtime dependencies.

```bat
git clone https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows.git
cd lock-microphone-volume-windows
build.bat
```

The exe ends up in `dist\MicLock.exe`. To regenerate the icon, run `powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1`.

To try the lock without a call app, `tools\test-lock.ps1` plays the "other app". From a separate process it changes your real mic level or mute, then measures how long it takes to come back. Lock the mic in MicLock first, or the change will stay:

```bat
powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 list
powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 poke default 100
powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 pokemute default 1
```

Project layout: `src/LockEngine.cs` holds the lock (callbacks, safety check, best-guess attribution), `src/CoreAudio.cs` the COM interop, `src/AppController.cs` the app logic, `*Form.cs` and `Toast.cs` the owner-drawn UI, and `docs/` the screenshots, icon and banner.

## More free tools by PriyanshuGeTRekT

| Tool | What it does | Platform |
|---|---|---|
| [SoundFlip](https://github.com/PriyanshuGeTRekT/SoundFlip) | Switch audio output (headset ↔ speakers) with one hotkey | Windows |
| [PingPulse](https://github.com/PriyanshuGeTRekT/PingPulse) | Live ping, jitter & packet-loss monitor: is it your Wi-Fi or your ISP? | Windows |
| [ShortsCut](https://github.com/PriyanshuGeTRekT/ShortsCut) | Turn horizontal videos into 9:16 Shorts, TikToks & Reels | Windows |
| [MonitorPin](https://github.com/PriyanshuGeTRekT/open-app-on-specific-monitor-windows) | Make any app always open on the monitor you choose | Windows |
| [DingDetective](https://github.com/PriyanshuGeTRekT/find-usb-device-disconnect-sound-windows) | Find the device behind the random USB disconnect sound | Windows |
| [SleepWhenDone](https://github.com/PriyanshuGeTRekT/shutdown-pc-when-download-finishes) | Shut down or sleep when a download or program finishes | Windows |
| [EarGuard](https://github.com/PriyanshuGeTRekT/windows-max-volume-limiter-headphones) | Set a max volume limit per headphone or speaker | Windows |
| [CursorCage](https://github.com/PriyanshuGeTRekT/lock-mouse-to-monitor-while-gaming) | Lock your mouse to one monitor while gaming | Windows |
| [SleepSleuth](https://github.com/PriyanshuGeTRekT/why-wont-my-pc-sleep-windows) | Find out why your PC won't sleep and what woke it | Windows |
| [WinClicker](https://github.com/PriyanshuGeTRekT/WinClicker) | Auto clicker that clicks in the background | Windows |
| [Brightness Tray](https://github.com/PriyanshuGeTRekT/Universal-Monitor-Brightness-control) | Brightness slider for every monitor | Windows |
| [Solstice](https://github.com/PriyanshuGeTRekT/solstice-pc-game-streaming-sunshine-moonlight) | One-click PC game streaming to a ROG Ally / handheld | Windows |
| [Claude Profile Switcher](https://github.com/PriyanshuGeTRekT/Claude-Code-Desktop-Switcher) | Several Claude desktop accounts at once (unofficial) | Win · Mac · Linux |
| [AgentDeck](https://github.com/PriyanshuGeTRekT/AI-harness-Character-creator) | One GUI to configure your AI coding agents | Win · Mac · Linux |
| [Clash Rekt Bot](https://github.com/PriyanshuGeTRekT/Clashofclans-REKTBOT) | Free Clash of Clans farming bot | Win · Mac · Linux |
| [Warden](https://github.com/PriyanshuGeTRekT/warden-mac-safety-check-scam-shield) | Safety check + tech-support scam shield | macOS |
| [Hearth](https://github.com/PriyanshuGeTRekT/hearth-simple-mac-for-seniors) | Simple big-button Mac for seniors | macOS |
| [Mulligan](https://github.com/PriyanshuGeTRekT/mulligan-undo-deleted-files-mac) | Undo deleted files on Mac | macOS |
| [MacMate](https://github.com/PriyanshuGeTRekT/macmate-macos-all-in-one-tool) | All-in-one menu bar app | macOS |

More videos on the [GET REKT YouTube channel](https://www.youtube.com/channel/UCMAALSgiUMjkYTxhzrQhMsg).

## Contributing

Bug reports, ideas and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to build and test, and [SECURITY.md](SECURITY.md) for reporting a vulnerability privately.

## License

[MIT](LICENSE) © 2026 PriyanshuGeTRekT
