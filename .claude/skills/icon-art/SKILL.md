---
name: icon-art
description: Draw any icon of the Unity remake in the common art style (art-style skill) - bag item icons (nón, áo, giày, vũ khí, nhẫn, dây chuyền, cánh, thú cưng, danh hiệu, nguyên liệu, vật phẩm, bùa, rương, trứng), the icons in the menu that opens from the three-line button (Nhân vật, Nhiệm vụ, Bảo điển, Sứ quân, Bảo Các, BXH...), the event row, the round HUD buttons, small tab/chat/clan icons and skill icons. Use when the user asks to "vẽ icon", "vẽ lại icon", "icon menu", "icon 3 gạch", "icon vật phẩm", "icon kỹ năng", "nút HUD", "danh hiệu", adds an item, menu entry, button or skill that needs a picture, or says an icon is "mờ", "xấu", "lệch style", "nhìn AI". Covers the measured size, card, pose and outline of all 18 icon families, the tested Codex pipeline in design/icon-art, the empty cards and discs, title lettering, installing (item number, .meta, admin webp, HudArt key, skill strips) and the checks.
---

# Vẽ icon

> **Icon không được nhìn như AI vẽ, nhất là màu** (mục 0). Vì vậy `icon.py` **không** dùng câu STYLE của
> [art-style](../art-style/SKILL.md) cho icon đồ vật (chỉ dùng cho `kynang`): câu đó đòi "thật bão hoà, vàng bóng, lấp
> lánh" và chính nó làm icon ra màu AI. Icon dùng `OBJECT_STYLE` trong `icon.py`, viết theo số đo của icon gốc.

Công cụ: `design/icon-art/`, chạy bằng `python3.13`. Ảnh trong game: `games/Assets/GameAssets/` (dưới đây viết GA).

**Xem [examples.png](../../../design/icon-art/examples.png) trước khi vẽ**: mỗi họ có 4 icon gốc cạnh 3 icon vẽ thử. Đó là
mức cần đạt. Mô tả đã cho ra các hình đó nằm ở `jobs/thu_<họ>.json`.

## 0. Màu và nét: không mang hướng AI

Chủ game đã chê lần lượt các bộ dưới đây. Icon mới phải tránh hết:

| Lỗi | Dấu hiệu | Phải là |
|---|---|---|
| "hello kitty" | đầu tròn xoe, mắt to, khối như đồ chơi | vật thật, tỉ lệ thật; thú đúng giải phẫu, mặt nghiêm |
| "cổ trang xấu" | chạm trổ vàng, tua rua, thỏi vàng, đèn cung đình, đỏ sẫm cả bộ | đồ vật đơn giản, ai cũng nhận ra, ít trang trí |
| "màu hướng AI" | xanh neon, xanh hoàng gia hay chàm, vàng chanh bóng nhựa, cam đặt cạnh xanh rực, vệt bóng trắng cứng, viền sáng, viền ngả tím, mọi chỗ đều chói | bảng màu dưới đây, bóng đổ mềm, nhiều nhất một vệt sáng nhỏ |
| "màu không tươi" | ám nâu vàng cả ảnh, trắng thành kem | trắng phải trắng, thép xám lam, đỏ và vàng tươi |
| "style quá AI" (nút bấm) | hình dán bóng: kiếm vát nhiều mặt, chuôi đỏ chắn vàng, giày có cánh, bia bắn, tia nắng sau lưng | theo nút gốc (mục dưới) |
| "bớt AI lại" (cả hàng menu) | bóng phun mượt, đốm sáng trắng, vàng nổi khối, đinh tán, viền đều tăm tắp, màu quá rực | tô tay: mục dưới |
| "quá xấu" (nút bấm) | ký hiệu vector một màu trên nền phẳng, như biển báo | như trên |

