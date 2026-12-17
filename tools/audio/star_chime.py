"""Builds the three Star chimes of the Cleared camera (#171) from scratch, with no samples.

Each chime is a soft bell: a few inharmonic partials with fast attacks and exponential decays, like a small glockenspiel bar.
The three clips rise a major arpeggio (C6, E6, G6), one per Star slot left to right, so a 3-Star clear climbs.

Run:  python tools/audio/star_chime.py
Writes WAV to a temporary folder, then encodes Assets/Art/Audio/Sfx/star_chime_<n>.ogg with ffmpeg (on PATH, libvorbis q6).
Only the Python standard library is used. The output is deterministic.
"""

import math
import os
import shutil
import struct
import subprocess
import sys
import tempfile
import wave

SAMPLE_RATE = 44100
SECONDS = 0.9
PEAK = 0.7  # leaves headroom under the Level cleared jingle

# One note per Star slot, left to right: C6, E6, G6.
NOTES_HZ = [1046.50, 1318.51, 1567.98]

# (frequency ratio, amplitude, decay seconds) per partial. The bar's 2.76 and 5.40 overtones give the glassy "ting";
# the body an octave below (0.5) is quiet and short so it stays light, not a church bell.
PARTIALS = [
    (1.00, 1.00, 0.45),
    (2.00, 0.30, 0.25),
    (2.76, 0.22, 0.12),
    (5.40, 0.08, 0.05),
    (0.50, 0.06, 0.20),
]

ATTACK_SECONDS = 0.004
FADE_SECONDS = 0.05  # tail fade so the clip ends on silence

OUTPUT_DIR = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Audio", "Sfx")


def chime(fundamental):
    count = int(SAMPLE_RATE * SECONDS)
    samples = []
    for n in range(count):
        t = n / SAMPLE_RATE
        value = 0.0
        for ratio, amplitude, decay in PARTIALS:
            value += amplitude * math.exp(-t / decay) * math.sin(2.0 * math.pi * fundamental * ratio * t)
        envelope = min(1.0, t / ATTACK_SECONDS)
        remaining = SECONDS - t
        if remaining < FADE_SECONDS:
            envelope *= remaining / FADE_SECONDS
        samples.append(value * envelope)

    peak = max(abs(s) for s in samples)
    return [s / peak * PEAK for s in samples]


def write_wav(path, samples):
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(SAMPLE_RATE)
        out.writeframes(b"".join(struct.pack("<h", int(round(s * 32767))) for s in samples))


def main():
    ffmpeg = shutil.which("ffmpeg")
    if ffmpeg is None:
        sys.exit("ffmpeg is not on PATH")

    os.makedirs(OUTPUT_DIR, exist_ok=True)
    with tempfile.TemporaryDirectory() as scratch:
        for index, fundamental in enumerate(NOTES_HZ):
            wav = os.path.join(scratch, f"star_chime_{index + 1}.wav")
            ogg = os.path.normpath(os.path.join(OUTPUT_DIR, f"star_chime_{index + 1}.ogg"))
            write_wav(wav, chime(fundamental))
            subprocess.run(
                [ffmpeg, "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "6", "-map_metadata", "-1", ogg],
                check=True,
            )
            print(ogg)


if __name__ == "__main__":
    main()
