"""Makes every sound of the prototype from scratch, so none needs a licence.

Usage: python3 tools/audio/generate_sounds.py [output folder]
Needs numpy. The same seed gives the same files. Replace any WAV with a better one of the same name.
"""
import os
import sys
import wave

import numpy as np

RATE = 44100
LOOP_RATE = 22050
LOOP_SECONDS = 24
rng = np.random.default_rng(7)


def times(seconds, rate=RATE):
    return np.arange(int(seconds * rate)) / rate


def noise(seconds):
    return rng.standard_normal(int(seconds * RATE))


def band(signal, low, high, rate=RATE):
    """Keeps a frequency band, with soft edges."""
    spectrum = np.fft.rfft(signal)
    f = np.fft.rfftfreq(len(signal), 1 / rate)
    keep = 1 / (1 + (low / np.maximum(f, 1e-3)) ** 4) / (1 + (f / high) ** 4)
    return np.fft.irfft(spectrum * keep, len(signal))


def decay(t, seconds, attack=0.001):
    return np.minimum(t / attack, 1) * np.exp(-t / seconds)


def sweep(t, start, end, seconds):
    """A sine that slides from one pitch to another."""
    f = end + (start - end) * np.exp(-t / seconds)
    return np.sin(2 * np.pi * np.cumsum(f) / RATE)


def shot(seconds, crack, thump, tail, brightness):
    t = times(seconds)
    s = band(noise(seconds), 300, brightness) * decay(t, crack) * 1.6
    s += sweep(t, thump * 3, thump, 0.03) * decay(t, crack * 2.5) * 1.3
    s += band(noise(seconds), 80, 1400) * decay(t, tail) * 0.45
    return np.tanh(s * 1.6)


def echoes(seconds, delays, fade, low, high):
    """A gunshot thrown back by surfaces after these delays, each time weaker."""
    out = np.zeros(int(seconds * RATE))
    for i, delay in enumerate(delays):
        start = int(delay * RATE)
        t = times(seconds - delay)[: len(out) - start]
        # Each time a little longer and duller than before.
        knock = band(rng.standard_normal(len(t)), low, high / (1 + 0.35 * i)) * decay(t, 0.012 + 0.012 * i)
        out[start:start + len(t)] += knock * fade ** i
    return out


def tail_room():
    t = times(0.5)
    return echoes(0.5, [0.004, 0.007, 0.011, 0.016, 0.022, 0.03], 0.85, 200, 5000) \
        + band(noise(0.5), 180, 3800) * decay(t, 0.075) * 0.9


def tail_hall():
    t = times(1.7)
    return echoes(1.7, [0.02, 0.034, 0.051, 0.073, 0.1], 0.85, 120, 3200) \
        + band(noise(1.7), 90, 2400) * decay(t, 0.36, 0.015) * 0.75


def tail_street():
    t = times(1.4)
    return echoes(1.4, [0.075, 0.13, 0.21, 0.34, 0.5], 0.6, 150, 2600) \
        + band(noise(1.4), 120, 1300) * decay(t, 0.25, 0.05) * 0.22


def tail_field():
    t = times(2.4)
    # Nothing nearby: only a low roll from far away that comes and goes.
    roll = 0.6 + 0.4 * np.sin(2 * np.pi * 2.3 * t + 1) * np.sin(2 * np.pi * 0.9 * t)
    return band(noise(2.4), 60, 520) * decay(t, 0.55, 0.16) * roll


def heartbeat():
    """Two low thumps, the second one weaker."""
    t = times(0.5)
    out = np.zeros(len(t))
    for start, level in ((0.0, 1.0), (0.17, 0.65)):
        part = t[: len(t) - int(start * RATE)]
        # The first moments of a sine that gets lower, with a few overtones for small speakers.
        thump = np.sin(2 * np.pi * (46 * part + 14 * (1 - np.exp(-part * 18)) / 18)) + 0.35 * np.sin(2 * np.pi * 112 * part)
        out[int(start * RATE):] += thump * decay(part, 0.05) * level
    return out


def glass():
    """A hard knock, and then many small pieces that ring and fall."""
    t = times(1.3)
    out = band(noise(1.3), 1800, 12000) * decay(t, 0.05) * 1.4
    for _ in range(70):
        start = int((rng.random() ** 2.2) * 0.95 * RATE)
        ring = t[: len(t) - start]
        pitch = 2200 + 6500 * rng.random()
        out[start:] += np.sin(2 * np.pi * pitch * ring) * decay(ring, 0.012 + 0.05 * rng.random()) * (0.1 + 0.3 * rng.random())
    # Pushed hard, because the peaks are short and the rest would drown in other sounds.
    return np.tanh(out * 2.5)


