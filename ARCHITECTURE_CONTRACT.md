# Architecture Contract — THE LAST CALL

All future AI-written code in this project must follow these rules.

## Rules

1. **Code Location & Namespaces**
   - All game code is C# placed under `Assets/_Project/Scripts`.
   - Every script uses the namespace `TheLastCall.<Folder>` matching its folder under `Scripts/` (e.g. `TheLastCall.Player`, `TheLastCall.Core`, `TheLastCall.Story`).

2. **One Class Per File**
   - Each `.cs` file contains a single class (or type).
   - The file name must exactly match the class name (e.g. `PlayerController.cs` defines `PlayerController`).

3. **Decoupled Communication**
   - Systems communicate through C# events or `ScriptableObject` assets.
   - Do **not** couple systems by locating each other at runtime with `GameObject.Find` (or similar global lookups).

4. **Single Source of Truth for State**
   - Story and game state is read and written **only** through the `StoryState` system.

5. **Packages & Dependencies**
   - Do **not** add third-party or paid packages without explicit approval. Free tools and built-in Unity packages only.

6. **Strict Change Scope**
   - Only modify or create the files explicitly named in the task.
   - Do not create `.meta` files manually (Unity generates them).

7. **Task Reporting**
   - Every task must end with a short list of all files created or changed.

8. **No Unity Type Name Collisions**
   - Never give a class the same name as a Unity engine/editor type; avoid ambiguous references.
