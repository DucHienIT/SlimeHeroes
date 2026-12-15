# Chapter 7: Elderwood (rừng già) — plan (2026-12-08)

Chapter 7 **Elderwood** (rừng già, quân tộc Elf), thêm sau Sunken Swamp. Làm theo cách của chapter 5-6
([NEW_CHAPTERS_PLAN.md](NEW_CHAPTERS_PLAN.md), mục 12) và tính sẵn những gì đã vấp ở đó (mục 9). Tên, số và danh sách
wave dưới đây là nháp. Khi đã vào asset thì asset là nguồn đúng, và [sim.md](sim.md) giữ số cân bằng đo được.

Chưa có dòng code nào. **Mục 1 đã chốt (08/12): theo cột đề xuất** (1a, 2c, 3a, 4a, 5b), giữ tên nháp (6), làm thêm để
sau (7).

## 1. Cần bạn chốt

| # | Câu hỏi | Lựa chọn | Đề xuất (đã chốt 08/12) |
|---|---|---|---|
| 1 | Chapter 5-6 chưa chơi thử (bước 5 và 8 của plan cũ đã bỏ qua) | (a) chơi thử chapter 5-6 và commit chapter 6 trước, rồi mới làm chapter 7; (b) làm chapter 7 luôn, chơi thử cả ba một lượt | (a): lỗi hình hay HUD của chapter 5-6 sẽ lặp lại ở chapter 7 |
| 2 | Ai vẽ art | (a) tôi vẽ tạm bằng code như chapter 5-6; (b) bạn hoặc artist vẽ bằng ChatGPT theo prompt tôi viết; (c) code trước để chạy được, tranh thật thay sau (chỉ cần thay file trong `tools/mimic/bake/source/` rồi bake lại) | (c) |
| 3 | Item trúng phép rễ cây trông thế nào | (a) look mới `Vine`: rễ quấn quanh item (6 hình phủ mới, máy bake ra), phép làm chậm thì phủ bào tử và dấu 🍄; (b) dùng lại lớp bùn của chapter 6 | (a): mỗi chapter một dấu ấn; code giống hệt băng / bùn |
| 4 | Cơ chế mới (tối đa một) | (a) **Elf né đòn**: quái có `Dodge` né một phần đòn của item (chữ "DODGED" đã có sẵn cho Mimic); (b) không cơ chế mới, đủ chất Elf nhờ do thám tàng hình (cơ chế ẩn hiện của Ghost) và tiên bay (cơ chế bay của Dragon Rider) | (a): một cơ chế nhỏ (~30 dòng + test), làm item bắn nhiều phát và chí mạng có giá trị hơn |
| 5 | Thước đo cân bằng | (a) giữ 30 bước talent, chapter 7 ~23% (thấp hơn chapter 6 khoảng 5 điểm); (b) đo số talent người chơi có khi mở chapter 7 (dự đoán ~35-38 bước), rồi đặt mục tiêu ở mốc đó | (b): người chơi tới chapter 7 đã mạnh hơn nhiều so với lúc mở chapter 5 |
| 6 | Tên chapter, quái, phép, item (mục 3) | giữ tên nháp / bạn đặt lại | giữ tên nháp |
| 7 | Làm thêm: lá rơi, đom đóm, âm thanh riêng (rễ quấn, tiên vỗ cánh) | làm ngay / để sau | để sau, như chapter 5-6 |

**Bước 2-4 (08/12): xong**, chưa commit, chưa chơi thử. Bạn bảo làm luôn chapter 7, không chờ chơi thử chapter 5-6
(quyết định 1 đổi thành 1b); chapter 6 đã commit (865c98f0). EditMode suite 337/337.
- Bước 2: look `Vine` (enum, lớp rễ trong `BellyArt`, kiểu bào tử `_spore` trên ItemView.prefab, job `coats` vẽ
  `shape_{fp}_vine`, dấu 🍄 `ui_spore`, câu Encyclopedia), test `HexTests` thêm ca Vine. Né đòn: `EnemyDef.Dodge`,
  `DamageSystem.Hit` gieo cho đòn của item, vụ nổ (`HitOpts.Blast`) và đòn của chính Mimic luôn trúng, chữ "dodge!" trên
  quái, dòng Encyclopedia; test `FoeDodgeTests`.
