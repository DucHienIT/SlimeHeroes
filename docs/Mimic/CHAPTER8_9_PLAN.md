# Chapter 8-9: Gravemoor (bãi tha ma) và Castle Nocturne (lâu đài vampire) — plan (2026-12-09)

Hai chapter thêm sau Elderwood, làm theo cách của chapter 5-7 ([NEW_CHAPTERS_PLAN.md](NEW_CHAPTERS_PLAN.md) mục 12,
[CHAPTER7_PLAN.md](CHAPTER7_PLAN.md)). Tên, số và danh sách wave dưới đây là nháp. Khi đã vào asset thì asset là nguồn
đúng, và [sim.md](sim.md) giữ số cân bằng đo được.

09/12: Gravemoor gần Necropolis nên dùng lại quái của Necropolis thay vì làm mới hết (ý bạn); mục 3 đã viết lại, chỉ còn
3 quái mới và 2 boss. **Mục 1 đã chốt (09/12): theo cột đề xuất.** Luật Holy áp chung cho mọi quái đứng dậy (bạn giữ
cách 1 sau khi hỏi về chapter 3).

**Chapter 8, bước 1-4 (09/12): xong**, chưa commit, chưa chơi thử. EditMode suite 346/346.
- Bước 1: người chơi mở chapter 8 ở **49 bước talent** (trung vị 24 hành trình, khoảng 40-59), sau khoảng 8 trận.
- Bước 2: Holy kết liễu (`HitOpts.Holy`, `DamageSystem.Kill(e, holy)`, chữ "purified!", dòng Encyclopedia), test
  `FoeHolyTests`; ca chapter 8 trong `BotRunTests`.
- Bước 3: `Chapter_graveyard.asset` sau `forest` (cả Bot Lab), 5 quái mới, 2 phép, 2 item, 10 wave đúng mục 3. Cân bằng
  ở 49 bước: **35%** (8 bộ seed x 80 trận), `HpMul` 1.85, Ghoul King 1000 máu (1500 thì nó chiếm 46% số trận thua),
  Horseman 10000. Thua: Ghoul King 35%, wave 9 32%, Horseman 16%, wave 1-3 5%; đỉnh 26 quái. Chapter 3 với luật Holy:
  76.4% so với 75.3% khi tắt Holy (20 bước), lệch 1 điểm, không chỉnh. Chi tiết trong sim.md "Chapter 8 (Gravemoor)".
- Bước 4: tranh tạm vẽ bằng code (5 quái, dạng nổi điên của 2 boss, Zombie nằm dưới mộ, 2 item ★1 / ★5, hành lang đêm
  trăng, lửa tím), bake, nối: FoeArt 5 dòng (Zombie và Ghoul King đào bằng ụ đất của Miner, Grave Crow bay như Pixie),
  `CorridorTheme_graveyard` trên FieldView, lửa trong atlas Field, nền bụng, thảm, ảnh menu, icon (chapter 🪦, phép ✋
  🎃). Danh sách cho artist: [ART_STANDIN_SPRITES.md](ART_STANDIN_SPRITES.md).
- Đổi so với nháp: tiến hoá ★4 của Grave Shovel chỉ làm choáng lâu hơn (bỏ "đánh lan").
- Tiếp theo (theo 3a): bạn chơi thử chapter 8, rồi mới làm chapter 9. Chapter 8 đã commit (d4e98aa2).

**Chapter 9, bước 5-7 (10/12): xong**, chưa commit, chưa chơi thử. EditMode suite 356/356.
- Bước 5: người chơi mở chapter 9 ở **58 bước talent** (trung vị 24 hành trình, khoảng 46-68), sau khoảng 9 trận. Code:
  look `Blood` (enum, lớp máu trong `BellyArt`, kiểu nạp chậm `_blood` trên ItemView.prefab, job `coats` vẽ
  `shape_{fp}_blood`, dấu 🩸 `ui_blood`, câu Encyclopedia, `HexTests` thêm ca Blood); hút máu (`EnemyDef.Lifesteal`,
  `DamageSystem.HurtMimic` hồi máu cho quái sau đòn trúng, chữ hồi máu như Cleric, dòng Encyclopedia), test
  `FoeLifestealTests`; ca chapter 9 trong `BotRunTests`.
