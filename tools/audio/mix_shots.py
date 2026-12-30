"""Mixes one sound for each gun out of the recorded shots, so that every gun is easy to tell from the others.

Usage: python3 tools/audio/mix_shots.py
Needs numpy. Reads Audio/Shot*, which tools/audio/fetch_recordings.py makes, and writes Audio/Gun*. The recording gives the
crack. A low boom and the first echo below it grow with the power of the gun.
"""
import os
import wave

import numpy as np

from generate_sounds import RATE, band, decay, norm, sweep, times

AUDIO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Audio")
rng = np.random.default_rng(11)

# Name, recordings, speed of the recording, length, pitch and length of the boom, its share, share of the echo, loudness.
GUNS = [
    ("GunSmg", "ShotSmg", 1.12, 0.32, 95, 0.03, 0.35, 0.10, 0.62),
    ("GunPistol", "ShotPistol", 1.0, 0.55, 78, 0.05, 0.55, 0.18, 0.72),
    ("GunAssault", "ShotAssault", 0.95, 0.6, 62, 0.07, 0.8, 0.22, 0.82),
    ("GunShotgun", "ShotShotgun", 0.9, 1.15, 46, 0.13, 1.25, 0.34, 0.93),
    ("GunRifle", "ShotRifle", 0.95, 1.4, 52, 0.11, 1.0, 0.4, 0.92),
    ("GunSniper", "ShotRifle", 0.74, 2.3, 36, 0.2, 1.6, 0.6, 1.0),
]


def read(path):
    with wave.open(path, "rb") as f:
        data = np.frombuffer(f.readframes(f.getnframes()), "<i2").astype(float) / 32768
        data = data.reshape(-1, f.getnchannels()).mean(axis=1)
        rate = f.getframerate()
    return np.interp(np.arange(int(len(data) * RATE / rate)) * rate / RATE, np.arange(len(data)), data)


def recordings(folder):
    """The long ones. The short ones only have the first moment."""
    files = [os.path.join(AUDIO, folder, name) for name in sorted(os.listdir(os.path.join(AUDIO, folder))) if name.endswith(".wav")]
    longest = max(map(os.path.getsize, files))
    return [read(path) for path in files if os.path.getsize(path) > longest / 2]


def mix(source, speed, seconds, pitch, boom, low, echo):
    t = times(seconds)
    at = np.arange(len(t)) * speed
    crack = norm(np.interp(at, np.arange(len(source)), source, right=0))
    crack = crack[max(0, int(np.argmax(np.abs(crack) > 0.2)) - 40):]
    crack = np.pad(crack, (0, len(t) - len(crack)))
    # Driven hard: a small speaker cannot play the lowest tones, but it plays their overtones.
    thump = np.tanh(sweep(t, pitch * 3.2, pitch, 0.035) * 5) * decay(t, boom, 0.002)
    thump = norm(band(thump, 110, 1800))
    air = norm(band(rng.standard_normal(len(t)), max(140, pitch * 3), 2600)) * decay(t, seconds * 0.2, 0.004)
    return np.tanh((crack * 1.3 + thump * low + air * echo) * 1.7)


def main():
    for name, folder, speed, seconds, pitch, boom, low, echo, peak in GUNS:
        os.makedirs(os.path.join(AUDIO, name), exist_ok=True)
        sources = recordings(folder)
        for i in range(1, 4):
            # Small differences, or a row of shots would sound like a machine.
            signal = norm(mix(sources[i % len(sources)], speed * (1 + 0.035 * (i - 2)), seconds, pitch, boom, low, echo))
            signal[-600:] *= np.linspace(1, 0, 600)
            with wave.open(os.path.join(AUDIO, name, f"{name}_{i}.wav"), "wb") as f:
                f.setnchannels(1)
                f.setsampwidth(2)
                f.setframerate(RATE)
                f.writeframes((signal * peak * 32767).astype("<i2").tobytes())
        print(name)


if __name__ == "__main__":
    main()