def burst():
    t = times(1.1)
    boom = sweep(t, 130, 38, 0.06) * decay(t, 0.22) * 2 + band(noise(1.1), 60, 900) * decay(t, 0.12) * 2
    drops = band(noise(1.1), 700, 3000) * decay(np.maximum(t - 0.08, 0), 0.25) * np.interp(
        t, np.linspace(0, 1.1, 60), rng.random(60) ** 3)
    return np.tanh(boom + drops * 1.4)


def click(at, seconds, low, high, strength):
    t = times(seconds) - at
    on = t >= 0
    return band(noise(seconds), low, high) * np.where(on, np.exp(-np.maximum(t, 0) / 0.012), 0) * strength


def voice(seconds, pitch, formants, breath, rough=0.0, attack=0.08, release=0.25):
    """A throat: a buzzing source shaped by resonances. pitch maps 0..1 of the length to Hz."""
    t = times(seconds)
    wobble = np.interp(t, np.linspace(0, seconds, int(seconds * 18) + 2),
                       rng.normal(0, 0.05, int(seconds * 18) + 2))
    phase = np.cumsum(pitch(t / seconds) * (1 + wobble)) / RATE
    source = 2 * (phase % 1) - 1 + noise(seconds) * breath
    if rough:
        source *= 1 - rough * (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(27 + 60 * wobble) / RATE))
    out = sum(band(source, f * 0.85, f * 1.15) * gain for f, gain in formants)
    shape = np.minimum(t / attack, 1) * np.minimum((seconds - t) / release, 1)
    return np.tanh(out / np.max(np.abs(out)) * 1.8) * shape


THROAT = [(420, 1.0), (780, 0.8), (1900, 0.25), (2900, 0.12)]


def footstep():
    t = times(0.16)
    heel = band(noise(0.16), 60, 420) * decay(t, 0.022) * 3
    return heel + band(noise(0.16), 1200, 5000) * decay(np.maximum(t - 0.02, 0), 0.02) * 0.25


def hit():
    t = times(0.22)
    return np.tanh(sweep(t, 190, 60, 0.03) * decay(t, 0.05) * 1.5 + band(noise(0.22), 250, 2200) * decay(t, 0.03) * 2)


def swing():
    t = times(0.28)
    shape = np.sin(np.pi * np.minimum(t / 0.28, 1)) ** 3
    return (band(noise(0.28), 500, 1500) + band(noise(0.28), 1500, 3500) * shape) * shape


def reload():
    return (click(0.03, 0.75, 900, 6000, 1.0) + click(0.10, 0.75, 400, 2500, 0.7)
            + click(0.52, 0.75, 700, 5000, 1.1) + click(0.57, 0.75, 1800, 8000, 0.8))


def rustle():
    t = times(0.35)
    grains = np.interp(t, np.linspace(0, 0.35, 26), rng.random(26) ** 2)
    return band(noise(0.35), 1500, 7000) * grains * np.minimum((0.35 - t) / 0.12, 1)


def use():
    t = times(0.4)
    return (sweep(t, 420, 230, 0.05) * decay(t, 0.05, 0.01)
            + np.where(t > 0.17, sweep(np.maximum(t - 0.17, 0), 360, 190, 0.05)
                       * decay(np.maximum(t - 0.17, 0), 0.06, 0.01), 0) + rustle_tail(t))


def rustle_tail(t):
    return band(noise(len(t) / RATE), 1500, 6000)[: len(t)] * decay(t, 0.12) * 0.15


def level_up():
    t = times(1.5)
    out = np.zeros_like(t)
    for i, f in enumerate([220, 277.2, 329.6, 440]):
        late = np.maximum(t - i * 0.09, 0)
        out += np.where(t >= i * 0.09, np.sin(2 * np.pi * f * late) + 0.3 * np.sin(4 * np.pi * f * late), 0) \
            * decay(late, 0.45, 0.01)
    return out


# Loops: every part repeats a whole number of times, so the end meets the start without a click.

def loop_times():
    return times(LOOP_SECONDS, LOOP_RATE)


def tone(f):
    """The nearest pitch that fits the loop."""
    return np.sin(2 * np.pi * round(f * LOOP_SECONDS) / LOOP_SECONDS * loop_times() + rng.random() * 6.28)


def slow(cycles, low=0.0, high=1.0):
    wave_ = 0.5 + 0.5 * np.sin(2 * np.pi * cycles / LOOP_SECONDS * loop_times() + rng.random() * 6.28)
    return low + (high - low) * wave_


def loop_noise(low, high):
    # Filtering in the frequency domain treats the signal as endless, which is what a loop is.
    return band(rng.standard_normal(LOOP_SECONDS * LOOP_RATE), low, high, LOOP_RATE)


