#!/usr/bin/env python3
"""Packs the builds of Project Z for players.

In Unity, run Project Z > Build Both first. Then run this script in any folder. It writes a tar.gz for Linux,
which keeps the permission to run the game, and a zip for Windows to Builds/Release.
"""
import re
import subprocess
import sys
import tarfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILDS = {"Linux": "ProjectZ.x86_64", "Windows": "ProjectZ.exe"}
# Unity writes debug files next to a build, whose names say that they are not for players.
NOT_FOR_PLAYERS = ("DoNotShip", "BackUpThisFolder")


def read_version():
    settings = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    return re.search(r"^  bundleVersion: (.+)$", settings, re.MULTILINE).group(1).strip()


def last_change():
    """When the game last changed in git, or 0 without git."""
    result = subprocess.run(["git", "log", "-1", "--format=%ct", "--", "Assets", "ProjectSettings", "Packages"],
                            cwd=ROOT, capture_output=True, text=True)
    return int(result.stdout.strip() or 0)


def files_of(build):
    for path in sorted(build.rglob("*")):
        name = path.relative_to(build)
        if path.is_file() and not any(word in str(name) for word in NOT_FOR_PLAYERS):
            yield path, name


def pack(system, version, texts):
    build = ROOT / "Builds" / system
    program = build / BUILDS[system]
    if not program.exists() or not (build / "ProjectZ_Data").is_dir():
        sys.exit(f"There is no complete build in {build}. In Unity, run Project Z > Build Both.")
    # Not of the program itself, which Unity copies with its old date.
    if max(path.stat().st_mtime for path, _ in files_of(build)) < last_change():
        print(f"WARNING: the {system} build is older than the last commit of the game. Build it again.")

    folder = f"ProjectZ-{version}-{system}"
    target = ROOT / "Builds/Release" / (folder + (".tar.gz" if system == "Linux" else ".zip"))
    target.parent.mkdir(parents=True, exist_ok=True)
    # Under another name first, so that a stopped run leaves no broken file for players.
    unfinished = target.with_name(target.name + ".part")
    if system == "Linux":
        with tarfile.open(unfinished, "w:gz") as archive:
            for path, name in list(files_of(build)) + texts:
                info = archive.gettarinfo(path, f"{folder}/{name}")
                info.mode = 0o755 if path == program else 0o644
                # Not the name of whoever packed it.
                info.uid = info.gid = 0
                info.uname = info.gname = ""
                with open(path, "rb") as file:
                    archive.addfile(info, file)
    else:
        with zipfile.ZipFile(unfinished, "w", zipfile.ZIP_DEFLATED) as archive:
            for path, name in list(files_of(build)) + texts:
                archive.write(path, f"{folder}/{name}")
    unfinished.replace(target)
    print(f"{target.relative_to(ROOT)}   {target.stat().st_size / 1e6:.0f} MB")


def main():
    version = read_version()
    guide = ROOT / "Builds/Release/README.txt"
    guide.parent.mkdir(parents=True, exist_ok=True)
    text = (ROOT / "tools/release/README.txt").read_text(encoding="utf-8").replace("{version}", version)
    # Old versions of Notepad need this kind of line end.
    guide.write_text(text, encoding="utf-8", newline="\r\n")
    texts = [(guide, "README.txt"), (ROOT / "ASSET_LICENSES.md", "LICENSES.md"),
             (ROOT / "Assets/_Project/Fonts/OFL.txt", "OFL.txt")]
    for system in BUILDS:
        pack(system, version, texts)


if __name__ == "__main__":
    main()