**Tô tay (cách chủ game đã duyệt cho menu và hàng sự kiện).** Vẽ hai bước: `icon.py` cho ra ý và dáng, chọn xong thì cho Codex **đồ lại**
cả tấm với [tay_prompt.txt](../../../design/icon-art/tay_prompt.txt): giữ nguyên ô, dáng, tư thế, chỉ đổi cách tô. Nét mực nâu đen đậm nhạt, mỗi
phần **hai tông phẳng** có ranh giới rõ, không gradient, không bóng, không đốm sáng; vàng là vàng đất; bỏ đinh tán và viền vàng thứ hai.
Ghép tấm `in.png` từ `icon.pieces(...)` như mỗi ô 390 px trên nền tách, đổi danh sách món và số lượng trong prompt. `tay.py` chỉnh màu cuối và
chép vào game. Màu Codex trả về theo prompt này bị trầm trên nền menu trắng xanh (chủ game chê "chưa tươi"): `fresh()` trong `tay.py` nâng
từng màu riêng, độ rực không vượt icon gốc. Nâng đều mọi màu thì hỏng: vàng ngả chanh, đỏ cháy thành cam neon, xanh vẫn xỉn. Đã thử kiểu màu bột nhiều bước: ở 80 px nhìn đục, không dùng. Icon mới của menu hay HUD phải qua bước này để đồng tay.

**Nút tròn: học từ nút gốc rồi mới vẽ.** Đã hỏng: ký hiệu mập trên đế phẳng, vector như biển báo, 12 phong cách lạ, nhân vật và quái trong
nút ("vẽ icon mà"), tranh kỹ năng bo tròn, kiếm nạm ngọc. Chủ game muốn "vẽ tựa assets của game". Đặt hình mới cạnh
`battle_bag`, `battle_surrender`, `iconchat` ở cùng cỡ, rồi so từng điểm:
- viền ký hiệu mảnh, màu là sắc **tối của lòng nút** (lục thẫm `0E3B3C`, chàm thẫm `10264F`, nâu đỏ `3A0F0E`), không đen;
- ký hiệu **ngả theo màu nút** (trắng lục, trắng lam), trên sáng dưới đậm dần; không trắng tinh, độ sáng L tối đa khoảng 95;
- dáng thon, góc sắc, đuôi vuốt nhọn; riêng kiếm: lưỡi dài gấp 4 bề ngang, mảnh hơn thành que tăm;
- lòng nút sáng ở giữa, tối dần ra mép; bóng đổ mềm rất nhẹ dưới ký hiệu;
- một ký hiệu, không người, không thú, không tia, không sao.

**Ba nút Đánh, Nhảy, Đổi mục tiêu trên bản đồ** (`a04`, `btn_jump`, `a10` và ảnh nhấn `a09`, `btn_jump_down`, `a11`) không còn là hình gốc: chủ game chọn
bộ vẽ mới, đừng trả về hình gốc. Ở đây Codex vẽ **nguyên cả nút** (prompt `nut_tron_prompt_{p,q}.txt`), `hud_buttons.py` cắt và đưa vào game. Rút ra:
- bỏ hết ánh sáng, vệt năng lượng cho "đơn giản" thì bị chê "đơn giản quá, màu xấu": lòng nút phẳng một màu nhìn như đĩa nhựa;
- được chọn: vành vàng có chỗ sáng chỗ tối, lòng nút chuyển cả sắc lẫn độ sáng (đánh `F09A48` `C2452A` `74202A`, nhảy `62CFA2` `22897A` `124650`, đổi
  `63ABDC` `2F619E` `182E5E`), ký hiệu chiếm 62–68 % bề ngang, có vệt chém, luồng gió hay đốm sáng mềm phía sau;
- ký hiệu thép ở cỡ thật bị xám và tối: nâng sáng trong lòng nút (gamma 0,78–0,92) tới mức của nút cũ. Ảnh nhấn = cùng hình, màu nhân 0,5.

Codex chỉ vẽ ký hiệu trên nền phẳng; đế nút do `cards.py` dựng (`disc`), ghép bằng code. Món có thép hay xám thì dùng nền tách **xanh lá**: nền hồng làm mép
lưỡi kiếm răng cưa.

Bảng màu đo từ icon gốc, dùng đúng các màu này trong `desc`:
- đỏ `D5413A`, tối `942629` · vàng `F7C243`, sáng `F7DF79`, tối `DB903A` · lá `4DA443`, `8AD647`
- lam thép `67A9DC`, `3F75C2` · trắng lạnh `F2F6FA`, `DBE7EE` · xám sắt `8F9AA7`, `404151`
- gỗ `AF6E45`, `7B4430`, `4B2721` · giấy `F5E4C3`, `E2B891` · viền nâu đen `180E11`

Mỗi icon tối đa 3 nhóm màu, một nhóm chiếm hơn nửa, bên cạnh có mảng lặng (trắng, sắt, giấy, gỗ, lông) cho màu chính nổi.
Một hàng icon nên xen màu: đỏ, trắng, lam, vàng, lá; đừng để cả hàng cùng đỏ hoặc cùng nâu.

