/* Mutation pictures (the run's "roguelike skills", drafted between waves). Painted since 2026-11-10 (the user's call:
 * the drawn ones, one thing plus a corner badge, were still hard to read): each is a small scene of the Mimic DOING
 * what the card gives (spitting an acid bomb, belching fire, a third eye on its lid...), or the item that gets
 * stronger with a green up arrow. ChatGPT drew them in the talents' painted style, from a sheet of the painted talents
 * and the items they name, on white. Each was cut off the white ground, stripped of its own outer ink and kept in
 * source/mutations/{id}.png (square, the picture touching its edges); the bake puts the talents' navy outline
 * (PK_EDGE, PK_INK) round it, so both sets' outlines match. Still from the game's world only, and no numbers on the
 * art: the values are retuned in Rules > MutVal.
 *
 * Loads after talent_art.js (its ink). Drawn in a 1 x 1 box; jobs_icons.js fits it like a 1x1 item's picture.
 * Ids are Mutations.asset's.
 */
'use strict';

// id -> what its picture shows
const MUTATION_ART = {
  grow: 'the open chest, its belly of tan cells with a row of new green cells, a green plus',
  hide: 'the chest grown over with bark and leaves, a red heart, a green up arrow',
  nap: 'the shut chest asleep, a sleep bubble, a red heart over it',
  acid: 'the open chest spitting a bomb dripping with lime acid',
  gut: 'the chest jumping with a hiccup, cheeks puffed, a lightning bolt',
  greed: 'the War Crown and the Golden Pocket Watch, a green up arrow',
  tongue: 'the open chest, its belly one tray row: a coin, a gem and two new green slots, a green plus',
  shark: 'the Fang, long and sharp, a green up arrow',
  burp: 'the open chest belching a fireball',
  owl: 'the shut chest with a violet third eye on its lid, a curse skull before it',
  thorns: 'the chest with steel spikes along its lid, a sword snapping on them',
  chew: 'the open chest spitting a bomb along a green arrow that loops back into its mouth',
  magnet: 'the open chest, its tongue out, a gold star resting on it, a green up arrow',
  // Not drawn by ChatGPT (2026-12-07, stand-in art): composed from the Dagger's icon (its outer ink peeled), a painted
  // gold crit burst and Long Fangs' green arrow.
  critrate: 'the Dagger on the diagonal, a small gold crit burst at its tip, a green up arrow',
  critdmg: 'a big gold crit burst, the Dagger driven into it from the lower left, a green up arrow',
};
const MUTATION_PIC = {};
BAKE_LOADS.push(Promise.all(Object.keys(MUTATION_ART).map(async (id) => {
  const img = new Image(); img.src = 'source/mutations/' + id + '.png'; await img.decode(); MUTATION_PIC[id] = img;
})));

// the whole picture of a mutation, in its 1 x 1 box, with the talents' navy ink round it
function paintMutationArt(g, id) {
  const l = artLayer(g);
  l.imageSmoothingEnabled = true; l.imageSmoothingQuality = 'high';
  l.drawImage(MUTATION_PIC[id], 0, 0, 1, 1);
  artOutline(g, l, PK_EDGE * artUnit(g), PK_INK);
  artBlit(g, l);
}
