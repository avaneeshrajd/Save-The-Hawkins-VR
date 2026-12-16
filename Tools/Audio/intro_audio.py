"""Generates the original sound effects for the Vecna's Curse intro slideshow.

Everything is synthesized here (sine tones and filtered noise), so the files carry no
third-party rights. Run from the project root:

    python3 Tools/Audio/intro_audio.py

Writes 16-bit mono WAV files to Assets/VecnaCurse/Audio/Intro/. The thunder claps and the
heartbeat are not made here: Tools/Audio/intro_cut_samples.py cuts them from project audio.
"""
import math
import os
import random
import struct
import wave

RATE = 44100
OUT = os.path.join("Assets", "VecnaCurse", "Audio", "Intro")
TAU = 2.0 * math.pi


def write(name, samples):
    os.makedirs(OUT, exist_ok=True)
    peak = max(1e-9, max(abs(s) for s in samples))
    gain = 0.89 / peak
    path = os.path.join(OUT, name)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s * gain)) * 32767)) for s in samples))
    print(f"{path}: {len(samples) / RATE:.2f} s")


def lowpass(samples, cutoff):
    a = 1.0 - math.exp(-TAU * cutoff / RATE)
    y = 0.0
    out = []
    for s in samples:
        y += a * (s - y)
        out.append(y)
    return out


def noise(count, rng):
    return [rng.uniform(-1.0, 1.0) for _ in range(count)]


def drone(rng):
    """24 s seamless loop. Every periodic part completes whole cycles in 24 s."""
    seconds = 24.0
    n = int(seconds * RATE)
    # Wind: low-passed noise. The loop seam is hidden by cross-fading the tail into the head.
    extra = int(2.0 * RATE)
    wind = lowpass(lowpass(noise(n + extra, rng), 260.0), 260.0)
    for i in range(extra):
        k = i / extra
        wind[i] = wind[i] * k + wind[n + i] * (1.0 - k)
    out = []
    for i in range(n):
        t = i / RATE
        swell = 0.55 + 0.45 * math.sin(TAU * t / 12.0)          # 2 cycles per loop
        pulse = 0.75 + 0.25 * math.sin(TAU * t / 4.0)           # 6 cycles per loop
        tone = (
            0.50 * math.sin(TAU * 41.25 * t)
            + 0.35 * math.sin(TAU * (41.25 + 1.0 / 24.0) * t)    # slow beating against the root
            + 0.22 * math.sin(TAU * 55.0 * t) * pulse
            + 0.10 * math.sin(TAU * 82.5 * t) * swell
            + 0.04 * math.sin(TAU * 165.0 * t) * (1.0 - swell)
        )
        out.append(tone * 0.8 + wind[i] * 3.2 * swell)
    return out


def hit(rng, seconds=3.2, depth=1.0):
    """Deep cinematic boom: falling sub tone, a noise thump and a faint metallic ring."""
    n = int(seconds * RATE)
    thump = lowpass(noise(n, rng), 400.0)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / RATE
        freq = 32.0 + 50.0 * math.exp(-t * 3.5) * depth
        phase += TAU * freq / RATE
        sub = math.sin(phase) * math.exp(-t * 1.1)
        body = thump[i] * 6.0 * math.exp(-t * 9.0)
        ring = (math.sin(TAU * 196.0 * t) + 0.6 * math.sin(TAU * 293.7 * t)) * 0.06 * math.exp(-t * 1.8)
        attack = min(1.0, t / 0.004)
        out.append((sub + body + ring) * attack)
    return out


def tick(rng):
    """Short wooden clock tick."""
    n = int(0.14 * RATE)
    click = noise(n, rng)
    out = []
    for i in range(n):
        t = i / RATE
        out.append(click[i] * math.exp(-t * 180.0) + 0.6 * math.sin(TAU * 1450.0 * t) * math.exp(-t * 60.0)
                   + 0.4 * math.sin(TAU * 620.0 * t) * math.exp(-t * 45.0))
    return out


def flash(rng):
    """Rising noise swell that slams into a deeper hit, for the final red flash."""
    rise_n = int(1.4 * RATE)
    rise = lowpass(noise(rise_n, rng), 1800.0)
    out = []
    for i in range(rise_n):
        k = i / rise_n
        out.append(rise[i] * (k ** 3) * 1.4 + math.sin(TAU * (60.0 + 140.0 * k * k) * i / RATE) * k * 0.5)
    out.extend(hit(rng, seconds=4.0, depth=1.4))
    return out


