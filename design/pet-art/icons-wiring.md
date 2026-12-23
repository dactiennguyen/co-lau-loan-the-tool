# Icon túi thú mới: gắn sau khi duyệt

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Icon: `ai/icons/i343.png` (Linh Điểu, món 627), `i344.png` (Thần Long, 630), `i345.png` (Kim Thiềm, 733). Hiện cả ba món
mượn icon 239 (Chồn). Cách vẽ và số đo: [docs/remake/pet-art.md](../../docs/remake/pet-art.md) mục 5a.

1. `/usr/bin/python3 design/pet-art/wire.py --icons` (xem trước), rồi `--write --icons`:
   - chép `i343–i345.png` vào `games/Assets/GameAssets/items/`, `.meta` chép từ `i239.png.meta`, GUID = md5(`items/i<số>.png`)
     (343 `8c37a56925571dc60aff75a6f27dae20`, 344 `53f71c463d8e4b6a3f050924de14d37e`, 345 `eb4b1f43ed9f0c4767760ee3756483b6`);
   - đổi `"icon":239` → 343/344/345 ở dòng 627/630/733 của `data/items.json`. Không đụng chỉ số, mô tả.
2. `npm run export:items` (ItemCatalog.txt + ItemArt.asset), kiểm diff chỉ có 3 dòng món + 3 icon mới.
3. Server không đổi. Cần **Game publish**.

Xem trước trong bản sao Unity (không đụng `games/`): `ICONS=1 design/pet-art/mirror_check.sh <thư mục ra>`, rồi
`mirror_board.py <thư mục ra>` → `board_icons.png`.
