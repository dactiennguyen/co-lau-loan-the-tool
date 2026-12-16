# Danh hiệu mới: kế hoạch vẽ và chuyển động

Trạng thái (16/12/2026): **đã vẽ và dựng chuyển động đủ 12 cái**, chưa gắn vào game, chưa thử trong Unity hay trên máy thật. Chủ game
đã duyệt cả 12. Phong cách theo skill [art-style](../../.claude/skills/art-style/SKILL.md).

| Mã | Danh hiệu | Tệp | Khung | Vòng lặp (nhịp 40 ms) | Tấm | Chuyển động |
|---|---|---|---|---|---|---|
| 9400 | Chúa Tể Luyện Ngục | `chua_te.py` | 300 × 201 | 72 | 1200 × 516 | quỷ há miệng phun lửa, lửa chạy từ giữa ra hai đầu chữ, nằm sau chữ |
| 9401 | Chiến Thần Bất Bại | `chien_than.py` | 300 × 205 | 64 | 1200 × 448 | hai giáo va nhau, cánh mũ bật ra, chớp và mảnh vàng |
| 9402 | Diệt Quỷ Sư | `diet_quy.py` | 300 × 208 | 76 | 1200 × 436 | bùa sáng, kiếm đâm xuyên đầu quỷ, quỷ tan thành lửa tím rồi tụ lại |
| 9403 | Độc Cô Cầu Bại | `doc_co.py` | 300 × 249 | 72 | 1200 × 364 | kiếm khách chém một nhát, chữ lệch đôi rồi khép lại |
| 9404 | Đại Gia Anh Hùng | `dai_gia.py` | 300 × 209 | 72 | 1200 × 244 | đồng Ken xoay, xu tuôn ra rơi làm chữ nảy |
| 9405 | Phú Khả Địch Quốc | `phu_kha.py` | 300 × 222 | 76 | 1200 × 404 | rương bật nắp, toả tia vàng, 5 viên ngọc bay một vòng |
| 9406 | Phục Hổ Anh Hùng | `phuc_ho.py` | 300 × 217 | 70 | 1200 × 660 | hổ trắng chồm tới gầm, ba vết cào, chữ đóng băng |
| 9407 | Thợ Săn Ma Thú | `tho_san.py` | 300 × 238 | 74 | 1200 × 496 | giương cung bắn lên, bốn mũi tên rơi xuống hai bên |
| 9408 | Nhất Thống Giang Sơn | `nhat_thong.py` | 300 × 229 | 72 | 1200 × 648 | dùi đánh trống đồng, vòng sóng vàng, cờ bay |
| 9409 | Minh Chủ Võ Lâm | `minh_chu.py` | 300 × 226 | 72 | 1200 × 540 | ấn rồng bay lên rồi đóng xuống, mây tím cuộn, chữ sáng vàng |
| 9410 | Thần Rèn | `than_ren.py` | 300 × 236 | 90 | 1200 × 460 | búa đập ba nhát, chữ thép nóng đỏ rồi nguội |
| 9411 | Thiên Công Bảo Khí | `thien_cong.py` | 300 × 235 | 84 | 1200 × 356 | năm viên ngũ hành bay quanh lò, chui vào, chữ chạy qua năm màu |

Khung cao hơn 180 của kế hoạch vì có chỗ trống phía trên cho vật nhảy lên. Lúc nghỉ, mọi danh hiệu đứng sát đáy
khung (cách 1 điểm). Hiệu ứng được thò xuống tối đa 8 điểm (`run()` chặn), vì ngay dưới là tên nhân vật.

Dựng lại: `build.sh` (12 tấm vào `out/sheet/`, rồi trang `out/xem.html`). Ảnh chụp nền của trang do `still.py` tạo. Xem một danh hiệu thành
bảng khung: `python3.13 look.py 9402 bang.png`. Mỗi lần dựng đều đọc lại tấm và so từng nhịp với bản dựng. Ảnh Codex đã chọn nằm ở `art/`
(không nén mất dữ liệu, có trong git, `cut.art(job)` đọc ở đó trước); `raw/`, `jobs/`, `out/` không vào git.

