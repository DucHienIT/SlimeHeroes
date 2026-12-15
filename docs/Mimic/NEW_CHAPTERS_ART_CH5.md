# Chapter 5 Frostfang Caverns: prompt vẽ (ChatGPT)

14 tranh cho chapter 5 (`glacier`), vẽ trong project ChatGPT **"[Hybrid Team] Lion Fantasy Artstyle"**, nơi đã vẽ quái,
hành lang và item hiện có. Phần hướng dẫn viết tiếng Việt; prompt để nguyên tiếng Anh, dán thẳng vào ChatGPT. Mỗi prompt
ghi rõ cần đính kèm ảnh nào (đường dẫn tính từ gốc repo). Plan chung ở [NEW_CHAPTERS_PLAN.md](NEW_CHAPTERS_PLAN.md).

## Cách làm

1. Mỗi tranh một lượt chat, theo thứ tự bảng dưới. Vẽ hết quái trong **cùng một chat**, để màu và nét giống nhau.
2. Đính kèm đúng các ảnh mẫu ghi ở từng prompt.
3. Tranh hỏng thì bảo ChatGPT sửa đúng chỗ hỏng ("same picture, but ..."), đừng vẽ lại từ đầu.
4. Lưu PNG gốc, không cắt, không thu nhỏ, vào `tools/mimic/bake/source/incoming/glacier/` theo tên ở cột **File**.
   Nền không trong suốt (trắng, ô caro) cũng được: tôi cắt nền.
5. Báo tôi khi xong một nhóm. Tôi cắt nền, bake, đưa vào game, rồi gửi bảng hình (quái mới cạnh quái cũ, hành lang,
   item trong bụng) để bạn duyệt (bước 4 của plan).

| # | File | Tranh | Ảnh mẫu đính kèm |
|---|---|---|---|
| 1 | `corridor_glacier.png` | Hành lang băng | `corridor_dungeon.png`, `corridor_tomb.png` |
| 2 | `flame_glacier.png` | Lửa đuốc xanh trắng | `flame_dungeon.png`, `flame_tomb.png` |
| 3 | `raider.png` | Frost Raider | `warrior.png`, `archer.png`, `rider.png` |
| 4 | `icearcher.png` | Ice Archer | `archer.png`, `warrior.png`, tranh #3 |
| 5 | `wolfrider.png` | Wolf Rider | `rider.png`, `ogre.png`, tranh #3 |
| 6 | `shaman.png` | Frost Shaman | `mage.png`, `cleric.png`, tranh #3 |
| 7 | `snowman.png` | Living Snowman | `sapper.png`, `ghost.png`, tranh #3 |
| 8 | `yeti.png` | Boss W5: Great Yeti | `golem.png`, `dwarfking.png`, tranh #3 |
| 9 | `yeti_enraged.png` | Great Yeti nổi điên | tranh #8, `berserker.png`, `berserker_enraged.png` |
| 10 | `queen.png` | Boss W10: The Ice Queen | `lich.png`, `huntress.png`, tranh #6 |
| 11 | `icespear.png` | Frost Spear ★1 | `item_sword_art.png`, `item_flame_art.png` |
| 12 | `icespear_max.png` | Everfrost Lance ★5 | tranh #11, `item_sword_max_art.png`, `item_flame_max_art.png` |
| 13 | `snowball.png` | Snowball ★1 | `item_bomb_art.png`, `item_potion_art.png` |
| 14 | `snowball_max.png` | Frozen Comet ★5 | tranh #13, `item_bomb_max_art.png`, `item_potion_max_art.png` |

Ảnh mẫu nằm ở:
- hành lang, lửa: `tools/mimic/bake/source/corridor/`
- quái: `tools/mimic/bake/source/soldiers/`
- item ★1: `Assets/_Mimic/Art/Items/`; item ★5: `Assets/_Mimic/Art/Items/Max/`

## Luật chung (đã có sẵn trong từng prompt)

- **Quái:** chibi (đầu khoảng 40% chiều cao), nhìn thẳng, đứng đối xứng, hai chân dạng, thấy rõ cả hai bàn chân ở đáy,
  mặt giận nhìn thẳng vào người xem. Viền đen nâu dày đều, tô phẳng một lớp tối một lớp sáng. Nền trong, không bóng
  dưới đất, không chữ, không hiệu ứng (lấp lánh, phát sáng, hạt, tia).