`cut` tự chỉnh màu bằng `grade()`: chặn độ rực của từng sắc ở mức cao nhất mà icon gốc có, kéo chàm về lam thép, kéo
viền về nâu đen. Nó chỉ sửa màu. Vệt bóng cứng, hình trẻ con hay ám nâu thì phải sửa `desc` và vẽ lại.

## 1. Chọn họ icon

Icon hợp với game khi theo đúng họ của nó: cùng cỡ món, cùng thẻ, cùng góc nhìn.

### Icon túi đồ: `GA/items/iN.png`, 96×96, thẻ nằm sẵn trong ảnh

| Họ | Thẻ | Khung món (rộng×cao) | Dáng |
|---|---|---|---|
| `non` | `nam` xanh / `nu` hồng | 78×62 | nhìn thẳng, chỉ có nón, không đầu |
| `ao` | `nam` / `nu` | 72×76 | cả bộ áo, quần, giày đứng như có người mặc, không đầu, không da |
| `giay` | `nam` / `nu` | 80×70 | một đôi, mũi chếch xuống trái, chiếc sau khuất nửa |
| `vukhi` | `vukhi` be | 86×88, được chạm mép | nằm chéo: cán trên phải, đầu dưới trái |
| `nhan` | `tim` | 66×52 | nhẫn dày nằm nghiêng, lỗ nhẫn là elip dẹt, mặt nhẫn ở giữa |
| `daychuyen` | `tim` | 78×82 | vòng dây to chiếm 2/3 trên và hết bề ngang, mặt dây đè lên đáy vòng |
| `canh` | `canh` xám xanh | 84×82 | **một** cánh, gốc dưới trái, có viền vàng sáng quanh cánh |
| `thu` | `tim` | 84×80 | cận mặt, mắt to, đáy cắt thẳng |
| `danhhieu` | `tim` | huy hiệu 80×30 | chỉ vẽ huy hiệu nhỏ; chữ và thẻ do `title.py` đặt (mục 4) |
| `nguyenlieu` | `tim` | 76×72 | một cục, bó hoặc cụm, góc 3/4 |
| `vatpham` | `xam` | 78×80 | một vật đứng, góc 3/4 |
| `buachu` | `xam` | 78×82 | cuộn giấy mở nghiêng phải, **một** ký hiệu to |
| `ruong` | `xam` | 80×82 | rương mở nắp, nhìn từ trước bên trái, đồ trồi lên khỏi rương |
| `trung` | `xam` | 78×83 | trứng tròn đứng, hoa văn 1–3 mảng to |

Đồ nam dùng thẻ `nam`, đồ nữ đặt `"card": "nu"` cho ô đó.

### Icon trong menu ba gạch: 88×88, nền trong suốt, họ `menu`

Vẽ 44 đơn vị trên nền bảng gần trắng. Ảnh ở `GA/unclassified/`. Khoá ảnh ở `HudFrameSpec.Menu`
([HudFrameSpec.cs](../../../games/Assets/Games/Runtime/UI/Specs/HudFrameSpec.cs)), các mục ở `MenuWindow.Open`.

| Nhóm | Mục → ảnh |
|---|---|
| Nhân vật | Nhân vật `i-char` · Danh hiệu `i-title-badge` · Nhiệm vụ `i-task` · Bảo điển `i-book` |
| Xã hội | Bạn bè `i-friend` · Sứ quân `i-clan` · Thế Giới `i-ctg` · Cộng đồng `i-social` |
| Thương quán | Chợ trời `i-market` · Nạp Kim `ui/btn_topup` (nút tròn, ẩn khi tắt nạp) · BXH `i-rank` |
| Hệ thống | Cẩm nang `i-tutorial` · Cài đặt `i-config` · Bảo mật `i-security` · Đăng xuất `i-logout` |

Dáng chung: một đồ vật đời thường, một đầu chibi hoặc một cụm nhỏ đọc ra thành một khối, lấp đầy ô vuông.
Cùng họ: hàng sự kiện (`i-event`, `icon10` Phúc lợi, `i-book`, `i-tiger`, `i-auto`) và `i-mail-2`, `i-map`, `i-forge`,
`i-pet`, `i-transmute`, `i-giftcode`, `i-loidai`, `i-shop`, `i-setting`, `i-chest-1`.