**Bài học**
- Hai dòng chữ không bao giờ cùng màu (chủ game chê bản 1A đầu tiên).
- Móc của Ư, Ơ mất khi tô viền ("SƯ" đọc thành "SU"): `letters.horn()` vẽ riêng phần móc.
- Tách nền magenta ăn cả màu tím: phải loang từ ngoài vào, rồi mới xoá các đốm hồng kẹt giữa hai nét viền.
- Vẽ lại một hình qua nhiều khung: canh mọi khung theo trục giữa, nếu không hình sẽ trôi ngang.
- Đặt vật ra ngoài khung dựng thì bị cắt phẳng ở mép: `Stage.put` chừa lề 60 điểm và báo lỗi nếu còn bị cắt, `run()` tự tăng chiều cao khung.
- Chữ nảy từng cái: viền phải dựng riêng quanh từng chữ (`Word.loose`). Cắt viền của cả dòng ra từng khúc thì lúc chữ lệch nhau lòi gai.
- Vòng sáng quanh mắt hay ngọc phủ kín cả hình bên dưới nếu vùng sáng to: dùng `eyes(..., veil=.3)`, và khoanh đúng ô mắt.
- Xu nhỏ quay ngang nhìn như cái que: `coin(..., thick=.34)`.

## 1. Danh hiệu gốc, dùng làm mốc

Đo trên tấm gốc `vfx/battle/<mã>.png` + `.fx` (điểm tấm; game vẽ nửa cỡ, trên điện thoại thử 1 điểm tấm ≈ 0,9 điểm màn hình).

| Mã | Cỡ khung | Số khung, nhịp | Cỡ tấm |
|---|---|---|---|
| 9264 Bá Chủ | 298 × 160 | 12 × 80 ms | 1192 × 480 |
| 9276 Hào Kiệt | 268 × 118 | 12 × 80 ms | 1072 × 354 |
| 9288 Vô địch Đấu trường | 238 × 150 | 12 × 80 ms | 952 × 450 |
| 9291 Võ sĩ Lôi Đài | 192 × 190 | 12 × 80 ms | 768 × 570 |
| 9260 Tân binh | 262 × 118 | 38 × 80 ms | 1048 × 1180 |

Bố cục chung: huy hiệu ở trên, hai vật đối xứng hai bên, **dòng chữ nhỏ** đè lên chân huy hiệu, **dòng chữ to** ở đáy. Chữ mập,
viền đậm, chuyển màu trên xuống. Danh hiệu mới giữ bố cục này để đứng cạnh đồ gốc không lạc.

## 2. Thông số bản mới

| Mục | Số | Vì sao |
|---|---|---|
| Khung | tối đa 300 × 180, căn 33 (giữa + đáy) | bằng cỡ Bá Chủ, tên dài hai dòng vẫn đọc được |
| Nhịp | hold 1 = 40 ms | mượt gấp đôi gốc |
| Vòng lặp | 64–90 nhịp (2,6–3,6 s): khoảng 40% nghỉ, 60% diễn | đông người không rối mắt |
| Tấm | tối đa 1200 × 1200 | không nặng hơn tấm gốc lớn nhất (9260, 9263) |
| Viền trống giữa hai mảnh trong tấm | 2 điểm | lọc bilinear không lem sang mảnh bên |

**Ghép nhiều mảnh thay vì lưu cả khung.** `.fx` cho mỗi bước nhiều mảnh, mỗi mảnh có vị trí riêng, và `FxView` đã vẽ được như vậy.
Vì thế chữ và huy hiệu đứng yên chỉ lưu một lần, tấm chỉ thêm mảnh chuyển động. Giới hạn: mảnh chỉ **dời chỗ**, không xoay, không
co giãn, không cộng sáng; phần nào cần những việc đó thì dựng sẵn thành khung nhỏ. Tối đa 255 bước.

**Không sửa code game** để có chuyển động mới: chỉ thêm ảnh và `.fx`.

## 3. Công cụ phải viết (`design/title-art/`)

