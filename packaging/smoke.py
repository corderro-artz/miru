"""Verify an extracted self-contained desktop app starts twice with an isolated profile."""

import argparse
import os
from pathlib import Path
import subprocess
import sys
import tarfile
import tempfile
from zipfile import ZipFile


def verify(archive):
    with tempfile.TemporaryDirectory(prefix="miru-desktop-check-") as staging:
        root = Path(staging)
        if archive.suffixes[-2:] == [".tar", ".gz"]:
            with tarfile.open(archive) as tar:
                tar.extractall(root, filter="data")
            executable = root / "Miru/Miru"
        elif sys.platform == "darwin":
            subprocess.run(["ditto", "-x", "-k", archive, root], check=True)
            executable = root / "Miru.app/Contents/MacOS/Miru"
        elif sys.platform == "win32":
            with ZipFile(archive) as zipped:
                zipped.extractall(root)
            executable = root / "Miru/Miru.exe"
        else:
            raise SystemExit("Use the archive for this host.")
        if sys.platform.startswith("linux"):
            # Exercise only a temporary XDG home, never the user’s existing launcher.
            home = root / "test data"
            env = {**os.environ, "XDG_DATA_HOME": str(home)}
            installer = [sys.executable, str(executable.with_name("desktop.py"))]
            entry = home / "applications/dev.vaporsoft.miru.desktop"
            subprocess.run(installer, check=True, env=env)
            if not entry.is_file() or f'Exec="{executable}"' not in entry.read_text():
                raise RuntimeError("The extracted app was not registered correctly.")
            subprocess.run([*installer, "--remove"], check=True, env=env)
            if entry.exists():
                raise RuntimeError("The launcher was not removed.")
            print("Installed and removed the isolated Linux menu launcher.", flush=True)
        for attempt in range(2):
            subprocess.run([executable, "--verify-startup"], cwd=root, check=True, timeout=60)
            print(f"Native startup {attempt + 1}/2 passed.", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    verify(parser.parse_args().archive.resolve(strict=True))
