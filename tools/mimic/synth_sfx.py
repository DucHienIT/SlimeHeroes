"""Renders the demo's synthesized sound effects (mimic-gobble-fpv/js/audio.js) to WAV.

    python tools/mimic/synth_sfx.py

Writes Assets/_Mimic/Sound/sfx_<name>.wav (44.1 kHz, 16-bit mono), one per entry of SFX.sounds, each
scaled to peak at -1 dBFS. The demo's own levels are quiet (its loudest clip, boom, peaks at 0.25, and
throw at 0.03), far under the game's music, and an AudioSource can only turn a clip down; so every clip
gets the whole range here and how loud it plays is Assets/_Mimic/Data/SfxMix.asset, set by ear.
A port of the WebAudio graph, not a recording:
  tone()  OscillatorNode: band-limited (additive Fourier series, like WebAudio's PeriodicWave,
          normalized to peak 1), frequency exponentialRamp freq -> slideTo over dur,
          gain exponentialRamp vol -> 0.001 over dur, stop at dur + 0.02.
  noise() white noise * (1 - i/n), BiquadFilter highpass at hp (Q = 1 dB, the WebAudio default),
          gain vol; and, not in the demo, a lowpass at lp (boom: the demo's was a hiss).
Two recipes are the port's own: boom (a thud) and evolve's tail (a chord, not a hiss); see art-and-audio.md.
  master  gain 0.35, as in SFX.init.
Noise is seeded per clip, so a re-run gives identical files.
"""
import math
import wave
from pathlib import Path

import numpy as np

SR = 44100
MASTER = 0.35
OUT = Path(__file__).resolve().parents[2] / "Assets" / "_Mimic" / "Sound"