- Bước 3: `Chapter_forest.asset` sau `swamp` (Bot Lab, `BotRunTests`), 9 quái, 4 phép, 2 item, 10 wave đúng mục 3.
  Cân bằng ở 43 bước talent: **32%** (8 bộ seed x 80 trận), `HpMul` 1.75, Elf Queen 8000 máu. Thua: wave 9 44%, wave 10
  31%, wave 1-3 gần 0, Elder Treant 7%; đỉnh 25 quái. Tắt né đòn thì 39%. Ở 30 bước talent: 9%. Chi tiết trong sim.md
  "Chapter 7 (Elderwood)".
- Đổi tên so với nháp: tiến hoá của Elven Longbow là **Thornwood Bow / Starsong Bow** (nháp Moonbow trùng gần với
  "Moonlight Bow", ★5 của Bow).
- Bước 4: tranh tạm vẽ bằng code (9 quái, 2 item ★1 / ★5, hành lang rừng: tán lá trên trần, rễ sát mép tường, vệt nắng,
  lá rụng, nấm phát sáng; lửa vàng nhạt), bake, nối: FoeArt 9 dòng (Pixie bay như Dragon Rider), `CorridorTheme_forest`
  trên FieldView, lửa trong atlas Field (đã chạy Apply Texture Overrides), nền bụng, thảm, ảnh menu, icon (chapter 🌳,
  phép 🌿 🍄 🪵 🌹).

## 2. Chỗ của chapter 7 trong game

- **Thứ tự:** `crypt, mine, tomb, lair, glacier, swamp, forest`, rồi tới các vòng lặp. `crypt_2` lùi từ chapter 7
  xuống chapter 8; game có 7 x 11 = 77 chapter.
- **Save cũ:** không cần code mới. Chapter đang chọn đã lưu theo id, chapter có kỷ lục luôn mở (việc 7 của plan cũ).
  Người đang ở `crypt_2` vẫn ở `crypt_2`, chỉ là nó thành chapter 8.
- **Mở khoá:** wave 5 của Sunken Swamp. Không kit riêng, không cắt wave. Nightmare vẫn mở sau chapter 5 (cổng theo số).
- **Thưởng:** `Reward` 6.8, nối chuỗi 4.2 / 5.4.
- **Item rơi:** item mới rơi từ chapter 7 (`ItemDef.Chapter` 6); vòng lặp có tất cả.
- **Analytics:** `mission_id` của mọi chapter vòng lặp tăng 1; `mission_name` (`main_<id>`) giữ nguyên.
- **Không đụng:** Equipment, daily quest, tutorial, các scene CPI.

## 3. Thiết kế

| | |
|---|---|
| Id, theme | `forest` |
| Tên | Elderwood |
| Horde | The Elven Wardens |
| Blurb | Giant old trees, roots like walls, glowing mushrooms. The elf wardens want their gold back. |
| Số khởi điểm | `HpMul` 1.6 (giữa chapter 5 là 2.0 và chapter 6 là 1.4), `DmgMul` 0.9, `Reward` 6.8; bot chỉnh tiếp |
| Dấu ấn | Elf né đòn (nếu chọn 4a); do thám tàng hình; tiên bay mà Fang không cắn tới; cây hộ vệ giáp dày; phép rễ quấn item |

### Quái (7 mới + 2 boss, thêm `thief` và `ogre` có sẵn)

| Id | Tên | Vai | Dựa trên |
|---|---|---|---|
| `warden` | Elf Warden | cận chiến cơ bản, né 15% (4a) | số của `warrior` |
| `elfarcher` | Elf Archer | đứng xa bắn tên, né 15% (4a) | `archer` |
| `scout` | Elf Scout | nhanh, lúc hiện lúc ẩn (lúc ẩn không đánh trúng được); Holy Candle trong bụng làm lộ | `ghost` (`PhaseShow` / `PhaseHide`) + tốc độ của `thief` |
| `pixie` | Pixie | nhỏ, bay: Fang không cắn tới, vũng lửa không đốt | `rider` (`Fly`) |
| `treant` | Treant | chậm, máu và giáp dày, chắn đường | `knight` (giáp) / `ogre` |
| `dryad` | Dryad | đứng xa; vỏ cây cho quái quanh nó +2 giáp; niệm Spore Cloud | `shieldbearer` (`AuraArmor`) + Cast |
| `druid` | Elf Druid | đứng xa, niệm Entangle | `mage` (Cast) |
| `eldertree` | **Boss W5:** The Elder Treant | to, chậm, giáp 5; Root Slam quấn cả một hàng bụng; cứ ~13 s gọi 2 Pixie | Cast + Summon (như Drill King) |
| `elfqueen` | **Boss W10:** The Elf Queen | đứng xa, bắn tên sát thương lớn; mưa tên (6 mũi); Thorn Storm quấn 5 ô rải rác; gọi 2 Elf Warden | Arrow + Volley (như Dragon Huntress) + Cast + Summon |

