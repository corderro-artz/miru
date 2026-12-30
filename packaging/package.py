"""Create a self-contained Miru archive. Build macOS bundles on a Mac."""

import argparse
from pathlib import Path
import plistlib
import shutil
import subprocess
import sys
import tarfile
import tempfile


ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
import version

OUTPUT = ROOT / "artifacts"

# Ad-hoc signing supports local execution, without Developer ID or notarization.
SIGN = ("codesign", "--force", "--sign", "-")

RIDS = ("win-x64", "linux-x64", "osx-x64", "osx-arm64")


def signed(file):
    return subprocess.run(["codesign", "--verify", "--strict", file], capture_output=True).returncode == 0


def bundle(app, app_version):
    contents = app / "Contents"
    numeric = app_version.split("-")[0]
    info = {
        "CFBundleName": "Miru",
        "CFBundleDisplayName": "Miru",
        "CFBundleExecutable": "Miru",
        "CFBundleIdentifier": "dev.vaporsoft.miru",
        "CFBundleInfoDictionaryVersion": "6.0",
        "CFBundlePackageType": "APPL",
        "CFBundleShortVersionString": numeric,
        "CFBundleVersion": numeric,
        "NSHighResolutionCapable": True,
    }
    plist = contents / "Info.plist"
    plist.write_bytes(plistlib.dumps(info))
    subprocess.run(["plutil", "-lint", plist], check=True)
    # macOS counts every file beside the executable as code, the .NET assemblies too, so each
    # needs a signature before the app does. The executable itself gets the one of the app. A native
    # library keeps the signature of its maker: codesign fails to replace one whose own signing time
    # and timestamp are over three minutes apart, as in .NET 10.0.16's libclrgc.dylib for Apple silicon.
    for file in (contents / "MacOS").rglob("*"):
        if file.is_file() and file.name != info["CFBundleExecutable"] and not signed(file):
            subprocess.run([*SIGN, file], check=True)
    subprocess.run([*SIGN, app], check=True)
    subprocess.run(["codesign", "--verify", "--deep", "--strict", app], check=True)


def linux_permissions(entry):
    # tarfile cannot infer Linux executable bits when cross-publishing on Windows.
    executable = entry.name in ("Miru/Miru", "Miru/createdump")
    entry.mode = 0o755 if entry.isdir() or executable else 0o644
    return entry


def package(rid, feed, app_version):
    mac = rid.startswith("osx-")
    if mac and sys.platform != "darwin":
        raise SystemExit("Build macOS bundles on macOS for signing and verification.")
    OUTPUT.mkdir(exist_ok=True)
    name = f"Miru-{app_version}-{rid}"
    with tempfile.TemporaryDirectory(dir=OUTPUT) as stage:
        app = Path(stage) / ("Miru.app" if mac else "Miru")
        binary = app / "Contents" / "MacOS" if mac else app
        command = [
            "dotnet", "publish", ROOT / "src/Miru", "-c", "Release",
            "-r", rid, "--self-contained", "true", "-o", binary,
            "-p:DebugType=None",
        ]
        if feed:
            command.append(f"-p:RestoreAdditionalProjectSources={feed.resolve(strict=True)}")
        subprocess.run(command, check=True, cwd=ROOT)
        executable = binary / ("Miru.exe" if rid == "win-x64" else "Miru")
        if not executable.is_file():
            raise SystemExit(f"Missing executable: {executable}")
        if rid != "win-x64":
            executable.chmod(0o755)
        resources = app / "Contents" / "Resources" if mac else app
        resources.mkdir(exist_ok=True)
        shutil.copyfile(ROOT / "LICENSE", resources / "LICENSE")
        if rid == "linux-x64":
            for asset in ("desktop.py", "dev.vaporsoft.miru.desktop"):
                shutil.copyfile(ROOT / "packaging" / asset, app / asset)
        if mac:
            bundle(app, app_version)
            archive = OUTPUT / f"{name}.zip"
            subprocess.run(["ditto", "-c", "-k", "--keepParent", app, archive], check=True)
        elif rid == "linux-x64":
            archive = OUTPUT / f"{name}.tar.gz"
            with tarfile.open(archive, "w:gz") as tar:
                tar.add(app, arcname=app.name, filter=linux_permissions)
        else:
            archive = shutil.make_archive(str(OUTPUT / name), "zip", stage, app.name)
        print(archive)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rid", choices=RIDS)
    parser.add_argument("--feed", type=Path, help="additional local NuGet package directory")
    parser.add_argument("--tag", help="require the release tag to match the project version")
    args = parser.parse_args()
    try:
        package(args.rid, args.feed, version.check(args.tag))
    except ValueError as error:
        raise SystemExit(str(error)) from None
    except subprocess.CalledProcessError as error:
        raise SystemExit(f"{error.cmd[0]} failed with exit code {error.returncode}") from None
    except OSError as error:
        raise SystemExit(str(error)) from None
