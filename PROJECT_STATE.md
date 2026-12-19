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
| StoryState | Verified | `Assets/_Project/Scripts/Story/` |
| Inventory/Evidence | Verified | Basic inventory & pickup (`Assets/_Project/Scripts/Interaction/`) |
| Dialogue | Specified only | |
| Event Director | Implemented, untested | `Assets/_Project/Scripts/Core/EventDirector.cs`, `EventTriggerVolume.cs` |
| Audio Manager | Implemented, untested | Placeholder procedural sounds (`Assets/_Project/Scripts/Audio/`) |
| Enemy AI | Specified only | |
| Hiding | Specified only | |
| Puzzles | Specified only | |
| Save system | Specified only | |
| Flashlight | Verified | `Assets/_Project/Scripts/Player/Flashlight.cs` |
| Debug overlay | Verified | `Assets/_Project/Scripts/Core/DebugOverlay.cs` |
| Footsteps | Implemented, untested | `Assets/_Project/Scripts/Player/FootstepSystem.cs` |
| Weather | Implemented, untested | `Assets/_Project/Scripts/Audio/WeatherSystem.cs` |
| House Ch1 blockout | Implemented, untested | `Assets/_Project/Scripts/Editor/HouseBuilder.cs`, `House_Ch1.unity` |
| Opening sequence | Implemented, untested | `Assets/_Project/Scripts/Core/SequenceRunner.cs`, `SequenceTrigger.cs` |
| Subtitle system | Implemented, untested | `Assets/_Project/Scripts/UI/SubtitleSystem.cs` |
| WorldStateObject | Implemented, untested | `Assets/_Project/Scripts/Story/WorldStateObject.cs` |
| Enemy AI (Entity) | Implemented, untested | NavMesh baked by EntitySetup. (`Assets/_Project/Scripts/AI/`) |
| Hiding system | Implemented, untested | `Assets/_Project/Scripts/Player/HidingController.cs`, `Interaction/HidingSpot.cs` |
| Tension system | Implemented, untested | `Assets/_Project/Scripts/Core/TensionSystem.cs`, `UI/TensionOverlay.cs`, `UI/ScreenFader.cs` |
| Checkpoints | Implemented, untested | `Assets/_Project/Scripts/Core/CheckpointSystem.cs`, `CheckpointZone.cs` |
| Heartbeat/drone audio | Implemented, untested | `ProceduralSounds.Heartbeat`, `ProceduralSounds.LowDrone`, `ProceduralSounds.EntityStep` |
| Title/GameFlow | Implemented, untested | `Assets/_Project/Scripts/UI/TitleScreen.cs`, `Core/GameFlow.cs` |
| Objectives | Implemented, untested | `Assets/_Project/Scripts/UI/ObjectiveHints.cs` |
| Final phone | Implemented, untested | `Assets/_Project/Scripts/Interaction/PhoneProp.cs`, `ProceduralSounds.PhoneRing` |
| Endings | Implemented, untested | `Assets/_Project/Scripts/UI/FinalChoiceUI.cs`, `Core/GameFlow.cs` |
| Post processing | Implemented, untested | `House_VolumeProfile.asset` + `PC_Renderer` SSAO via `ArtStep7EffectsAndPost` |
| Windows build | Implemented, untested | `TheLastCall/Build Windows Game` menu item |
| Art pass | Implemented, untested | `Assets/_Project/Scripts/Editor/Art/` (Steps 0–7 + Run All, procedural CC0 fallback + `DOWNLOADS_TODO.md`) |
| Lightmaps | Implemented, untested | `ArtStep5LightingSetup.cs`, `ArtStep6BakeLighting.cs` (CPU progressive, 1024 max, 2 LightProbeGroups, 4 ReflectionProbes) |
| Effects | Implemented, untested | `RainFollower.cs`, `Art_Rain`, `Art_Dust_*`, `Art_MoonShaft_*`, `Art_WindowGlass_*` |

## Open Bugs

_None._

## Next Tasks

_None._