def blizzard():
    """Gusts that howl: a narrow band of noise that goes up and down, over a deep rush."""
    gust = 0.55 + 0.45 * np.sin(2 * np.pi * 2 * np.arange(LOOP_SECONDS * LOOP_RATE) / (LOOP_SECONDS * LOOP_RATE)) * tone(5 / LOOP_SECONDS)
    high = 0.5 + 0.5 * tone(3 / LOOP_SECONDS)
    howl = norm(loop_noise(420, 560)) * high + norm(loop_noise(300, 390)) * (1 - high)
    return norm(norm(loop_noise(90, 700)) * 0.8 * gust + howl * 0.7 * gust ** 2 + norm(loop_noise(1500, 5000)) * 0.12 * gust)


def pour():
    """Fuel that glugs out of a can: a rush, and bubbles that come slower and slower."""
    seconds = 3.2
    t = times(seconds)
    out = band(noise(seconds), 500, 3200) * 0.22 * np.minimum(1, t / 0.25) * np.minimum(1, (seconds - t) / 0.4)
    at = 0.12
    while at < seconds - 0.3:
        length = 0.16
        i = int(at * RATE)
        b = times(length)
        f = 170 + 110 * rng.random()
        glug = np.sin(2 * np.pi * (f * b + 420 * b ** 2)) * decay(b, 0.045, 0.008)
        out[i:i + len(b)] += glug * (0.6 + 0.4 * rng.random())
        at += 0.17 + 0.05 * rng.random() + 0.02 * at
    return out


def hiss(ticks):
    """A dry rattle that swells and dies away, with a little breath behind it."""
    seconds = 1.4
    t = times(seconds)
    swell = np.sin(np.pi * t / seconds) ** 1.5
    out = band(noise(seconds), 900, 2600) * 0.16
    at = 0.0
    while at < seconds - 0.03:
        i = int(at * RATE)
        tick = band(noise(0.024), 1400, 4200) * decay(times(0.024), 0.006, 0.001)
        out[i:i + len(tick)] += tick
        at += 1 / (ticks + 5 * rng.random())
    return out * swell


def grunt(pitch, seconds):
    """A boar: a rough low voice in short pushes."""
    t = times(seconds)
    f = pitch * (1 + 0.25 * np.exp(-t / 0.08)) * (1 + 0.05 * np.sin(2 * np.pi * 27 * t))
    phase = 2 * np.pi * np.cumsum(f) / RATE
    voice = np.sign(np.sin(phase)) * 0.4 + np.sin(phase * 2.02) * 0.3 + band(noise(seconds), 200, 1400) * 0.9
    return band(voice, 90, 1700) * decay(t, seconds * 0.35, 0.015)


def ui_hover():
    t = times(0.07)
    return band(noise(0.07), 1800, 6000) * decay(t, 0.006) + np.sin(2 * np.pi * 1250 * t) * decay(t, 0.012) * 0.35


def ui_click():
    """Like the safety of a gun: two short clicks and a low body."""
    t = times(0.22)
    s = band(noise(0.22), 500, 3500) * decay(t, 0.012) * 1.2 + np.sin(2 * np.pi * 185 * t) * decay(t, 0.05)
    later = int(0.055 * RATE)
    s[later:] += (band(noise(0.22), 900, 5000) * decay(t, 0.01))[:-later] * 0.8
    return s


def norm(signal):
    return signal / np.max(np.abs(signal))


def calm():
    out = tone(55) * slow(2, 0.5) + tone(55.3) * 0.7 + tone(82.4) * slow(3, 0.1, 0.7) + tone(110) * slow(5, 0, 0.35)
    out += tone(130.8) * slow(4, 0, 0.4) + tone(220) * slow(3, 0.05, 0.35) + tone(329.6) * slow(5, 0, 0.2)
    return out + norm(loop_noise(100, 500)) * slow(2, 0.1, 0.4)


def danger():
    t = loop_times()
    beat = t % 0.6
    pulse = np.sin(2 * np.pi * (46 * beat + 6 * (1 - np.exp(-beat / 0.03)))) * np.exp(-beat / 0.13)
    second = (t + 0.45) % 1.2
    pulse += 0.6 * np.sin(2 * np.pi * 58 * second) * np.exp(-second / 0.1)
    drone = tone(55) + tone(58.3) * 0.8 + tone(116.5) * slow(6, 0, 0.5) + tone(174.6) * slow(8, 0, 0.3)
    return pulse * 2.2 + drone * 0.5 + norm(loop_noise(150, 900)) * slow(10, 0, 0.35)


def wind(low, high, gusts):
    return norm(loop_noise(low, high)) * slow(gusts, 0.25) * slow(gusts + 2, 0.5)


