"""Install the chosen ElevenLabs drafts (AudioDraft/slime/) into Assets/_Mimic/Sound/ and set their levels.

    python tools/mimic/audio/install_slime_audio.py            # every job of slime_audio.json
    python tools/mimic/audio/install_slime_audio.py --only hit,zap

The draft taken is AudioDraft/<preset out_dir>/<stem>.mp3, or the job's "pick" stem (e.g. "sfx_wave_2").
Each one overwrites Assets/_Mimic/Sound/<stem>.wav|.ogg in place, so its .meta (GUID, import settings) stays.

  SFX    leading and trailing silence cut (ElevenLabs makes 0.5 s at least), a 15 ms fade out, mono
         (mg_sting stays stereo), peak at -1 dBFS like every clip of the game. Its SfxMix volume is set so the
         clip plays at the job's "level": its loudest 100 ms, K-weighted (LUFS), at the volume it plays at.
         "mute": true keeps the row at 0 (the sound stays off).
  Music  stereo, nothing cut (a loop), gained in the file so its whole-file K-weighted loudness is the job's
         "level"; the music AudioSource's volume is not touched.

Needs numpy and ffmpeg (on PATH, or the imageio-ffmpeg binary).
"""
import argparse, json, math, re, shutil, subprocess, sys, wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
JOBS = Path(__file__).with_name("slime_audio.json")
PRESETS = ROOT / ".claude" / "elevenlabs" / "presets"
SOUND = ROOT / "Assets" / "_Mimic" / "Sound"
MIX = ROOT / "Assets" / "_Mimic" / "Data" / "SfxMix.asset"
SR = 44100
PEAK = 10 ** (-1 / 20)


def ffmpeg():
    ff = shutil.which("ffmpeg")
    if ff:
        return ff
    import imageio_ffmpeg
    return imageio_ffmpeg.get_ffmpeg_exe()


