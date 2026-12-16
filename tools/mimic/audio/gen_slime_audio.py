"""Generate the slime-theme sounds listed in slime_audio.json with the imba-audio plugin (ElevenLabs).

    python tools/mimic/audio/gen_slime_audio.py --dry-run          # print every request, spend nothing
    python tools/mimic/audio/gen_slime_audio.py                    # all jobs, 1 draft each
    python tools/mimic/audio/gen_slime_audio.py --only ui          # a group (ui, belly, fight, stinger, music) ...
    python tools/mimic/audio/gen_slime_audio.py --only hit,zap --n 3   # ... or clip names, 3 drafts each

Drafts go to AudioDraft/slime/<ui|sfx|jingle|music>/ (gitignored). Nothing here touches Assets/.
Each real call spends ElevenLabs credits; music costs the most.
"""
import argparse, glob, json, os, shutil, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
JOBS = Path(__file__).with_name("slime_audio.json")


def el_audio():
    p = os.environ.get("EL_AUDIO")
    if p:
        return p
    hits = sorted(glob.glob(str(Path.home() / ".claude/plugins/cache/imba/imba-audio/*/skills/elevenlabs-audio/scripts/el_audio.py")))
    if not hits:
        sys.exit("imba-audio plugin not found: set EL_AUDIO to el_audio.py")
    return hits[-1]


def ffmpeg_env():
    """el_audio.py converts with `ffmpeg` on PATH; fall back to the imageio-ffmpeg binary if there is none."""
    env = dict(os.environ)
    if shutil.which("ffmpeg"):
        return env
    try:
        import imageio_ffmpeg
        src = imageio_ffmpeg.get_ffmpeg_exe()
    except Exception:
        print("ffmpeg not found: drafts stay MP3", file=sys.stderr)
        return env
    d = Path(tempfile.gettempdir()) / "el_ffmpeg"
    d.mkdir(exist_ok=True)
    dst = d / ("ffmpeg.exe" if os.name == "nt" else "ffmpeg")
    if not dst.exists():
        shutil.copy2(src, dst)
    env["PATH"] = str(d) + os.pathsep + env.get("PATH", "")
    return env


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", help="comma list of groups or clip names")
    ap.add_argument("--n", type=int, default=1, help="drafts per clip (each one costs credits)")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--workers", type=int, default=3)
    a = ap.parse_args()

    jobs = json.loads(JOBS.read_text(encoding="utf-8"))["jobs"]
    if a.only:
        want = {s.strip() for s in a.only.split(",")}
        jobs = [j for j in jobs if j["name"] in want or j["group"] in want]
    if not jobs:
        sys.exit("no job matches --only")

    script, env = el_audio(), ffmpeg_env()

    def run(j):
        kind = "music" if j["preset"] in ("mg_bgm", "mg_jingle") else "sfx"
        cmd = [sys.executable, script, kind, "--preset", j["preset"], "--name", j["name"], "--prompt", j["prompt"], "--n", str(a.n)]
        if "duration" in j:
            cmd += ["--duration", str(j["duration"])]
        if "length" in j:
            cmd += ["--length", str(j["length"])]
        if a.dry_run:
            cmd.append("--dry-run")
        r = subprocess.run(cmd, cwd=ROOT, env=env, capture_output=True, text=True, encoding="utf-8")
        return j["name"], r.returncode, (r.stdout + r.stderr).strip()

    failed = 0
    with ThreadPoolExecutor(max_workers=1 if a.dry_run else a.workers) as ex:
        for name, code, out in ex.map(run, jobs):
            print(f"== {name}" + ("" if code == 0 else f"  FAILED ({code})"))
            print(out)
            failed += code != 0
    print(f"\n{len(jobs) - failed}/{len(jobs)} ok")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