- Bước 6: `Chapter_castle.asset` sau `graveyard` (cả Bot Lab), 9 quái, 3 phép, 2 item, 10 wave đúng mục 4. Cân bằng ở 58
  bước: **33%** (8 bộ seed x 80 trận), `HpMul` 2.5, Werewolf Alpha 650 máu (1100 thì nó chiếm 49% số trận thua),
  Vampire Lord 13000. Thua: wave 9 28%, Alpha 23%, wave 4 18%, Vampire Lord 13%, wave 1-3 8%; đỉnh 23 quái. Tắt hút máu
  thì 35%. Chi tiết trong sim.md "Chapter 9 (Castle Nocturne)".
- Bước 7: tranh tạm vẽ bằng code (9 quái, dạng nổi điên của Werewolf và Alpha, quan tài của Vampire Lord có quầng đỏ, 2
  item ★1 / ★5, hành lang lâu đài, lửa đỏ thẫm), bake, nối: FoeArt 9 dòng (dơi và Gargoyle bay như Pixie),
  `CorridorTheme_castle` trên FieldView, lửa trong atlas Field, lớp máu phủ item, nền bụng, thảm, ảnh menu, icon (chapter 🦇,
  phép 🩸 🐺 🌑, dấu 🩸). Danh sách cho artist: [ART_STANDIN_SPRITES.md](ART_STANDIN_SPRITES.md).
- Đổi so với nháp: Wooden Stake ★1 chỉ đâm xuyên, kết liễu từ ★4 (kết liễu là hiệu ứng tiến hoá); ★5 đâm 3 đường hình quạt.
- 10/12, theo ý bạn: dơi vỗ cánh. Tranh dơi tách thân và cánh phải (`bat_wing`), bake cánh rời như Dragon Rider (rộng 2r),
  FoeArt thêm `WingFreq` / `WingFlap` cho riêng từng quái: dơi 24 rad/s, ±0.55 rad (Dragon Rider giữ 10, ±0.35).
- Tiếp theo: bạn chơi thử chapter 9; commit khi bạn bảo.

## 1. Cần bạn chốt

| # | Câu hỏi | Lựa chọn | Đề xuất |
|---|---|---|---|
| 1 | Chapter 7 và script bake chưa commit (script bake đang stage, đã mất một lần ngày 08/12) | (a) bạn commit chapter 7 trước khi tôi làm tiếp; (b) làm luôn | (a) |
| 2 | Thứ tự | (a) **Gravemoor là chapter 8, Castle Nocturne là chapter 9**; (b) ngược lại | (a): bãi tha ma nằm dưới chân lâu đài, quái dễ hiểu hơn; Vampire Lord là boss cuối mạnh nhất |
| 3 | Cách làm | (a) xong hẳn chapter 8 (data, cân bằng, art), bạn duyệt, rồi mới làm chapter 9; (b) làm cả hai theo từng bước | (a): lỗi của chapter 8 không lặp sang chapter 9 |
| 4 | Ai vẽ art | (a) tôi vẽ tạm bằng code; (b) artist vẽ trước; (c) code trước, tranh thật thay sau như chapter 7 | (c); hình tạm thêm vào [ART_STANDIN_SPRITES.md](ART_STANDIN_SPRITES.md) |
| 5 | Item trúng phép trông thế nào | (a) Gravemoor dùng lại đá như Necropolis, Castle Nocturne có look mới `Blood` (máu đông đỏ sẫm); (b) Gravemoor cũng có look mới (mạng nhện); (c) không look mới | (a): Gravemoor dùng chung quái và phép Plague với Necropolis nên đá hợp; Castle vẫn có dấu ấn riêng |
| 6 | Cơ chế mới của Gravemoor (tối đa một) | (a) **Holy kết liễu xác sống**: quái có `Revive` không đứng dậy được nếu đòn chết là của item Holy (Bell, Holy Candle, quà mới); áp cho mọi quái có `Revive`, kể cả Skeleton và Death Knight của chapter 3; (b) không cơ chế mới | (a): một luật dễ hiểu, cho item Holy một vai rõ; Skeleton có mặt ở cả hai chapter nên luật phải chung; chapter 3 sẽ dễ hơn một chút, tôi đo lại |
| 7 | Cơ chế mới của Castle Nocturne (tối đa một) | (a) **Hút máu**: quái có `Lifesteal` hồi máu theo % sát thương nó gây cho Mimic (chữ hồi máu đã có sẵn, của Cleric); (b) không cơ chế mới, chất vampire nhờ dơi bay, ma cà rồng chết tan thành dơi (cơ chế tách của Bloated Toad), người sói nổi điên | (a) |
| 8 | Thước đo cân bằng | như chapter 7: đo số bước talent khi mở chapter, đặt mục tiêu ~33% ở mốc đó | như chapter 7 |
| 9 | Tên chapter, quái, phép, item (mục 3-4) | giữ tên nháp / bạn đặt lại | giữ tên nháp |
| 10 | Làm thêm: sương mù, trăng, dơi bay ngang, âm thanh riêng (tiếng hú, tiếng khóc) | làm ngay / để sau | để sau |