def _series(kind):
    """(harmonic numbers, amplitudes) of WebAudio's built-in waveforms."""
    k = np.arange(1, 400)
    if kind == "sine":
        return np.array([1]), np.array([1.0])
    if kind == "square":
        odd = k[k % 2 == 1]
        return odd, 4 / (math.pi * odd)
    if kind == "sawtooth":
        return k, 2 / math.pi * ((-1.0) ** (k + 1)) / k
    if kind == "triangle":
        odd = k[k % 2 == 1]
        return odd, 8 / math.pi ** 2 * ((-1.0) ** ((odd - 1) // 2)) / odd ** 2
    raise ValueError(kind)


def _peak(kind):
    h, a = _series(kind)
    ph = np.linspace(0, 2 * math.pi, 4096, endpoint=False)
    return np.abs((a[:, None] * np.sin(h[:, None] * ph[None, :])).sum(0)).max()


PEAK = {k: _peak(k) for k in ("sine", "square", "sawtooth", "triangle")}


def _biquad(x, fc, high):
    """RBJ highpass or lowpass; WebAudio's BiquadFilter Q is in dB (the default, 1 dB)."""
    q = 10 ** (1 / 20)
    w0 = 2 * math.pi * fc / SR
    alpha = math.sin(w0) / (2 * q)
    cw = math.cos(w0)
    if high:
        b0, b1, b2 = (1 + cw) / 2, -(1 + cw), (1 + cw) / 2
    else:
        b0, b1, b2 = (1 - cw) / 2, 1 - cw, (1 - cw) / 2
    a0, a1, a2 = 1 + alpha, -2 * cw, 1 - alpha
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros(len(x))
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        xi = x[i]
        yi = b0 * xi + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, xi, y1, yi
        y[i] = yi
    return y


class Clip:
    def __init__(self, seed):
        self.buf = np.zeros(SR * 3)
        self.end = 0
        self.rng = np.random.default_rng(seed)

    def _add(self, start, sig):
        i0 = int(round(start * SR))
        self.buf[i0:i0 + len(sig)] += sig
        self.end = max(self.end, i0 + len(sig))

    def tone(self, freq, dur, kind="square", vol=0.3, slide=None, delay=0.0):
        n = int(round((dur + 0.02) * SR))
        t = np.arange(n) / SR
        u = np.minimum(t / dur, 1.0)
        f = freq * (max(20.0, slide) / freq) ** u if slide else np.full(n, float(freq))
        g = vol * (0.001 / vol) ** u
        phase = 2 * math.pi * np.cumsum(f) / SR
        h, a = _series(kind)
        sig = np.zeros(n)
        for hk, ak in zip(h, a):
            alive = hk * f < SR / 2          # band limit: drop harmonics above Nyquist
            if not alive.any():
                break
            sig += np.where(alive, ak * np.sin(hk * phase), 0.0)
        self._add(delay, sig / PEAK[kind] * g)

    def noise(self, dur, vol=0.3, hp=400, delay=0.0, lp=None):
        n = int(SR * dur)
        x = (self.rng.random(n) * 2 - 1) * (1 - np.arange(n) / n)
        y = _biquad(x, hp, high=True)
        # Not in the demo: a lowpass too, for a thud instead of a hiss (white noise over a highpass alone is all hiss)
        if lp:
            y = _biquad(y, lp, high=False)
        self._add(delay, y * vol)

    def samples(self):
        return np.clip(self.buf[:self.end] * MASTER, -1, 1)


# audio.js SFX.sounds, one to one (and the port's own, after them: the seeds go by position)
SOUNDS = {
    "chomp":  lambda c: (c.noise(0.08, 0.35, 200), c.tone(140, 0.09, "square", 0.2, 70)),
    "throw":  lambda c: c.tone(900, 0.06, "triangle", 0.08, 500),
    "hit":    lambda c: c.noise(0.05, 0.15, 1500),
    "arrow":  lambda c: c.tone(1400, 0.05, "sine", 0.06, 700),
    "fire":   lambda c: (c.noise(0.25, 0.22, 300), c.tone(200, 0.2, "sawtooth", 0.08, 90)),
    "zap":    lambda c: c.tone(1800, 0.12, "sawtooth", 0.08, 300),
    "heal":   lambda c: c.tone(660, 0.12, "sine", 0.12, 990),
    "shield": lambda c: c.tone(330, 0.15, "triangle", 0.15, 520),
    "gulp":   lambda c: (c.tone(300, 0.12, "sine", 0.25, 110), c.tone(180, 0.1, "sine", 0.2, 90, 0.08)),
    "spit":   lambda c: (c.noise(0.12, 0.3, 800), c.tone(500, 0.18, "sawtooth", 0.12, 120)),
    # The demo's boom was white noise over a 60 Hz highpass and a square: at full scale a hiss ("xa", the user's
    # call, 2026-11-16). A thud instead: the noise under a lowpass, and a triangle drop.
    "boom":   lambda c: (c.noise(0.35, 0.5, 40, lp=500), c.tone(120, 0.35, "triangle", 0.3, 40)),
    "hurt":   lambda c: c.tone(110, 0.14, "square", 0.22, 55),
    "merge":  lambda c: [c.tone(f, 0.12, "triangle", 0.15, None, i * 0.06) for i, f in enumerate([523, 659, 784, 1046])],
    "place":  lambda c: c.tone(220, 0.05, "triangle", 0.18, 160),
    "bad":    lambda c: c.tone(160, 0.12, "square", 0.12, 120),
    "steal":  lambda c: (c.tone(880, 0.1, "square", 0.14, 440), c.tone(660, 0.1, "square", 0.14, 330, 0.1)),
    "hex":    lambda c: c.tone(220, 0.5, "sine", 0.12, 110),
    "stone":  lambda c: c.noise(0.18, 0.3, 120),
    "kill":   lambda c: c.tone(520, 0.07, "square", 0.08, 260),
    "wave":   lambda c: [c.tone(f, 0.18, "square", 0.12, None, i * 0.1) for i, f in enumerate([392, 523, 659])],
    "win":    lambda c: [c.tone(f, 0.25, "triangle", 0.18, None, i * 0.12) for i, f in enumerate([523, 659, 784, 1046, 1318])],
    "lose":   lambda c: [c.tone(f, 0.3, "sawtooth", 0.12, None, i * 0.18) for i, f in enumerate([392, 330, 262, 196])],
    # The demo's arpeggio; its tail (a 2 kHz-highpassed noise and a sawtooth growl) was a hiss, the user's call
    # (2026-11-16): a held chord and three sparkles ring on instead.
    "evolve": lambda c: ([c.tone(f, 0.22, "triangle", 0.16, None, i * 0.07) for i, f in enumerate([392, 523, 659, 784, 1046, 1318, 1568])],
                         [c.tone(f, 0.7, "sine", 0.07, None, 0.49) for f in (784, 1046, 1318, 1568)],
                         [c.tone(f, 0.18, "sine", 0.035, None, d) for f, d in ((2093, 0.52), (2637, 0.6), (3136, 0.68))]),
    "burp":   lambda c: (c.tone(120, 0.35, "sawtooth", 0.25, 60), c.noise(0.3, 0.2, 200)),
    # not in the demo: the Holy Bell's toll (a struck bell: inharmonic sine partials over a short click)
    "bell":   lambda c: (c.noise(0.03, 0.08, 3000), c.tone(392, 1.0, "sine", 0.08), c.tone(784, 0.9, "sine", 0.14),
                         c.tone(940, 0.7, "sine", 0.06), c.tone(1568, 0.5, "sine", 0.06), c.tone(2350, 0.3, "sine", 0.04)),
}


def write_wav(path, x):
    pcm = (x * 32767).round().astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


PEAK_DB = -1.0


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for i, (name, recipe) in enumerate(SOUNDS.items()):
        clip = Clip(seed=1000 + i)
        recipe(clip)
        x = clip.samples()
        gain = 10 ** (PEAK_DB / 20) / np.abs(x).max()
        x = np.clip(x * gain, -1, 1)
        write_wav(OUT / f"sfx_{name}.wav", x)
        print(f"sfx_{name}.wav  {len(x) / SR:.2f} s  x{gain:.1f} ({20 * math.log10(gain):+.1f} dB)")


if __name__ == "__main__":
    main()