- **Người tuyết không có chân** (không có bước đi). Các quái khác cần hai bàn chân tách nhau, vì máy cắt phần chân để
  làm bước đi.
- **Boss** chi tiết hơn quái thường (giáp, trang sức, nhiều mảng hơn) nhưng cùng tỉ lệ chibi. Độ to trong game do máy
  chỉnh, không cần vẽ boss to hơn.
- **Item:** cùng style với item hiện có: một vật, viền đen nâu dày, tô phẳng, không hiệu ứng. ★1 là bản mộc mạc nhất
  (gỗ, sắt, da). ★5 giữ **đúng dáng và hướng** của ★1, chỉ đổi vật liệu cho quý hơn.
- **Hành lang** giữ đúng bố cục của chapter 1: vòm cửa giữa, sàn, tường, chỗ đặt đuốc, như Necropolis và Lair đã làm.

## 1. Hành lang băng: `corridor_glacier.png`

Đính kèm: `corridor_dungeon.png`, `corridor_tomb.png`.

```
Redraw the first attached picture (a dungeon corridor seen in first person) as an ICE CAVE corridor, the way the
second attached picture redraws the same corridor as a green tomb. Keep EVERYTHING in exactly the same place and
size: the camera, the perspective, the far arched doorway in the middle with the two small glowing yellow eyes in
its darkness, the pillars, the floor tiles, the side walls, and the two empty iron torch brackets on the left and
right walls (leave the brackets EMPTY: no flame, the flame is added separately).

Theme: Frostfang Caverns. Walls built of big blocks of pale blue glacier ice with darker blue cracks, a few short
icicles hanging from the top edge, the floor of frosted blue-grey stone tiles with patches of snow along the walls.
Replace the props in the same spots: the crate and barrel on the left become a crate and barrel half buried in snow
with icicles; on the right a frozen round shield and a broken spear stuck in a snow drift instead of the sword and
crate. Cold blue-white light pools on the walls around the two torch brackets, like the warm light around them in the
original.

Same cartoon style as the attachments: thick dark outlines, flat colours with soft shading, no texture noise.
Landscape 3:2, 1536 x 1024. No characters, no text, no frame.
```

## 2. Lửa đuốc: `flame_glacier.png`

Đính kèm: `flame_dungeon.png`, `flame_tomb.png`.

```
Redraw the first attached flame (a flat cartoon torch flame in three layers) in an ICY BLUE-WHITE colour scheme, the
way the second attached picture recolours the same flame green. Exactly the same shape, layers and proportions:
outer layer deep icy blue, middle layer light cyan, inner core almost white. No outline added, no glow, no sparks.
Transparent background, the flame centred and filling the canvas height, portrait 2:3.
```

## 3. Frost Raider: `raider.png`

Đính kèm: `warrior.png`, `archer.png`, `rider.png`.

```
Draw a new enemy for the same game as the attached characters, in exactly their style: chibi proportions (big head
about 40% of the height, short body, stubby legs), thick even dark-brown outline, flat colours with one soft shade
and one highlight.

Character: FROST RAIDER, the basic foot soldier of a winter raiding army. A young northern raider in a white fur hood
with a blue cloth band, a padded blue-grey tunic with a brown leather belt and round gold buckle, fur boots. Holds a
short iron sword in his right hand and a small round wooden shield painted blue with a white snowflake in his left.

Strict front view, symmetric stance, feet apart and both feet fully visible at the bottom, angry face looking straight
at the viewer. One character, centred, full body. Transparent background, no ground shadow, no text, no effects (no
sparkles, glow, particles, breath clouds, motion lines). Square 1024 x 1024.
```

## 4. Ice Archer: `icearcher.png`

Đính kèm: `archer.png`, `warrior.png`, tranh #3 (`raider.png` đã duyệt).

```
Draw a new enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight). Same army as the third attached character
(the Frost Raider).

Character: ICE ARCHER. A hooded archer in a long white fur hood and a pale blue scarf over the lower face, a pale blue
tunic, fur boots, a quiver of arrows with white feathers on the back. Holds a short bow of pale birch wood with
ice-blue tips upright in the left hand. Must not look like the first attached archer: white and blue instead of green,
scarf instead of feather cap.

Strict front view, symmetric stance, feet apart and both feet fully visible at the bottom, angry eyes looking straight
at the viewer. One character, centred, full body. Transparent background, no ground shadow, no text, no effects.
Square 1024 x 1024.
```