def night():
    t = loop_times()
    out = wind(70, 380, 3)
    for f, period, offset in [(4180, 1.2, 0.1), (3920, 1.6, 0.7), (4420, 2.4, 1.3)]:
        chirp = (t + offset) % period
        out += np.sin(2 * np.pi * f * chirp) * (chirp < 0.28) * np.sin(np.pi * chirp / 0.04) ** 2 * 0.07
    return out


def rain():
    out = norm(loop_noise(500, 7000)) * slow(3, 0.75) + norm(loop_noise(120, 500)) * 0.5
    # Single drops close by.
    for start in rng.integers(0, len(out) - 400, LOOP_SECONDS * 30):
        t = np.arange(400) / LOOP_RATE
        out[start:start + 400] += np.sin(2 * np.pi * rng.uniform(900, 3200) * t) * np.exp(-t / 0.004) * rng.uniform(0.1, 0.6)
    return out


def fire():
    out = norm(loop_noise(60, 420)) * slow(5, 0.4) * 0.5
    for start in rng.integers(0, len(out) - 500, LOOP_SECONDS * 9):
        t = np.arange(500) / LOOP_RATE
        out[start:start + 500] += rng.standard_normal(500) * np.exp(-t / rng.uniform(0.001, 0.006)) * rng.uniform(0.2, 1)
    return out


def thunder(seconds, crack):
    t = times(seconds)
    s = band(noise(seconds), 25, 160) * decay(t, seconds / 4, 0.05) * 3 + band(noise(seconds), 200, 4000) * decay(t, 0.12) * crack
    # It rolls.
    for start in np.sort(rng.uniform(0.2, seconds * 0.6, 5)):
        late = np.maximum(t - start, 0)
        s += band(noise(seconds), 30, 260) * decay(late, 0.35, 0.08) * (t > start) * rng.uniform(0.8, 2)
    return s


def cough(pitch):
    t = times(0.95)
    s = np.zeros_like(t)
    for start, loud in [(0.0, 1.0), (0.32, 0.8), (0.56, 0.6)]:
        late = np.maximum(t - start, 0)
        burst = band(noise(0.95), 350, 3200) + 0.7 * band(noise(0.95), 150, 700) + 0.35 * np.sign(np.sin(2 * np.pi * pitch * late))
        s += burst * decay(late, 0.055, 0.006) * (t > start) * loud
    return band(s, 120, 3500)


def engine():
    out = np.zeros(LOOP_SECONDS * LOOP_RATE)
    for i, loud in enumerate([1.0, 0.75, 0.5, 0.42, 0.25, 0.2, 0.12], 1):
        out += tone(31 * i) * loud
    # Four strokes that are not quite alike.
    out *= 0.72 + 0.28 * tone(15.5)
    return norm(out) + norm(loop_noise(80, 700)) * 0.22 * (0.6 + 0.4 * tone(62))


def crash(seed_low):
    t = times(1.1)
    s = band(noise(1.1), 60, 500) * decay(t, 0.09) * 2.2 + band(noise(1.1), 900, 7000) * decay(t, 0.16) * 0.9
    for f in rng.uniform(seed_low, seed_low * 5, 9):
        s += np.sin(2 * np.pi * f * t) * decay(t, rng.uniform(0.05, 0.3)) * 0.22
    return s


def crash_wood():
    t = times(1.0)
    s = band(noise(1.0), 50, 320) * decay(t, 0.11) * 2.6
    # The trunk cracks a few times.
    for start in (0.0, 0.05, 0.13, 0.24, 0.38):
        late = np.maximum(t - start, 0)
        s += band(noise(1.0), 500, 3200) * decay(late, 0.022, 0.001) * (t >= start) * rng.uniform(0.6, 1.5)
    return s


def crash_stone():
    t = times(1.3)
    s = band(noise(1.3), 35, 240) * decay(t, 0.14) * 3.2 + band(noise(1.3), 600, 4000) * decay(t, 0.06) * 0.8
    for start in np.arange(0.12, 0.9, 0.06):
        late = np.maximum(t - start, 0)
        s += band(noise(1.3), 700, 5000) * decay(late, 0.02, 0.001) * (t >= start) * 0.35 * (1 - start)
    return s


def knock_bin():
    t = times(1.5)
    s = band(noise(1.5), 150, 1500) * decay(t, 0.05) * 1.4
    # A hollow can that lands again and again, and cans and bottles.
    for start, loud in ((0.0, 1.0), (0.38, 0.55), (0.62, 0.35), (0.8, 0.22)):
        late = np.maximum(t - start, 0)
        for f in (310, 547, 893, 1420):
            s += np.sin(2 * np.pi * f * late) * decay(late, 0.11, 0.001) * (t >= start) * loud * 0.5
    for start in rng.uniform(0.15, 1.2, 9):
        late = np.maximum(t - start, 0)
        s += np.sin(2 * np.pi * rng.uniform(1800, 5200) * late) * decay(late, 0.04, 0.001) * (t >= start) * 0.22
    return s


