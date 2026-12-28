"""Downloads the free recordings listed in ASSET_LICENSES.md and sorts them into Assets/_Project/Audio.

Usage: python3 tools/audio/fetch_recordings.py
Then run Project Z > Use Recorded Sounds in Unity. Needs only Python. Safe to run again.
Kenney's site has no lasting link, so its two packs are taken from your Downloads folder.
The gun recordings are one download of 194 MB, which is kept for the next time.
"""
import array
import fnmatch
import io
import os
import re
import shutil
import struct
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
    ("scream_horror1_0.mp3", [("Scream", r".")]),
    ("qubodup-DoorSet.7z", [("DoorOpen", r"open"), ("DoorClose", r"clos|slam|shut")]),
    ("glass_breaking.wav", [("GlassSmash", r".")]),
    ("swishes.zip", [("Swish", r".")]),
    ("sword_-_starninjas_1.zip", [("Blade", r".")]),
]
# Folder, names of real guns to look for, and seconds to keep of one shot.
GUNS = "Prepared%20SFX%20Library.7z"
SHOTS = [
    ("ShotPistol", r"1911|walther|ppq|bersa", 0.8),
    ("ShotSmg", r"ppsh|carlgustav|gustav|m45b?smg", 0.45),
    ("ShotShotgun", r"benelli|nova|charlesdaly|model12|shotgun|12ga", 1.2),
    ("ShotRifle", r"tikka|mosin|savage|springfield1917", 1.3),
    ("ShotAssault", r"ar15|ak47", 0.55),
]
SHOTS_PER_GUN = 4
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
            expected = response.headers.get("Content-Length")
            if expected and len(data) != int(expected):
                raise OSError("the download stopped early")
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


def read_7z(path, keep_folders=False):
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
                            label = os.path.relpath(os.path.join(parent, name), folder) if keep_folders else name
                            found.append((label, f.read()))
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


def read_wav(data):
    """Returns the rate, one channel in 16 bits, and all text around the sound. Reads PCM of 16 to 32 bits."""
    if data[:4] != b"RIFF" or data[8:12] != b"WAVE":
        return None
    rate = channels = width = 0
    sound, text = b"", []
    at = 12
    while at + 8 <= len(data):
        kind, size = data[at:at + 4], struct.unpack("<I", data[at + 4:at + 8])[0]
        body = data[at + 8:at + 8 + size]
        if kind == b"fmt ":
            code, channels, rate, _, _, bits = struct.unpack("<HHIIHH", body[:16])
            # The extended header has the real code further on. 1 is plain numbers.
            if code == 0xFFFE:
                code = struct.unpack("<H", body[24:26])[0]
            width = bits // 8
            if code != 1 or width not in (2, 3, 4):
                return None
        elif kind == b"data":
            sound = body
        else:
            text.append(body.decode("latin-1"))
        at += 8 + size + size % 2
    if not sound or not rate:
        return None
    # The two highest bytes of the first channel.
    step = width * channels
    count = len(sound) // step
    pairs = bytearray(count * 2)
    pairs[0::2] = sound[width - 2:count * step:step]
    pairs[1::2] = sound[width - 1:count * step:step]
    samples = array.array("h", bytes(pairs))
    if sys.byteorder == "big":
        samples.byteswap()
    return rate, samples, " ".join(text)


def cut_shot(rate, samples, seconds):
    """Returns the first shot as a WAV, without what comes before and without the next shot."""
    peak = max(max(samples), -min(samples))
    if peak < 1000:
        return None
    first = next(i for i, v in enumerate(samples) if abs(v) > peak * 0.35)
    start = max(0, first - rate * 3 // 1000)
    end = min(len(samples), start + int(seconds * rate))

    # The next shot is where it gets loud again after having been quiet.
    block = rate // 100
    was_quiet = False
    for at in range(first + block * 5, end - block, block):
        level = max(abs(v) for v in samples[at:at + block])
        if level < peak * 0.12:
            was_quiet = True
        elif was_quiet and level > peak * 0.35:
            end = at - block
            break

    # Half the rate is plenty, and Unity then loads it faster.
    shot = samples[start:end]
    if rate > 48000:
        shot = array.array("h", ((shot[i] + shot[i + 1]) // 2 for i in range(0, len(shot) - 1, 2)))
        rate //= 2
    gain = 31000 / max(1, max(max(shot), -min(shot)))
    fade = max(1, len(shot) // 3)
    shot = array.array("h", (
        int(v * gain * min(1.0, (len(shot) - i) / fade)) for i, v in enumerate(shot)))
    if sys.byteorder == "big":
        shot.byteswap()
    out = io.BytesIO()
    with wave.open(out, "wb") as target:
        target.setnchannels(1)
        target.setsampwidth(2)
        target.setframerate(rate)
        target.writeframes(shot.tobytes())
    return out.getvalue()


def sort_guns(path):
    """Finds each gun by its folder, its file name or the description inside the file."""
    recordings = []
    for name, data in read_7z(path, keep_folders=True):
        wav = read_wav(data)
        if wav:
            recordings.append((name, *wav))
    for group, pattern, seconds in SHOTS:
        found = [r for r in recordings if re.search(pattern, plain(r[0]))] \
            or [r for r in recordings if re.search(pattern, plain(r[3]))]
        # Close ones are clear. The game adds its own echo.
        close = [r for r in found if not re.search(r"far|distan|medium|behind|suppress", r[0], re.I)] or found
        cuts = [cut_shot(rate, samples, seconds) for _, rate, samples, _ in close[:SHOTS_PER_GUN]]
        cuts = [cut for cut in cuts if cut]
        for i, cut in enumerate(cuts):
            write(group, f"{group}_{i + 1}.wav", cut)
        if not cuts:
            problems.append(f"{group}: no recording matches '{pattern}'. Send this list to whoever maintains this "
                            "script: " + ", ".join(name for name, *_ in recordings[:80]))


def plain(text):
    return re.sub(r"[^a-z0-9]", "", text.lower())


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

    path = download(GUNS)
    if path:
        print("Cutting single shots out of the gun recordings")
        sort_guns(path)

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
