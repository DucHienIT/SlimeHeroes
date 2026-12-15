"""Offline compile check for the Lion project while the Unity editor is closed.

    python tools/mimic/compile_check.py

Builds, in Unity's order and with Unity's own Roslyn:
  0. the first-party module assemblies (asmdefs under Assets/Modules/, e.g. Imba.Equipment), from their current
     sources, so a module edit is checked too; the later steps reference these builds instead of Unity's
  1. Assembly-CSharp       Unity's last response file, minus deleted files, plus new ones under Assets/
  2. Assembly-CSharp-Editor  same, for Editor/ folders
Outputs go to Temp/MimicCompile/. Exit code 0 = both compile.
The Bee response files go stale as files are added or deleted; this script corrects both directions.
"""
import glob
import json
import os
import re
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
os.chdir(ROOT)
CSC = r'C:/Program Files/Unity/Hub/Editor/6000.0.83f1/Editor/Data/DotNetSdkRoslyn/csc.dll'
OUT = 'Temp/MimicCompile'


def bee_rsp(name):
    hits = sorted(glob.glob(f'Library/Bee/artifacts/*/{name}.rsp'), key=os.path.getmtime)
    if not hits:
        sys.exit(f'no Bee response file for {name}: open the project in Unity once')
    return open(hits[-1], encoding='utf-8').read().splitlines()


def unquote(s):
    return s[1:-1] if s.startswith('"') and s.endswith('"') else s


def is_editor_path(p):
    return '/Editor/' in p.replace('\\', '/') + '/'


def asmdef_dirs():
    # Folders owned by an asmdef are compiled into that assembly, not Assembly-CSharp.
    return [os.path.dirname(p).replace('\\', '/') + '/' for p in glob.glob('Assets/**/*.asmdef', recursive=True)]


def loose_sources(editor):
    owned = asmdef_dirs()
    out = []
    for p in glob.glob('Assets/**/*.cs', recursive=True):
        p = p.replace('\\', '/')
        if any(p.startswith(d) for d in owned):
            continue
        if '/Plugins/' in p or p.startswith('Assets/Standard Assets/'):
            continue  # firstpass assemblies
        if is_editor_path(p) == editor:
            out.append(p)
    return out


MODULES = 'Assets/Modules/'


def module_asmdefs():
    # (assembly name, its folder, the names it references), for the asmdefs under Assets/Modules/.
    out = []
    for p in glob.glob(MODULES + '**/*.asmdef', recursive=True):
        data = json.load(open(p, encoding='utf-8-sig'))
        out.append((data['name'], os.path.dirname(p).replace('\\', '/') + '/', data.get('references', [])))
    return out


def module_sources(folder):
    # The .cs files under the asmdef's folder that no deeper asmdef owns.
    deeper = [d for d in asmdef_dirs() if d != folder and d.startswith(folder)]
    return [p.replace('\\', '/') for p in glob.glob(folder + '**/*.cs', recursive=True)
            if not any(p.replace('\\', '/').startswith(d) for d in deeper)]


def ref_pattern(names):
    # Matches a response file's reference to any of these assemblies (Unity's .dll or .ref.dll).
    return r'[\\/](' + '|'.join(re.escape(n) for n in names) + r')(\.ref)?\.dll'


def build_modules():
    # Each module assembly in dependency order; returns {name: built dll}, or None on a failure.
    todo, built = module_asmdefs(), {}
    while todo:
        ready = [m for m in todo if all(r in built or r not in [t[0] for t in todo] for r in m[2])]
        if not ready:
            sys.exit('asmdef reference cycle under ' + MODULES)
        for name, folder, _ in ready:
            todo.remove((name, folder, _))
            drop = ref_pattern(list(built)) if built else None
            dll = build(name, bee_rsp(name), module_sources(folder), list(built.values()), drop_ref=drop)
            if not dll:
                return None
            built[name] = dll
    return built


def build(name, lines, sources, extra_refs, drop_ref=None):
    os.makedirs(OUT, exist_ok=True)
    keep = []
    for line in lines:
        s = line.strip()
        if not s or s.startswith('-out:') or s.startswith('-refout:'):
            continue
        if s.endswith('.cs') or s.endswith('.cs"'):
            continue
        if drop_ref and s.startswith('-r:') and re.search(drop_ref, s):
            continue
        keep.append(s)
    out = f'{OUT}/{name}.dll'
    # Unity feeds Assets/csc.rsp to every assembly it compiles.
    if os.path.isfile('Assets/csc.rsp'):
        keep += [l.strip() for l in open('Assets/csc.rsp', encoding='utf-8') if l.strip()]
    keep.append(f'-out:"{out}"')
    keep += [f'"-r:{os.path.abspath(r)}"' for r in extra_refs]
    keep += [f'"{s}"' for s in sorted(set(sources))]
    rsp = f'{OUT}/{name}.rsp'
    open(rsp, 'w', encoding='utf-8').write('\n'.join(keep) + '\n')
    r = subprocess.run(['dotnet', CSC, '@' + rsp, '-nologo'], capture_output=True, text=True)
    msgs = [l for l in (r.stdout + r.stderr).splitlines() if ': error ' in l or (': warning ' in l and '_Mimic' in l)]
    status = 'OK' if r.returncode == 0 else 'FAILED'
    print(f'{name}: {status} ({len(sources)} files)')
    for m in msgs[:60]:
        print('   ', m)
    return out if r.returncode == 0 else None


def main():
    modules = build_modules()
    if modules is None:
        return 1
    mods = list(modules.values())
    # Mimic.Sim (the old pure-C# assembly) is gone; a stale reference to it is dropped. So are Unity's builds of
    # the modules, in favour of the ones just built.
    stale = r'Mimic\.Sim' + ('|' + ref_pattern(list(modules)) if modules else '')
    game = build('Assembly-CSharp', bee_rsp('Assembly-CSharp'), loose_sources(False), mods, drop_ref=stale)
    if not game:
        return 1
    editor = build('Assembly-CSharp-Editor', bee_rsp('Assembly-CSharp-Editor'), loose_sources(True),
                   [game] + mods, drop_ref=r'(Assembly-CSharp(\.ref)?\.dll|' + stale + ')')
    return 0 if editor else 1


if __name__ == '__main__':
    sys.exit(main())
