"""
nc_desktop_server.py - starts the existing NeuroCompanion FastAPI backend (main:app)
for the packaged Windows desktop application.

The Unity player (BackendAutoStarter.cs) runs this script with the bundled Python
runtime, hidden, when NeuroCompanion.exe opens. It does not add or change any API:
it only prepares the per-user data folder and then serves main:app with uvicorn.

  * Data folder:  %LOCALAPPDATA%\\NeuroCompanion\\
        data\\neurocompanion.db   the application database (writable, kept between runs)
        .env                      optional private settings, e.g. GEMINI_API_KEY
        logs\\backend.log          backend log
  * On first run the database is copied once from the seed shipped with the app
    (app\\data\\neurocompanion.db). An existing database is never replaced.
  * --parent-pid: the backend exits by itself if NeuroCompanion.exe is gone, so no
    backend process is left behind even if the application crashes.

Development use is unchanged: `uvicorn main:app` still uses Backend\\data\\neurocompanion.db.
"""

from __future__ import annotations

import argparse
import ctypes
import os
import shutil
import socket
import sys
import threading
import time
from pathlib import Path

HOST = "127.0.0.1"
PORT = 8000

APP_DIR = Path(__file__).resolve().parent
SEED_DB = APP_DIR / "data" / "neurocompanion.db"


def data_root() -> Path:
    base = os.environ.get("LOCALAPPDATA") or str(Path.home() / "AppData" / "Local")
    return Path(base) / "NeuroCompanion"


def redirect_output(log_dir: Path) -> None:
    """pythonw.exe has no console; send all output to a log file instead."""
    log_dir.mkdir(parents=True, exist_ok=True)
    log_path = log_dir / "backend.log"
    try:
        if log_path.exists() and log_path.stat().st_size > 5 * 1024 * 1024:
            shutil.move(str(log_path), str(log_dir / "backend.previous.log"))
    except OSError:
        pass
    stream = open(log_path, "a", encoding="utf-8", buffering=1)
    sys.stdout = stream
    sys.stderr = stream
    print(f"\n==== NeuroCompanion backend starting {time.strftime('%Y-%m-%d %H:%M:%S')} ====")


def prepare_database(db_path: Path) -> None:
    """Copy the shipped database once; never overwrite an existing one."""
    db_path.parent.mkdir(parents=True, exist_ok=True)
    if db_path.exists():
        print(f"Using existing database: {db_path}")
        return
    if SEED_DB.exists():
        tmp = db_path.with_suffix(".db.copying")
        shutil.copyfile(SEED_DB, tmp)
        os.replace(tmp, db_path)
        print(f"Created database from the shipped copy: {db_path}")
    else:
        print(f"No shipped database found; the backend will create a new one at {db_path}")


def load_private_settings(root: Path) -> None:
    """Load %LOCALAPPDATA%\\NeuroCompanion\\.env (e.g. GEMINI_API_KEY). Values are never logged."""
    env_file = root / ".env"
    if not env_file.exists():
        print("No private settings file (.env) found; Carl's Gemini conversation will be unavailable.")
        return
    try:
        from dotenv import dotenv_values
        values = dotenv_values(env_file)
    except Exception as exc:  # pragma: no cover
        print(f"Could not read private settings: {exc}")
        return
    for key, value in values.items():
        if value and key not in os.environ:
            os.environ[key] = value
    print("Private settings loaded: " + ", ".join(sorted(k for k, v in values.items() if v)))


def port_in_use() -> bool:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.settimeout(0.3)
        return s.connect_ex((HOST, PORT)) == 0


def watch_parent(pid: int) -> None:
    """Exit when the NeuroCompanion application process has ended."""
    SYNCHRONIZE = 0x00100000
    INFINITE = 0xFFFFFFFF
    kernel32 = ctypes.windll.kernel32
    handle = kernel32.OpenProcess(SYNCHRONIZE, False, pid)
    if not handle:
        print(f"Application process {pid} is not running; stopping backend.")
        os._exit(0)

    def wait() -> None:
        kernel32.WaitForSingleObject(handle, INFINITE)
        print("NeuroCompanion closed; stopping backend.")
        sys.stdout.flush()
        os._exit(0)

    threading.Thread(target=wait, name="parent-watch", daemon=True).start()


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--parent-pid", type=int, default=0)
    parser.add_argument("--console", action="store_true", help="keep output in the console (diagnostics)")
    args = parser.parse_args()

    root = data_root()
    if not args.console:
        redirect_output(root / "logs")

    if port_in_use():
        print(f"Port {PORT} is already in use; not starting a second backend.")
        return 3

    db_path = root / "data" / "neurocompanion.db"
    prepare_database(db_path)
    os.environ["NEUROCOMPANION_DB_PATH"] = str(db_path)
    os.environ.setdefault("PYTHONDONTWRITEBYTECODE", "1")
    load_private_settings(root)

    if args.parent_pid:
        watch_parent(args.parent_pid)

    os.chdir(APP_DIR)
    sys.path.insert(0, str(APP_DIR))

    import uvicorn
    from main import app  # the existing backend; nothing else is defined here

    uvicorn.run(app, host=HOST, port=PORT, log_level="info", access_log=False, use_colors=False)
    return 0


if __name__ == "__main__":
    sys.exit(main())