## 5. Wolf Rider: `wolfrider.png`

Đính kèm: `rider.png`, `ogre.png`, tranh #3.

```
Draw a new enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight). Same army as the third attached character
(the Frost Raider).

Character: WOLF RIDER, the fastest foe. A big grey-and-white snow wolf seen strictly from the FRONT, head low and
snarling at the viewer, its two front paws apart at the bottom of the picture; a small raider in a white fur hood
rides on its back, seen from the front above the wolf's head, holding a short spear upright. The wolf's front paws are
the feet: both clearly visible, apart, at the very bottom. Compact: about as tall as the other characters, not a long
side view.

Angry faces on both, looking straight at the viewer. Transparent background, no ground shadow, no text, no effects (no
speed lines, no dust). Square 1024 x 1024.
```

## 6. Frost Shaman: `shaman.png`

Đính kèm: `mage.png`, `cleric.png`, tranh #3.

```
Draw a new enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight). Same army as the third attached character
(the Frost Raider).

Character: FROST SHAMAN, a spellcaster who stands back. An old shaman with a long white beard, wearing a headdress made
from a small white elk skull with antlers, a long white fur cloak over a blue robe that reaches the ground, bone
beads. Holds a gnarled wooden staff topped with a pointed blue ice crystal in his right hand, upright. Must not look
like the purple wizard attached: no pointed hat, no stars, white and blue.

Strict front view, symmetric stance, both boots showing apart under the robe's hem at the bottom, angry face looking
straight at the viewer. One character, centred, full body. Transparent background, no ground shadow, no text, no
effects (no glow on the crystal, no magic swirls). Square 1024 x 1024.
```

## 7. Living Snowman: `snowman.png`

Đính kèm: `sapper.png`, `ghost.png`, tranh #3.

```
Draw a new enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight).

Character: LIVING SNOWMAN, a foe that waddles to the player and bursts. A chubby snowman of two snowballs (small head,
big round body), angry coal eyes with thick frowning brows, a carrot nose, a jagged coal mouth, a dented iron bucket as
a helmet, a short tattered red scarf, two stick arms raised with twig fingers. It has NO legs: the bottom snowball
sits flat on the ground with a little snow around its base.

Strict front view, symmetric. One character, centred, full body. Transparent background, no ground shadow, no text, no
effects (no falling snow, no sparkles). Square 1024 x 1024.
```

## 8. Boss W5, Great Yeti: `yeti.png`

Đính kèm: `golem.png`, `dwarfking.png`, tranh #3.

```
Draw a BOSS enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight). A boss is drawn with more detail than a
common foe, like the first two attached bosses.

Character: GREAT YETI, a huge, slow, heavy beast of the frozen caves. Shaggy white fur in big tufts, a blue-grey face
and chest, two short curved horns, small angry eyes, a wide mouth with two lower fangs, enormous fists hanging low,
heavy bracers of blue ice crystals on its forearms bound with iron bands, a belt of rope with a bone ornament. Broad
and wide, a little wider than tall.

Strict front view, symmetric stance, the two big feet apart and fully visible at the bottom, angry face looking
straight at the viewer. One character, centred, full body. Transparent background, no ground shadow, no text, no
effects (no snow, no breath, no glow). Square 1024 x 1024.
```

## 9. Great Yeti nổi điên: `yeti_enraged.png`

Đính kèm: tranh #8 (`yeti.png` đã duyệt), `berserker.png`, `berserker_enraged.png`.

```
Redraw the first attached character (the Great Yeti) ENRAGED, the way the third attached picture is the enraged form
of the second: the same character, the same size, pose, colours and proportions, only angrier. Changes: glowing red
eyes, mouth wide open in a roar showing the fangs, fur standing up in spikes along the shoulders and head, fists raised
to shoulder height, one ice bracer cracked. Keep both feet apart and fully visible at the bottom, same place.

Strict front view, symmetric. Transparent background, no ground shadow, no text, no other effects. Square 1024 x 1024.
```

## 10. Boss W10, The Ice Queen: `queen.png`

