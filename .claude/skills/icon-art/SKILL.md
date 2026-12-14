---
name: icon-art
description: Draw any icon of the Unity remake in the common art style (art-style skill) - bag item icons (nón, áo, giày, vũ khí, nhẫn, dây chuyền, cánh, thú cưng, danh hiệu, nguyên liệu, vật phẩm, bùa, rương, trứng), the icons in the menu that opens from the three-line button (Nhân vật, Nhiệm vụ, Bảo điển, Sứ quân, Bảo Các, BXH...), the event row, the round HUD buttons, small tab/chat/clan icons and skill icons. Use when the user asks to "vẽ icon", "vẽ lại icon", "icon menu", "icon 3 gạch", "icon vật phẩm", "icon kỹ năng", "nút HUD", "danh hiệu", adds an item, menu entry, button or skill that needs a picture, or says an icon is "mờ", "xấu", "lệch style", "nhìn AI". Covers the measured size, card, pose and outline of all 18 icon families, the tested Codex pipeline in design/icon-art, the empty cards and discs, title lettering, installing (item number, .meta, admin webp, HudArt key, skill strips) and the checks.
---

# Vẽ icon

> **Đọc skill chung [art-style](../art-style/SKILL.md) trước.** `icon.py` tự chèn câu STYLE của skill đó vào prompt, rồi
> thêm luật riêng cho icon. Chỗ nào hai bên khác nhau thì theo luật icon: icon nhỏ cần ít chi tiết hơn và màu dịu hơn.

Công cụ: `design/icon-art/`, chạy bằng `python3.13`. Ảnh trong game: `games/Assets/GameAssets/` (dưới đây viết GA).

**Xem [examples.png](../../../design/icon-art/examples.png) trước khi vẽ**: mỗi họ có 4 icon gốc cạnh 3 icon vẽ thử. Đó là
mức cần đạt. Mô tả đã cho ra các hình đó nằm ở `jobs/thu_<họ>.json`.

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
| Thương quán | Bảo Các `i-market` · Nạp Ken `ui/btn_topup` (nút tròn, ẩn khi tắt nạp) · BXH `i-rank` |
| Hệ thống | Cẩm nang `i-tutorial` · Cài đặt `i-config` · Đăng xuất `i-logout` |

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
| Cải trang | `design/costume-art/icon.py` (đầu cắt từ tấm đã chốt) |
| Rương cùng kiểu i326 | `design/pet-chest/chest_icon.py` |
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

**Viết `desc`** (tiếng Anh):
- Món gì, 2–4 phần to, màu từng phần. Một màu chính và 1–2 màu nhấn. Nhiều nhất một hoa văn.
- Chỉ nêu thứ thật sự muốn có. Nêu cả vị trí khi quan trọng ("a red gem where they cross").
- Nghĩ xem hình có bị đọc nhầm ở cỡ nhỏ không. Ví dụ thật: "vòng quay 6 múi đỏ vàng" ra hình giống biển cảnh báo phóng xạ.
- Cần nhiều phương án cho một món: mỗi ô một **ý khác nhau**, rồi để chủ game chọn theo số.

**Chỉnh không cần vẽ lại**: thêm vào ô đó `scale`, `dx`, `dy`, `angle`, `card`, `disc`, `sat` (độ rực), rồi chạy lại `cut`.

**Không để Codex vẽ thẻ, vòng nút, khung kỹ năng hay chữ.** `cards.py` dựng lại chúng từ icon gốc.
`run.sh` bỏ qua lần vẽ đã có ảnh: muốn vẽ lại thì dùng số lần mới. Đổi `jobs/` hay `families.py` thì chạy lại `prep`.

## 4. Danh hiệu: chữ do code đặt

Codex viết sai dấu tiếng Việt. Codex chỉ vẽ huy hiệu (họ `danhhieu`, có thể bỏ), chữ đặt bằng `title.py`:

```bash
python3.13 title.py OUT.png MÀU "DÒNG 1" "DÒNG 2" --emblem out/JOB/1_1.png    # MÀU: xanh tim lua vang bac dong la
```