### Các icon khác

| Họ | Ảnh | Ghi chú |
|---|---|---|
| `nut` | nút tròn HUD 88×88: `unclassified/iconmenu`, `iconchat`, `ui/btn_mail`, `btn_map`, `btn_topup`, `btn_donate` | vòng vàng + lòng `navy` / `gold` / `teal` / `red` (`"disc"`), ở giữa **một** ký hiệu 56×52 |
| `nho` | `ui/chat_ch_*` 48, `ui/ic_action_*` 56, `ui/sq_*` 40–80, `ui/mk_tab_*` 56 | hiện chỉ khoảng 24 đơn vị: 2–4 mảng to. Đặt `"size"` và `"box"` trong job theo ảnh cùng nhóm |
| `kynang` | `GA/skills/skill{1,2,4}.png` (1 Hỏa, 2 Lôi, 4 Băng), 9 ô 84×84 mỗi tấm | tranh sáng rực kín ô, nền tối màu của hệ, không theo luật "màu dịu" |

Ảnh to hơn (`gift_ic_*` 128, `iap_pile_*`, cờ, biểu ngữ, huy chương) chưa có họ: làm như `menu`, đổi `size`, `box`, `refs`.

## 2. Món đã có hình trong game thì lấy icon từ chính hình đó

Công cụ ở đây vẽ từ lời mô tả, nên không dùng cho món đã có sprite: icon sẽ khác món đang mặc.

| Món | Dùng |
|---|---|
| 8 icon của một bộ đồ 151 | `design/gear-art/set151/icon_grid.py` rồi `icon_cut.py` |
| Vũ khí mới | skill [weapon-art](../weapon-art/SKILL.md), icon dựng từ bản vẽ chính: `design/gear-art/weapon_icon_clean.py` |
| Thú cưng mới | `design/pet-art/pet_icon.py` |
| Cánh | `design/wing-art/codex_icon.sh`, rồi `icon_glow.py` cho viền vàng |
| Rương cùng kiểu i326 | `design/pet-chest/chest_icon.py`; thu nhỏ bằng `wing_cut.py` (viền, mép làm ở khổ lớn, thu một lần; không `UnsharpMask`, không nắn alpha: răng cưa và màu nhựa) |
| Thú hoặc icon thú bị răng cưa | `design/pet-art/smooth_edge.py` (nắn viền trên tấm đã có, giữ dáng và ô) |
| Cải trang | skill [costume-art](../costume-art/SKILL.md), `design/costume-art/icon.py` (đầu cắt từ tấm đã chốt) |
| Cùng món, khác bậc | đổi màu: `design/ring-ln/recolor.py`. Ghi ra file mới, không ghi đè icon gốc |

Các họ `ao`, `non`, `giay`, `vukhi`, `canh`, `thu` ở đây dùng khi cần ý tưởng trước, hoặc món chỉ có icon.

## 3. Quy trình

```bash
cd design/icon-art
python3.13 icon.py new JOB HỌ          # tạo jobs/JOB.json, điền tên và mô tả
python3.13 icon.py prep JOB            # raw/JOB/in.png (icon gốc cùng họ) + prompt.txt
./run.sh JOB 1 JOB 2                   # Codex vẽ 2 lần song song, vài phút
python3.13 icon.py cut JOB 1 2         # out/JOB/<lần>_<ô>.png + board.png + bảng số
open -a Preview out/JOB/board.png
```

Một job là một họ, tối đa 6 ô. `key` là màu nền tách: `magenta`, đổi sang `green` khi có món hồng hoặc tím.

```json
{"family": "menu", "key": "green", "cells": [
  {"name": "Nấu ăn", "desc": "a round purple iron pot, orange soup, one wooden ladle, red coals under it"}
]}
```

**Trước khi viết `desc` cho nút hay mục menu, mở cửa sổ của nó ra xem**: chữ trong `vi.json`, lớp `*Window.cs`, ảnh dùng trong
đó. Hình phải nói đúng việc người chơi làm ở đó, không minh hoạ cái tên. Ví dụ: nút "Sự kiện" mở "Lật hình may mắn", nên pháo
hoa, lều hội, loa đều bị chê; hai thẻ bài, một thẻ úp có dấu "?" như trong cửa sổ, một thẻ lật ra ngôi sao, thì được chọn.

