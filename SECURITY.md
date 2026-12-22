# Security policy

## Supported versions

| Version | Supported |
|---|---|
| 1.0.x (latest release) | Yes |
| Older builds | No, please update to the latest release |

## Reporting a vulnerability

Please **don't** open a public issue for security problems.

Report it privately through GitHub Security Advisories:
[Report a vulnerability](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/security/advisories/new)
(the **Security** tab → **Report a vulnerability**). If that page isn't available to you, open an issue that only asks
for a private contact, without any details about the problem.

Include what you found, how to reproduce it, and which version you used. You'll get a reply as soon as possible,
and a fix will be released before the details are made public. Credit is given in the release notes if you want it.

## Scope

MicLock runs as your normal user (no admin rights), makes no network connections, and only changes the level and
mute state of the microphones you lock or adjust, its own files in `%APPDATA%\MicLock\` (settings, activity log,
error log), and, if you turn on *Start with Windows*, one value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

Release builds are not code-signed. Only download `MicLock.exe` from this repository's
[Releases page](https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases).
