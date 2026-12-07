# Gắn hai cánh mới (chưa làm, chờ người dùng duyệt hình)

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Chi tiết và số đo: [docs/remake/wing-pet-art.md mục 6](../../docs/remake/wing-pet-art.md).

1. `/usr/bin/python3 design/wing-art/wire.py` (xem), rồi `--write`:
   - `games/Assets/GameAssets/pets-wings/130200.png`, `130299.fx.bytes`, `130300.png`, `130399.fx.bytes` + `.meta`
     (chép từ 130000 / 130099, GUID = md5 đường dẫn);
   - `games/Assets/GameAssets/items/i341.png`, `i342.png` + `.meta` (chép từ i163);
   - `CharacterExtraArt.asset`: `effects` id 130299, 130399;
   - `data/items.json`: 734 Cánh Phượng Hoàng (icon 341, graphic 130200), 735 Cánh Thanh Long (icon 342, graphic 130300); loại 4,
     cấp 101, độ bền 300, 5 búa, cả hai giới, như 393 Cánh Tiên.
2. `npm run export:items` (ItemCatalog.txt + ItemArt.asset có icon 341, 342).
3. Server, khi người dùng duyệt: `wire.py --write --world` thêm `[[item]]` 734, 735 (`equip = { slot = "wing", level = 101,
   graphic = …, durability = 300, hammers = 5 }`, 3 dòng chỉ số tự bốc theo `[gear.wing]`). Nguồn món (chế tạo, cửa hàng, quà)
   chưa có: người dùng chọn.
4. `game-server/crates/core/src/data/tests.rs`: số món kiểm 323 → 325; `cargo test -p game-core`.
5. Phát hành: deploy server + Game publish cùng lúc (ảnh trong nhóm Addressable `GameArt`).
