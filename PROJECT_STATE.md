# Project State — THE LAST CALL

## Project Summary

**THE LAST CALL** is a first-person psychological horror game set in a single house location. Built with Unity 6, Universal Render Pipeline (URP), and C#, using free tools only.

## Tech Decisions

- **Engine:** Unity 6
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Language:** C#
- **Tooling / Asset Constraint:** Free tools and assets only (no third-party or paid packages without explicit approval)
- **Setting Scope:** Single house location

## System Status

Allowed statuses: `Specified only`, `Implemented, untested`, `Verified`.

| System | Status | Notes |
| --- | --- | --- |
| Player controller | Verified | `Assets/_Project/Scripts/Player/FirstPersonController.cs` |
| Interaction | Verified | `Assets/_Project/Scripts/Interaction/` |
| StoryState | Implemented, untested | `Assets/_Project/Scripts/Story/` |
| Inventory/Evidence | Implemented, untested | Basic inventory & pickup (`Assets/_Project/Scripts/Interaction/`) |
| Dialogue | Specified only | |
| Event Director | Specified only | |
| Audio Manager | Specified only | |
| Enemy AI | Specified only | |
| Hiding | Specified only | |
| Puzzles | Specified only | |
| Save system | Specified only | |
| Flashlight | Implemented, untested | `Assets/_Project/Scripts/Player/Flashlight.cs` |
| Debug overlay | Implemented, untested | `Assets/_Project/Scripts/Core/DebugOverlay.cs` |

## Open Bugs

_None._

## Next Tasks

_None._