def knock_pole():
    t = times(2.0)
    s = band(noise(2.0), 100, 2500) * decay(t, 0.05) * 1.6
    for f, last in ((187, 0.7), (421, 0.5), (766, 0.35), (1290, 0.2)):
        s += np.sin(2 * np.pi * f * t) * decay(t, last) * 0.55
    late = np.maximum(t - 0.95, 0)
    return s + (band(noise(2.0), 120, 1800) * decay(late, 0.06, 0.001) + np.sin(2 * np.pi * 240 * late) * decay(late, 0.2, 0.001)) * (t >= 0.95) * 0.9


def chop():
    t = times(0.45)
    s = band(noise(0.45), 700, 5000) * decay(t, 0.018, 0.001) * 1.6 + band(noise(0.45), 120, 700) * decay(t, 0.05) * 1.8
    for f in rng.uniform(190, 520, 4):
        s += np.sin(2 * np.pi * f * t) * decay(t, 0.06) * 0.5
    return s


def tree_fall():
    seconds = 3.4
    t = times(seconds)
    s = np.zeros_like(t)
    # The trunk creaks faster and faster, then the crown rushes down and hits the ground.
    start = 0.0
    step = 0.16
    while start < 1.25:
        late = np.maximum(t - start, 0)
        s += band(noise(seconds), 300, 2600) * decay(late, 0.03, 0.001) * (t >= start) * rng.uniform(0.6, 1.3)
        start += step
        step = max(0.035, step * 0.87)
    rush = np.clip((t - 0.7) / 0.85, 0, 1) ** 2 * (t < 1.55)
    s += band(noise(seconds), 900, 6000) * rush * 0.7
    late = np.maximum(t - 1.5, 0)
    s += (band(noise(seconds), 30, 200) * decay(late, 0.22, 0.002) * 4 + band(noise(seconds), 400, 4500) * decay(late, 0.3, 0.004) * 1.1) * (t >= 1.5)
    return s


def helicopter():
    t = loop_times()
    # Exactly 11 blades per second, so that the loop fits.
    beat = (t * 11) % 1
    thud = np.exp(-beat / 0.16) * np.minimum(beat / 0.02, 1)
    out = norm(loop_noise(35, 260)) * thud * 1.4 + norm(loop_noise(300, 2600)) * (0.25 + 0.75 * thud) * 0.35
    return out + tone(430) * 0.05 + tone(645) * 0.03 + tone(44) * thud * 0.5


def radio():
    seconds = 2.6
    t = times(seconds)
    s = band(noise(seconds), 900, 4200) * 0.35
    # A voice that nobody can understand, between two beeps.
    for i, start in enumerate(np.arange(0.35, 2.0, 0.17)):
        late = np.maximum(t - start, 0)
        pitch = 120 + 30 * np.sin(i * 1.7)
        buzz = np.sign(np.sin(2 * np.pi * pitch * late)) * (late > 0) * (late < 0.13)
        s += band(buzz, 450 + 130 * (i % 3), 2400) * 0.8
    for start in (0.05, 2.25):
        s += np.sin(2 * np.pi * 1150 * t) * (t > start) * (t < start + 0.12) * 0.6
    return band(s, 400, 3200)


def tail_far():
    """The shot comes back from hills and house fronts, one after the other, and rolls away."""
    seconds = 5.0
    t = times(seconds)
    out = np.zeros(len(t))
    for i, delay in enumerate([0.42, 0.78, 1.25, 1.95, 2.8]):
        part = t[: len(t) - int(delay * RATE)]
        thud = band(rng.standard_normal(len(part)), 45, 620 / (1 + 0.45 * i)) * decay(part, 0.16 + 0.1 * i, 0.02 + 0.015 * i)
        out[int(delay * RATE):] += norm(thud) * 0.72 ** i
    roll = 0.55 + 0.45 * np.sin(2 * np.pi * 1.7 * t) * np.sin(2 * np.pi * 0.6 * t + 1)
    return out + norm(band(noise(seconds), 40, 300)) * decay(np.maximum(t - 0.3, 0), 1.1, 0.4) * roll * 0.6


