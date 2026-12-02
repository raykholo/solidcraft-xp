"""Original local tones. Regenerate with python3 tools/mksound.py."""
import math
import struct
import wave
from pathlib import Path


def render(path, notes):
    rate = 22050
    frames = bytearray()
    for frequency, duration in notes:
        count = int(rate * duration)
        for i in range(count):
            envelope = min(1.0, i / (rate * .015), (count - i) / (rate * .04))
            value = int(6500 * envelope * math.sin(2 * math.pi * frequency * i / rate))
            frames.extend(struct.pack('<h', value))
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, rate, 0, 'NONE', 'not compressed'))
        out.writeframes(frames)


def main():
    folder = Path(__file__).resolve().parents[1] / 'src/App/Gags/Sounds'
    folder.mkdir(parents=True, exist_ok=True)
    render(folder / 'nudge.wav', [(110, .12), (140, .12)] * 4)
    render(folder / 'notify.wav', [(660, .15), (880, .25)])
    render(folder / 'tour.wav', [(f, .25) for f in (262, 330, 392, 330, 294, 349, 440, 349)] * 2)


if __name__ == '__main__':
    main()
