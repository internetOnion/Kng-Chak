"""Kng Chak music (#88), made from scratch with numpy, so there is no licence to credit.

    python Docs/audio/source/make_music.py [out folder]     (default: Assets/_Game/Audio/Music)

Every track loops without a gap: notes that ring past the end wrap round to the start.
The three wave layers are the same length and play together; each wave adds one.
"""
import functools, os, sys, wave
import numpy as np
import make_sfx as fx
from make_sfx import bell, crash, drum, env, lowpass, noise, note, t

fx.SR = SR = 32000
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(fx.HERE, "..", "..", "..", "Assets", "_Game", "Audio", "Music")


class Track:
    """A stereo loop. add() places a sound on a beat."""

    def __init__(self, bars, beat):
        self.beat, self.n = beat, round(bars * 4 * beat * SR)
        self.a = np.zeros((self.n, 2))

    def add(self, beat, sound, gain=1.0, pan=0.0):
        i = (round(beat * self.beat * SR) + np.arange(len(sound))) % self.n
        for ch, g in ((0, min(1, 1 - pan)), (1, min(1, 1 + pan))):
            np.add.at(self.a[:, ch], i, sound * gain * g)

    def echo(self, beats, gain):
        """A ping-pong echo that loops with the track."""
        d = round(beats * self.beat * SR)
        self.a += gain * np.roll(self.a[:, ::-1], d, 0) + gain ** 2 * np.roll(self.a, 2 * d, 0)
        return self


@functools.lru_cache(None)
def saw(n, sec, cut, attack=0.01, release=0.08, detune=8):
    """Two detuned saws through a filter."""
    x, f0 = t(sec), note(n)
    out = 0
    for c in (-detune, detune):
        f = f0 * 2 ** (c / 1200)
        out = out + sum(np.sin(2 * np.pi * f * k * x + k) / k for k in range(1, int(min(24, 7000 / f)) + 1))
    return lowpass(out, cut) * np.minimum(1, x / attack) * np.minimum(1, (sec - x) / release) / 2


def pad(tr, beat, notes, beats, cut=1100, gain=0.1):
    for i, n in enumerate(notes):
        tr.add(beat, saw(n, beats * tr.beat + 0.5, cut, 0.35, 0.8, 11), gain, (-0.5, 0.5, -0.2, 0.2)[i % 4])


@functools.lru_cache(None)
def pluck(n, sec=0.3, cut=2600):
    return saw(n, sec, cut, 0.004, 0.05) * env(sec, 0.004, 2)


KICK, SNARE = drum(160, 46, 0.3), noise(0.2, 400, 6000) * env(0.2, 0.001, 3) + 0.5 * np.sin(fx.sweep(0.2, 240, 150)) * env(0.2, 0.001, 4)
HAT, OPEN = noise(0.05, 6000, 14000) * env(0.05, 0.001, 3), noise(0.2, 6000, 14000) * env(0.2, 0.001, 3)

# A minor: Am F C G, then Am F Dm E
WAVE = [(45, (57, 60, 64)), (41, (57, 60, 65)), (48, (55, 60, 64)), (43, (55, 59, 62)),
        (45, (57, 60, 64)), (41, (57, 60, 65)), (38, (57, 62, 65)), (40, (56, 59, 64))] * 2


def menu():
    """Calm: slow pads and a few bells drifting in space."""
    tr = Track(16, 0.75)
    chords = [(45, (57, 60, 64, 71)), (41, (57, 60, 65, 67)), (48, (55, 60, 64, 71)), (43, (55, 59, 62, 69))] * 2
    song = (76, None, 79, 83, 81, None, 76, None, 79, 74, None, 72, 74, None, 71, None)
    for i, (root, notes) in enumerate(chords):
        pad(tr, i * 8, notes, 8, 900, 0.13)
        tr.add(i * 8, saw(root - 12, 5.5, 260, 0.3, 1.5), 0.35)
        for j in range(4):
            if (n := song[(i * 4 + j) % 16]) is not None:
                tr.add(i * 8 + j * 2 + (0.5 if j == 3 else 0), bell(n, 2.4), 0.13, (-0.5, 0.5)[j % 2])
    return tr.echo(1.5, 0.45)


def wave_1():
    """Always on in a wave: the beat, a bouncing bass and soft pads."""
    tr = Track(16, 0.5)
    for i, (root, notes) in enumerate(WAVE):
        b = i * 4
        pad(tr, b, notes, 4, 1200, 0.1)
        for k in range(4):
            tr.add(b + k, KICK, 0.6)
            tr.add(b + k + 0.5, HAT, 0.12, 0.2)
        for k, up in ((0.5, 0), (1, 12), (1.5, 0), (2.5, 0), (3, 12), (3.5, 7)):
            tr.add(b + k, pluck(root - 12 + up, 0.24, 700), 0.5)
    return tr