Một dòng 3–5 chữ cái là đẹp nhất; dòng dài bị thu nhỏ ("ĐỆ NHẤT" vẫn đọc được). Font `fonts/ttf/barmene_bold.ttf` có đủ
chữ Việt; `playfull_rocket` thiếu Đ và Ị. Ảnh ra chép tay vào `out/JOB/<lần>_<ô>.png` để dùng `install`.

## 5. Đọc bảng số của `cut`

Dòng `gốc` là trung vị của icon gốc cùng họ. Bảng dùng để tìm chỗ lệch, không thay cho mắt.

| Cột | Cần | Lệch thì |
|---|---|---|
| rộng, cao | lệch gốc dưới 10 % (món có dáng hẹp tự nhiên như bình, cột cờ thì bỏ qua) | `scale`, hoặc sửa dáng trong `desc` |
| viền (px) | 2–3,5. Dưới 1,8 là mảnh (trừ `canh`, vì có viền vàng ngoài cùng) | vẽ lần mới |
| nét (độ dày đặc bên trong) | không quá khoảng 1,5 lần gốc. Cao hơn thường là nét vụn, "nhìn AI"; dây xích và icon 48 px tự nhiên cao hơn | bớt phần và hoa văn trong `desc` |
| tối (độ sáng của vùng tối nhất) | dưới 0,35 | trên 0,4 là nhạt: ghi thêm màu đậm ở vùng tối |
| bãohoà | `cut` tự kéo về mức của họ, hạ nhiều nhất 25 % | đặt `sat` cho ô |

Họ `nut` và `kynang` không có số, chỉ nhìn bảng. `danhhieu` chỉ so dòng của icon mới, vì ảnh gốc có cả thẻ.

## 6. Kiểm trước khi đưa chủ game xem

1. Nhìn **hàng "Cỡ thật trong game"** trước. Che tên đi vẫn phải nhận ra món, và không lạc giữa hàng icon gốc.
2. Soi ô phóng to: không còn viền hồng hay xanh của nền tách, không lỗ, viền ngoài liền.
3. Không có thứ không yêu cầu: mây, rồng, chim, hoa văn trống đồng, ngôi sao. Có thì vẽ lần mới.
4. Trong một job, các món phải cùng cỡ và cùng độ dày viền.
5. Bảng tự ghép thêm phải phóng bằng NEAREST, lưu `dpi=(144,144)`. Phóng mượt làm icon trông mờ hơn trong game.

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
- Icon màu nhạt nhìn mờ ở cỡ 96 (Phi Vũ): màu đậm ở vùng tối, viền đậm.
- "1 màu quá": màu chính khoảng 70 %, thêm 1–2 màu nhấn.
- Hình cho UI nhỏ phải đơn giản, đọc ra ngay. Huy hiệu tròn nhiều hoạ tiết và rồng đã bị chê.
- Chi tiết là mảng sáng tối, không phải thêm nét mảnh.

Rút ra từ 27 tấm vẽ thử (hai đời prompt, 18 họ):
- Câu STYLE chung một mình làm Codex tự thêm rồng lên cánh buồm, chim trống đồng lên cổ tay, mây lên bình. Luật "chỉ vẽ điều
  mô tả nêu" chữa được.
- Phải nói rõ độ dày viền (1/28 bề ngang món) và "mỗi phần một vệt sáng". Nhờ vậy cột `nét` giảm từ 120 xuống 85 ở `menu`
  (gốc 70) và từ 101 xuống 66 ở `vatpham` (gốc 75).
- Màu Codex rực hơn gốc (0,85 so với 0,6): vừa dặn trong prompt, vừa kéo về bằng code.
- Dây chuyền: không tả kỹ thì Codex vẽ vòng nhỏ và mặt dây dài, món chỉ rộng 55–60 thay vì 78. Đừng thêm tua dưới mặt dây.
- Món có phần chìa ra xa (tua kiếm, lá trong miệng thú) làm cả món bị thu nhỏ hoặc chạm mép. Kéo phần đó sát vào thân.
- Vẽ món hình mới vào ô trống. Chỉ cho Codex sửa từ icon cũ khi món cùng dáng (rương, cùng bộ).

## Đã thử tới đâu

18 họ đều đã vẽ bằng Codex và so cạnh icon gốc ở cỡ thật. `install` chạy đúng cả bốn kiểu trên bản sao. Chưa icon nào
của công cụ này được đưa vào game.
