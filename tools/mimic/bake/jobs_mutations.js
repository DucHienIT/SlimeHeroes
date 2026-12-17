// Row-major order in the transparent slime skill sheet. Keep legacy save IDs as sprite keys.
job('icons-mutation', async () => {
  const ids = 'grow hide nap gut greed shark burp owl thorns magnet critrate critdmg'.split(' ');
  const sheet = new Image();
  sheet.src = 'slime_mutations.png';
  await sheet.decode();
  const size = sheet.width / 4;
  const tile = makeCanvas(size, size);
  const ctx = tile.getContext('2d');
  for (const [i, id] of ids.entries()) {
    ctx.clearRect(0, 0, size, size);
    ctx.drawImage(sheet, -(i % 4) * size, -Math.floor(i / 4) * size);
    const b = alphaBounds(tile, 0);
    if (!b) throw new Error('Missing slime icon ' + id);
    const k = 224 / Math.max(b.w, b.h);
    const w = b.w * k, h = b.h * k;
    await bake('Icons/mut_' + id + '.png', {
      box: [0, 0, 128, 128], scale: 2, crop: false, src: 'slime_mutations.png'
    }, g => {
      g.imageSmoothingQuality = 'high';
      g.drawImage(tile, b.x, b.y, b.w, b.h, (256 - w) / 4, (256 - h) / 4, w / 2, h / 2);
    });
  }
});