| Tệp | Việc |
|---|---|
| `letters.py` | chữ to từ `barmene_bold.ttf`, lấy lại cách tô của `design/icon-art/title.py` (chuyển màu, mép sáng trên, viền). Xuất riêng mặt nạ chữ để vệt sáng chạy **trong** nét chữ |
| `jobs/<khoá>.txt` + `run.sh` | lượt Codex vẽ từng lớp trên nền magenta, 3 bản mỗi lượt (danh hiệu có màu tím: nền xanh lá) |
| `layers.py`, `prompts.py` | đề bài Codex: hình chuẩn và các lớp chuyển động |
| `cut.py` | tách nền, cắt từng vật |
| `parts.py` | phần chung: đặt mảnh, chữ nóng lên, vệt sáng, mắt sáng |
| `masters.py`, `effects.py` | đề bài Codex của 10 cái sau |
| `chua_te.py`, `chien_than.py`… | nhịp của từng danh hiệu, mỗi cái một tệp |
| `look.py`, `sheet_view.py` | bảng khung để soi |
| `pack.py` | gộp mảnh trùng, xếp tấm, ghi `.png` + `.fx.bytes`, rồi đọc lại bằng bộ giải mã và so từng điểm ảnh với bản dựng |
| `page.py` | trang xem chạy thật: cạnh danh hiệu gốc, trên ảnh chụp game, đúng tốc độ và chậm 4 lần |

## 4. Mẫu 1: Chúa Tể Luyện Ngục (khoá `chua_te`)

**Hình.** Đỏ thẫm + đen tím + vàng. Đầu quỷ chính diện ở giữa, hai sừng cong vàng sẫm, bờm lửa, nanh to; cỡ khoảng 110 × 95. Hai bên
là hai chùm lửa đỏ cam. Dòng nhỏ "CHÚA TỂ" vàng cam, dòng to "LUYỆN NGỤC" đỏ rực chuyển vàng ở đỉnh chữ, viền nâu đen.

**Lớp Codex vẽ**

| Lớp | Số hình | Ghi chú |
|---|---|---|
| Đầu quỷ miệng ngậm | 1 | hình chuẩn, vẽ trước |
| Đầu quỷ miệng há | 1 | sửa từ hình chuẩn: chỉ đổi hàm dưới, sừng và mắt giữ y |
| Lửa hai bên | 6 | vòng lặp; một bên, code lật sang bên kia |
| Luồng lửa phun | 6 | từ nhỏ tới to rồi tan |

**Code làm:** chữ, mắt sáng, chữ nóng lên theo luồng lửa, tàn lửa.

**Nhịp: 72 × 40 ms = 2,9 s**

| Nhịp | Đầu quỷ | Lửa | Chữ |
|---|---|---|---|
| 0–29 | yên, mắt đỏ thở nhẹ | hai bên cháy, 3 nhịp một hình | yên |
| 30–37 | hạ 2 điểm (lấy đà), mắt sáng dần | hai bên bùng cao | yên |
| 38–41 | bật lên 3 điểm, há miệng | luồng lửa ló ra | yên |
| 42–57 | giữ miệng há, rung 1 điểm | phun xuống rồi quét trái sang phải qua dòng to | chỗ lửa tới đổi sang vàng trắng |
| 58–65 | ngậm miệng, về chỗ | tan, 5–6 tàn lửa bay lên | nguội dần từ trái, vàng → cam → đỏ |
| 66–71 | yên | hai bên về mức thường | yên, nối mượt về nhịp 0 |

## 5. Mẫu 2: Chiến Thần Bất Bại (khoá `chien_than`)

**Hình.** Vàng kim + xanh lam đậm, để khác hẳn Vô địch Đấu trường (vàng toàn bộ, trống và hai kiếm). Khiên tròn xanh viền vàng hoa văn
trống đồng, mũ trụ vàng có chùm lông đỏ trước khiên; cỡ khoảng 105 × 95. Hai ngọn giáo bắt chéo phía sau. Dòng to "CHIẾN THẦN" vàng kim ở
**trên** dòng nhỏ "BẤT BẠI" màu bạc xanh: đọc đúng thứ tự tên.

**Lớp Codex vẽ**

| Lớp | Số hình | Ghi chú |
|---|---|---|
| Khiên + mũ trụ, không chùm lông | 1 | hình chuẩn, đối xứng |
| Chùm lông đỏ | 3 | phất trái, giữa, phải |
| Ngọn giáo | 1 | code xoay, lật ra hai bên |
| Chớp va chạm | 3 | ngôi sao vàng trắng, to nhất rồi tan |

