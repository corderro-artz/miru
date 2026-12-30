"""Register this extracted Linux copy in your applications menu, or remove its entry."""

import argparse
import os
from pathlib import Path


def desktop_entry(app):
    if any(ch in str(app) for ch in "\n\r"):
        raise SystemExit("Move Miru to a folder without line breaks.")
    # Escape both the desktop file string and the quoted Exec argument.
    text = str(app).replace("%", "%%")
    for char in ('\\', '"', '$', '`'):
        text = text.replace(char, '\\' + char)
    return 'Exec="' + text.replace('\\', '\\\\') + '"'


def register(remove):
    app = Path(__file__).resolve().with_name("Miru")
    template = app.with_name("dev.vaporsoft.miru.desktop")
    home = Path(os.getenv("XDG_DATA_HOME") or Path.home() / ".local/share")
    target = home / "applications" / template.name
    content = template.read_text().replace("Exec=Miru", desktop_entry(app))
    if target.is_symlink() or (target.exists() and target.read_text() != content):
        raise SystemExit(f"A different launcher already exists at {target}.")
    if remove:
        target.unlink(missing_ok=True)
    elif app.is_file() and os.access(app, os.X_OK):
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.exists():
            with target.open("x") as entry:
                entry.write(content)
    else:
        raise SystemExit(f"Missing or non-executable app: {app}")
    print(target)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--remove", action="store_true", help="remove this launcher's menu entry")
    register(parser.parse_args().remove)