## 2. Chỗ của hai chapter trong game

Theo đề xuất 2a:

- **Thứ tự:** `crypt, mine, tomb, lair, glacier, swamp, forest, graveyard, castle`, rồi tới các vòng lặp. `crypt_2` lùi
  từ chapter 8 xuống chapter 10; game có 9 x 11 = 99 chapter.
- **Save cũ:** không cần code mới. Người đang ở một vòng lặp vẫn ở đó, chỉ là số thứ tự tăng 2.
- **Mở khoá:** Gravemoor mở ở wave 5 của Elderwood, Castle Nocturne mở ở wave 5 của Gravemoor. Không kit riêng, không
  cắt wave.
- **Thưởng:** `Reward` khoảng 8.6 và 10.8, nối chuỗi 5.4 / 6.8 (mỗi chapter x1.26).
- **Item rơi:** quà của Gravemoor có `ItemDef.Chapter` 7, của Castle Nocturne là 8; vòng lặp có tất cả.
- **Analytics:** `mission_id` của mọi chapter vòng lặp tăng 2; `mission_name` (`main_<id>`) giữ nguyên.
- **Không đụng:** Equipment, daily quest, tutorial, các scene CPI.

## 3. Chapter 8: Gravemoor (bãi tha ma)

| | |
|---|---|
| Id, theme | `graveyard` |
| Tên | Gravemoor |
| Horde | The Restless Dead |
| Blurb | Crooked tombstones, thick fog, a full moon. The dead dig their way out to take your gold. |
| Số khởi điểm | `HpMul` 1.9, `DmgMul` 0.95, `Reward` 8.6; bot chỉnh tiếp |
| Dùng lại gì của Necropolis (chapter 3) | 4 quái (Skeleton, Ghost, Necromancer, Plague Doctor) và phép Plague, giữ nguyên số và hình. Chỉ làm mới những gì Necropolis không có: xác sống chui lên từ đất, quạ bay, bí ngô nổ, 2 boss riêng |
| Khác Necropolis ở đâu | ngoài trời ban đêm; quân chính chui lên từ đất; có quái bay; boss mới |
| Dấu ấn | Zombie chui lên từ đất giữa hành lang (cơ chế lặn của Miner); Zombie và Skeleton đứng dậy lần nữa trừ khi item Holy kết liễu (6a); quạ bay mà Fang không cắn tới |

### Quái: 3 mới + 2 boss mới, dùng lại 4 quái của Necropolis, thêm `ogre` và `thief`

Mới:

