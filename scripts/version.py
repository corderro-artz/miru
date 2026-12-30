"""Check the Miru project version, its changelog and the release tag."""

import argparse
from pathlib import Path
import re
import subprocess
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
TAG = r"v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-(alpha|beta))?"
STAGES = {"alpha": 0, "beta": 1, None: 2}


def precedence(version):
    match = re.fullmatch(TAG, "v" + version)
    if match is None:
        raise ValueError(f"Invalid Miru version: {version!r}")
    major, minor, patch, stage = match.groups()
    return int(major), int(minor), int(patch), STAGES[stage]


def validate(version, tag=None, previous=None):
    current = precedence(version)
    if tag is not None and tag != "v" + version:
        raise ValueError(f"Expected tag v{version}, got {tag!r}")
    if previous is not None and current <= precedence(previous):
        raise ValueError(f"Miru {version} must follow {previous}")


def project_version(xml):
    versions = ElementTree.fromstring(xml).findall("PropertyGroup/Version")
    if len(versions) != 1 or not versions[0].text:
        raise ValueError("Directory.Build.props must contain one Miru version")
    return versions[0].text


def check(tag=None, base=None):
    version = project_version((ROOT / "Directory.Build.props").read_bytes())
    previous = None
    if base:
        files = subprocess.check_output(["git", "ls-tree", "--name-only", base, "Directory.Build.props"], cwd=ROOT)
        if files:
            previous = project_version(subprocess.check_output(["git", "show", f"{base}:Directory.Build.props"], cwd=ROOT))
        elif version != "0.0.0-alpha":
            raise ValueError("The initial Miru version must be 0.0.0-alpha")
    validate(version, tag, previous)
    changelog = (ROOT / "CHANGELOG.md").read_text(encoding="utf-8")
    sections = re.split(r"^## ", changelog, flags=re.MULTILINE)
    if len(sections) < 2 or sections[1].splitlines()[0] != version or not re.search(r"^- \S", sections[1], re.MULTILINE):
        raise ValueError(f"Add a changelog entry under ## {version}")
    if base and subprocess.check_output(["git", "tag", "--list", "v" + version], cwd=ROOT):
        raise ValueError(f"Tag v{version} already exists")
    return version


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--tag")
    parser.add_argument("--base")
    args = parser.parse_args()
    try:
        print(check(args.tag, args.base))
    except (ValueError, ElementTree.ParseError) as error:
        raise SystemExit(str(error)) from None
