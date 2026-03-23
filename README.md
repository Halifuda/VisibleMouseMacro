# VisibleMouseMacro

Windows desktop mouse macro tool with visible click markers.

## Current Features

- Recording mode
  - Normal click: blue marker + absolute coordinates.
  - Hold `R` and click: red marker with sequence number.
  - Stop recording and keep/discard result.
- Editor mode
  - Edit event list (X, Y, delay).
  - Add, delete, and repeat selected event.
  - Red markers are synced from the event list.
- Persistence
  - Save macro to local JSON files.
  - Load saved macros on startup.
- Import/Export
  - Import macro JSON from any local file.
  - Export selected macro JSON to any local file.
- Playback and background hotkeys
  - Play once / play loop / stop.
  - Register/unregister global hotkeys per macro.
  - Restore saved hotkeys on startup (best effort).
  - Hotkey conflict errors report clearer reason.
- Emergency stop
  - Press `Esc` globally to stop current playback immediately.
- Animation
  - Toggle mouse event animation visibility.
- Elevation
  - App manifest requests administrator privilege on startup (UAC prompt).

## Run

```powershell
dotnet run --project .\src\VisibleMouseMacro.App\VisibleMouseMacro.App.csproj
```

## Storage

Saved macros are stored under app directory:

`<AppExecutableDirectory>\Macros`

For published app, this means the `Macros` folder beside the `.exe` file.