def menu_music():
    """Slow and sad: a piano over long chords, one minute that ends where it began."""
    beat, chords = 0.8, [(57, 0, 3, 7), (53, 0, 4, 7), (48, 0, 4, 7), (55, 0, 4, 7), (57, 0, 3, 7), (53, 0, 4, 7), (50, 0, 3, 7), (52, 0, 4, 7)]
    bar = beat * 8
    size = int(bar * len(chords) * LOOP_RATE)
    piano, pad = np.zeros(size), np.zeros(size)

    def pitch(note):
        return 440 * 2 ** ((note - 69) / 12)

    def strike(note, at, loud):
        t = np.arange(int(4.5 * LOOP_RATE)) / LOOP_RATE
        f = pitch(note)
        tone_ = sum(np.sin(2 * np.pi * f * k * (1 + 0.0004 * k * k) * t) * np.exp(-t * (0.55 + 0.5 * k)) / k ** 1.5 for k in range(1, 7))
        tone_ *= np.minimum(t / 0.004, 1) * np.minimum((4.5 - t) / 0.3, 1)
        piano[(int(at * LOOP_RATE) + np.arange(len(t))) % size] += tone_ * loud

    # Over the arpeggio, in A minor. None is a rest.
    melody = [76, None, 74, 72, None, 69, None, None, 72, None, None, 71, 69, None, None, None,
              67, None, 72, None, 76, None, 74, None, 74, None, None, 71, None, 67, None, None,
              76, None, 77, 76, None, 72, None, None, 81, None, 79, 77, None, 76, None, None,
              74, None, 77, None, 76, None, 74, None, 71, None, None, 68, None, None, None, None]
    for i, (root, *steps) in enumerate(chords):
        start = i * bar
        strike(root - 12, start, 0.9)
        for j, step in enumerate([0, 2, 1, 2, 0, 2, 1, 2]):
            strike(root + steps[step], start + j * beat + rng.uniform(0, 0.02), 0.34 + (0.1 if j % 4 == 0 else 0))
        for j in range(8):
            note = melody[i * 8 + j]
            if note:
                strike(note, start + j * beat + rng.uniform(0, 0.03), 0.62)
        length = int((bar + 2.4) * LOOP_RATE)
        t = np.arange(length) / LOOP_RATE
        shape = np.minimum(t / 2.4, 1) * np.minimum((bar + 2.4 - t) / 2.4, 1)
        strings = sum(np.sin(2 * np.pi * pitch(root + step - 12 * (n == 0)) * detune * t + rng.random() * 6.28) * (0.5 if step else 0.8)
                      for n, step in enumerate(steps) for detune in (0.997, 1, 1.0035))
        pad[(int(start * LOOP_RATE) + np.arange(length)) % size] += strings * shape
    dry = norm(piano) + norm(pad) * 0.3
    # A large empty hall. The transform treats the signal as endless, which is what a loop is.
    t = np.arange(size) / LOOP_RATE
    hall = band(rng.standard_normal(size), 150, 3500, LOOP_RATE) * np.exp(-t / 0.75)
    wet = np.fft.irfft(np.fft.rfft(dry) * np.fft.rfft(hall), size)
    wind_ = norm(band(rng.standard_normal(size), 200, 900, LOOP_RATE)) * (0.5 + 0.5 * np.sin(2 * np.pi * 3 * t / t[-1]))
    return norm(dry) + norm(wet) * 0.55 + wind_ * 0.05


def explosion():
    """A crack, a deep push of air, and earth that falls down again."""
    seconds = 3.2
    t = times(seconds)
    s = band(noise(seconds), 500, 9000) * decay(t, 0.05) * 2.2 + sweep(t, 190, 27, 0.07) * decay(t, 0.42) * 2.4
    s += band(noise(seconds), 35, 520) * decay(t, 0.36, 0.004) * 5
    late = np.maximum(t - 0.35, 0)
    grains = np.interp(t, np.linspace(0, seconds, 150), rng.random(150) ** 4)
    return np.tanh(s * 1.5) + band(noise(seconds), 700, 6000) * decay(late, 0.55, 0.15) * grains * 1.6


def bottle_fire():
    """Glass, and then the fire that takes a deep breath."""
    seconds = 2.0
    t = times(seconds)
    whoof = band(noise(seconds), 70, 900) * decay(np.maximum(t - 0.06, 0), 0.42, 0.12) * 3.4
    out = whoof + band(noise(seconds), 900, 5000) * decay(np.maximum(t - 0.06, 0), 0.3, 0.1) * 0.7
    pieces = glass() * 0.75
    out[:len(pieces)] += pieces
    return out


def gas_leak():
    """A knock on the ground, and a valve that empties itself."""
    seconds = 4.2
    t = times(seconds)
    out = band(noise(seconds), 2600, 9500) * np.minimum(t / 0.08, 1) * np.exp(-t / 1.6) * (0.85 + 0.15 * np.sin(2 * np.pi * 9 * t))
    return out + band(noise(seconds), 250, 1800) * decay(t, 0.05) * 2.4


