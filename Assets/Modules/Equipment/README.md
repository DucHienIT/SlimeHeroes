# Imba Equipment Module

Màn hình trang bị cho hero: túi đồ, 6 slot (SubWeapon, Ring, Necklace, Hat, Shirt, Gloves), merge 3 → 1 lên rarity tiếp theo, nâng cấp bằng coin, bonus % mở khoá theo rarity. Tách ra từ ButtonClash (WinterGameplay).

Module **không phụ thuộc code game**. Mọi thứ riêng của game (hero, coin, icon, model 3D, tutorial, âm thanh) đi qua interface trong `Runtime/IEquipmentProviders.cs`.

## Yêu cầu
TextMeshPro (đã import TMP Essentials), UGUI, `com.unity.nuget.newtonsoft-json`.

## Mang sang project khác
1. **ButtonClash:** `Tools/Imba Equipment/Export Package...` → file `.unitypackage`. Tool tự ghi `ExternalDependencies.json` (danh sách asset không đóng gói, như Layer Lab GUI Pro-SuperCasual, TMP).
2. **Project mới:** Import package, rồi chọn `Tools/Imba Equipment/Install Claude Skill` để copy skill vào `.claude/skills/equipment-integration/`.
3. Nhờ Claude (có MCP Unity) *"tích hợp equipment module theo skill equipment-integration"*. Hoặc tự làm theo [Claude/SKILL.md](Claude/SKILL.md):
   - `Tools/Imba Equipment/Remap Sprites & Fonts...`: dùng ảnh/font cùng tên có sẵn trong project mới, và chọn ảnh thay cho asset bị thiếu.
   - Khởi tạo: thêm `EquipmentBootstrap` vào scene đầu, hoặc viết bridge gọi `EquipmentService.Initialize(...)`.
   - Đặt `Prefabs/EquipmentScreen.prefab` vào Canvas menu (1080×1920).

## API nhanh
```csharp
var s = EquipmentService.Instance;
s.AddToBag(rewards);                 // thưởng item
s.GetHeroHP(heroId); s.GetHeroDamage(heroId);
s.GetTotalBonusPercent(heroId, TypeBonus.BonusAtkRate);
s.Changed += ...;                    // cập nhật chấm đỏ menu
EquipmentUIEvents.ButtonClicked += ...; // âm thanh click
```
