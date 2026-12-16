"""Cuts short one-shot clips for the intro from two longer project audio files.

- Assets/Audio/Thunder_BGM.mp3: four thunder claps. The onset times were found by
  detecting sharp rises in the low-frequency (under 150 Hz) energy.
- Assets/Audio/Heart Beat.mp3: one "lub-dub" beat. The file beats once per second.

macOS only: decoding uses the built-in afconvert. Run from the project root:

    python3 Tools/Audio/intro_cut_samples.py

Writes 16-bit mono WAV files to Assets/VecnaCurse/Audio/Intro/.
"""
import array
import os
import subprocess
import tempfile
import wave

OUT = os.path.join("Assets", "VecnaCurse", "Audio", "Intro")

# (output name, start second, length in seconds, fade-in seconds, fade-out seconds)
THUNDER = [
    ("VC_Intro_ThunderClap1.wav", 34.7, 5.5, 0.12, 1.8),
    ("VC_Intro_ThunderClap2.wav", 46.0, 5.5, 0.12, 1.8),
    ("VC_Intro_ThunderClap3.wav", 97.0, 5.5, 0.12, 1.8),
    ("VC_Intro_ThunderClap4.wav", 190.0, 5.5, 0.12, 1.8),
]
HEARTBEAT = [("VC_Intro_HeartbeatBeat.wav", 6.02, 0.78, 0.005, 0.18)]


def decode(source):
    """Decodes an audio file to mono 16-bit 44.1 kHz samples with afconvert."""
    handle, path = tempfile.mkstemp(suffix=".wav")
    os.close(handle)
    try:
        subprocess.run(["afconvert", "-f", "WAVE", "-d", "LEI16@44100", "-c", "1", source, path], check=True)
        with wave.open(path) as w:
            rate = w.getframerate()
            samples = array.array("h")
            samples.frombytes(w.readframes(w.getnframes()))
    finally:
        os.remove(path)
    return samples, rate


def cut(samples, rate, start, length, fade_in, fade_out):
    a = int(start * rate)
    b = min(len(samples), a + int(length * rate))
    piece = [s / 32768.0 for s in samples[a:b]]
    n = len(piece)
    fi = max(1, int(fade_in * rate))
    fo = max(1, int(fade_out * rate))
    for i in range(n):
        gain = 1.0
        if i < fi:
            gain *= i / fi
        if i >= n - fo:
            gain *= (n - i) / fo
        piece[i] *= gain
    peak = max(1e-9, max(abs(v) for v in piece))
    return [v * 0.89 / peak for v in piece]


def write(name, piece, rate):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    data = array.array("h", (int(max(-1.0, min(1.0, v)) * 32767) for v in piece))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(data.tobytes())
    print(f"{path}: {len(piece) / rate:.2f} s")


def main():
    for source, clips in (("Assets/Audio/Thunder_BGM.mp3", THUNDER), ("Assets/Audio/Heart Beat.mp3", HEARTBEAT)):
        samples, rate = decode(source)
        for name, start, length, fade_in, fade_out in clips:
            write(name, cut(samples, rate, start, length, fade_in, fade_out), rate)


if __name__ == "__main__":
    main()
