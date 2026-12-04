# Treo máy: giữ màn hình sáng và màn tiết kiệm pin khi tự động

Phần này do bản làm lại tự thiết kế (04/12/2026), game gốc không có. Mục đích: người chơi để máy treo tự động mà máy không tự tắt màn
(tắt màn thì Android/iOS dừng game, server ngắt kết nối sau 60 s không có gói, tự động chết).

Code: luật `Core/AutoFarm/PowerSaver.cs` + `PowerSaverSpec.cs`; màn `Runtime/App/PowerSaverOverlay.cs` (gọi cuối `GameApp.Update`);
bố cục `Runtime/UI/Specs/PowerSaverViewSpec.cs`; Cài đặt `SettingsWindow` mục TREO MÁY; tùy chọn `HudPrefs.KeepScreenOnInAuto`,
`HudPrefs.PowerSaverDelay`. Test: `Tests/EditMode/AutoFarm/PowerSaverTests.cs` (luật, chạy được bằng dotnet),
`PowerSaverOverlayTests.cs` (Unity), `SoundSettingsTests.Settings_window_switches_write_prefs`. Mock: `hud-auto-saver`, `hud-settings-idle` (Cài đặt cuộn tới
TREO MÁY); ảnh mock vẽ cả các canvas gốc khác đang bật (`UiMock.Capture`).

## Luật

- **"Đang chạy"** = tự động bật và không tạm dừng (`AutoFarmController.Active && !Paused`, kể cả trong trận tự chơi).
- **Giữ màn hình sáng**: đang chạy và ô "Giữ màn hình sáng khi tự động" bật (mặc định bật) thì `Screen.sleepTimeout = NeverSleep`;
  ngược lại trả về `SystemSetting` (máy tự tắt màn như thường).
- **Màn treo máy** hiện khi đang chạy và đã quá "Màn treo máy" (Tắt / 1 / 3 / 5 phút, mặc định 1 phút) không chạm, không bấm
  phím. Thời gian chờ tính từ lần chạm cuối, hay từ lúc tự động bắt đầu chạy nếu muộn hơn.
- Đang hiện thì:
  - canvas đen thứ tự 1000 phủ mọi màn (bản đồ, trận, hộp, thông báo); canvas chính thôi vẽ (`Canvas.enabled = false`), khung
    hình 15 / s (thường 60). Logic vẫn chạy: vòng tự động, trận tự chơi, nhặt đồ, đồng hồ (logic tính theo thời gian thật, không
    theo số khung).
  - nuốt mọi lần chạm: chạm không mở khoá và không làm tự động tạm dừng (`WorldScreen.AutoFrame` bỏ qua chạm khi màn đang hiện;
    màn bản đồ đọc trạng thái trước `PowerSaverOverlay.Tick` trong cùng khung).
  - chữ giữa màn: "Đang treo máy", dòng giờ như thanh tự động ("Đang tự động - còn H:MM:SS" / "Đang tự động" khi không giới hạn),
    "Đã đánh N trận, thua M" (`AutoFarmController.Fights` / `Losses` của lần chạy này), "Vuốt ngang để mở khoá". Khối chữ dời
    chỗ mỗi 30 s (5 chỗ) để màn OLED không lưu ảnh.
- **Mở khoá**: vuốt ngang ít nhất 1/4 bề ngang màn hình, hay bấm một phím (máy tính). Mở khoá thì đếm lại thời gian chờ từ lúc đó.
  Mở khoá bằng phím thì màn bản đồ vẫn bỏ qua phím, chạm cho tới khi nhả hết phím (`PowerSaver.SwallowsInput`): giữ phím mũi
  tên để mở khoá không làm tự động tạm dừng ở khung sau.
- **Tự động dừng khi màn đang hiện** (thua đủ số trận, hết giờ, rời bản đồ, mất kết nối): màn ở lại, dòng giờ đổi thành "Đã dừng
  tự động: <lời>" (`AutoFarmController.StopReason`: lời của `StopWith` hay chữ server gửi khi dừng), và thôi giữ màn hình sáng để
  máy tự tắt màn.

## Cài đặt

Mục **TREO MÁY** chèn giữa THÔNG BÁO và TÀI KHOẢN (y 777 của nội dung cuộn; các dòng TÀI KHOẢN dời xuống 102,
`HudSettingsSpec.IdleBlock`):

| Dòng | Kiểu | Mặc định | Tệp prefs |
|---|---|---|---|
| Giữ màn hình sáng khi tự động | ô tích (12, 797) | bật | `auto_keep_awake` |
| Màn treo máy | 4 nút Tắt / 1 phút / 3 phút / 5 phút (128, 833, 300 × 34) | 1 phút | `power_saver_delay` (chỉ số 0…3) |

Mọi nền tảng đều có (máy tính cũng đỡ tốn GPU khi treo); đổi có hiệu lực sau tối đa 0,5 s.

## Giới hạn

- Ẩn app hay tắt màn bằng nút nguồn thì game vẫn dừng như trước: phần này chỉ giúp người chơi để màn mở mà ít tốn pin. Treo cả
  khi tắt app cần server đánh hộ (chưa làm).
- Chưa thử trên máy thật (Android/iOS): độ sáng màn không đổi (chỉ màn đen), mức tiết kiệm pin chưa đo.
