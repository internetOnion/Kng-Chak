"""Kng Chak sound effects (#87), made from scratch with numpy, so there is no licence to credit.

    python Docs/audio/source/make_sfx.py [out folder]     (default: Assets/_Game/Audio/Sfx)

Every sound is 44.1 kHz, mono, 16 bit. The names ending in _loop repeat without a click.
"""
import os, sys, wave
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Audio", "Sfx")
rng = np.random.default_rng(87)


def t(sec):
    return np.arange(int(sec * SR)) / SR


def env(sec, attack=0.004, power=3.0):
    """Quick rise, then a curve down to exactly 0 at the end."""
    x = t(sec)
    return np.minimum(1, x / attack) * (1 - x / sec) ** power


def noise(sec, lo, hi):
    """Noise between two frequencies. Built in the frequency domain, so it also loops seamlessly."""
    n = int(sec * SR)
    f = np.fft.rfftfreq(n, 1 / SR)
    gain = 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
    x = np.fft.irfft(gain * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def sweep(sec, f0, f1, curve=1.0):
    """Phase of a tone gliding from f0 to f1."""
    x = np.linspace(0, 1, int(sec * SR)) ** curve
    return 2 * np.pi * np.cumsum(f0 * (f1 / f0) ** x) / SR


def tone(freq, sec, power=3.0, bright=0.35):
    """A soft synth note: a few harmonics that fade faster the higher they are."""
    x = t(sec)
    return sum(bright ** k * np.sin(2 * np.pi * freq * (k + 1) * x) * np.exp(-3 * k * x) for k in range(5)) * env(sec, 0.006, power)


def mix(*parts):
    """Adds (start second, sound) pairs."""
    out = np.zeros(max(int(s * SR) + len(a) for s, a in parts))
    for s, a in parts:
        i = int(s * SR)
        out[i:i + len(a)] += a
    return out


def note(n):
    return 440 * 2 ** ((n - 69) / 12)       # MIDI number to Hz


def tune(notes, step, sec, power=2.5):
    return mix(*[(i * step, tone(note(n), sec, power)) for i, n in enumerate(notes)])


def rubble(sec, count):
    """Small stone ticks scattered after a break."""
    return mix(*[(rng.random() ** 1.6 * sec, noise(0.03, 1200, 5000) * env(0.03, 0.001) * rng.uniform(0.2, 0.7)) for _ in range(count)])


def fade(a, sec=0.03):
    """Fades the end out, so it never clicks."""
    n = int(sec * SR)
    a = a.copy()
    a[-n:] *= np.linspace(1, 0, n)
    return a


def lowpass(a, hz):
    """Takes the harsh top off a sound."""
    f = np.fft.rfftfreq(len(a), 1 / SR)
    return np.fft.irfft(np.fft.rfft(a) / (1 + (f / hz) ** 4), len(a))


def reverb(a, sec=1.6, wet=0.3, lo=250, hi=6000):
    """Adds the echo of a big space."""
    ir = noise(sec, lo, hi) * np.exp(-5 * t(sec) / sec)
    ir /= np.sqrt((ir ** 2).sum())
    n = len(a) + len(ir)
    w = np.fft.irfft(np.fft.rfft(a, n) * np.fft.rfft(ir, n), n)
    out = np.zeros(n)
    out[:len(a)] = a
    return fade(out + wet * w, 0.2)


def adsr(sec, a=0.02, r=0.3):
    """Volume curve for a held note."""
    x = t(sec)
    return np.minimum(1, x / a) * np.minimum(1, (sec - x) / r) * (0.75 + 0.25 * np.exp(-6 * x))


def brass(n, sec, cut=2600, r=0.25, bend=0.0):
    """Three slightly detuned saws: a wide, warm synth-brass note."""
    x = t(sec); out = 0
    glide = 2 ** (bend * (x / sec) ** 2 / 12)
    for cents in (-7, 0, 7):
        f = note(n) * 2 ** (cents / 1200); ph = 2 * np.pi * np.cumsum(f * glide) / SR + rng.random() * 6.28
        out = out + sum(np.sin(k * ph) / k for k in range(1, int(min(28, 9000 / f)) + 1))
    return lowpass(out, cut) * adsr(sec, 0.02, r) / 3


def chord(ns, sec, **k):
    """Several brass notes at once."""
    return sum(brass(n, sec, **k) for n in ns)


def bell(n, sec):
    """A glassy note."""
    x = t(sec)
    f = note(n)
    return np.sin(2*np.pi*f*x + 1.6*np.exp(-9*x)*np.sin(2*np.pi*f*3.5*x)) * env(sec, 0.002, 3)


def drum(f0=150, f1=45, sec=0.4):
    """A deep hit."""
    return np.sin(sweep(sec, f0, f1, 0.4)) * env(sec, 0.002, 3) + 0.3 * noise(sec, 80, 1200) * env(sec, 0.001, 8)


def crash(sec=1.6):
    """A cymbal."""
    return noise(sec, 3500, 12000) * env(sec, 0.002, 4)


def engine_loop():
    sec = 2.0                                # whole cycles of every tone, so it loops
    x = t(sec)
    hum = np.sin(2 * np.pi * 55 * x) + 0.5 * np.sin(2 * np.pi * 110 * x + 0.4 * np.sin(2 * np.pi * 3 * x)) + 0.2 * np.sin(2 * np.pi * 165 * x)
    return hum * (1 + 0.12 * np.sin(2 * np.pi * 6 * x)) + 0.7 * noise(sec, 80, 420)


def flame_loop():
    x = t(2.0)
    return noise(2.0, 250, 1500) * (1 + 0.3 * np.sin(2 * np.pi * 4 * x) + 0.15 * np.sin(2 * np.pi * 11 * x)) + 0.4 * noise(2.0, 60, 200)


def swell(sec, peak, power=2.0):
    """Volume curve that rises to a peak, then falls to 0."""
    x = t(sec)
    return np.where(x < peak, (x / peak) ** 1.5, np.clip(1 - (x - peak) / (sec - peak), 0, 1) ** power)


def snap(sec=0.03, lo=1500, hi=10000):
    """A very short, hard crack."""
    return noise(sec, lo, hi) * env(sec, 0.0004, 4)


def roar(sec, lo, hi, rate=40):
    """Fire: rough noise that flutters."""
    x = t(sec)
    return np.tanh(2.4 * noise(sec, lo, hi) * (1 - 0.45 * np.abs(np.sin(np.pi * rate * x + 2 * np.sin(2 * np.pi * 7 * x)))))


def flyby(sec, f0, f1, lo=250, steps=6):
    """Noise that gets darker as it goes, like something fast flying away."""
    x = np.linspace(0, steps - 1, int(sec * SR))
    return sum(np.clip(1 - np.abs(x - i), 0, 1) * noise(sec, lo, f0 * (f1 / f0) ** (i / (steps - 1))) for i in range(steps))


def crackle(sec, count):
    """Embers popping."""
    return mix(*[(rng.random() ** 1.4 * sec, noise(0.02, 900, 6000) * env(0.02, 0.0006) * rng.uniform(0.2, 0.8)) for _ in range(count)])


def drive(a, amount=2.4, low=0.35):
    """Turns deep bass down and adds overtones, so a phone speaker can play the hit too."""
    f = np.fft.rfftfreq(len(a), 1 / SR)
    a = np.fft.irfft(np.fft.rfft(a) * (low + (1 - low) / (1 + (170 / np.maximum(f, 1)) ** 4)), len(a))
    return np.tanh(amount * a / np.abs(a).max())


def overtones(a, amount):
    """Adds higher tones made from the bass, so a phone speaker that can't play the bass still gives a feel of it."""
    low = lowpass(a, 220)
    low = low / np.abs(low).max()
    f = np.fft.rfftfreq(len(a), 1 / SR)
    high = np.fft.irfft(np.fft.rfft(np.tanh(4 * low) - np.tanh(1.2 * low)) / (1 + (200 / np.maximum(f, 1)) ** 4), len(a))
    return a / np.abs(a).max() + amount * high / np.abs(high).max()


def ring_out(freq, sec, fall=3.0, drop=0.2):
    """A deep note that sinks a little and fades slowly, like the air after a big hit."""
    x = t(sec)
    return np.sin(2 * np.pi * np.cumsum(freq * np.exp(-drop * x)) / SR) * np.exp(-fall * x) * np.clip((sec - x) / (0.2 * sec), 0, 1)


def boost():
    """The dash: one long, smooth swoosh that rises, falls and fades."""
    sec = 0.85
    tone_ = np.sin(sweep(sec, 330, 62, 0.5) + 0.5 * np.sin(sweep(sec, 165, 50, 0.5)))
    swoosh = (1.3 * tone_ + 0.6 * flyby(sec, 5000, 500, 250) + 0.4 * roar(sec, 70, 600, 26)) * swell(sec, 0.2, 1.2)
    return fade(reverb(overtones(drive(swoosh, 1.4, 0.9), 0.45), 0.6, 0.16, 250, 4500)[:SR], 0.15)


def slingshot():
    return mix((0, 0.9 * noise(0.8, 500, 5000) * env(0.8, 0.12, 2)), (0, 0.7 * np.sin(sweep(0.8, 180, 1100, 0.6)) * env(0.8, 0.05, 2)))


def rock_primed():
    return mix((0, 0.6 * tone(note(76), 0.28)), (0.05, 0.6 * tone(note(83), 0.3)), (0, 0.25 * noise(0.2, 3000, 8000) * env(0.2)))


def rock_break():
    """A bass hit: a crack, a drop, then the boom fades away."""
    hit = mix((0, 0.8 * snap(0.03, 1200, 9000)), (0, 1.2 * np.sin(sweep(0.16, 330, 62, 0.4)) * env(0.16, 0.0008, 1.4)),
              (0.09, 1.2 * np.sin(sweep(0.45, 230, 78, 0.6)) * env(0.45, 0.03, 1.0)), (0.12, 1.0 * ring_out(80, 1.6, 2.2)),
              (0.02, 0.4 * noise(1.3, 60, 520) * env(1.3, 0.01, 3)), (0.02, 0.35 * rubble(0.5, 18)))
    return fade(reverb(overtones(drive(hit, 3.6, 0.6), 0.6), 0.9, 0.14, 100, 2800)[:int(1.75 * SR)], 0.3)


def rock_split():
    return mix((0, rock_break()), (0.07, 0.6 * noise(0.2, 500, 4000) * env(0.2, 0.001, 4)), (0.14, 0.5 * noise(0.18, 800, 5000) * env(0.18, 0.001, 4)))


def clang():
    x = t(0.9)
    ring = sum(a * np.sin(2 * np.pi * f * x) * np.exp(-d * x) for f, a, d in
               ((410, 1, 6), (873, .8, 7), (1322, .6, 9), (2110, .5, 12), (3170, .35, 16)))
    return mix((0, ring * env(0.9, 0.001, 1)), (0, 0.8 * noise(0.05, 1500, 8000) * env(0.05, 0.001)))


def perfect():
    return mix((0, 0.8 * rock_break()), (0.02, tune([72, 76, 79, 84], 0.06, 0.55)), (0.2, 0.3 * tone(note(96), 0.6)))


def planet_hit():
    """A rock slams into the ground: a dull crunch, a heavy boom and falling dirt."""
    hit = mix((0, 0.7 * snap(0.05, 500, 4500)), (0, 1.4 * np.sin(sweep(0.9, 150, 38, 0.45)) * env(0.9, 0.001, 1.1)), (0, 0.7 * roar(0.9, 60, 1000, 23) * env(0.9, 0.003, 1.8)),
              (0.15, 1.1 * ring_out(52, 1.6, 1.8)), (0.1, 0.55 * rubble(1.0, 44)), (0.05, 0.45 * noise(1.4, 90, 900) * env(1.4, 0.03, 3)))
    return fade(reverb(overtones(drive(hit, 2.8, 0.7), 0.7), 0.9, 0.16, 80, 2600)[:int(1.8 * SR)], 0.3)


def inferno_explode():
    """The Inferno blows up: a short breath in, a huge blast, two smaller ones, then the fire dies down."""
    def blast(f, sec):
        return mix((0, 0.9 * snap(0.06, 700, 9000)), (0, 1.3 * np.sin(sweep(sec, f, 30, 0.35)) * env(sec, 0.001, 1.6)), (0, 1.1 * roar(sec, 70, 2200, 19) * env(sec, 0.002, 2)))
    gather = 0.3
    breath = flyby(gather, 700, 6000, 200) * np.linspace(0, 1, int(gather * SR)) ** 2
    parts = mix((0, 0.5 * breath), (gather, 1.3 * blast(200, 1.6)), (gather + 0.42, 0.6 * blast(150, 0.9)), (gather + 0.85, 0.45 * blast(120, 0.8)),
                (gather, 1.2 * ring_out(46, 4.6, 0.75)), (gather, 0.8 * roar(4.6, 60, 800, 13) * env(4.6, 0.02, 1.9)),
                (gather + 0.1, 0.5 * rubble(2.6, 90)), (gather + 0.2, 0.4 * crackle(3.0, 80)))
    return fade(reverb(drive(parts, 2.8, 0.75), 2.2, 0.28, 80, 3000)[:int(5.2 * SR)], 0.8)


def low_hp():
    beep = lambda n: 0.7 * np.tanh(2 * np.sin(2 * np.pi * note(n) * t(0.16))) * np.minimum(1, np.minimum(t(0.16), 0.16 - t(0.16)) / 0.012)
    return mix((0, beep(76)), (0.2, beep(71)), (0.4, beep(76)), (0.6, beep(71)))


def victory():
    """Notes sparkle upward into a big, warm chord."""
    run = (60, 64, 67, 71, 72, 76, 79, 83, 84)
    p = [(i * .08, .6 * bell(n, .9)) for i, n in enumerate(run)] + [(.1, .5 * noise(.7, 800, 7000) * np.linspace(0, 1, int(.7 * SR)) ** 2)]
    p += [(.8, chord((48, 55, 60, 64, 67, 71, 74), 2.2, r=1.4, cut=1900)), (.8, 2 * drum(120, 38, .6)), (.8, .5 * crash(2))]
    p += [(1.0 + i * .13, .35 * bell(n, 1)) for i, n in enumerate((96, 91, 95, 88, 98))]
    return reverb(mix(*p), 2.4, .5)


def game_over():
    """The planet falls: three dark chords that sink, then a boom."""
    p = [(0, chord((48, 60, 63, 67), .6, cut=1500)), (.6, chord((44, 56, 60, 63), .6, cut=1300)), (1.2, chord((36, 48, 55, 60, 63), 1.9, cut=1000, r=1.4, bend=-2)),
         (1.2, 3 * drum(90, 28, 1.1)), (0, 1.2 * drum(sec=.3)), (.6, 1.2 * drum(sec=.3))]
    return reverb(mix(*p), 2.2, .4, 120, 3000)


def click():
    """A soft, round water-drop tap, like a phone keyboard."""
    return mix((0, np.sin(sweep(.055, 520, 1150, 1.4)) * env(.055, .002, 2)), (0, .25 * noise(.012, 1500, 5000) * env(.012, .001)))


SOUNDS = {
    "kc_sfx_engine_loop": (engine_loop, 0.5), "kc_sfx_flame_loop": (flame_loop, 0.5),
    "kc_sfx_boost": (boost, 0.8), "kc_sfx_slingshot": (slingshot, 0.85),
    "kc_sfx_rock_primed": (rock_primed, 0.5), "kc_sfx_rock_break": (rock_break, 0.85), "kc_sfx_rock_split": (rock_split, 0.85),
    "kc_sfx_clang": (clang, 0.8), "kc_sfx_perfect": (perfect, 0.9),
    "kc_sfx_planet_hit": (planet_hit, 0.95), "kc_sfx_inferno_explode": (inferno_explode, 0.95), "kc_sfx_low_hp": (low_hp, 0.6),
    "kc_sfx_combo_up": (lambda: tune([79, 84], 0.05, 0.25), 0.5), "kc_sfx_combo_lost": (lambda: tune([67, 62], 0.09, 0.35), 0.5),
    "kc_sfx_wave_start": (lambda: tune([60, 67, 72], 0.12, 0.6), 0.7), "kc_sfx_wave_clear": (lambda: tune([67, 72, 76, 79], 0.1, 0.7), 0.7),
    "kc_sfx_victory": (victory, 0.85), "kc_sfx_game_over": (game_over, 0.85), "kc_sfx_click": (click, 0.5),
}


def main():
    global rng
    os.makedirs(OUT, exist_ok=True)
    for name, (make, peak) in SOUNDS.items():
        rng = np.random.default_rng(sum(name.encode()))  # its own seed, so changing one sound leaves the others alone
        a = make()
        a = a / np.abs(a).max() * peak
        with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
            f.setnchannels(1)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes((a * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    main()