**Viết `desc`** (tiếng Anh):
- Món gì, 2–4 phần to, màu từng phần theo bảng màu mục 0 (viết "full red", "steel blue", "clean white"; tránh "glossy", "shiny",
  "glowing", "vivid", "royal blue", "cyan"; cũng tránh "old", "ancient", "ornate"). Nhiều nhất một hoa văn.
- Chỉ nêu thứ thật sự muốn có. Nêu cả vị trí khi quan trọng ("a red gem where they cross").
- Nghĩ xem hình có bị đọc nhầm ở cỡ nhỏ không. Ví dụ thật: "vòng quay 6 múi đỏ vàng" ra hình giống biển cảnh báo phóng xạ.
- Cần nhiều phương án cho một món: mỗi ô một **ý khác nhau**, rồi để chủ game chọn theo số.

**Chỉnh không cần vẽ lại**: thêm vào ô đó `scale`, `dx`, `dy`, `angle`, `card`, `disc`, `colour` (mức chặn màu, mặc định 1; 1.2 = cho
phép rực hơn 20 %), rồi chạy lại `cut`.

**Không để Codex vẽ thẻ, vòng nút, khung kỹ năng hay chữ.** `cards.py` dựng lại chúng từ icon gốc.
`run.sh` bỏ qua lần vẽ đã có ảnh: muốn vẽ lại thì dùng số lần mới. Đổi `jobs/` hay `families.py` thì chạy lại `prep`.

## 4. Danh hiệu: chữ do code đặt

Codex viết sai dấu tiếng Việt. Codex chỉ vẽ huy hiệu (họ `danhhieu`, có thể bỏ), chữ đặt bằng `title.py`:

```bash
python3.13 title.py OUT.png MÀU "DÒNG 1" "DÒNG 2" --emblem out/JOB/1_1.png    # MÀU: xanh tim lua vang bac dong la
```

Một dòng 3–5 chữ cái là đẹp nhất; dòng dài bị thu nhỏ ("ĐỆ NHẤT" vẫn đọc được). Font `fonts/ttf/barmene_bold.ttf` có đủ
chữ Việt; `playfull_rocket` thiếu Đ và Ị. Ảnh ra chép tay vào `out/JOB/<lần>_<ô>.png` để dùng `install`.

**Cùng món, khác số ngày hay số lượng** (Ẩn Binh Phù 7 và 30 ngày): một hình dùng chung, chỉ khác con số vàng ở góc trên trái (góc dưới phải là số lượng của ô đồ: "30" bị đè thành "31").
`number.py JOB LẦN Ô 7 30` đặt số bằng code và làm mượt mép bằng `pet-art/smooth_edge.py` (không vẽ lại), rồi `install JOB LẦN Ô_7 item`.
Hiệu ứng dưới khung nhân vật thì ghép từ ảnh gốc (`star_lock.py`: sao x2 và ổ khoá của Xu khóa), không vẽ mới. Đừng vẽ mỗi mức một hình khác nhau: chủ game đã chê.

## 5. Đọc bảng số của `cut`

Dòng `gốc` là trung vị của icon gốc cùng họ. Bảng dùng để tìm chỗ lệch, không thay cho mắt.

| Cột | Cần | Lệch thì |
|---|---|---|
| rộng, cao | lệch gốc dưới 10 % (món có dáng hẹp tự nhiên như bình, cột cờ thì bỏ qua). **Hàng nút HUD: cả hai chiều từ 78 trở lên**, không thì nhìn lùn và lệch so với nút bên cạnh | `scale` không cứu được hình bè: ghi "exactly as tall as it is wide" trong `desc` rồi vẽ lại |
| viền (px) | 2–3,5. Dưới 1,8 là mảnh (trừ `canh`, vì có viền vàng ngoài cùng) | vẽ lần mới |
| nét (độ dày đặc bên trong) | không quá khoảng 1,5 lần gốc. Cao hơn thường là nét vụn, "nhìn AI"; dây xích và icon 48 px tự nhiên cao hơn | bớt phần và hoa văn trong `desc` |
| tối (độ sáng của vùng tối nhất) | dưới 0,35 | trên 0,4 là nhạt: ghi thêm màu đậm ở vùng tối |
| rực (độ màu trung vị) | món nhiều trắng, sắt: 5–30; món một màu: 45–65 | trên 65 mà không phải món toàn đỏ hoặc vàng: thêm mảng lặng |
| lạnh (% xanh ngọc đến lam) | 0, hoặc dưới 45 khi món chính là màu lam | cả hàng icon không quá một, hai món lam |