def clank():
    """A small heavy thing that lands and rolls."""
    t = times(0.9)
    s = np.zeros_like(t)
    for start, loud in ((0.0, 1.0), (0.17, 0.5), (0.28, 0.3), (0.36, 0.2)):
        late = np.maximum(t - start, 0)
        for f in (830, 1370, 2210, 3480):
            s += np.sin(2 * np.pi * f * late) * decay(late, 0.045, 0.001) * (t >= start) * loud * 0.4
        s += band(noise(0.9), 120, 900) * decay(late, 0.02, 0.001) * (t >= start) * loud * 1.5
    return s


def gull():
    """Three cries that go up, break and fall."""
    seconds = 1.7
    t = times(seconds)
    out = np.zeros_like(t)
    for start, length, pitch in ((0.0, 0.42, 1150), (0.5, 0.38, 1240), (0.98, 0.5, 1180)):
        late = t - start
        on = (late > 0) & (late < length)
        x = np.clip(late / length, 0, 1)
        f = pitch * (0.78 + 0.5 * np.sin(np.pi * x ** 0.7)) * (1 + 0.03 * np.sin(2 * np.pi * 31 * t))
        phase = 2 * np.pi * np.cumsum(np.where(on, f, 0)) / RATE
        out += (np.sin(phase) + 0.6 * np.sin(2 * phase) + 0.35 * np.sin(3 * phase)) * np.sin(np.pi * x) ** 0.6 * on
    return out + band(noise(seconds), 1500, 5000) * 0.05


def ringing():
    """What is left in the ears after an explosion, and a dull heart below it."""
    seconds = 6.5
    t = times(seconds)
    out = (np.sin(2 * np.pi * 3150 * t) + 0.5 * np.sin(2 * np.pi * 3171 * t)) * np.exp(-t / 2.2) * np.minimum(t / 0.05, 1) * 0.5
    for start in np.arange(0.9, 5.5, 0.92):
        beat = heartbeat() * 0.55
        at = int(start * RATE)
        out[at:at + len(beat)] += beat
    return out


def drag():
    """A body and cloth over earth, with a breath of pain."""
    seconds = 1.15
    t = times(seconds)
    shape = np.sin(np.pi * np.clip(t / 0.9, 0, 1)) ** 1.5
    grains = np.interp(t, np.linspace(0, seconds, 70), rng.random(70) ** 2)
    out = band(noise(seconds), 180, 2600) * shape * (0.3 + grains)
    return out + voice(seconds, lambda x: 118 - 22 * x, [(520, 1.0), (1000, 0.6), (2500, 0.2)], 0.9, 0.2, 0.2, 0.5) * 0.28


