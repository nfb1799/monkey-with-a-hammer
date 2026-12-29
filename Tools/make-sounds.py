"""Makes every sound in Assets/Game/Audio from scratch, so nothing needs a license. Needs numpy.

Run from the project folder: python Tools/make-sounds.py
"""
import os
import wave
import numpy as np

RATE = 44100
OUT = "Assets/Game/Audio"
rng = np.random.default_rng(3)


def t(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def tone(freq, seconds, shape="sine"):
    """freq is a number, or (start, end) for a slide."""
    n = int(RATE * seconds)
    f = np.geomspace(*freq, n) if isinstance(freq, tuple) else np.full(n, float(freq))
    phase = np.cumsum(f) / RATE
    if shape == "sine":
        return np.sin(2 * np.pi * phase)
    if shape == "tri":
        return 2 * np.abs(2 * (phase % 1) - 1) - 1
    return np.tanh(3 * np.sin(2 * np.pi * phase))


def noise(seconds, low=20, high=16000):
    n = int(RATE * seconds)
    spectrum = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / RATE)
    spectrum *= 1 / (1 + (f / high) ** 4) * (1 - 1 / (1 + (f / low) ** 4))
    x = np.fft.irfft(spectrum, n)
    return x / np.abs(x).max()


def fade(x, decay, attack=0.002):
    """Quick attack, exponential decay (seconds to about a third), and a clean end."""
    s = np.arange(len(x)) / RATE
    tail = np.clip((len(x) / RATE - s) / 0.01, 0, 1)
    return x * np.clip(s / attack, 0, 1) * np.exp(-s / decay) * tail


def mix(*layers):
    """Layers are (start seconds, volume, samples)."""
    out = np.zeros(max(int(RATE * a) + len(x) for a, _, x in layers))
    for a, v, x in layers:
        i = int(RATE * a)
        out[i:i + len(x)] += v * x
    return out


def wood(freq, decay=0.06):
    """A struck block: a few uneven partials and a click."""
    s = decay * 7
    return mix((0, 1, fade(tone(freq, s), decay)), (0, .5, fade(tone(freq * 2.71, s), decay * .5)),
               (0, .25, fade(tone(freq * 5.2, s), decay * .25)), (0, .35, fade(noise(.03, 800, 6000), .006)))


def metal(freq, decay=0.25):
    s = decay * 5
    return sum(fade(tone(freq * k, s), decay / (1 + .4 * i)) / (1 + i) for i, k in enumerate((1, 1.48, 2.09, 2.76, 3.9)))


def marimba(freq, seconds=0.5):
    return mix((0, 1, fade(tone(freq, seconds), .16)), (0, .28, fade(tone(freq * 4, seconds), .04)), (0, .08, fade(noise(.02, 400, 4000), .005)))


def note(name):
    """"C4" and so on."""
    return 440 * 2 ** ((dict(C=-9, D=-7, E=-5, F=-4, G=-2, A=0, B=2)[name[0]] + 12 * (int(name[-1]) - 4) + name.count("#")) / 12)


def save(name, x, peak):
    x = np.asarray(x, float)
    x = x - x.mean()
    x = x / np.abs(x).max() * peak
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def looped(x, seconds):
    """Crossfades the end into the start."""
    n = int(RATE * seconds)
    over = len(x) - n
    a = np.linspace(0, 1, over)
    out = x[:n].copy()
    out[:over] = x[:over] * np.sqrt(a) + x[n:] * np.sqrt(1 - a)
    return out


def whoosh(low, high, seconds):
    s = t(seconds)
    return noise(seconds, low, high) * np.sin(np.pi * s / seconds) ** 2