Họ `nut` và `kynang` không có số, chỉ nhìn bảng. `danhhieu` chỉ so dòng của icon mới, vì ảnh gốc có cả thẻ.

## 6. Kiểm trước khi đưa chủ game xem

1. Nhìn **hàng "Cỡ thật trong game"** trước. Che tên đi vẫn phải nhận ra món, và không lạc giữa hàng icon gốc.
2. Soi ô phóng to: không còn viền hồng hay xanh của nền tách, không lỗ, viền ngoài liền.
3. Không có thứ không yêu cầu: mây, rồng, chim, hoa văn trống đồng, ngôi sao. Có thì vẽ lần mới.
4. Đặt cạnh cả hàng icon gốc của menu: nhìn một lượt, không cái nào chói hơn, xỉn hơn hay vàng hơn phần còn lại.
   Soát lại các lỗi ở mục 0.
5. Trong một job, các món phải cùng cỡ và cùng độ dày viền.
6. Bảng tự ghép thêm phải phóng bằng NEAREST, lưu `dpi=(144,144)`. Phóng mượt làm icon trông mờ hơn trong game.

Sau khi ảnh đã vào `games/`, chụp màn thật bằng skill [mock-ui](../mock-ui/SKILL.md): `hud-menu` cho menu ba gạch, `hud` cho nút.

## 7. Đưa vào game (sau khi chủ game chọn)

```bash
python3.13 icon.py install JOB LẦN Ô item              # icon túi: số iN kế tiếp + .meta + data/icons/iN.webp
python3.13 icon.py install JOB LẦN Ô ui/ten_icon       # menu, nút, icon nhỏ: ảnh + .meta + dòng trong HudArt.asset
python3.13 icon.py install JOB LẦN Ô unclassified/i-x  # khoá đã có ảnh: chỉ thay ảnh, giữ .meta
python3.13 icon.py install JOB LẦN Ô skill:K:I         # ô I (0–8) của skillK.png và bản xám skillKgrey.png
```

`install` dừng lại khi cỡ ảnh không khớp chỗ đặt. Đặt `ROOT=<thư mục>` phía trước để thử trên một bản sao.

| Loại | Làm tiếp | Deploy |
|---|---|---|
| Icon túi | đặt `"icon": N` cho món trong `data/items.json`, rồi `npm run export:items`. Số icon phải liền nhau | server + admin + game |
| Mục menu mới | hằng khoá trong `HudFrameSpec.Menu`, một dòng trong `MenuWindow.Open`, tên ở `menu.item.*` trong `Resources/i18n/vi.json`. Mỗi hàng xếp 4 mục | chỉ game |
| Nút, icon nhỏ | hằng khoá trong class Specs của cửa sổ, vẽ bằng `UiKit.Img` | chỉ game |
| Kỹ năng | không cần nối thêm | chỉ game |

- Món mới lấy **số icon mới**. Không ghi đè icon gốc, trừ khi chủ game bảo vẽ lại đúng icon đó.
- Icon gốc chưa món nào dùng, xem trước khi vẽ: i39–42, 54, 112, 113, 166, 179–186, 206, 209, 212, 245, 320–323.
- Chỉ commit khi chủ game bảo. Commit `jobs/` và ảnh trong `games/`; git đã bỏ qua `raw/` và `out/`.

## Bài học (thêm tiếp vào đây)

Góp ý của chủ game:
- Icon có tiền của game (Nạp Kim): vẽ đúng viên tiền đang dùng (`m-kim` kim cương xanh lơ), đưa ảnh đó cho Codex làm mẫu (`-i`) và không qua `grade()` hay tô tay. Đá tự nghĩ ra bị chê "không giống kim cương trong game"; chủ game chọn chỉ viên Kim + dấu cộng như nút Nạp (`design/icon-art/nap_kim.py`), lòng nút vàng thì bớt rực.
- Icon màu nhạt nhìn mờ ở cỡ 96 (Phi Vũ): màu đậm ở vùng tối, viền đậm.
- "1 màu quá": màu chính khoảng 70 %, thêm 1–2 màu nhấn.
- Hình cho UI nhỏ phải đơn giản, đọc ra ngay. Huy hiệu tròn nhiều hoạ tiết và rồng đã bị chê.
- Chi tiết là mảng sáng tối, không phải thêm nét mảnh.