def save(folder, name, signal, peak, rate=RATE):
    if rate == RATE:
        # Ends at silence, or the cut would click.
        fade = min(len(signal), 220)
        signal[-fade:] *= np.linspace(1, 0, fade)
    data = (norm(signal) * peak * 32767).astype("<i2")
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(rate)
        f.writeframes(data.tobytes())


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
        os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Audio")
    os.makedirs(folder, exist_ok=True)

    save(folder, "Pistol", shot(0.5, 0.035, 70, 0.11, 7000), 0.9)
    save(folder, "Shotgun", shot(0.9, 0.06, 48, 0.2, 5000), 0.98)
    save(folder, "Smg", shot(0.3, 0.022, 90, 0.06, 8500), 0.75)
    save(folder, "Swing", swing(), 0.5)
    save(folder, "Reload", reload(), 0.55)
    save(folder, "Pickup", rustle(), 0.45)
    save(folder, "Use", use(), 0.5)
    save(folder, "LevelUp", level_up(), 0.5)
    for i in range(1, 5):
        save(folder, f"Footstep{i}", footstep(), 0.5)
    for i in range(1, 4):
        save(folder, f"Hit{i}", hit(), 0.7)
    for i, (low, seconds) in enumerate([(72, 1.5), (88, 1.2), (64, 1.9), (80, 1.6)], 1):
        save(folder, f"ZombieGroan{i}", voice(
            seconds, lambda p, b=low: b * (1 + 0.35 * np.sin(np.pi * p)), THROAT, 0.35, 0.5, 0.25, 0.5), 0.55)
    for i, low in enumerate([95, 115, 105], 1):
        save(folder, f"ZombieAttack{i}", voice(
            0.55, lambda p, b=low: b * (1 + 0.8 * p), THROAT, 0.6, 0.8, 0.03, 0.15), 0.75)
    for i, low in enumerate([120, 100], 1):
        save(folder, f"ZombieDeath{i}", voice(
            1.1, lambda p, b=low: b * (1 - 0.55 * p), THROAT, 0.5, 0.6, 0.02, 0.6), 0.7)
    save(folder, "ZombieScream", voice(
        1.7, lambda p: 520 + 480 * np.sin(np.pi * np.minimum(p * 1.6, 1) / 2),
        [(1100, 1), (2300, 0.9), (3600, 0.6)], 0.5, 0.45, 0.05, 0.5), 0.9)
    for i, high in enumerate([165, 150], 1):
        save(folder, f"PlayerHurt{i}", voice(
            0.32, lambda p, b=high: b * (1.15 - 0.4 * p), [(620, 1), (1150, 0.7), (2500, 0.2)], 0.25, 0, 0.015, 0.2), 0.6)
    save(folder, "PlayerDeath", voice(
        1.2, lambda p: 170 * (1.1 - 0.55 * p), [(560, 1), (1000, 0.7), (2400, 0.2)], 0.4, 0.2, 0.02, 0.8), 0.7)

    save(folder, "MusicCalm", calm(), 0.5, LOOP_RATE)
    save(folder, "MusicDanger", danger(), 0.7, LOOP_RATE)
    save(folder, "AmbienceDay", wind(150, 900, 4), 0.4, LOOP_RATE)
    save(folder, "AmbienceNight", night(), 0.4, LOOP_RATE)

    # Add new sounds at the end. The random numbers run on, so the ones above stay the same.
    save(folder, "Rifle", shot(0.7, 0.045, 60, 0.17, 6000), 0.95)
    save(folder, "AssaultRifle", shot(0.38, 0.028, 78, 0.08, 7500), 0.82)
    save(folder, "Burst", burst(), 0.95)
    save(folder, "TailRoom", tail_room(), 0.8)
    save(folder, "TailHall", tail_hall(), 0.8)
    save(folder, "TailStreet", tail_street(), 0.8)
    save(folder, "TailField", tail_field(), 0.8)
    save(folder, "Glass", glass(), 0.85)
    save(folder, "Heartbeat", heartbeat(), 0.9)
    save(folder, "Rain", rain(), 0.5, LOOP_RATE)
    save(folder, "Fire", fire(), 0.6, LOOP_RATE)
    save(folder, "Thunder1", thunder(4.5, 1.4), 0.95)
    save(folder, "Thunder2", thunder(5.5, 0.4), 0.9)
    save(folder, "Cough1", cough(140), 0.7)
    save(folder, "Cough2", cough(125), 0.7)
    save(folder, "Engine", engine(), 0.7, LOOP_RATE)
    save(folder, "Crash1", crash(240), 0.95)
    save(folder, "Crash2", crash(330), 0.95)
    save(folder, "Helicopter", helicopter(), 0.9, LOOP_RATE)
    save(folder, "Radio", radio(), 0.6)
    save(folder, "CrashWood1", crash_wood(), 0.95)
    save(folder, "CrashWood2", crash_wood(), 0.95)
    save(folder, "CrashStone", crash_stone(), 0.95)
    save(folder, "KnockBin", knock_bin(), 0.9)
    save(folder, "KnockPole", knock_pole(), 0.9)
    for i in range(1, 4):
        save(folder, f"Chop{i}", chop(), 0.9)
    save(folder, "TreeFall", tree_fall(), 0.95)
    save(folder, "TailFar", tail_far(), 0.9)
    save(folder, "Pour", pour(), 0.8)
    save(folder, "Hiss1", hiss(24), 0.2)
    save(folder, "Hiss2", hiss(30), 0.2)
    save(folder, "Grunt1", grunt(92, 0.42), 0.9)
    save(folder, "Grunt2", grunt(78, 0.55), 0.9)
    save(folder, "Grunt3", np.concatenate([grunt(110, 0.2), grunt(96, 0.24), grunt(84, 0.4)]), 0.9)
    save(folder, "UiHover", ui_hover(), 0.35)
    save(folder, "UiClick", ui_click(), 0.6)
    save(folder, "Wind", blizzard(), 0.6, LOOP_RATE)
    save(folder, "MusicMenu", menu_music(), 0.8, LOOP_RATE)
    save(folder, "Explosion", explosion(), 0.98)
    save(folder, "BottleFire", bottle_fire(), 0.92)
    save(folder, "GasLeak", gas_leak(), 0.75)
    save(folder, "Clank", clank(), 0.7)
    save(folder, "Throw", swing(), 0.5)
    save(folder, "Gull", gull(), 0.7)
    save(folder, "Ringing", ringing(), 0.6)
    save(folder, "Drag", drag(), 0.6)


if __name__ == "__main__":
    main()
