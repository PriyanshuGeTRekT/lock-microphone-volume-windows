# Changelog

All notable changes to MicLock are listed here.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-12-22

### Added
- Lock the volume of each microphone: any change to the Windows level is undone as soon as Windows reports it.
- Mute lock per microphone: *Keep unmuted* or *Keep muted*, with or without a level lock.
- Safety check every 2 seconds, and a check at startup for changes made while MicLock wasn't running.
- Activity log with the old and new level, time and speed of each fix; repeats are merged into one row.
- Best-guess "likely" app, or *app unknown* when there is no clue.
- **Test the lock** button.
- Optional popup when a change is undone, limited to one per mic every 10 s, 30 s, 1 min or 5 min.
- Tray icon with status tooltip, per-mic lock toggles and *Pause all locks*.
- Start with Windows, `--background`, `--quit` and `--screenshot <folder>` command-line options.
- `tools/test-lock.ps1`, which changes the mic from a separate process to test the lock.

### Known limits
- Tested with one microphone and with a separate test process, not with real call apps.
- Unplugging and replugging a microphone has not been tested.

[Unreleased]: https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/PriyanshuGeTRekT/lock-microphone-volume-windows/releases/tag/v1.0.0