**Code làm:** chữ, vệt sáng trên viền khiên và trong chữ, vòng sóng vàng, tia bắn, khiên nén rồi nảy.

**Nhịp: 64 × 40 ms = 2,6 s**

| Nhịp | Giáo | Khiên và mũ | Chữ, hiệu ứng |
|---|---|---|---|
| 0–27 | bắt chéo, yên | chùm lông phất nhẹ; một vệt sáng chạy quanh viền khiên | yên |
| 28–35 | rút ra hai bên 10 điểm, chậm dần | nén 2% | yên |
| 36–38 | lao vào, có bóng tốc độ | yên | yên |
| 39 | chạm khiên | nén còn 94% | chớp sáng, cả chữ dập xuống 2 điểm |
| 40–50 | nảy 3 điểm rồi đứng | nảy 104% → 100% | vòng sóng vàng toả ra, 8 tia bắn, vệt sáng chạy trong hai dòng chữ |
| 51–63 | về chỗ | chùm lông lắng lại | tia tắt hết, nối về nhịp 0 |

## 6. Mười cái còn lại

Đã làm xong, xem bảng đầu trang. Đề bài Codex: `masters.py` (huy hiệu, 2 bản mỗi cái), `effects.py` (các lớp chuyển động). Bản huy hiệu đang dùng:
Diệt Quỷ a, Độc Cô b, Đại Gia b, Phú Khả b, Phục Hổ a, Thợ Săn a, Nhất Thống b, Minh Chủ a, Thần Rèn a, Thiên Công a. Bản còn lại xem ở cuối trang
`out/xem.html`.

## 7. Các bước và điểm chủ game duyệt

1. **Vẽ hình chuẩn.** Mỗi mẫu 3 bản huy hiệu, ghép sẵn chữ, đặt trên ảnh chụp game ở cỡ thật cạnh 9264 và 9288.
   **→ Chủ game chọn 1 bản mỗi mẫu.**
2. **Vẽ các lớp còn lại** từ bản đã chọn (luôn sửa từ hình chuẩn, không vẽ lại từ đầu).
3. **Dựng chuyển động**, xuất trang xem.
   **→ Chủ game xem chạy thật, góp ý nhịp và hiệu ứng.**
4. **Đóng tấm** `.png` + `.fx`, icon túi 96 × 96 bằng `title.py`.
5. **Gắn vào game, chỉ khi được bảo** (mục 8).
6. Làm 10 cái còn lại theo lô, mỗi lô qua đúng hai điểm duyệt trên.

**Tự kiểm trước mỗi lần đưa xem**
- Đọc được tên ở cỡ thật tại **mọi** nhịp, dấu tiếng Việt đúng.
- Huy hiệu không rung nét giữa các nhịp; chỉ phần được cho động mới động.
- Nhịp cuối nối nhịp đầu không giật.
- Không viền hồng, không răng cưa, không hạt bụi, không mờ.
- Chụp thử trên nền sáng, nền tối (Luyện Ngục) và 6 người đứng sát nhau.

## 8. Gắn vào game (sau khi duyệt)

| Việc | Chỗ |
|---|---|
| Tấm ảnh | `vfx/battle/9400…9411` (9300–9399 là thú cưng); kiểm còn trống lúc gắn |
| Món thẻ loại 7, icon túi | `data/items.json`. Nhánh cải trang đã giữ món 799–801 và icon 411–413: lấy số sau đó |
| Danh sách ảnh của client | `CharacterExtraArt.asset`, HudArt, cỡ hình ở `HudTitlesSpec.cs` |
| Số ngày đeo | `[[arena.titles]]` của world.toml, admin sửa được |
| Phát cho người chơi | thưởng tuần Đấu Trường, Mốc tiêu Ken, thư, giftcode. Tự phát theo thành tích (phá đảo Luyện Ngục, hạ boss): **chưa kiểm**, có thể phải làm thêm ở server |
| Ra mắt | deploy server + admin và bản game mới |

Sổ danh hiệu của remake đang hiện hình đứng yên; game gốc cho hình chạy cả trong sổ. Muốn thấy chuyển động mới ở đó thì phải sửa
`TitlesWindow.cs` (việc riêng, chưa chốt).
