#!/usr/bin/env node
/* Writes tools/mimic/bake/MANIFEST.md from out/manifest.json (written by the bake) and the
 * hand-written header in MANIFEST.head.md. Run after bake.js:  node tools/mimic/bake/manifest_md.js
 */
'use strict';
const fs = require('fs');
const path = require('path');

const dir = __dirname;
const rows = JSON.parse(fs.readFileSync(path.join(dir, 'out', 'manifest.json'), 'utf8'));
const head = fs.readFileSync(path.join(dir, 'MANIFEST.head.md'), 'utf8');

const byFolder = {};
for (const r of rows) (byFolder[r.file.split('/')[0]] = byFolder[r.file.split('/')[0]] || []).push(r);

const esc = (s) => String(s).replace(/\|/g, '\\|');
let out = head.trimEnd() + '\n\n---\n\n## Files\n\n';
out += 'Columns: **px** texture size · **pivot** Unity normalized (0,0 = bottom-left) · **at** the logical point the pivot stands for · ';
out += '**k** texture px per logical px (PPU = 100k) · **9s** 9-slice border L,B,R,T in px. A note is printed once for a run of rows that share it.\n\n';
out += `Total: ${rows.length} files.\n\n`;
for (const [folder, list] of Object.entries(byFolder)) {
  out += `### ${folder}/ (${list.length})\n\n| file | px | pivot | at | k | 9s | drawn by | note |\n|---|---|---|---|---|---|---|---|\n`;
  let prevNote = null, prevSrc = null;
  for (const r of list) {
    const note = r.note === prevNote ? '〃' : esc(r.note);
    const src = r.src === prevSrc ? '〃' : esc(r.src);
    prevNote = r.note; prevSrc = r.src;
    out += `| ${r.file.slice(folder.length + 1)} | ${r.w}x${r.h} | ${r.pivot.join(', ')} | ${r.anchor.join(', ')} | ${r.scale} | ${r.border ? r.border.join(',') : ''} | ${src} | ${note} |\n`;
  }
  out += '\n';
}
fs.writeFileSync(path.join(dir, 'MANIFEST.md'), out);
console.log(`MANIFEST.md: ${rows.length} files in ${Object.keys(byFolder).length} folders`);