| Id | Tên | Vai | Dựa trên |
|---|---|---|---|
| `zombie` | Zombie | quân chính: chậm, máu dày; chui lên từ đất ở khoảng 1/3 hành lang; ngã rồi đứng dậy 1 lần với 40% máu, trừ khi item Holy kết liễu (6a) | máu x1.5 của `warrior`, chậm như `knight`; `Burrow` của `miner`; `Revive` của `skeleton` |
| `crow` | Grave Crow | nhỏ, bay, nhanh, đi theo đàn | `rider` (`Fly`), máu thấp |
| `pumpkin` | Pumpkin Head | chạy tới miệng rồi nổ | `sapper` / `snowman` |
| `ghoulking` | **Boss W5:** The Ghoul King | to, giáp 3; lặn từ cổng và trồi lên giữa hành lang; Grave Grasp choáng 1 cột; cứ ~13 s gọi 2 Zombie; còn 40% máu thì nổi điên (nhanh hơn) | `Burrow` + Cast + Summon + Enrage (như Drill King, Yeti) |
| `horseman` | **Boss W10:** The Headless Horseman | đứng xa, ném bí ngô lửa sát thương lớn; mưa bí ngô (5 quả); Pumpkin Blaze đốt 4 ô rải rác; cứ ~14 s gọi 3 Grave Crow; còn 30% máu thì nổi điên | Arrow + Volley + Cast (Burn) + Summon + Enrage (như Dragon Huntress) |

Dùng lại, không sửa gì:

| Id | Tên | Vai trong Gravemoor |
|---|---|---|
| `skeleton` | Skeleton | cận chiến nhanh, đứng dậy 1 lần |
| `ghost` | Ghost | lúc ẩn lúc hiện (Holy Candle làm lộ) |
| `necro` | Necromancer | đứng xa, gọi Skeleton |
| `plague` | Plague Doctor | đứng xa, niệm Plague làm item nạp chậm |
| `ogre` | Ogre | chắn đường |
| `thief` | Thief | wave Grave Robbers |

So với bản nháp đầu đã bỏ Ghoul, Gravedigger, Banshee, Stitched Brute và phép Bury, Wail: Skeleton, Necromancer, Ghost,
Plague Doctor và Ogre làm đúng các vai đó. Quái mới giảm từ 9 xuống 5.

Thêm ngày 14/12/2026, vì chương chỉ có 3 quái riêng (art gen bằng ChatGPT theo style chibi của game; chỉ số chưa qua Bot Lab):

| Id | Tên | Vai | Dựa trên |
|---|---|---|---|
| `banshee` | Banshee | đứng xa (StopY 240), quanh nó 180 px quái đi nhanh hơn 25%; Hp 55; cao bằng Zombie, to hơn Ghost | `bard` (`Ranged` + `AuraHaste`) |
| `bloat` | Carrion Bloat | chậm, máu 130; chết thì vỡ ra 3 Grave Crow | `toad` (`SplitType crow`, `SplitN 3`) |

Quái dùng lại mạnh lên theo `HpMul` của Gravemoor như mọi quái. Muốn chỉnh riêng chúng ở Gravemoor thì dùng `HpMul`
từng nhóm trong wave (đã có trong asset chapter), không sửa def, để Necropolis giữ nguyên.

Cần kiểm khi làm: Zombie do Ghoul King gọi ra cũng lặn (`Burrow`), nên phải xem chúng trồi lên ngay tại chỗ hay lặn tiếp.
Nếu trông sai thì cho boss gọi một loại "Risen Zombie" không lặn.

### Phép: 2 mới của boss, dùng lại Plague

Hình đá như Necropolis (nếu chọn 5a).

| Id | Tên | Hiệu ứng | Hình | Ai niệm |
|---|---|---|---|---|
| `gravegrasp` | Grave Grasp | Stun | 1 cột | The Ghoul King |
| `pumpkinfire` | Pumpkin Blaze | Burn (như phép lửa của Lair) | 4 ô rải rác | The Headless Horseman |
| `rot` (có sẵn) | Plague | Sick: item nạp chậm | 2x2 | Plague Doctor |

### Wave (nháp)

| # | Tên | Quái |
|---|---|---|
| 1 | Fresh Graves | zombie 6, skeleton 3 |
| 2 | A Murder of Crows | zombie 6, crow 6, skeleton 2 |
| 3 | Restless Spirits | ghost 4, zombie 6, banshee 1, crow 2 |
| 4 | The Raiser | necro 1, pumpkin 3, zombie 6, skeleton 3 |
| 5 | BOSS: The Ghoul King | zombie 5, ghoulking, crow 3, skeleton 2 |
| 6 | Plague Night | plague 2, zombie 8, crow 4, pumpkin 2, bloat 1 |
| 7 | Pumpkin Patch | pumpkin 5, ghost 3, zombie 6, bloat 2 |
| 8 | Grave Robbers | thief 3, zombie 6, ghost 3, crow 4, banshee 1 |
| 9 | The Dead Rise | zombie 12, skeleton 4, ghost 3, crow 6, banshee 2, plague 2, bloat 2 |
| 10 | BOSS: The Headless Horseman | zombie 8, skeleton 3, horseman, crow 4, banshee 1, bloat 1 |