Bài học đã tính vào (chapter 5-6): boss W10 phải có đòn gây sát thương thật; quân gọi thêm có giới hạn (pool 72, đỉnh
dưới 50); boss không cao hơn Dragonslayer (chạm HUD).

### Phép (look `Vine` nếu chọn 3a)

| Id | Tên | Hiệu ứng | Hình | Ai niệm |
|---|---|---|---|---|
| `entangle` | Entangle | Stun | 2x2 | Elf Druid |
| `spores` | Spore Cloud | Sick: item nạp chậm 50% | 2x2 | Dryad |
| `rootslam` | Root Slam | Stun | 1 hàng | The Elder Treant |
| `thorns` | Thorn Storm | Stun | 5 ô rải rác | The Elf Queen |

### Wave (nháp)

| # | Tên | Quái |
|---|---|---|
| 1 | Into the Woods | warden 6, elfarcher 2 |
| 2 | Arrows in the Leaves | warden 6, elfarcher 4, pixie 3 |
| 3 | Unseen | scout 4, warden 6, elfarcher 2 |
| 4 | Living Bark | dryad 1, treant 2, warden 8, elfarcher 3 |
| 5 | BOSS: The Elder Treant | warden 5, eldertree, pixie 4, dryad 1 |
| 6 | Pixie Swarm | pixie 8, warden 6, druid 1, elfarcher 3 |
| 7 | Tangled Roots | druid 2, treant 3, warden 8, scout 3 |
| 8 | The Hunt | elfarcher 6, scout 4, pixie 4, thief 3, ogre 1 |
| 9 | The Whole Court | warden 12, treant 3, elfarcher 4, pixie 6, dryad 2, druid 2 |
| 10 | BOSS: The Elf Queen | warden 8, treant 2, elfqueen, pixie 4, dryad 1 |

Đông nhất là wave 9: 29 quái, cộng quân boss gọi ở wave 5 và 10.

### Item quà

| Id | Tên (★4 / ★5) | Loại | Đòn | Quà vòng |
|---|---|---|---|---|
| `thornwhip` | Thorn Whip (Briar Lash / Worldroot Whip) | Melee, 1x3 | Cleave (quét quái ở miệng, như Sword) + chảy máu (`OnHit.BleedDps`) | I |
| `elvenbow` | Elven Longbow (Moonbow / Starsong Bow) | Ranged, 1x3 | Snipe (bắn quái xa nhất, như Bow) + xuyên giáp (`ArmorBreak`) | II (Elderwood II) |

Cleave và Snipe đã truyền hiệu ứng trúng đòn (kiểm lại khi làm). Xuyên giáp có lý do để có mặt: Treant, Dryad và hai
boss đều có giáp. Số và tiến hoá làm trong Designer.

## 4. Code dùng chung: chỉ những việc này

