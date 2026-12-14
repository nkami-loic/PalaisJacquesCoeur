"""Genere la musique et les ambiances du palais (aucun echantillon externe, aucun droit d'auteur).

Usage : python Tools/gen_audio.py   (depuis la racine du projet ; necessite numpy)
"""
import wave
import numpy as np

SR = 44100
OUT = "Assets/Audio/Ambiance/"
rng = np.random.default_rng(1450)


def save(name, x, loop_fade=0.0):
    x = np.asarray(x, dtype=np.float64)
    if loop_fade:
        # fondu croise fin -> debut pour une boucle sans clic
        n = int(loop_fade * SR)
        head = x[:n].copy()
        x = x[n:]
        ramp = np.linspace(0, 1, n)
        x[-n:] = x[-n:] * (1 - ramp) + head * ramp
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.89
    with wave.open(OUT + name, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())


def lowpass(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def pluck(freq, dur, bright=0.5):
    """Corde pincee (Karplus-Strong) : timbre de luth."""
    n = int(dur * SR)
    period = int(SR / freq)
    buf = rng.uniform(-1, 1, period)
    buf = lowpass(buf, 2000 + 5000 * bright)
    out = np.empty(n)
    decay = 0.996
    for i in range(n):
        j = i % period
        v = buf[j]
        out[i] = v
        buf[j] = decay * 0.5 * (v + buf[(j + 1) % period])
    return out * np.exp(-np.linspace(0, dur * 1.6, n))


def note(name):
    names = {"D": 0, "E": 2, "F": 3, "G": 5, "A": 7, "B": 9, "C": 10}
    oct_ = int(name[-1])
    return 146.83 * 2 ** ((names[name[0]] + 12 * (oct_ - 3)) / 12)


def music():
    """Danse lente en mode de re (dorien) : luth + bourdon + tambourin. ~64 s, en boucle."""
    bpm = 84
    beat = 60 / bpm
    phrases = [
        "D4 F4 A4 G4 F4 E4 D4 - A3 C4 D4 E4 F4 E4 D4 -",
        "F4 G4 A4 C5 A4 G4 F4 G4 A4 G4 F4 E4 D4 E4 D4 -",
        "A4 A4 G4 F4 G4 A4 G4 F4 E4 F4 G4 F4 E4 D4 C4 -",
        "D4 E4 F4 G4 A4 G4 F4 E4 F4 E4 D4 C4 D4 - D4 -",
    ]
    seq = " ".join(phrases * 2).split()
    total = len(seq) * beat + 4
    out = np.zeros(int(total * SR))
    t = 0.0
    for s in seq:
        if s != "-":
            x = pluck(note(s), beat * 2.2, 0.55) * 0.55
            i = int(t * SR)
            out[i:i + len(x)] += x[: len(out) - i]
            # quinte basse sur les temps forts
            if int(round(t / beat)) % 4 == 0:
                b = pluck(note(s) / 2, beat * 3, 0.3) * 0.35
                out[i:i + len(b)] += b[: len(out) - i]
        t += beat
    # bourdon (re-la) facon vielle a roue
    tt = np.arange(len(out)) / SR
    drone = sum(np.sin(2 * np.pi * f * tt + 3 * np.sin(2 * np.pi * 0.2 * tt)) / (k + 1) ** 1.4
                for k, f in enumerate([73.42, 110.0, 146.83, 220.0, 293.66]))
    out += drone * 0.07 * (1 + 0.15 * np.sin(2 * np.pi * 0.11 * tt))
    # tambourin sur les temps 1 et 3
    hit = np.exp(-np.linspace(0, 30, int(0.25 * SR)))
    body = np.sin(2 * np.pi * 90 * np.arange(len(hit)) / SR) * hit
    for k in range(int(total / beat)):
        if k % 2 == 0:
            i = int(k * beat * SR)
            h = body * (0.4 if k % 4 == 0 else 0.22) + rng.uniform(-1, 1, len(hit)) * hit * 0.05
            out[i:i + len(h)] += h[: len(out) - i]
    # petite reverberation de salle
    rev = np.zeros_like(out)
    for d, g in [(0.031, .5), (0.047, .4), (0.071, .32), (0.113, .25), (0.17, .18), (0.26, .12)]:
        n = int(d * SR)
        rev[n:] += out[:-n] * g
    save("musique.wav", out + lowpass(rev, 3000) * 0.6, loop_fade=3.0)


def fire(dur=14.0, crackle=1.0):
    n = int(dur * SR)
    roar = lowpass(rng.normal(0, 1, n), 380) * (0.6 + 0.4 * lowpass(rng.normal(0, 1, n), 1.5) * 8)
    out = roar * 0.5
    for _ in range(int(dur * 11 * crackle)):
        i = rng.integers(0, n - 4000)
        ln = rng.integers(200, 2500)
        env = np.exp(-np.linspace(0, 9, ln))
        out[i:i + ln] += rng.uniform(-1, 1, ln) * env * rng.uniform(0.3, 1.6)
    return out


def wind(dur=24.0):
    n = int(dur * SR)
    tt = np.arange(n) / SR
    gust = 0.55 + 0.45 * np.sin(2 * np.pi * tt / 9.0) * np.sin(2 * np.pi * tt / 5.3)
    return lowpass(rng.normal(0, 1, n), 500) * gust + lowpass(rng.normal(0, 1, n), 1400) * 0.15 * gust ** 3


def bells():
    """Cloches de la chapelle (partiels inharmoniques d'une cloche)."""
    dur = 9.0
    n = int(dur * SR)
    tt = np.arange(n) / SR
    out = np.zeros(n)
    for start, f0 in [(0.0, 392.0), (1.1, 329.6), (2.2, 293.7), (3.3, 196.0)]:
        i = int(start * SR)
        t = tt[: n - i]
        b = sum(a * np.sin(2 * np.pi * f0 * r * t) * np.exp(-t * dcy)
                for r, a, dcy in [(0.5, .6, .5), (1, 1, .8), (1.2, .5, 1.2), (1.5, .35, 1.5), (2, .3, 2), (2.67, .2, 3)])
        out[i:] += b
    return out


if __name__ == "__main__":
    import os
    os.makedirs(OUT, exist_ok=True)
    music()
    save("feu_cheminee.wav", fire(), loop_fade=1.5)
    save("flambeau.wav", fire(10.0, 0.35), loop_fade=1.0)
    save("vent.wav", wind(), loop_fade=3.0)
    save("cloches.wav", bells())
    print("ok")
