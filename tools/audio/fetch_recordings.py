"""Downloads the free recordings listed in ASSET_LICENSES.md and sorts them into Assets/_Project/Audio.

Usage: python3 tools/audio/fetch_recordings.py
Then run Project Z > Use Recorded Sounds in Unity. Needs only Python. Safe to run again.
Kenney's site has no lasting link, so its two packs are taken from your Downloads folder.
"""
import fnmatch
import io
import os
import re
import shutil
import subprocess
import sys
import tempfile
import urllib.request
import wave
import zipfile

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Audio")
CACHE = os.path.join(os.path.expanduser("~"), ".cache", "projectz-sounds")
DOWNLOADS = os.path.join(os.path.expanduser("~"), "Downloads")
OGA = "https://opengameart.org/sites/default/files/"
SOUND = re.compile(r"\.(wav|ogg|mp3|aiff?|flac)$", re.I)

# Where each folder gets its sounds: archive, then a pattern for the file names inside.
ONLINE = [
    ("zombies.zip", [("Zombies", r".")]),
    ("crunch_-_tito.zip", [("Eat", r".")]),
    ("qubodup-bottle-and-drink-sounds.7z", [("Drink", r"drink|gulp|swallow|sip"),
                                             ("Bottle", r"bottle|shake|cap|open|slosh")]),
    ("shotgunsounds.zip", [("ReloadShotgun", r"shell|load|insert"), ("RackShotgun", r"pump|rack|cock|slide")]),
    ("reload.wav", [("ReloadPistol", r".")]),
    ("singlebullet1.wav", [("Ammo", r".")]),
    ("clipload1.wav", [("Magazine", r".")]),
    ("clipload2.wav", [("Magazine", r".")]),
    ("craft_0.ogg", [("Craft", r".")]),
    ("dog_0.7z", [("Wolf", r".")]),
    # It holds every growl twice. The other copies are FLAC.
    ("bear.zip", [("Bear", r"\.ogg$")]),
]
GRUNTS = "death%20pain%20grunts.wav"
KENNEY = [
    ("kenney_impact-sounds*.zip", "https://kenney.nl/assets/impact-sounds", [
        ("Footsteps", r"footstep_concrete"), ("Punch", r"impactPunch_medium"), ("Can", r"impactTin_medium"),
        ("Wood", r"impactWood_(light|medium)"), ("Metal", r"impactMetal_light")]),
    ("kenney_rpg-audio*.zip", "https://kenney.nl/assets/rpg-audio", [
        ("Cloth", r"^cloth\d"), ("Bandage", r"clothBelt"), ("Gun", r"metalLatch|metalClick")]),
]

problems = []


