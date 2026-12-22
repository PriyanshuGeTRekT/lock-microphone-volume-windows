## What this changes

<!-- A sentence or two. Link an issue with "Fixes #123" if there is one. -->

## Why

<!-- What problem does it solve? If it works around a Windows quirk, please say so in a code comment too. -->

## How it was tested

Please tick what you actually ran.

- [ ] `build.bat` builds without errors or new warnings
- [ ] The window lists the active microphones with their current level
- [ ] With a mic locked, **Test the lock** brings the level straight back and adds an activity row
- [ ] A change from outside MicLock (Windows Sound settings, `tools\test-lock.ps1` or a real app) is undone
- [ ] *Keep unmuted* / *Keep muted* and *Pause all locks* work
- [ ] Settings changes survive a restart

Environment:

- Windows version:
- Microphones used:
- Real apps tried (Discord, Teams, Zoom, Chrome...), if any:

## Checklist

- [ ] No usernames, machine names or personal paths in code, screenshots or logs
- [ ] `CHANGELOG.md` updated under *Unreleased* if users will notice the change