def effects():
    for i in range(3):
        k = 1 + .12 * i
        save(f"swing{i + 1}", mix((0, 1, whoosh(300 * k, 1500 * k, .2)), (.02, .25, fade(tone((260 * k, 130 * k), .16), .08))), .5)
        save(f"clonk{i + 1}", mix((0, 1, wood(310 * k, .05)), (0, .7, metal(520 * k, .12)), (0, .8, fade(tone((190, 80), .15), .05))), .85)
        save(f"tock{i + 1}", mix((0, 1, wood(520 * k, .045)), (0, .3, fade(noise(.1, 300, 3000), .02))), .7)
        crack = mix(*[(j * .045 + rng.random() * .02, .3 + .1 * j, fade(noise(.05, 500, 5000), .01)) for j in range(5)])
        save(f"fell{i + 1}", mix((0, .5, crack), (.02, .25, fade(tone((230 * k, 120 * k), .3, "tri"), .15)), (.3, 1, wood(120 * k, .09)), (.36, .5, wood(180 * k, .05)), (.3, .5, fade(noise(.3, 200, 5000), .08))), .75)
        save(f"nail{i + 1}", mix((0, 1, fade(noise(.09, 900, 9000), .016)), (0, .7, fade(tone((900 * k, 220), .08), .03))), .6)
        # A slide whistle: up, then down.
        up = tone((500 * k, 1300 * k), .18)
        down = tone((1300 * k, 420 * k), .4)
        s = np.concatenate([up, down])
        save(f"yelp{i + 1}", fade(s * (1 + .12 * np.sin(2 * np.pi * 22 * np.arange(len(s)) / RATE)), .6, .02), .45)

    save("roll", mix((0, .7, whoosh(150, 900, .26)), (.03, .5, wood(200, .03)), (.11, .5, wood(240, .03)), (.19, .5, wood(190, .03))), .5)
    save("slam", mix((0, 1, fade(tone((130, 38), .5), .16)), (0, .8, fade(noise(.5, 60, 2500), .09)), (0, .6, wood(150, .08)), (.14, .2, wood(420, .03)), (.21, .14, wood(510, .03))), .95)
    # Bat crack plus a rising ring.
    save("bat", mix((0, 1, wood(760, .05)), (0, .5, fade(noise(.05, 1500, 9000), .01)), (.01, .45, fade(tone((700, 1500), .3), .12))), .9)
    wobble = t(.35)
    save("hurt", mix((0, .9, fade(np.sin(2 * np.pi * (620 * wobble - 500 * wobble ** 2) + 3 * np.sin(2 * np.pi * 17 * wobble)), .16)), (0, .8, wood(180, .06))), .8)
    save("windup", mix(*[(i * .11, .5 + .1 * i, wood(880 + 110 * i, .02)) for i in range(5)]), .45)
    save("ignite", mix((0, 1, whoosh(120, 1400, .5)), (.04, .4, fade(tone((90, 190), .4), .2, .08))), .7)
    save("blast", mix((0, 1, fade(tone((160, 34), .8), .2)), (0, 1, fade(noise(.8, 40, 1800), .16)), (0, .4, fade(noise(.1, 1000, 8000), .02))), .95)
    save("volley", mix(*[(i * .09, 1, fade(tone((420, 120), .16), .05)) for i in range(7)], *[(i * .09, .5, fade(noise(.12, 200, 2500), .03)) for i in range(7)]), .8)
    junk = [(0.05 + rng.random() * .6, .25 + .25 * rng.random(), metal(rng.uniform(380, 1500), .05)) for _ in range(12)]
    save("smash", mix((0, 1, fade(tone((170, 45), .4), .12)), (0, .8, fade(noise(.35, 150, 5000), .07)), (0, .6, metal(300, .3)), *junk), .95)
    save("generator", mix((0, 1, fade(tone((170, 45), .4), .12)), (0, .7, fade(noise(.35, 150, 5000), .07)), (.1, .45, fade(tone((640, 50), 1.1, "saw"), .7)), *junk), .95)
    bigger = [(0.1 + rng.random() * 1.3, .25 + .3 * rng.random(), metal(rng.uniform(220, 1200), .08)) for _ in range(26)]
    save("hq", mix((0, 1, fade(tone((140, 30), 1.2), .35)), (0, 1, fade(noise(1.2, 40, 3000), .25)), (.3, .8, fade(tone((110, 28), 1), .3)), (.62, .7, fade(noise(.8, 40, 2500), .2)), *bigger), .98)
    s = t(.45)
    save("boing", fade(np.sin(2 * np.pi * (240 * s + 6 * np.sin(2 * np.pi * 13 * s) * np.exp(-s * 5))), .16) + .4 * fade(tone(480, .45), .05), .75)
    save("shielddown", mix((0, .8, fade(tone((1100, 90), .9, "tri"), .6)), (.75, 1, metal(260, .25)), (.75, .7, fade(noise(.4, 300, 9000), .1))), .8)
    save("prop", mix((0, 1, metal(880, .1)), (0, .6, wood(260, .05)), *[(.12 + .07 * i, .4, metal(1900 + 230 * (i * 7 % 5), .06)) for i in range(6)]), .7)
    save("hiss", fade(noise(.6, 2500, 12000), .18, .01), .5)
    for i, n in enumerate(("C5", "E5", "G5", "C6")):
        save(f"grow{i + 1}", mix((0, 1, marimba(note(n))), (.04, .3, fade(tone((note(n), note(n) * 1.5), .12), .06))), .5)
    save("click", wood(640, .03), .55)
    win = [("C5", 0), ("E5", .13), ("G5", .26), ("C6", .39), ("G5", .56), ("C6", .69), ("E6", .82)]
    save("won", mix(*[(a, 1, marimba(note(n), .8)) for n, a in win], (.82, .6, marimba(note("C6"), 1.2)), (.82, .6, marimba(note("G5"), 1.2)), *[(a, .3, wood(300, .03)) for _, a in win]), .85)
    sad = mix(*[(a, 1, fade(tone((note(n), note(n) * f), d, "tri") * (1 + .1 * np.sin(2 * np.pi * 6 * t(d))), .5, .03)) for n, a, d, f in (("G4", 0, .3, .97), ("F#4", .32, .3, .97), ("F4", .64, .3, .97), ("E4", .96, 1.0, .8))])
    save("lost", sad, .6)

    n = 2.5
    s = t(n)
    save("flameloop", looped(noise(n, 80, 1300) * (1 + .35 * noise(n, 2, 14)), 2), .6)
    pops = np.zeros(int(RATE * 4.5))
    for _ in range(90):
        i = int(rng.random() * (len(pops) - 3000))
        x = fade(noise(.03, 700, 7000), .004) * rng.uniform(.2, 1)
        pops[i:i + len(x)] += x
    save("fireloop", looped(.35 * noise(4.5, 60, 700) + pops, 4), .6)


