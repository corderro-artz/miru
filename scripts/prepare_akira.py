"""Build the four collector packages from Miru's recorded Akira commit."""

from pathlib import Path
import re
import subprocess
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
AKIRA = ROOT / "artifacts" / "akira"
FEED = ROOT / "artifacts" / "feed"
REPOSITORY = "https://github.com/vaporsoft-dev/akira.git"


def prepare():
    project = ElementTree.parse(ROOT / "src/Miru/Miru.csproj")
    commit = project.findtext("PropertyGroup/AkiraSourceCommit")
    version = project.findtext("PropertyGroup/AkiraPackageVersion")
    if not commit or not re.fullmatch("[0-9a-f]{40}", commit):
        raise SystemExit("Pin an exact Akira commit.")
    if not AKIRA.exists():
        subprocess.run(["git", "clone", "--no-checkout", "--no-tags", REPOSITORY, AKIRA], check=True)
        subprocess.run(["git", "checkout", "--detach", commit], cwd=AKIRA, check=True)

    head = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=AKIRA, text=True).strip()
    changes = subprocess.check_output(["git", "status", "--porcelain"], cwd=AKIRA)
    if head != commit or changes:
        raise SystemExit(f"Expected a clean Akira checkout at {commit} in {AKIRA}.")
    actual = ElementTree.parse(AKIRA / "src/Directory.Build.props").findtext("PropertyGroup/Version")
    if actual != version:
        raise SystemExit(f"Expected Akira {version}, found {actual}.")
    subprocess.run(["dotnet", "pack", AKIRA / "akira.slnx", "-c", "Release", "-o", FEED], check=True)


if __name__ == "__main__":
    prepare()