def download(name):
    """Returns the cached file, or None when it cannot be fetched."""
    path = os.path.join(CACHE, name.replace("%20", "_"))
    if os.path.exists(path):
        return path
    print("Downloading", name)
    try:
        request = urllib.request.Request(OGA + name, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(request, timeout=60) as response:
            data = response.read()
    except OSError as error:
        problems.append(f"Could not download {OGA + name} ({error}). Save it as {path} and run this again.")
        return None
    with open(path, "wb") as f:
        f.write(data)
    return path


def read_sounds(path):
    """Returns (file name, bytes) for every sound in an archive, or for the file itself."""
    if path.endswith(".zip"):
        with zipfile.ZipFile(path) as archive:
            names = [n for n in archive.namelist() if SOUND.search(n) and "__MACOSX" not in n]
            return [(os.path.basename(n), archive.read(n)) for n in sorted(names)]
    if path.endswith(".7z"):
        return read_7z(path)
    with open(path, "rb") as f:
        return [(os.path.basename(path), f.read())]


def read_7z(path):
    tools = [["bsdtar", "-xf", path, "-C"], ["7z", "x", "-y", path], ["7zz", "x", "-y", path], ["7za", "x", "-y", path]]
    for tool in tools:
        if not shutil.which(tool[0]):
            continue
        with tempfile.TemporaryDirectory() as folder:
            command = tool + ([folder] if tool[0] == "bsdtar" else [f"-o{folder}"])
            if subprocess.run(command, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode != 0:
                continue
            found = []
            for parent, _, files in os.walk(folder):
                for name in files:
                    if SOUND.search(name):
                        with open(os.path.join(parent, name), "rb") as f:
                            found.append((name, f.read()))
            return sorted(found)
    problems.append(f"Nothing here can open {path}. Install 7zip (sudo apt install 7zip) and run this again.")
    return []


def write(group, name, data):
    folder = os.path.join(ROOT, group)
    os.makedirs(folder, exist_ok=True)
    name = re.sub(r"[^A-Za-z0-9._-]+", "_", name)
    if name.lower().endswith(".flac"):
        # Unity cannot be relied on to read FLAC.
        target = os.path.join(folder, name[:-5] + ".wav")
        if not shutil.which("ffmpeg"):
            problems.append(f"{name} needs ffmpeg to be converted (sudo apt install ffmpeg).")
            return
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", "pipe:0", target], input=data, check=False)
        return
    with open(os.path.join(folder, name), "wb") as f:
        f.write(data)


def sort_into(path, groups):
    sounds = read_sounds(path)
    for group, pattern in groups:
        picked = [s for s in sounds if re.search(pattern, s[0], re.I)]
        if not picked and sounds:
            problems.append(f"{group}: no name in {os.path.basename(path)} matches '{pattern}'. It holds: "
                            + ", ".join(name for name, _ in sounds[:40]))
        for name, data in picked:
            write(group, name, data)


def split_grunts(data):
    """The pain sounds are one long recording. Cuts it at the pauses, and returns (seconds, wav bytes)."""
    with wave.open(io.BytesIO(data)) as source:
        params = source.getparams()
        frames = source.readframes(params.nframes)
    size = params.sampwidth * params.nchannels
    step = params.framerate // 50
    # The top byte of the first channel is enough to tell a voice from silence. In 8 bits it is unsigned.
    top = params.sampwidth - 1
    levels = []
    for start in range(0, params.nframes - step, step):
        values = frames[start * size + top:(start + step) * size:size]
        if params.sampwidth == 1:
            levels.append(max(abs(v - 128) for v in values))
        else:
            levels.append(max(v if v < 128 else 255 - v for v in values))
    if not levels:
        return []
    limit = max(3, max(levels) * 0.1)

    parts, begin, quiet = [], None, 0
    for i, level in enumerate(levels + [0] * 20):
        if level > limit:
            begin = i if begin is None else begin
            quiet = 0
        elif begin is not None:
            quiet += 1
            if quiet >= 12:
                end = i - quiet + 4
                if end - begin >= 8:
                    parts.append((max(0, begin - 1), end))
                begin = None

    result = []
    for begin, end in parts:
        out = io.BytesIO()
        with wave.open(out, "wb") as target:
            target.setparams(params)
            target.writeframes(frames[begin * step * size:end * step * size])
        result.append(((end - begin) / 50, out.getvalue()))
    return result


def main():
    os.makedirs(CACHE, exist_ok=True)
    for name, groups in ONLINE:
        path = download(name)
        if path:
            sort_into(path, groups)

    path = download(GRUNTS)
    if path:
        with open(path, "rb") as f:
            grunts = sorted(split_grunts(f.read()))
        # The longest one is somebody dying. The others up to 1.2 seconds are pain.
        for i, (seconds, data) in enumerate(g for g in grunts[:-1] if g[0] <= 1.2):
            write("Hurt", f"hurt_{i + 1:02}.wav", data)
        if grunts:
            write("Death", "death.wav", grunts[-1][1])

    for pattern, page, groups in KENNEY:
        found = [os.path.join(DOWNLOADS, n) for n in os.listdir(DOWNLOADS) if fnmatch.fnmatch(n, pattern)] \
            if os.path.isdir(DOWNLOADS) else []
        if found:
            sort_into(max(found, key=os.path.getmtime), groups)
        else:
            problems.append(f"Not in {DOWNLOADS}: {pattern}. Download it from {page} and run this again.")

    print("\nSounds in place:")
    for group in sorted(os.listdir(ROOT)):
        folder = os.path.join(ROOT, group)
        if os.path.isdir(folder):
            print(f"  {group:14} {sum(1 for n in os.listdir(folder) if SOUND.search(n))}")
    if problems:
        print("\nTo fix:")
        for problem in problems:
            print(" -", problem)
        sys.exit(1)
    print("\nNow run Project Z > Use Recorded Sounds in Unity.")


if __name__ == "__main__":
    main()