def wave_2():
    """Added in wave 2: snare, busy hats and a running arpeggio."""
    tr = Track(16, 0.5)
    for i, (root, notes) in enumerate(WAVE):
        b, up = i * 4, [n + 12 for n in notes] + [notes[0] + 24]
        for k in (1, 3):
            tr.add(b + k, SNARE, 0.4)
        for k in range(16):
            tr.add(b + k / 4, HAT, 0.1 if k % 4 else 0.05, -0.3)
            tr.add(b + k / 4, pluck(up[(0, 1, 2, 3, 2, 1)[k % 6]], 0.22), 0.17, 0.45 * (-1) ** k)
        if i % 4 == 3:
            for k in (3.25, 3.5, 3.75):
                tr.add(b + k, SNARE, 0.3)
    tr.a *= 1.9          # so the step up from wave 1 is easy to hear
    return tr.echo(0.75, 0.22)


def wave_3():
    """Added in wave 3: a lead tune, off-beat open hats and a driving low pulse."""
    tr = Track(16, 0.5)
    tune = [(0, 76, 1.5), (1.5, 74, .5), (2, 72, 1), (3, 74, 1), (4, 77, 1.5), (5.5, 76, .5), (6, 72, 2), (8, 79, 1.5), (9.5, 76, .5), (10, 72, 1), (11, 76, 1),
            (12, 74, 3), (15, 71, 1), (16, 76, 1.5), (17.5, 77, .5), (18, 79, 1), (19, 81, 1), (20, 81, 1.5), (21.5, 79, .5), (22, 77, 2), (24, 77, 1), (25, 76, 1),
            (26, 74, 2), (28, 76, 2), (30, 80, 2)]
    for rep in (0, 32):
        for b, n, d in tune:
            tr.add(rep + b, saw(n, d * 0.5 + 0.08, 3200, 0.015, 0.1, 10), 0.2, -0.1)
        tr.add(rep, crash(1.5), 0.25)
    for i, (root, _) in enumerate(WAVE):
        for k in range(8):
            tr.add(i * 4 + k / 2 + 0.25, pluck(root, 0.16, 1500), 0.2, 0.25)
        for k in range(4):
            tr.add(i * 4 + k + 0.5, OPEN, 0.12, 0.3)
    return tr.echo(0.75, 0.25)


def boss():
    """The Inferno: faster, D minor, a grinding bass, war drums and brass stabs."""
    tr = Track(16, 0.4)
    roots = (38, 38, 39, 36, 38, 38, 34, 33) * 2
    riff = (0, 0, 12, 0, 0, 1, 0, 0, 12, 0, 0, 7, 0, 5, 3, 1)
    stab = {38: (62, 65, 69), 39: (63, 67, 70), 36: (60, 64, 67), 34: (58, 62, 65), 33: (61, 64, 69)}
    for i, root in enumerate(roots):
        b = i * 4
        for k, up in enumerate(riff):
            tr.add(b + k / 4, np.tanh(2.2 * pluck(root - 12 + up if root - 12 + up > 26 else root + up, 0.15, 1300)), 0.3)
        for k in (0, 0.75, 1.5, 2, 2.75, 3.5):
            tr.add(b + k, KICK, 0.6)
        for k in (1, 3):
            tr.add(b + k, SNARE, 0.45)
        for k in range(8):
            tr.add(b + k / 2, HAT, 0.12, 0.3 * (-1) ** k)
        for k, d in ((0, 0.6), (1.5, 0.3), (2.5, 0.5)):
            for j, n in enumerate(stab[root]):
                tr.add(b + k, saw(n, d, 2200, 0.01, 0.12, 12), 0.13, (-0.4, 0, 0.4)[j])
        if i % 4 == 3:
            for k in range(6):
                tr.add(b + 2.5 + k / 4, drum(190 - 18 * k, 60, 0.25), 0.4, -0.5 + 0.2 * k)
        if i % 8 == 0:
            tr.add(b, crash(2), 0.35)
        if i >= 8:          # second half: a rising siren line on top
            tr.add(b, saw((74, 74, 75, 72, 77, 77, 74, 73)[i - 8], 1.55, 2400, 0.05, 0.2, 14), 0.16)
    return tr.echo(0.5, 0.15)


def main():
    os.makedirs(OUT, exist_ok=True)
    layers = [wave_1(), wave_2(), wave_3()]
    peak = np.abs(sum(l.a for l in layers)).max()       # the layers share one level, so all three together don't clip
    for name, tr, top in [("menu", menu(), None), *((f"wave_{i + 1}", l, peak) for i, l in enumerate(layers)), ("boss", boss(), None)]:
        a = tr.a / (top or np.abs(tr.a).max()) * 0.8
        with wave.open(os.path.join(OUT, f"kc_music_{name}.wav"), "wb") as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes((a * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    main()
