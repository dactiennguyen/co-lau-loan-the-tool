# Âm thanh và các mục Cài đặt (bản làm lại tự thiết kế)

Game gốc có mục ÂM THANH trong Cài đặt (`e.sqgr`, [code-sources](code-sources.md)) nhưng cách nó tắt tiếng, chỉnh âm lượng và
phát nhạc nền chưa REA. Ngày 04/12 người dùng chọn tự thiết kế phần này; bố cục cửa sổ vẫn theo game gốc.

## Bốn mục ÂM THANH

| Mục | Tệp prefs (`cllt.`) | Mặc định | Tác dụng |
|---|---|---|---|
| Bật âm thanh | `sound_on` | bật | tắt là im hết (nhạc nền và hiệu ứng); hai ô dưới mờ đi nhưng vẫn giữ lựa chọn riêng |
| Nhạc nền | `sound_music` | bật | tắt nhạc nền, tiếng hiệu ứng vẫn còn |
| Hiệu ứng | `sound_effects` | bật | tắt tiếng bàn cờ, kỹ năng, đi lại, rơi đồ |
| Âm lượng | `sound_volume` | 80 | 0–100, bước 10, nhân chung cho cả hai |

Công thức (`Core/Sound/SoundLevels.cs`):

- Hiệu ứng: `âm lượng / 100` nếu bật âm thanh và bật hiệu ứng, ngược lại 0. Nhân vào âm lượng riêng từng tiếng của
  `SoundSpec.Volumes` (`BattleUi.Play`, `MapSounds.Play`); 0 thì không phát.
- Nhạc nền: `âm lượng / 100 × 0,6` nếu bật âm thanh và bật nhạc nền, ngược lại 0. Nhạc nhỏ hơn hiệu ứng để không lấn tiếng bàn cờ.

Mọi thay đổi có hiệu lực ngay, không cần mở lại game.

## Trong trận