Rút ra từ 27 tấm vẽ thử (hai đời prompt, 18 họ):
- Codex hay tự thêm rồng, chim, mây, trống đồng. Luật "chỉ vẽ điều mô tả nêu" trong prompt chữa được.
- Độ rực của lượt bị chê "màu AI" là 57 (gốc 33), xanh chiếm 33 % (gốc 7 %). Sau khi đổi prompt và `grade()`: 32 và 16 %.
- Dặn "ấm, màu đất" thì Codex ám nâu cả ảnh, hổ trắng ra màu kem. Phải dặn kèm "trắng phải trắng, không ám vàng".
- `refs` quyết định nhiều: chọn icon gốc đẹp, đủ màu (`i-tiger`, `icon10`, `i-book`, `i-mail-2`, `i-loidai`, `i-auto`). Toàn
  ảnh gỗ, giấy thì hình mới cũng nâu.
- Chủ game chọn hình **khác hẳn** bản cũ chứ không chỉ chỉnh nhẹ; mỗi mục đưa 3 ý, đánh số. Hình trên nút tròn phải gọn: tay áo dài của nút Donate
  bị cắt bớt.
- Hàng sự kiện đã được duyệt và dùng trong game (mẫu tốt để noi theo): `i-event` thẻ lật, `icon10` hộp quà trắng nơ đỏ,
  `i-book` sách lam sao vàng, `i-tiger` đầu hổ gầm nghiêng, `i-auto` song kiếm trong vòng mũi tên lá. Mô tả ở `jobs/hang_su_kien_*.json`.
- Vẽ lại một hàng icon: đưa nhiều ý khác nhau cho mỗi mục trên một bảng đánh số, để chủ game chọn theo số.
- Phải nói rõ độ dày viền (1/28 bề ngang món) và "mỗi phần một vệt sáng". Nhờ vậy cột `nét` giảm từ 120 xuống 85 ở `menu`
  (gốc 70) và từ 101 xuống 66 ở `vatpham` (gốc 75).
- Dây chuyền: không tả kỹ thì Codex vẽ vòng nhỏ và mặt dây dài, món chỉ rộng 55–60 thay vì 78. Đừng thêm tua dưới mặt dây.
- Món có phần chìa ra xa (tua kiếm, lá trong miệng thú) làm cả món bị thu nhỏ hoặc chạm mép. Kéo phần đó sát vào thân.
- Nguyên liệu i215–i238 có viền mềm, ngả theo màu món: viền đen của `cut` làm icon mới lạc bộ. Vẽ hai bước: (1) `prep` với `refs` là bậc trên và
  bậc dưới để chọn hướng màu, (2) cho Codex đồ lại tấm đã chọn, kèm tấm gốc làm mẫu nét ("outline in the dark shade of the material, never
  black"), rồi `cut` với `"soft": true`; nhạt thì thêm `"gamma": 1.4` cho ô đó. Mẫu: `jobs/nl_bac4_y.json` (bước 1), `jobs/nl_bac4.json` (bước 2).
- Món nằm trên thẻ tím mà cả món cũng tím thì bị chê "một màu" (bậc 4 cũ). Chủ game chọn: nền món xám, kem, nâu; tím chỉ là điểm nhấn, thêm chút vàng.
- Bảo mật (`i-security`): chủ game chọn khiên xanh lá có ổ khoá vàng trong 6 ý (`jobs/menu_bao_mat.json`), sau bước đồ lại bằng tay
  (`jobs/menu_bao_mat_tay.json`, lần 2 ô 1) rồi `tay.fresh()`. Menu chưa có icon xanh lá nào nên nhận ra ngay.
- Vẽ món hình mới vào ô trống. Chỉ cho Codex sửa từ icon cũ khi món cùng dáng (rương, cùng bộ).

## Đã thử tới đâu

18 họ đều đã vẽ bằng Codex và so cạnh icon gốc ở cỡ thật. Hình thử của 18 họ vẽ bằng prompt cũ, chỉ màu được chỉnh lại theo
mục 0. Họ `menu` đã vẽ bằng prompt mới, chủ game chọn 5 icon và đã đưa vào game. `install` chạy đúng cả bốn kiểu trên bản sao.
