# NeuroCompanion Windows desktop release

How `NeuroCompanion.exe` starts and stops its own backend, where data lives, and how to
rebuild the release.

## Release folder

```
D:\NeuroCompanion_Release\NeuroCompanion\
  NeuroCompanion.exe              Unity 6.3 Windows x86_64 player (SampleScene)
  NeuroCompanion_Data\            Unity data, assets, Resources (voice clips, birds, ...)
  UnityPlayer.dll, ...            Unity runtime libraries
  Backend\
    runtime\                      private Python 3.14 runtime + every package from Backend\venv
      pythonw.exe                 started hidden (no console window)
      python314._pth              isolates the runtime from any Python installed on the PC
    app\                          the existing backend: main.py, api, telemetry, model, ml,
                                  migrations, saved_model, reports
      nc_desktop_server.py        desktop entry point (serves the existing main:app)
      data\neurocompanion.db      database shipped with the release (seed copy)
      data\raw, data\processed    OASIS data files
```

Nothing in the release depends on `D:\NeuroCompanion`, the Unity Editor or the developer's
Python. The whole folder can be copied to another Windows 10/11 x64 PC.

## Startup

1. `NeuroCompanion.exe` starts. Before the scene loads, `BackendAutoStarter`
   (`Assets/Scripts/Backend/BackendAutoStarter.cs`) runs. In a desktop build it:
   * reuses a backend if `GET http://127.0.0.1:8000/health` already answers like NeuroCompanion;
   * reports a clear message if port 8000 is held by another program;
   * otherwise starts `Backend\runtime\pythonw.exe -B Backend\app\nc_desktop_server.py --parent-pid <exe pid>`
     hidden (`CreateNoWindow`), with `PYTHONPATH`/`PYTHONHOME` removed;
   * puts that process in a Windows job object with *kill on job close*;
   * polls `/health` (every 0.4 s, up to 90 s).
2. `BackendStartupOverlay` covers the screen with "Getting the garden ready…" until the
   backend is ready, so the login screen cannot be used early. On failure it shows a plain
   message with **Try again** and **Close**.
3. `nc_desktop_server.py`:
   * sends its output to `%LOCALAPPDATA%\NeuroCompanion\logs\backend.log`;
   * refuses to start a second backend if port 8000 is taken (exit code 3);
   * prepares the database (below) and sets `NEUROCOMPANION_DB_PATH`;
   * loads `%LOCALAPPDATA%\NeuroCompanion\.env` (private settings such as `GEMINI_API_KEY`;
     key names are logged, values never);
   * starts the existing `main:app` with uvicorn on 127.0.0.1:8000. The model pipeline, auth,
     telemetry, assistance runtime (AS01–AS10, unchanged), Carl chat/voice and activity routes
     are all the existing code.
4. Measured: the backend answers `/health` about 7–8 s after launch on the development PC.

Only one NeuroCompanion window can run at a time (`forceSingleInstance`, set by the build
script for the build only).

## Shutdown

Three independent safeguards, each touching only the backend this app started:

1. `Application.quitting` → `StopOwnedBackend()` kills the process it started (by handle).
2. The job object closes when NeuroCompanion's process ends (even after a crash), and
   Windows ends the backend with it.
3. `nc_desktop_server.py` waits on the exe's process handle (`--parent-pid`) and exits when
   the app is gone.

A backend that was already running before NeuroCompanion opened is reused and never stopped.

## Data

| What | Where |
|---|---|
| Database | `%LOCALAPPDATA%\NeuroCompanion\data\neurocompanion.db` |
| Private settings | `%LOCALAPPDATA%\NeuroCompanion\.env` (not shipped) |
| Backend log | `%LOCALAPPDATA%\NeuroCompanion\logs\backend.log` |
| Unity settings (PlayerPrefs) | `HKCU\Software\DefaultCompany\NeuroCompanion` |
| Telemetry offline journal | `%USERPROFILE%\AppData\LocalLow\DefaultCompany\NeuroCompanion` |

On first launch the shipped database (`Backend\app\data\neurocompanion.db`, a consistent
snapshot of `Backend\data\neurocompanion.db` taken with SQLite's backup API) is copied to
`%LOCALAPPDATA%`. After that the existing file is always used and never replaced, so
updating or re-copying the release does not reset data. The existing schema initialisation
and backward-compatible migrations in `telemetry/database.py` run as before.

`NEUROCOMPANION_DB_PATH` is read by `telemetry/database.py`, `ml/assistance/persistence.py`
and `migrations/migration_v3_extended.py`. When it is not set (development), they use
`Backend\data\neurocompanion.db` exactly as before.

## External requirements

* **Internet + Gemini API key** for Carl's free conversation (`/carl/chat`) and speech
  recognition (`/carl/voice-stt`: Gemini, with Google Web Speech as fallback). The key is not
  in the release. Put a `.env` file containing `GEMINI_API_KEY=...` in
  `%LOCALAPPDATA%\NeuroCompanion\` on each PC. Without it, the app, login, dashboard,
  activities and pre-recorded voice lines still work, but Carl cannot hold a free conversation
  or understand speech.
* **Windows SAPI voice "Microsoft David"** (built into Windows 10/11 English) for Carl's
  live synthesized replies.
* A microphone for voice interaction.

## Rebuilding the release

```powershell
# 1. Backend bundle (development folder is only read)
Remove-Item D:\NeuroCompanion_Release\NeuroCompanion\Backend -Recurse -Force
D:\NeuroCompanion\Backend\venv\Scripts\python.exe D:\NeuroCompanion\Backend\packaging\build_backend_bundle.py D:\NeuroCompanion_Release\NeuroCompanion

# 2. Unity player (close the Unity Editor first, or use the menu NeuroCompanion > Build Windows Release)
& "D:\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath D:\NeuroCompanion\Unity\NeuroCompanion -buildTarget Win64 -executeMethod NeuroCompanion.EditorTools.NeuroCompanionWindowsBuild.BuildFromCommandLine -releaseDir D:\NeuroCompanion_Release\NeuroCompanion -logFile D:\NeuroCompanion_Release\unity_build.log
```

Step 1 snapshots the current development database into the release. PCs that already ran
NeuroCompanion keep their own `%LOCALAPPDATA%` database.