def click(rng):
    """Soft typewriter-like click for text appearing letter by letter."""
    n = int(0.05 * RATE)
    hiss = noise(n, rng)
    out = []
    for i in range(n):
        t = i / RATE
        out.append(hiss[i] * math.exp(-t * 260.0) * 0.6 + math.sin(TAU * 2300.0 * t) * math.exp(-t * 150.0) * 0.4)
    return out


def crackle(rng):
    """0.3 s burst of VHS static with a few pops, for the image glitch."""
    n = int(0.3 * RATE)
    hiss = noise(n, rng)
    out = []
    for i in range(n):
        t = i / RATE
        env = min(1.0, t / 0.01) * (1.0 - t / 0.3)
        pop = 1.0 if rng.random() < 0.002 else 0.0
        hum = math.sin(TAU * 60.0 * t) * 0.3
        out.append(hiss[i] * 0.7 * env + pop * rng.uniform(-1.0, 1.0) + hum * env)
    return out




def buzz(rng):
    """Electrical buzz and crackle of a failing light bulb, 0.6 s."""
    n = int(0.6 * RATE)
    hiss = noise(n, rng)
    out = []
    for i in range(n):
        t = i / RATE
        gate = 1.0 if math.sin(TAU * 7.0 * t + math.sin(TAU * 3.0 * t) * 2.0) > -0.2 else 0.15
        tone = math.sin(TAU * 120.0 * t) + 0.5 * math.sin(TAU * 240.0 * t) + 0.25 * math.sin(TAU * 360.0 * t)
        env = min(1.0, t / 0.02) * min(1.0, (0.6 - t) / 0.08)
        out.append((tone * 0.5 + hiss[i] * 0.35) * gate * env)
    return out


def snap(rng):
    """Sharp crack of a cord snapping, with a short metallic twang, 0.35 s."""
    n = int(0.35 * RATE)
    hiss = noise(n, rng)
    out = []
    for i in range(n):
        t = i / RATE
        crack = hiss[i] * math.exp(-t * 90.0)
        twang = math.sin(TAU * (900.0 - 500.0 * t) * t) * math.exp(-t * 14.0) * 0.35
        out.append(crack + twang)
    return out


def glass_break(rng):
    """A light bulb shattering on the floor: an impact thud, a burst of broken glass, then tinkling bits, 1.6 s."""
    seconds = 1.6
    n = int(seconds * RATE)
    hiss = noise(n, rng)
    # High-passed noise: the hiss minus its low-passed copy.
    low = lowpass(hiss, 2500.0)
    bright = [h - l for h, l in zip(hiss, low)]
    out = [0.0] * n
    for i in range(n):
        t = i / RATE
        thud = math.sin(TAU * 70.0 * t) * math.exp(-t * 30.0) * 0.6
        burst = bright[i] * math.exp(-t * 9.0) * 1.4
        out[i] = thud + burst
    # Tinkles: many short high pings of glass bits landing, thinning out over time.
    for _ in range(70):
        start = rng.random() ** 1.8 * (seconds - 0.2)
        freq = rng.uniform(3000.0, 9000.0)
        level = rng.uniform(0.08, 0.3) * math.exp(-start * 1.5)
        a = int(start * RATE)
        for j in range(int(0.06 * RATE)):
            if a + j >= n:
                break
            tt = j / RATE
            out[a + j] += math.sin(TAU * freq * tt) * math.exp(-tt * 70.0) * level
    return out


def main():
    rng = random.Random(1986)
    write("VC_Intro_Drone.wav", drone(rng))
    write("VC_Intro_Hit.wav", hit(rng))
    write("VC_Intro_Tick.wav", tick(rng))
    write("VC_Intro_Flash.wav", flash(rng))
    write("VC_Intro_Click.wav", click(rng))
    write("VC_Intro_Crackle.wav", crackle(rng))
    write("VC_Intro_Buzz.wav", buzz(rng))
    write("VC_Intro_Snap.wav", snap(rng))
    write("VC_Intro_GlassBreak.wav", glass_break(rng))


if __name__ == "__main__":
    main()