| # | Việc | Khi nào | Quy mô |
|---|---|---|---|
| 1 | `Chapter_forest.asset` vào `MimicDatabase._chapters` (sau `swamp`) và danh sách của Bot Lab; ca chapter 7 trong `BotRunTests` | luôn | data + 2 dòng test |
| 2 | Look `Vine`: thêm giá trị vào cuối `HexLook`; `BellyArt.ItemLayers` thêm lớp rễ; `ItemView` thêm `SickStyle` bào tử (nối trên prefab bằng YAML); job `coats` vẽ `shape_{fp}_vine`; job `icons-status` vẽ dấu 🍄; `FoeNotes` ghi "wraps items in roots" / "items hit are covered in SPORES"; mở rộng test `HexTests` | nếu 3a | ~40 dòng + test, giống băng / bùn |
| 3 | Né đòn: `EnemyDef.Dodge`; `DamageSystem` gieo xác suất cho đòn của item (đòn phun của Mimic và bom vẫn trúng, quyết khi làm); hiện chữ "DODGED" tại quái; `FoeNotes` thêm dòng "Dodges 15% of item hits"; test | nếu 4a | ~30 dòng + test |
| 4 | Không gì khác. Ẩn hiện, bay, giáp hào quang, mưa tên, gọi quân, nổi điên đều đã có | | |

## 5. Cân bằng

- Bot `GreedyBot` như chapter 5-6: Normal, không quà chapter, không hồi sinh, không Equipment; mỗi con số là ít nhất 4
  bộ seed x 80 trận (một lần gọi Unity MCP chạy được ~320 trận chapter 6).
- **Bước 1 đã đo (08/12).** Mô phỏng 24 hành trình từ save trắng, giống mục 7 của plan cũ nhưng kéo dài tới khi qua
  wave 5 của Sunken Swamp. Người chơi mở chapter 7 ở **43 bước talent** (trung vị, khoảng 34-50), sau khoảng 7 trận;
  chapter 5 ở 31 (26-35), chapter 6 ở 35 (28-42).

  | Bot thắng | 30 bước | ở mốc mở chapter đó | 43 bước (mốc mở chapter 7) |
  |---|---|---|---|
  | Lair (chapter 4) | 38% | - | 58% |
  | Frostfang Caverns (chapter 5) | 34% | 34% (31 bước) | 66% |
  | Sunken Swamp (chapter 6) | 27% | **49%** (35 bước) | 55% |

  Bước talent 35 là một ô bụng (`cells`): chapter 6 nhảy từ 27% lên 49% trong 5 bước. Vì vậy, lúc vừa mở, chapter 6 dễ
  hơn chapter 5 lúc vừa mở. Đường talent từ 29 tới 44: cells, dmg, spd, lifesteal, spd, hp, cells, hp, critrate, cells,
  hp, dmg, hp, magnet, critdmg, defense.
- **Mục tiêu đề xuất:** chapter 7 ~33% ở 43 bước, bằng cảm giác chapter 5 lúc vừa mở. Tùy chọn: chapter 6 chỉnh khó lên
  cho ~33% ở 35 bước (hiện 49%). Chờ bạn chốt.
- **Mục tiêu khác:** thua ở wave 1-3 dưới 15% số trận thua; boss W5 không chiếm quá nửa; phần khó nhất ở wave 9-10;
  đỉnh quái trên sân dưới 50.
- **Cần gạt, theo thứ tự đã hiệu quả ở chapter 5-6:** `HpMul` của chapter (ở chapter 6, 2.0 → 1.4 đổi 6% thành 24%),
  rồi máu boss W10 cho mấy điểm cuối, rồi sát thương boss đứng xa. Né đòn (nếu có) là cần gạt riêng: chỉnh % né trước khi
  đụng `HpMul`. Cây hộ vệ quá lì thì giảm giáp trước máu.
- Chỉ chỉnh số. Muốn đổi hành vi quái thì hỏi trước.

## 6. Các bước và điểm duyệt

| Bước | Việc | Giao cho bạn | Điểm duyệt |
|---|---|---|---|
| 0 | Bạn chốt mục 1 | - | không code gì trước bước này |
| 1 | Đo talent khi mở chapter 7 và chapter 5-6 ở mốc đó; viết prompt vẽ nếu chọn 2b / 2c | bảng số đo | chốt mục tiêu |
| 2 | Code dùng chung đã chốt (mục 4); compile check, EditMode suite | danh sách file đổi, kết quả test | xem diff |
| 3 | Data chapter 7, bot chỉnh tới mục tiêu | bảng thắng / thua theo wave | duyệt số |
| 4 | Art (vẽ bằng code hoặc nhận tranh), bake, nối vào Unity | bảng hình: quái mới cạnh quái cũ, bước đi, ẩn hiện, bay, hành lang, item ★1 / ★5, icon, ảnh menu | duyệt hình |
| 5 | Chơi thử trên 9:16 và màn cao hơn (boss và HUD, Encyclopedia, NEW ITEM, giới thiệu boss); docs cùng lượt (sim.md, art-and-audio.md, field-view.md, ui.md, số chapter trong CLAUDE.md) | - | bạn chơi duyệt; commit khi bạn bảo |

