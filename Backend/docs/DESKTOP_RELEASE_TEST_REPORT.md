# NeuroCompanion Windows release: testing report (2026-12-02)

**EXE:** `D:\NeuroCompanion_Release\NeuroCompanion\NeuroCompanion.exe`
**Release folder:** `D:\NeuroCompanion_Release\NeuroCompanion\` (931 MB, copy the whole folder)
**Backup made before any change:** `D:\NeuroCompanion_Backups\pre_windows_export_2026-12-02\` (Unity project without Library, backend without venv, including the database)
**Architecture and rebuild steps:** [DESKTOP_RELEASE.md](DESKTOP_RELEASE.md)
**Test PC:** Windows 10 Pro 19045, 4 cores, Intel HD Graphics 520 (driver 26.20.100.6999)

## Results

| # | Check | Result | How it was checked |
|---|---|---|---|
| A1 | Unity Windows x86_64 build | ✅ Succeeded, 0 errors | Batch build with Unity 6000.3.28f1 (24 m 47 s). Only scene is SampleScene (from Build Settings). |
| A2 | EXE runs outside the Editor | ✅ | Started directly with the Editor and development backend closed. |
| A3 | Missing DLLs, assets or scenes | ✅ none found | Player.log contains no `DllNotFound` or missing-asset errors. |
| A4 | First launch crashed in the Intel graphics driver | ⚠️ ➜ ✅ fixed | Crash in `igd10iumd64` during D3D11 device creation in graphics-jobs mode. Turning graphics jobs off in `boot.config` fixed it; app then ran stably. |
| B1 | Backend starts by itself, hidden, no console | ✅ | `BackendAutoStarter` logged "Started packaged backend", then "Backend is ready". |
| B2 | Health endpoint | ✅ | `/health` returned `{"status":"ok","model_loaded":true}`. |
| B3 | Startup time | ✅ 19 s normal launch; 142 s first launch after a rebuild | The release was first shipped without compiled bytecode, so every launch recompiled pandas and scikit-learn (41 s) and one launch timed out at 90 s. Fixed: the bundle is now pre-compiled (`build_backend_bundle.py`), and the wait limit is 240 s with a "This can take a minute" note. The first launch after a rebuild is slow because Windows Defender scans the new files and only ~1 GB of RAM was free. |
| B4 | No dependence on developer Python | ✅ | Ran with `PATH` limited to `C:\Windows`. `python314._pth` isolates the runtime. |
| B5 | No duplicate backend | ✅ by design | Exits with code 3 if port 8000 is taken. The app reuses a healthy backend and allows only one window (`single-instance`). |
| B6 | Backend ends with the app | ✅ | When the parent process ended, the log shows "NeuroCompanion closed; stopping backend". When the EXE crashed, the job object ended the backend and nothing was left on port 8000. |
| C1 | Development database untouched | ✅ | `Backend\data\neurocompanion.db` still has 8 activity results. The release copy was taken read-only. |
| C2 | Existing users and data preserved | ✅ | Release database has the existing users and your `patient_001` results (8). |
| C3 | Sign-up, login, profile, wrong password | ✅ | 201 / 200 / 200 / 401, tested on an isolated test copy. |
| C4 | Data persists after restart | ✅ | Database is reused ("Using existing database"). Results grew 8 → 11 from your own play in the EXE. |
| D1 | OASIS prediction | ✅ | `/predict` returned a class with model `oasis-practical-v1`. |
| D2 | Assistance runtime (AS01–AS10) | ✅ unchanged | `/api/v1/assistance/evaluate` returned a decision. No assistance code was modified. |
| D3 | Activity results, progress, assistance summary | ✅ | Save, then read back. |
| D4 | Carl conversation (Gemini) + Carl's voice (SAPI) | ✅ | `/carl/chat` returned a Gemini reply with synthesized audio. |
| D5 | Full app (login, dashboard, Patient Mode, activities, Carl) | ✅ | Tested by the user in the EXE: "all project working 100 percent fine". |
| E | Clean launch | ✅ | Unity Editor closed, development backend stopped, EXE started directly. |
| F | Normal close of the EXE | ✅ | Window close (same as Alt+F4): Player.log shows "Backend stopped". No bundled `pythonw.exe` was left running and port 8000 was free. Only the app's own backend was stopped. |

| G | Exit button (top-right, asks "Close NeuroCompanion?") | ✅ | Rebuilt EXE. User checked "No, stay" and "Yes, close". After closing, Player.log shows "Backend stopped", no backend process remained and port 8000 was free. |

| H | Carl welcomes the signed-in person by name | ✅ backend, ⏳ in-app | New `POST /api/v1/carl/speak` (Carl's existing SAPI voice, no Gemini) returned 7.7 s of WAV in 0.7 s. `/carl/chat` still answers with Gemini and audio. In-app: user to sign in and open Patient Mode. |

## Automated tests

| Suite | Before changes | After changes |
|---|---|---|
| Unity EditMode | 355 / 355 pass | 366 / 366 pass (Unity Test Runner, batch mode; includes 11 new greeting tests) |
| Backend unittest (246 tests, on a copy) | 239 pass, 7 fail | 239 pass, same 7 fail |

The 7 backend failures (`test_phase4_ml` dataset loaders) are identical before and after. They need the
research datasets in `research_archive`, which the test copy left out. They are not used by the
running app.

## Known issues (not introduced by this work)

* `LoginController.Update` reads the keyboard with `UnityEngine.Input` while the project uses the
  Input System only. It logs an `InvalidOperationException` every frame (also in the Editor).
  The app keeps working, but a keyboard shortcut on the login screen may not respond.

## Not yet verified

* The graphics-jobs fix is now also written into `NeuroCompanionWindowsBuild.cs` for future builds.
  The release already has it (`boot.config`), but that build-script edit has not been compiled or
  run yet.
* An installer was not made. The release is a portable folder.