Đông nhất là wave 9: 31 quái (Bloat vỡ thêm Crow), cộng Skeleton do Necromancer gọi; wave 5 và 10 cộng quân boss gọi.

### Item quà

| Id | Tên (★4 / ★5) | Loại | Đòn | Quà vòng |
|---|---|---|---|---|
| `holywater` | Holy Water (Blessed Vial / Saint's Grace) | Explosion + Holy, 1x1 | ném nổ một vùng (như Bomb); là Holy nên kết liễu được xác sống (6a) | I |
| `shovel` | Grave Shovel (Iron Spade / Gravewarden's Spade) | Melee, 1x2 | đập quái ở miệng (như Axe) + choáng ngắn (`OnHit.Stun`) | II (Gravemoor II) |

## 4. Chapter 9: Castle Nocturne (lâu đài vampire)

| | |
|---|---|
| Id, theme | `castle` |
| Tên | Castle Nocturne |
| Horde | The Night Court |
| Blurb | Red carpets, cold candles, portraits whose eyes follow you. The vampire court wakes at dusk, hungry. |
| Số khởi điểm | `HpMul` 2.1, `DmgMul` 1.0, `Reward` 10.8; bot chỉnh tiếp |
| Dấu ấn | ma cà rồng hút máu (7a); chết thì tan thành dơi; người sói nổi điên; gargoyle bay mà có giáp |

### Quái (7 mới + 2 boss, thêm `thief` có sẵn)

| Id | Tên | Vai | Dựa trên |
|---|---|---|---|
| `thrall` | Blood Thrall | cận chiến cơ bản, người hầu của lâu đài | `warrior` |
| `bat` | Vampire Bat | rất nhỏ, bay, đi theo đàn, hút máu (7a) | `rider` (`Fly`), máu thấp |
| `fledgling` | Fledgling Vampire | cận chiến, hút 50% sát thương gây ra (7a); chết thì tan thành 2 Vampire Bat | `warrior` + `SplitN` |
| `werewolf` | Werewolf | nhanh; còn 50% máu thì nổi điên (nhanh hơn, cắn mạnh hơn) | `berserker` (Enrage) + tốc độ của `wolfrider` |
| `gargoyle` | Gargoyle | bay, giáp 3: Fang không cắn tới, vũng lửa không đốt | `rider` (`Fly`) + giáp |
| `bloodmage` | Blood Mage | đứng xa, niệm Blood Curse | `plague` (Cast Sick) |
| `bride` | Vampire Bride | đứng xa, hồi máu cho đồng minh; hoá sương (lúc ẩn lúc hiện, Holy Candle làm lộ) | `cleric` (Heal) + `ghost` (Phase) |
| `brute` | Stitched Brute (thêm 2026-12-11, ý người dùng: một con kiểu Frankenstein) | tank chậm, máu dày, giáp 2: đứng trước hứng đạn; không cơ chế mới | `ogre` (240 máu, tốc 22, cắn 18 / 2 s) |
| `alpha` | **Boss W5:** The Werewolf Alpha | to, nhanh, giáp 3; Howl choáng 1 hàng; cứ ~14 s gọi 2 Werewolf; còn 50% máu thì nổi điên | Cast + Summon + Enrage |
| `vampirelord` | **Boss W10:** The Vampire Lord | đứng giữa hành lang, phóng cầu máu và hút máu (7a); Blood Rain (6 giọt); Crimson Night choáng hình chữ thập; cứ ~14 s gọi 3 Vampire Bat; ngã rồi trỗi dậy từ quan tài 1 lần với 35% máu (item Holy kết liễu thì không, 6a) | Bolt + Volley + Cast + Summon + `Revive` (như Death Knight) |

### Phép (look `Blood` nếu chọn 5a)

| Id | Tên | Hiệu ứng | Hình | Ai niệm |
|---|---|---|---|---|
| `bloodcurse` | Blood Curse | Sick: item nạp chậm 50% | 2x2 | Blood Mage |
| `howl` | Howl | Stun | 1 hàng | The Werewolf Alpha |
| `crimson` | Crimson Night | Stun | chữ thập | The Vampire Lord |

### Wave (nháp)

| # | Tên | Quái |
|---|---|---|
| 1 | Dusk | thrall 6, bat 3 |
| 2 | Wings in the Hall | thrall 6, bat 8 |
| 3 | First Bite | fledgling 4, thrall 6, bat 2 |
| 4 | Full Moon | werewolf 3, thrall 6, bloodmage 1, bat 3 |
| 5 | BOSS: The Werewolf Alpha | thrall 5, alpha, bat 4, bloodmage 1 |
| 6 | Stone Wings | gargoyle 3, thrall 3, fledgling 3, bat 4, brute 1 |
| 7 | The Brides | bride 2, fledgling 5, werewolf 2, thrall 6 |
| 8 | Blood Hunt | werewolf 4, gargoyle 2, bat 8, bloodmage 2, thief 2, brute 1 |
| 9 | The Night Court | thrall 6, fledgling 4, werewolf 3, gargoyle 2, bat 6, bride 2, bloodmage 2, brute 1 |
| 10 | BOSS: The Vampire Lord | thrall 8, fledgling 3, vampirelord, bat 4, bride 1 |

Đông nhất là wave 9: 31 quái (Bloat vỡ thêm Crow), cộng dơi do Fledgling tan ra và do Vampire Lord gọi.

### Item quà

| Id | Tên (★4 / ★5) | Loại | Đòn | Quà vòng |
|---|---|---|---|---|
| `stake` | Wooden Stake (Ashwood Stake / Sunpiercer) | Melee + Holy, 1x2 | đâm xuyên một hàng (như Trident) + kết liễu quái dưới 15% máu (`Execute`) | I |
| `crossbow` | Silver Crossbow (Hunter's Crossbow / Nightbane Crossbow) | Ranged + Holy, T 3x2 (khối của Trident / Holy Bell, từ 2026-12-10; trước là 2x2) | bắn quái xa nhất (như Bow), sát thương lớn, chậm | II (Castle Nocturne II) |

Cả hai là Holy: đánh tốt Vampire Lord (không cho trỗi dậy, 6a), và Zombie, Skeleton của Gravemoor ở vòng lặp. Số và tiến hoá làm
trong Designer.

## 5. Code dùng chung: chỉ những việc này

| # | Việc | Khi nào | Quy mô |
|---|---|---|---|
| 1 | `Chapter_graveyard.asset`, `Chapter_castle.asset` vào `MimicDatabase._chapters` (sau `forest`) và danh sách của Bot Lab; ca chapter 8, 9 trong `BotRunTests` | luôn | data + 4 dòng test |
| 2 | Look `Blood` (chỉ Castle Nocturne): thêm vào cuối `HexLook`; `BellyArt` thêm 1 lớp; `ItemView` thêm `SickStyle` giọt máu cho Blood Curse, nối trên prefab bằng YAML; job `coats` vẽ `shape_{fp}_blood`; job icon vẽ dấu 🩸; `FoeNotes` "covers items in blood"; `HexTests` | nếu 5a | ~40 dòng + test, giống băng / bùn / rễ |
| 3 | Holy kết liễu: `HitOpts.Holy` bật khi item bắn có tag Holy (cả vụ nổ của item Holy); `DamageSystem` bỏ qua `Revive` khi đòn chết là Holy; chữ "PURIFIED" tại quái; `FoeNotes` sửa dòng đứng dậy thành "... unless a Holy item finishes it"; test | nếu 6a | ~25 dòng + test |
| 4 | Hút máu: `EnemyDef.Lifesteal`; quái gây sát thương cho Mimic thì hồi `Lifesteal` x sát thương đó, hiện chữ hồi máu như Cleric; `FoeNotes` "Heals 50% of the damage it deals"; test | nếu 7a | ~25 dòng + test |
| 5 | Bake: ụ đất cho quái lặn của Gravemoor (Zombie, Ghoul King), như ụ của Miner nhưng màu đất mộ; xác nằm chờ đứng dậy cho Zombie và Vampire Lord (như đống xương của Skeleton), máy lấy tranh đứng đặt nằm | luôn | trong `tools/mimic/bake/` |
| 6 | Không gì khác. Lặn, bay, tách, đứng dậy, ẩn hiện, hồi máu đồng minh, nổi điên, nổ, mưa tên, gọi quân đều đã có | | |

## 6. Cân bằng

- Bot `GreedyBot` như chapter 5-7: Normal, không quà chapter, không hồi sinh, không Equipment; mỗi con số là ít nhất 4
  bộ seed x 80 trận.
- **Bước 1:** kéo dài mô phỏng 24 hành trình (sim.md, "How many talent steps a player has when a chapter opens") tới
  khi qua wave 5 của chapter 8, rồi của chapter 9. Dự đoán: chapter 8 mở ở ~50 bước talent, chapter 9 ở ~57. Đường
  talent dài 111 bước nên người chơi vẫn còn mạnh lên.
- **Mục tiêu:** mỗi chapter ~33% ở mốc mở của nó (như chapter 7). Thua ở wave 1-3 dưới 15% số trận thua; boss W5 không
  chiếm quá nửa; phần khó nhất ở wave 9-10; đỉnh quái trên sân dưới 50 (pool 72).
- **Nếu chọn 6a:** đo lại Necropolis (chapter 3) ở mốc mở của nó (~20 bước). Nếu lệch quá 5 điểm thì báo bạn trước khi
  chỉnh.
- **Quái dùng lại của Necropolis:** không sửa def; chỉnh bằng `HpMul` từng nhóm trong wave của Gravemoor.
- **Cần gạt, theo thứ tự đã hiệu quả:** `HpMul` của chapter, rồi máu boss W10, rồi sát thương boss đứng xa. Cơ chế mới
  có cần gạt riêng, chỉnh trước `HpMul`: % máu khi Zombie đứng dậy, % hút máu. Quân gọi thêm hay tách ra làm đông sân
  thì giảm số con hoặc kéo dài thời gian gọi.
- Chỉ chỉnh số. Muốn đổi hành vi quái thì hỏi trước.

## 7. Các bước và điểm duyệt

Theo đề xuất 3a.

| Bước | Việc | Giao cho bạn | Điểm duyệt |
|---|---|---|---|
| 0 | Bạn chốt mục 1; commit chapter 7 (1a) | - | không code gì trước bước này |
| 1 | Đo talent khi mở chapter 8 | bảng số đo | chốt mục tiêu |
| 2 | Code dùng chung của chapter 8 (mục 5: 1, 3, 5 phần ụ đất); compile check, EditMode suite | danh sách file đổi, kết quả test | xem diff |
| 3 | Data Gravemoor, bot chỉnh tới mục tiêu; đo lại chapter 3 nếu 6a | bảng thắng / thua theo wave | duyệt số |
| 4 | Art Gravemoor (vẽ bằng code), bake, nối vào Unity | bảng hình: quái mới cạnh quái cũ, chui lên từ đất, đứng dậy, bay, hành lang, item ★1 / ★5, icon, ảnh menu | duyệt hình; bạn chơi thử; commit khi bạn bảo |
| 5 | Đo talent khi mở chapter 9; code còn lại (`Blood`, hút máu) | bảng số đo, diff, test | xem diff |
| 6 | Data Castle Nocturne, bot chỉnh | bảng thắng / thua | duyệt số |
| 7 | Art Castle Nocturne, bake, nối | bảng hình | duyệt hình |
| 8 | Chơi thử trên 9:16 và màn cao hơn (boss và HUD, Encyclopedia, NEW ITEM, giới thiệu boss); docs cùng lượt (sim.md, art-and-audio.md, field-view.md, ui.md, ART_STANDIN_SPRITES.md, số chapter trong CLAUDE.md) | - | bạn chơi duyệt; commit khi bạn bảo |

## 8. Art

| Tranh | Gravemoor | Castle Nocturne |
|---|---|---|
| Hành lang 1600 x 1096, đúng bố cục chapter 1, giá đuốc để trống | ngoài trời ban đêm: tường là hàng rào sắt, bia mộ nghiêng, tường lăng mộ; trần là trời đêm có trăng tròn; sương mù sát sàn; đất và cỏ úa trên sàn | thảm đỏ chạy giữa sàn; tường đá có tranh chân dung, rèm nhung đỏ; cửa kính màu cuối hành lang với trăng đỏ |
| Lửa đuốc | tím nhạt như ma trơi | đỏ thẫm như nến trong lâu đài |
| Quái | 5 mới: Zombie da xám xanh, áo rách (quân chính, xuất hiện nhiều nhất); quạ đen; Pumpkin Head đầu bí ngô sáng; Ghoul King; Headless Horseman cưỡi ngựa đen, cầm bí ngô lửa, nhìn thẳng. 4 quái dùng lại giữ tranh của Necropolis | 9: Thrall áo hầu; dơi; Fledgling áo choàng, răng nanh; Werewolf; Gargoyle đá có cánh; Blood Mage áo đỏ; Bride váy trắng, mắt đỏ; Werewolf Alpha; Vampire Lord áo choàng đỏ đen, cổ áo cao |
| Dạng nổi điên (giữ nguyên dáng dạng thường) | Ghoul King, Headless Horseman | Werewolf, Werewolf Alpha |
| Item | 2 x (★1 + ★5) | 2 x (★1 + ★5) |

Quái bay (quạ, dơi, gargoyle) vẽ cánh luôn trong tranh như Pixie, trừ khi muốn đập cánh (vẽ cánh riêng như Dragon Rider).
Boss không cao hơn Dragonslayer (chạm HUD). Màu quái mới phải tách khỏi quái dùng lại (Skeleton, Ghost trắng xanh): Gravemoor xám xanh rêu và cam bí ngô;
Castle Nocturne đỏ, đen, trắng.

Máy làm (bake), không cần vẽ: bước đi và chớp trúng đòn, icon Encyclopedia, ảnh menu, nền bụng và thảm theo bảng màu
của theme, vòng phép, lớp máu phủ item (nếu 5a), ụ đất và xác nằm (mục 5 việc 5), icon chapter và icon phép (emoji Noto: gợi
ý Gravemoor 🪦, Grave Grasp ✋, Pumpkin Blaze 🎃; Castle Nocturne 🦇, Blood Curse 🩸, Howl 🐺, Crimson Night
🌑).

## 9. Bẫy kỹ thuật

Mọi bẫy của chapter 5-7 vẫn còn: [CHAPTER7_PLAN.md](CHAPTER7_PLAN.md) mục 8 (demo lấy tạm từ git `58e9322f`, 8 file vẽ
tay phải `git checkout` sau bake, chạy cả job `coats`, tag item theo demo, `noLegs` cho quái thân tròn, Apply Texture
Overrides sau khi thêm lửa, Refresh Belly Art / UiArt / Build Catalogs, xoá cache `_data` của `MimicDatabase`, sửa scene
bằng YAML). Thêm cho hai chapter này:

- **Lặn và quân gọi thêm:** Zombie do Ghoul King gọi ra giữa hành lang phải trông đúng: trồi lên tại chỗ, không chạy
  ngầm từ cổng.
- **Holy và vụ nổ:** `DamageSystem.Aoe` tự dựng `HitOpts`, nên cờ Holy của Holy Water phải được truyền vào đó, không thì
  quà của Gravemoor không kết liễu được xác sống.
- **Hút máu của quái bay và quái đứng xa:** quyết khi làm là chỉ tính đòn chạm Mimic thật (cận chiến, tên, cầu máu), không
  tính vụ nổ của Pumpkin Head.
- **Quái mới có cờ mới** thì thêm dòng vào `FoeNotes`, và đọc lại câu cũ: câu đứng dậy của Skeleton và Death Knight đổi
  nếu chọn 6a.
- **Tên trùng gần:** tên nháp đã soát với 30 item có sẵn (đã tránh Dawnbringer, Phoenix Tear, Cleansing Flask,
  Moonlight Bow, Hellfire Staff / Anvil). Tên nào bạn đặt lại thì soát lại như vậy.