## 7. Art

| Tranh | Số | Yêu cầu |
|---|---|---|
| Hành lang 1600 x 1096 | 1 | hành lang chapter 1 ở đúng chỗ cũ, tông rừng: rễ cây lớn trên tường, dây leo, nấm phát sáng, vệt nắng xuyên lá, lá khô trên sàn; giá đuốc để trống |
| Lửa đuốc | 1 | vàng nhạt như đèn đom đóm (tránh xanh lá của Necropolis, hổ phách của Sunken Swamp, xanh trắng của Frostfang) |
| Quái | 9 + 1 | nhìn thẳng, mặt giận, hai chân dạng, nền trong; Elf tai nhọn, áo xanh rêu / nâu lá; Treant và Elder Treant thân gỗ có rêu; Pixie có cánh (vẽ cánh riêng như Dragon Rider nếu cần đập cánh); thêm dạng giận của Elder Treant nếu muốn |
| Item | 2 x (★1 + ★5) | theo `tools/mimic/max_art/style/` |

Máy làm (bake), không cần vẽ: bước đi và chớp trúng đòn của quái, icon Encyclopedia, ảnh menu, nền bụng và thảm theo
bảng màu của theme, icon chapter và icon phép (emoji Noto: gợi ý chapter 🌳, Entangle 🌿, Spore Cloud 🍄, Root Slam 🪵,
Thorn Storm 🌹), vòng phép, lớp rễ phủ item (nếu 3a).

## 8. Bẫy kỹ thuật (đã gặp ở chapter 5-6)

- **Script bake phải commit cùng chapter.** `tools/` vẫn nằm trong git. Ngày 08/12 các script bake bị trả về bản
  trong git, phần sửa của chapter 5 mất và phải dựng lại từ log.
- Bake cần demo HTML5: lấy tạm từ git `58e9322f` (`git archive 58e9322f mimic-gobble-fpv | tar -x -C .`), xoá sau khi
  bake. Nội dung mới khai trong `tools/mimic/bake/port_config.js`.
- Sau mỗi lượt bake: `git checkout` 8 file vẽ tay bị ghi đè (`Fx/power_up`, `power_down`, `square`,
  `Icons/item_fang`, `mut_critrate`, `mut_critdmg`, `ui_spit`, `Items/item_fang_art`). Chạy cả job `coats`, không thì
  `art_pivots.json` mất 12 mục lớp phủ. So `art_pivots.json` trước và sau: chỉ được thêm mục.
- Item trong `port_config.js` lấy loại theo tag của demo (`beast`, `blade`, `ranged`, `magic`, ...), không phải tên loại
  của port (`melee` không có, khối sẽ ra màu nâu).
- Quái thân tròn chạm đất (cóc, có thể cả Treant): đặt `noLegs`, không thì bước đi xé ngang bụng.
- Thêm lửa đuốc vào atlas `Field` xong phải chạy **Tools ▸ Mimic ▸ Build ▸ Apply Texture Overrides** (lửa glacier
  từng bị nén hai lần vì sót bước này).
- Sau khi bake: Refresh Belly Art, Refresh UiArt, Build Catalogs; thêm theme vào `ArtTables.Themes`; dòng `FoeArt`
  (chép số từ quái cùng vai); `CorridorTheme_forest` chép từ `CorridorTheme_swamp`, gắn vào `_themes` trên
  FieldView.prefab bằng YAML.
- `MimicDatabase` giữ data trong cache: sửa asset khi Unity mở thì xoá `_data` bằng reflection trước khi chạy test hay
  bot.
- `Gameplay.unity` và `BotLab.unity`: sửa YAML từng dòng, không SaveScene.
- Quái mới có cờ mới thì thêm dòng vào `FoeNotes` (Encyclopedia), và kiểm câu cũ còn đúng không (câu lặn của thợ mỏ đã
  phải viết lại cho cá sấu).