Hộp **Cài đặt trận** (`BattleSettingsPanel`, [battle-ui](battle-ui.md#cài-đặt-trận-comgesqeu)) có phần âm thanh dưới ô "Rung máy khi
chí mạng" (chủ game 10/12; game gốc không có): thanh **Âm lượng** 0–100 bước 10 (mốc "0 %" / "100 %"), ô **Bật âm thanh**, rồi
**Nhạc nền** và **Hiệu ứng** chung một hàng (mỗi ô nửa cột). Cùng tệp prefs với bảng trên nên đổi ở đâu thì chỗ kia thấy ngay: Cài
đặt đọc lại khi mở, nhạc nền đọc lại mỗi 0,25 s, tiếng hiệu ứng đọc lúc phát. Tắt "Bật âm thanh" thì hai ô dưới mờ đi như trong
Cài đặt. Nút "Mặc định" của hộp chỉ đặt lại ba thanh tỉ lệ, không đụng âm thanh.

Hiện hết một hộp thì cao 534. Khi không vừa dưới đỉnh 48 (`534 > cao stage − 48`: màn ngang, stage cao khoảng 500) thì hộp chia hai
tab **Hiển thị** | **Âm thanh** (hàng nút chọn 34 như Cài đặt, ngay dưới tiêu đề, cách phần dưới 8): hộp cao 423 (tab Hiển thị) hay 261 (tab Âm thanh), đỉnh vẫn ở 48 nên hàng tab đứng yên; tab
đang mở giữ qua nút Mặc định. Màn dọc đủ chỗ nên hiện hết, không có tab. Mock: `battle-settings`, `battle-settings-sound`,
`battle-settings-mute` (ngang và `CLLT_MOCK_SIZE=1080x2307`).

## Nhạc nền

`Runtime/App/GameMusic.cs`, `GameApp.Music`; `ScreenRouter.Show` báo màn mới.

| Màn | Bài |
|---|---|
| Tải, Đăng nhập, Đăng ký, Tạo nhân vật, Sảnh | `music_title` |
| Bản đồ | `music_map` |
| Trận đấu | `music_battle` |

- Lặp vô hạn. Đổi màn thì bài cũ nhỏ dần 0,6 s, bài mới to dần 0,6 s; cùng bài thì không phát lại từ đầu.
- Âm lượng về 0 (tắt nhạc, tắt âm thanh, âm lượng 0) thì tạm dừng; bật lại chạy tiếp chỗ cũ.
- File `GameAssets/audio/music_*.ogg` (bản gốc của game), khai trong `Resources/MapExtraArt.asset` nên nằm trong bản cài
  (khoảng 1,5 MB), nhập dạng Streaming để không giải nén cả bài vào bộ nhớ.

## Các mục khác của Cài đặt nối cùng lúc

- **Rung máy khi chí mạng**: cùng tệp `crit_vibrate` với ô trong hộp cài đặt trong trận.
- **Chữ thông báo**: cùng tệp `notice_scale` với thanh trong hộp cài đặt trong trận.
- **Mặc định**: Bảng ghép, Nhân vật, Chữ thông báo về 100 % rồi dựng lại cửa sổ, như nút cùng tên trong trận.
- Mục **TỰ ĐỘNG** của game gốc bỏ khỏi Cài đặt từ 04/12; từ 10/12 chỗ đó là mục **NHẶT ĐỒ** ([auto-fight-original](auto-fight-original.md#khác-với-bản-làm-lại) dòng 10).
- Mục **TREO MÁY** (bản làm lại, giữa THÔNG BÁO và TÀI KHOẢN): giữ màn hình sáng khi tự động và màn treo máy, xem [auto-power-saver](auto-power-saver.md).

Chưa nối: "Thông báo boss, chat thế giới", "Danh sách chặn", "Xóa tài khoản".

Test: `Tests/EditMode/SoundSettingsTests.cs`.

## Màu cửa sổ Cài đặt

Bản làm lại tự chỉnh, người dùng chọn ngày 04/12. Khung và nút vẫn là ảnh của game gốc; công tắc chọn và thanh trượt vẽ lại ngày 14/12.

- **Tiêu đề mục** (ĐIỀU KHIỂN, MÀN HÌNH, KHUNG CẢNH, TRẬN ĐẤU, ÂM THANH, THÔNG BÁO, TÀI KHOẢN):
  - chữ đậm cỡ 15, màu nâu vàng `8c5a10`;
  - một đường kẻ vàng nhạt `d2a94e` (độ đậm 75 %, dày 2) bắt đầu sau chữ 8 đơn vị, chạy tới cách mép phải 12;
  - game gốc viết tiêu đề cùng cỡ, cùng màu xanh đậm `0b1b59` với chữ thường.
- Bề rộng chữ tiêu đề đo ở tỉ lệ canvas 1 (`ScaleFreeWidth`). Đo bằng `preferredWidth` thì lệch khi canvas đổi tỉ lệ sau lúc dựng, như khi chụp mock màn dọc.
- **Ô tích:** từ 14/12 mọi cửa sổ dùng chung `unclassified/checkbox-0/1` (ô viền xanh bo góc, dấu tích xanh lá), khai báo ở `HudCommonSpec.Check`.
  - Đúng game gốc: ảnh máy 1.1.2 và 1.2.0 của Cài đặt, Bản thân (Ẩn Nón), Trò chuyện (Ẩn chat thế giới) và Tự động đều là ô này.
  - Ảnh cũ 24 điểm `ui/x1/checkbox_on/off` (ô xanh lá đặc, tích trắng) đã xoá khỏi dự án. Đừng thêm lại.
- **Công tắc chọn và thanh trượt** (Cài đặt và Cài đặt trận dùng chung, người dùng chọn 14/12): khác game gốc.
  - Ảnh gốc viền vàng dày, lòng xanh đen, núm ngọc không ăn với khung xanh nền trắng. Bản toàn xanh dương thì lẫn với nút − + và khung, rối mắt.
  - Rãnh xám nhạt, ô đang chọn và phần đầy vàng, núm trắng viền nâu vàng. Thanh tiến độ của Phúc lợi (`ui/gift_bar_track`, `gift_bar_fill`) cùng bộ.
  - Năm ảnh `unclassified/set_seg_track`, `set_seg_on`, `set_slider_trough`, `set_slider_fill`, `set_slider_knob` và hai ảnh thanh Phúc lợi dựng bằng
    `design/ui-art/settings/draw.py`, giữ nguyên tên, cỡ và chỗ cắt 9 ô.
  - Núm chạy gọn trong rãnh, ở mức tối đa không đè lên nút +.
  - Ảnh gốc cùng bộ không dùng đã xoá: `ui/x1/slider_fill/knob/trough`, `unclassified/set_slider_mark`, `set_seg_press`. `ui/x1/slider_mark` giữ lại (vạch trên thanh của Sự kiện).
- **Chữ** của hai cửa sổ này: nâu trung tính `40352b`, chữ mốc `7a6f64`, chữ ô đang chọn nâu đậm `4a2e00`. Các cửa sổ khác vẫn xanh đậm `0b1b59`.

Code: `HudSettingsSpec.Header`, `HudSettingsSpec.Check.On/Off`, `SettingsWindow.Settings` (`Sec`), `HudColorSpec.SettingsInk/SliderMark/SegmentSelected/SegmentIdle`.