Đính kèm: `lich.png`, `huntress.png`, tranh #6 (`shaman.png` đã duyệt).

```
Draw a BOSS enemy for the same game as the attached characters, in exactly their style (chibi proportions, thick even
dark-brown outline, flat colours with one soft shade and one highlight). A boss is drawn with more detail than a
common foe, like the first two attached bosses. She commands the army of the third attached character.

Character: THE ICE QUEEN, a cold sorceress queen. Pale blue skin, long white hair, a tall crown of jagged ice crystals
set in silver, a high collar of ice shards, a long gown in ice blue and white with silver trim that reaches the ground,
a short white fur cape. Holds a silver sceptre topped with a large six-pointed snowflake crystal upright in her right
hand; her left hand open at her side.

Strict front view, symmetric stance, both shoes showing apart under the gown's hem at the bottom, cold angry face
looking straight at the viewer. One character, centred, full body. Transparent background, no ground shadow, no text,
no effects (no glow, no snowflakes in the air, no magic). Square 1024 x 1024.
```

## 11. Frost Spear ★1: `icespear.png`

Đính kèm: `item_sword_art.png`, `item_flame_art.png`.

```
Draw a new item for the same game as the attached items, in exactly their style: one object, thick even dark-brown
outline, flat colours with one soft shade and one highlight, no effects.

Item: FROST SPEAR, the humblest version. A plain spear standing straight UP, like the two attached items: a plain wood
shaft with a leather grip wrap near the bottom and a small iron butt cap, and a simple leaf-shaped spearhead of pale
blue ice on top, bound to the shaft with rope. The spear is long and thin: it fills a tall 1 x 3 strip (three times
as tall as wide), centred.

No glow, no frost particles, no sparkles. Transparent background, no shadow. Portrait 2:3, 1024 x 1536.
```

## 12. Everfrost Lance ★5: `icespear_max.png`

Đính kèm: tranh #11 (`icespear.png` đã duyệt), `item_sword_max_art.png`, `item_flame_max_art.png`.

```
Redraw the first attached item (the Frost Spear) as its ultimate evolution, EVERFROST LANCE, the way the second and
third attached items are the ultimate forms of a plain sword and staff. Keep EXACTLY the same silhouette, size,
upright direction and proportions. Change only the materials: a white-silver shaft with ice-blue bands and a small
gold guard below the head, a larger clear ice-crystal blade with a darker blue core line, a small blue gem in the
guard, a gold butt cap.

No sparkles, glow, rings or light rays. Transparent background, no shadow. Portrait 2:3, 1024 x 1536.
```

## 13. Snowball ★1: `snowball.png`

Đính kèm: `item_bomb_art.png`, `item_potion_art.png`.

```
Draw a new item for the same game as the attached items, in exactly their style: one object, thick even dark-brown
outline, flat colours with one soft shade and one highlight, no effects.

Item: SNOWBALL, a thrown item. A round, hand-packed snowball, white with light blue shading on its lower right, a few
packed lumps and one small crack on the surface, a white highlight at the top left. Round and compact, filling a
square, centred, like the attached bomb.

No falling snow, no sparkles, no motion lines. Transparent background, no shadow. Square 1024 x 1024.
```

## 14. Frozen Comet ★5: `snowball_max.png`

Đính kèm: tranh #13 (`snowball.png` đã duyệt), `item_bomb_max_art.png`, `item_potion_max_art.png`.

```
Redraw the first attached item (the Snowball) as its ultimate evolution, FROZEN COMET, the way the second and third
attached items are the ultimate forms of a plain bomb and potion. Keep EXACTLY the same round silhouette, size and
position. Change only the materials: a sphere of clear blue glacier ice with a darker blue swirl inside, wrapped by a
thin silver band with a small six-pointed snowflake emblem and a blue gem at the front.

No sparkles, glow, comet tail, rings or light rays. Transparent background, no shadow. Square 1024 x 1024.
```

## Máy làm, không cần vẽ

Bước đi và chớp trúng đòn của quái, icon Encyclopedia, ảnh menu của chapter (ghép từ hành lang và lửa), nền bụng và thảm,
icon chapter và icon phép (emoji Noto: ❄️ và các phép), vòng phép của hex, lớp băng phủ item trúng phép (6 hình dạng).