def decode(path):
    """-> float32 array [samples, channels] at 44.1 kHz."""
    probe = subprocess.run([ffmpeg(), "-i", str(path)], capture_output=True, text=True).stderr
    ch = 1 if re.search(r"Audio:.*\bmono\b", probe) else 2
    raw = subprocess.run([ffmpeg(), "-loglevel", "error", "-i", str(path), "-f", "f32le", "-ac", str(ch), "-ar", str(SR), "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, ch).copy()


def _biquad(x, b, a):
    b0, b1, b2 = (v / a[0] for v in b)
    a1, a2 = a[1] / a[0], a[2] / a[0]
    y = np.empty_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i, xi in enumerate(x.tolist()):
        yi = b0 * xi + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, xi, y1, yi
        y[i] = yi
    return y


def kweight(x):
    """ITU-R BS.1770 K-weighting (high shelf + high pass), coefficients for any rate (as pyloudnorm)."""
    A = 10 ** (4.0 / 40)
    w = 2 * math.pi * 1681.974450955533 / SR
    al = math.sin(w) / (2 * (1 / math.sqrt(2)))
    c, sA = math.cos(w), math.sqrt(A)
    shelf = ([A * ((A + 1) + (A - 1) * c + 2 * sA * al), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - 2 * sA * al)],
             [(A + 1) - (A - 1) * c + 2 * sA * al, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - 2 * sA * al])
    w = 2 * math.pi * 38.13547087602444 / SR
    al, c = math.sin(w) / (2 * 0.5003270373238773), math.cos(w)
    hp = ([(1 + c) / 2, -(1 + c), (1 + c) / 2], [1 + al, -2 * c, 1 - al])
    return np.stack([_biquad(_biquad(x[:, k].astype(np.float64), *shelf), *hp) for k in range(x.shape[1])], axis=1)


def loud100(x):
    """Loudest 100 ms (10 ms hop), K-weighted, LUFS. A clip shorter than 100 ms is one window padded with silence."""
    sq = (kweight(x) ** 2).sum(axis=1)
    n = int(0.1 * SR)
    if len(sq) <= n:
        return -0.691 + 10 * math.log10(max(sq.sum() / n, 1e-12))
    cs = np.concatenate([[0.0], np.cumsum(sq)])
    hop = int(0.01 * SR)
    ms = (cs[n::hop] - cs[:-n:hop][: len(cs[n::hop])]) / n
    return -0.691 + 10 * math.log10(max(ms.max(), 1e-12))


def whole(x):
    """Whole-file K-weighted loudness, LUFS (ungated: the music has no silence)."""
    return -0.691 + 10 * math.log10(max((kweight(x) ** 2).sum(axis=1).mean(), 1e-12))


def trim(x):
    env = np.abs(x).max(axis=1)
    p = env.max()
    on = np.nonzero(env > p * 10 ** (-45 / 20))[0]
    off = np.nonzero(env > p * 10 ** (-50 / 20))[0]
    a = max(0, on[0] - int(0.002 * SR))
    b = min(len(x), off[-1] + int(0.005 * SR))
    x = x[a:b].copy()
    f = min(int(0.015 * SR), len(x) // 10)
    if f > 1:
        x[-f:] *= np.linspace(1, 0, f, dtype=np.float32)[:, None]
    return x


def limit(x, gain):
    """x * gain with its peaks held under -1 dBFS by ffmpeg's lookahead limiter (its delay compensated)."""
    ch = x.shape[1]
    out = subprocess.run([ffmpeg(), "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", str(ch), "-i", "-",
                          "-af", f"alimiter=level_in={gain:.4f}:limit={PEAK * 0.97:.4f}:attack=2:release=40:level=false:latency=true",
                          "-f", "f32le", "-"], input=x.astype("<f4").tobytes(), capture_output=True, check=True).stdout
    y = np.frombuffer(out, dtype=np.float32).reshape(-1, ch).copy()
    return np.pad(y, ((0, max(0, len(x) - len(y))), (0, 0)))[: len(x)]


def write_wav(path, x):
    pcm = (np.clip(x, -1, 1) * 32767).round().astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(x.shape[1])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def write_ogg(path, x):
    subprocess.run([ffmpeg(), "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", str(x.shape[1]), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "6", str(path)], input=x.astype("<f4").tobytes(), check=True)


def guid(asset):
    m = re.search(r"^guid: ([0-9a-f]{32})", Path(str(asset) + ".meta").read_text(encoding="utf-8"), re.M)
    return m[1]


def set_mix(text, g, vol):
    pat = re.compile(r"(- Clip: \{fileID: 8300000, guid: " + g + r", type: 3\}\r?\n    Volume: )([0-9.eE-]+)")
    if not pat.search(text):
        sys.exit(f"SfxMix has no row for {g}")
    return pat.sub(lambda m: m[1] + (f"{vol:.2f}".rstrip("0").rstrip(".") if vol else "0"), text, count=1)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", help="comma list of groups or clip names")
    a = ap.parse_args()
    jobs = json.loads(JOBS.read_text(encoding="utf-8"))["jobs"]
    if a.only:
        want = {s.strip() for s in a.only.split(",")}
        jobs = [j for j in jobs if j["name"] in want or j["group"] in want]
    mix = MIX.read_text(encoding="utf-8")
    print(f"{'clip':22} {'secs':>5} {'LUFS':>6} {'level':>6}  volume / gain")
    for j in jobs:
        pr = json.loads((PRESETS / f"{j['preset']}.json").read_text(encoding="utf-8"))
        stem = f"{pr['prefix']}_{j['name']}"
        src = ROOT / "AudioDraft" / pr["out_dir"] / f"{j.get('pick', stem)}.mp3"
        x = decode(src)
        music = pr.get("to") == "ogg"
        dst = SOUND / f"{stem}.{'ogg' if music else 'wav'}"
        if not Path(str(dst) + ".meta").exists():
            sys.exit(f"{dst.name}: no .meta in {SOUND} (move the old clip there first, so its GUID stays)")
        if music:
            if x.shape[1] == 1:
                x = np.repeat(x, 2, axis=1)
            lufs = whole(x)
            gain = 10 ** ((j["level"] - lufs) / 20)
            limited = float(np.abs(x).max()) * gain > PEAK
            x = limit(x, gain) if limited else x * gain
            write_ogg(dst, x)
            print(f"{stem:22} {len(x) / SR:5.2f} {lufs:6.1f} {j['level']:6.1f}  file gain {20 * math.log10(gain):+.1f} dB"
                  + (f"  (limited, now {whole(x):.1f})" if limited else ""))
            continue
        if j["preset"] != "mg_sting":
            x = x.mean(axis=1, keepdims=True)
        x = trim(x)
        x *= PEAK / float(np.abs(x).max())
        lufs = loud100(x)
        short = j["level"] - lufs  # dB the clip lacks even at volume 1: made up by limiting its peaks
        drive = 0.0
        if short > 0.5 and not j.get("mute"):
            src, drive = x, short
            while True:  # a peaky clip loses most of the gain to the limiter: drive it harder, up to 6 dB more
                x = limit(src, 10 ** (drive / 20))
                lufs = loud100(x)
                if lufs >= j["level"] - 0.3 or drive >= short + 6:
                    break
                drive += 1.0
        write_wav(dst, x)
        vol = 0.0 if j.get("mute") else min(1.0, 10 ** ((j["level"] - lufs) / 20))
        mix = set_mix(mix, guid(dst), round(vol, 2))
        note = "  (muted)" if j.get("mute") else (f"  (limiter driven +{drive:.1f} dB)" if drive else "")
        print(f"{stem:22} {len(x) / SR:5.2f} {lufs:6.1f} {j['level']:6.1f}  {round(vol, 2)}{note}")
    MIX.write_text(mix, encoding="utf-8", newline="")


if __name__ == "__main__":
    main()
