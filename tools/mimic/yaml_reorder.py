"""Put a Unity-saved prefab / scene back in its old document order, so the git diff shows only the real change.

    python tools/mimic/yaml_reorder.py OLD_COPY NEW_FILE [--check]

PrefabUtility.SaveAsPrefabAsset rewrites a big prefab (UIRoot) with thousands of documents moved around. This keeps
each document that is in both files at its old place with its new content, drops the removed ones, and puts each
added one right after the kept document that precedes it in the new file. It prints what was added, removed and
changed; --check only prints.
"""
import re, sys

HEAD = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?", re.M)


def split(text):
    starts = [m.start() for m in HEAD.finditer(text)]
    pre = text[:starts[0]] if starts else text
    docs = []
    for i, s in enumerate(starts):
        e = starts[i + 1] if i + 1 < len(starts) else len(text)
        m = HEAD.match(text, s)
        docs.append((m.group(2), text[s:e]))
    return pre, docs


def main():
    old_p, new_p = sys.argv[1], sys.argv[2]
    check = "--check" in sys.argv
    old = open(old_p, encoding="utf-8", newline="").read()
    new = open(new_p, encoding="utf-8", newline="").read()
    pre_o, docs_o = split(old)
    pre_n, docs_n = split(new)
    new_map = dict(docs_n)
    old_ids = [i for i, _ in docs_o]
    old_set = set(old_ids)
    removed = [i for i in old_ids if i not in new_map]
    added = [i for i, _ in docs_n if i not in old_set]
    changed = [i for i, d in docs_o if i in new_map and new_map[i] != d]
    print(f"docs old {len(docs_o)} new {len(docs_n)}: added {len(added)}, removed {len(removed)}, changed {len(changed)}")
    for i in added:
        print("  + ", new_map[i].splitlines()[0], (re.search(r"m_Name: (.*)", new_map[i]) or [None, ""])[1])
    for i in removed:
        print("  - ", dict(docs_o)[i].splitlines()[0])
    if check:
        return
    # where each added doc goes: after the nearest preceding doc (in the new file) that also exists in the old one
    after = {}
    last_kept = None
    for i, _ in docs_n:
        if i in old_set:
            last_kept = i
        else:
            after.setdefault(last_kept, []).append(i)
    out = [pre_n]
    for i in after.get(None, []):
        out.append(new_map[i])
    for i in old_ids:
        if i not in new_map:
            continue
        out.append(new_map[i])
        for a in after.get(i, []):
            out.append(new_map[a])
    text = "".join(out)
    assert sorted(split(text)[1]) == sorted(docs_n), "reorder lost or duplicated a document"
    open(new_p, "w", encoding="utf-8", newline="").write(text)
    print("reordered", new_p)


if __name__ == "__main__":
    main()