def music():
    """Sixteen bars of toy band: marimba tune, plucked bass, woodblocks and shaker."""
    beat = 60 / 116
    bars = 16
    out = np.zeros(int(RATE * beat * 4 * bars) + RATE * 2)

    def put(at, volume, x):
        i = int(RATE * beat * at)
        out[i:i + len(x)] += volume * x

    chords = ["C", "C", "F", "G", "C", "A", "F", "G", "F", "C", "D", "G", "F", "C", "G", "C"]
    third = dict(C="E", F="A", G="B", A="C", D="F")
    fifth = dict(C="G", F="C", G="D", A="E", D="A")
    a = [("G4", 0, 1), ("E5", 1, 1), ("D5", 1.5, 1), ("C5", 2, 1), ("A4", 3, .8), ("G4", 3.5, .8)]
    b = [("C5", 0, 1), ("C5", .5, .7), ("D5", 1, .8), ("E5", 1.5, 1), ("G5", 2.5, 1)]
    c = [("A4", 0, 1), ("C5", .5, .8), ("F5", 1, 1), ("E5", 2, .8), ("C5", 2.5, .8), ("A4", 3, 1)]
    d = [("B4", 0, 1), ("D5", .5, .8), ("G5", 1, 1), ("F5", 2, .8), ("D5", 3, .8)]
    e = [("F5", 0, 1), ("E5", .75, .8), ("F5", 1.5, 1), ("A5", 2, 1), ("F5", 3, .8)]
    f = [("E5", 0, 1), ("D5", .75, .8), ("E5", 1.5, 1), ("G5", 2, 1), ("E5", 3, .8)]
    g = [("D5", 0, 1), ("F5", .75, .8), ("A5", 1.5, 1), ("F5", 2.5, 1), ("D5", 3, .8)]
    end = [("C5", 0, 1), ("G4", 1, .8), ("C5", 2, 1)]
    tune = [a, b, c, d, a, [("A4", 0, 1), ("C5", 1, 1), ("E5", 1.5, 1), ("A5", 2.5, 1)], c, d, e, f, g, d, e, f, d, end]
    for bar in range(bars):
        root = chords[bar]
        for n, at, v in tune[bar]:
            put(bar * 4 + at, .5 * v, marimba(note(n), .6))
        for k, n in ((0, root), (2, fifth[root])):
            f0 = note(n + "2") if n in "FGAB" else note(n + "3")
            put(bar * 4 + k, .55, fade(tone(f0, .5, "tri"), .2, .004))
        for k in (1, 3):
            for n in (root, third[root], fifth[root]):
                put(bar * 4 + k, .1, marimba(note(n + "4"), .25))
        for k in range(8):
            put(bar * 4 + k / 2, .05 if k % 2 == 0 else .09, fade(noise(.05, 5000, 14000), .015))
        for k, p in ((0, 420), (1.5, 560), (2.5, 560), (3, 420)):
            put(bar * 4 + k, .14, wood(p, .025))
    n = int(RATE * beat * 4 * bars)
    out[:len(out) - n] += out[n:]
    save("music", out[:n], .8)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    effects()
    music()
