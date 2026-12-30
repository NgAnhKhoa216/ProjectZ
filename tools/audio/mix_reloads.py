"""Puts single clicks and clacks together to one reload for each gun, in step with the hands in BodyMotion.cs.

Usage: python3 tools/audio/mix_reloads.py [folder with sounds of your own]
Needs numpy and ffmpeg. It runs mix_shots.py first, and adds the pump or bolt to the shots of three guns.

Without a folder it uses the free recordings and writes to Audio, for everybody.
With a folder it takes NAME_shot.mp3, NAME_reload.mp3 (a whole reload) or NAME_action.mp3 (one pump, bolt or slide), and
writes to Audio/MyGuns, which wins over the others. That one is not in git: most sites, like ElevenLabs, allow their
sounds in a game, but not as files that anybody can download. NAME is Pistol, Smg, Shotgun, Rifle, Assault or Sniper.
ChainsawIdle.mp3 and ChainsawRun.mp3 are loops.
"""
import os
import subprocess
import sys
import wave

import numpy as np

import mix_shots
from generate_sounds import RATE, norm

AUDIO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Audio")
SOUNDS = (".mp3", ".wav", ".ogg")
# Must be the same as in PlayerFigure.cs.
CYCLE_START, CYCLE_END = 0.3, 0.85
# Seconds of a reload and between shots, as in PrototypeSetup.cs. The speed of the parts: a heavy gun is lower.
GUNS = {
    "Pistol": ("magazine", 1.4, 0, 1.0),
    "Smg": ("magazine", 1.8, 0, 0.9),
    "Assault": ("magazine", 2.1, 0, 0.76),
    "Shotgun": ("shells", 2.2, 0.85, 1.0),
    "Rifle": ("bolt", 2.6, 1.1, 0.9),
    "Sniper": ("bolt", 3.2, 1.7, 0.72),
}


def read(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(RATE), "-f", "s16le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, "<i2").astype(float) / 32768


def cut(name, start=0.0, end=99.0):
    part = norm(read(os.path.join(AUDIO, name))[int(start * RATE):int(end * RATE)])
    part[-300:] *= np.linspace(1, 0, 300)
    return trim(part)


def trim(sound):
    """Without the silence before it, so that it starts when it should."""
    return sound[max(0, int(np.argmax(np.abs(sound) > 0.15 * np.abs(sound).max())) - 60):]


def put(out, sound, at, loud=1.0, speed=1.0):
    sound = np.interp(np.arange(0, len(sound), speed), np.arange(len(sound)), sound)
    start = int(at * RATE)
    sound = sound[:len(out) - start]
    out[start:start + len(sound)] += sound * loud


def write(folder, name, sound, peak, fade=400):
    os.makedirs(folder, exist_ok=True)
    sound = norm(sound)
    if fade:
        sound[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((sound * peak * 32767).astype("<i2").tobytes())


def reload(kind, seconds, speed, action):
    out = np.zeros(int((seconds + 0.25) * RATE))
    if kind == "shells":
        for i in range(4):
            shell = cut("ReloadShotgun/First_Shell.mp3", 0.35, 0.6)
            put(out, shell, seconds * 0.8 * (i + 0.8) / 4, 0.55, 1.15 + 0.04 * (i % 3))
        put(out, action, seconds * 0.87, 1.0, speed)
    elif kind == "bolt":
        put(out, cut("Gun/metalLatch.ogg"), seconds * 0.04, 0.6, speed)
        put(out, cut("Magazine/clipload1.wav"), seconds * 0.12, 0.55, speed)
        for at in (0.48, 0.75):
            for i in range(3):
                put(out, cut("Ammo/singlebullet1.wav"), seconds * at + i * 0.07, 0.5, speed * (1 + 0.08 * i))
        put(out, action, seconds * 0.85, 1.0, speed)
    else:
        put(out, cut("Gun/metalClick.ogg", 0.05, 0.2), seconds * 0.07, 0.5, speed)
        put(out, cut("Magazine/clipload2.wav"), seconds * 0.12, 0.5, speed * 0.85)
        put(out, cut("ReloadPistol/reload.wav", 0.58, 0.78), seconds * 0.62, 0.9, speed)
        put(out, action, seconds * 0.84, 1.0, speed)
    return out


def with_action(shot, action, between, speed):
    """The pump or bolt after a shot, much quieter than the shot itself."""
    start = CYCLE_START + (between * CYCLE_END - CYCLE_START) * 0.25
    out = np.zeros(max(len(shot), int((start + 0.7) * RATE)))
    put(out, shot, 0)
    put(out, action, start, 0.3, speed)
    return out


def main():
    own = sys.argv[1] if len(sys.argv) > 1 else None
    target = os.path.join(AUDIO, "MyGuns") if own else AUDIO
    if not own:
        mix_shots.main()

    def mine(name):
        paths = [os.path.join(own, name + end) for end in SOUNDS] if own else []
        path = next(filter(os.path.exists, paths), None)
        return norm(trim(read(path))) if path else None

    for gun, (kind, seconds, between, speed) in GUNS.items():
        shot, whole, action = mine(gun + "_shot"), mine(gun + "_reload"), mine(gun + "_action")
        if own and shot is None and whole is None and action is None:
            continue
        own_action = action is not None
        if not own_action:
            action = cut("RackShotgun/Rack.mp3", 0.55, 1.1) if kind == "shells" else cut("ReloadPistol/reload.wav", 1.0, 1.35)
        pace = 1.0 if own_action else speed
        if whole is not None:
            # As long as the movement of the hands.
            write(os.path.join(target, "Load" + gun), "Load" + gun, np.interp(np.linspace(0, len(whole) - 1, int(seconds * RATE)), np.arange(len(whole)), whole), 0.8)
        elif not own or own_action:
            write(os.path.join(target, "Load" + gun), "Load" + gun, reload(kind, seconds, pace, action), 0.8)

        folder = os.path.join(AUDIO, "Gun" + gun)
        for name in sorted(n for n in os.listdir(folder) if n.endswith(".wav")):
            i = int(name[-5])
            source = np.interp(np.arange(0, len(shot), 1 + 0.035 * (i - 2)), np.arange(len(shot)), shot) if shot is not None else read(os.path.join(folder, name))
            if shot is None and (own or not between):
                continue
            peak = np.abs(source).max() if shot is None else 0.93
            write(os.path.join(target, "Gun" + gun), name[:-4], with_action(source, action, between, pace) if between else source, peak)
        print(gun)

    for name in ("ChainsawIdle", "ChainsawRun"):
        loop = mine(name)
        if loop is None:
            continue
        # The end fades into the start.
        fade = min(len(loop) // 4, RATE // 2)
        loop[:fade] = loop[:fade] * np.linspace(0, 1, fade) ** 0.5 + loop[-fade:] * np.linspace(1, 0, fade) ** 0.5
        folder = os.path.join(target, name)
        write(folder, name, loop[:-fade], 0.85, 0)
        print(name)


if __name__ == "__main__":
    main()
