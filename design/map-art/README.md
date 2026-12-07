# Công cụ art bản đồ

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Style gốc, cách làm và kết quả: [docs/remake/map-art.md](../../docs/remake/map-art.md). Cần Python 3 + Pillow (`/usr/bin/python3`).

**M16 Thiên Môn (bản vẽ mới bằng Codex, không lấy art map cũ):**

```
python3 design/map-art/m16_ai.py            # out/18.png, 10057.png, 10058.png, M16.bin, M16_full.png (tự chạy check_reach)
python3 design/map-art/layout_m16.py [seed]  # in bố cục dạng chữ
python3 design/map-art/check_reach.py M13    # kiểm mọi mặt đứng đều tới được (map gốc hoặc file .bin)
```

Ảnh đã hậu kỳ ở `ai/m16/`, prompt Codex ở `ai/m16/prompts/`, script lúc vẽ ở `ai/m16/scripts/`, bố cục (seed) ở
`layout_m16.py`, bước hậu kỳ ở `postfix.py`. M16 đã nối vào game (05/12): chạy lại thì chép `out/18.png` vào
`games/Assets/GameAssets/maps/` và `out/M16.bin` vào `game-server/data/maps/`.
Chạy lại `m16_ai.py` / `m17_ai.py` thì lớp 3 (làn quái) về toàn 1: chạy tiếp `/usr/bin/python3 design/mob-art/wire.py --write`.
Đừng chạy `build_layouts.py`, `recolor_m16_m17.py`, `houses_m16.py` sau nó: các script cũ đó ghi đè M16 bằng bản ghép từ map gốc.

**M17 Mẫu Sơn (vẽ mới bằng Codex như M16):**

```
python3 design/map-art/m17_ai.py            # out/19.png, 10059.png, 10060.png, M17.bin, M17_full.png
python3 design/map-art/layout_m17.py [seed]  # in bố cục dạng chữ
```

Ảnh ở `ai/m17/`, prompt ở `ai/m17/prompts/`, script lúc vẽ ở `ai/m17/scripts/`. Code chung của hai map: `layout_ai.py`
(bố cục), `map_ai.py` (dựng). Bản M17 cũ (đổi màu, ghép nhà gốc: `build_layouts.py`, `recolor_m16_m17.py`,
`houses_m17.py`) đã thay; chạy chúng sẽ ghi đè `out/` bằng bản cũ.

`kitbash.py` là bộ công cụ ghép (thêm ô vào tileset, lật, biển chữ, lấy nhà trong map gốc, tách mái/thân).
`recolor.py` là bộ đổi màu theo vùng. Skill `.claude/skills/map-art/` tóm cách làm.
