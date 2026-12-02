"""
build_backend_bundle.py - packages the existing NeuroCompanion backend for the
Windows desktop release.

    venv\\Scripts\\python.exe packaging\\build_backend_bundle.py <release folder>

Creates <release folder>\\Backend\\ with:
    runtime\\   a private copy of the Python runtime the backend venv was built from,
               plus every package installed in the venv (no system Python needed)
    app\\       the existing backend code, trained models and a snapshot of the database

Nothing in the development Backend folder is changed. The database snapshot is taken
with SQLite's online backup API (read-only on the source), so it is consistent even
while the development backend is running. The private .env (API keys) is NOT copied.
"""

from __future__ import annotations

import shutil
import sqlite3
import sys
from pathlib import Path

BACKEND = Path(__file__).resolve().parents[1]
VENV_SITE = BACKEND / "venv" / "Lib" / "site-packages"

# Backend code and files the running API needs. Development-only folders are left out:
# tests, docs, research_archive, venv, __pycache__ and the private .env.
APP_ITEMS = [
    "main.py", "nc_desktop_server.py", "README.md",
    "api", "telemetry", "model", "ml", "migrations", "saved_model", "reports",
]
DATA_ITEMS = ["raw", "processed"]

IGNORE = shutil.ignore_patterns("__pycache__", "*.pyc", ".env", ".env.*", "tests", "*.db-journal")
RUNTIME_SKIP = {"Lib/site-packages", "Lib/test", "Lib/idlelib", "Doc", "include", "libs", "Scripts", "__install__.json"}


def base_python() -> Path:
    cfg = (BACKEND / "venv" / "pyvenv.cfg").read_text(encoding="utf-8")
    for line in cfg.splitlines():
        if line.lower().startswith("home"):
            return Path(line.split("=", 1)[1].strip())
    raise SystemExit("pyvenv.cfg has no 'home' entry")


def copy_runtime(dest: Path) -> None:
    src = base_python()
    print(f"Python runtime: {src}")

    def ignore(folder: str, names: list[str]) -> set[str]:
        rel = Path(folder).relative_to(src).as_posix()
        skipped = {n for n in names if (f"{rel}/{n}" if rel != "." else n) in RUNTIME_SKIP}
        return skipped | {n for n in names if n == "__pycache__"}

    shutil.copytree(src, dest, ignore=ignore)
    print("Copying the backend's installed packages ...")
    shutil.copytree(VENV_SITE, dest / "Lib" / "site-packages",
                    ignore=shutil.ignore_patterns("__pycache__"))

    # A ._pth file makes the runtime self-contained: it ignores PYTHONPATH, the
    # registry and any Python installed on the computer.
    ver = f"{sys.version_info.major}{sys.version_info.minor}"
    (dest / f"python{ver}._pth").write_text(
        "python{0}.zip\nDLLs\nLib\nLib\\site-packages\n..\\app\nimport site\n".format(ver),
        encoding="ascii")


def copy_app(dest: Path) -> None:
    dest.mkdir(parents=True)
    for item in APP_ITEMS:
        src = BACKEND / item
        if src.is_dir():
            shutil.copytree(src, dest / item, ignore=IGNORE)
        elif src.exists():
            shutil.copy2(src, dest / item)
    data = dest / "data"
    data.mkdir()
    for item in DATA_ITEMS:
        if (BACKEND / "data" / item).exists():
            shutil.copytree(BACKEND / "data" / item, data / item, ignore=IGNORE)

    source_db = BACKEND / "data" / "neurocompanion.db"
    src = sqlite3.connect(f"file:{source_db.as_posix()}?mode=ro", uri=True)
    dst = sqlite3.connect(data / "neurocompanion.db")
    with dst:
        src.backup(dst)
    src.close()
    dst.close()
    print(f"Database snapshot: {data / 'neurocompanion.db'}")


def precompile(out: Path) -> None:
    """Compile every .py once, here. The app runs Python with -B (it never writes into the
    install folder), so without this it would recompile pandas, scikit-learn, etc. on
    every launch: measured 41 s instead of ~10 s."""
    import subprocess
    print("Pre-compiling the backend and its libraries (a few minutes) ...")
    subprocess.run([str(out / "runtime" / "python.exe"), "-m", "compileall", "-q", "-j", "0",
                    str(out / "runtime" / "Lib"), str(out / "app")], check=False)


def main() -> None:
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    release = Path(sys.argv[1]).resolve()
    out = release / "Backend"
    if out.exists():
        raise SystemExit(f"{out} already exists; remove it first.")
    copy_runtime(out / "runtime")
    copy_app(out / "app")
    precompile(out)
    size = sum(f.stat().st_size for f in out.rglob("*") if f.is_file())
    print(f"Backend bundle ready: {out} ({size / 1e6:.0f} MB)")


if __name__ == "__main__":
    main()
