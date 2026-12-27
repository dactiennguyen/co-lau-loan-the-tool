# App nguy hiểm trong máy

Game quét app trong máy ở màn Đăng nhập: máy có app của danh sách trang quản trị đặt thì game hiện lời nhắn, và với nhóm không
cho vào thì người chơi không đăng nhập, không vào game được tới khi gỡ app [project đặt 27/12, game gốc không có]. Khác với
[Kiểm tra thiết bị](device.md) (sau khi vào game, chỉ báo cho quản trị viên, không bao giờ chặn).

Luật thuần ở `crates/core/src/package_guard/` (`config.rs` khoá `[package_guard]`, so gói, giới hạn; `tests.rs`); gói ở
`crates/server/src/packets/package_guard.rs`; xử lý ở `crates/server/src/handlers/package_guard.rs` (mời ở nhánh Hello, từ chối ở
Login, LoginToken, EnterGame); lưu ở `crates/storage/src/{memory,postgres}/package_guard.rs` (bảng `package_hits`, migration 0006);
trang quản trị `crates/admin/src/package_hits.rs`. Test qua TCP thật: `tests/package_guard_tcp.rs`. Client:
`games/Assets/Games/Core/Auth/LoginNotice.cs` (`PackageGuard`, gói, danh sách iOS), `Runtime/App/DeviceProbe.cs` (`PackageProbe`),
`LoginScreen.ShowPackageWarning`, plugin iOS `games/Assets/Plugins/iOS/GamesDevice.mm` (`games_can_open_scheme`), khai báo lúc build
`Editor/AndroidPipManifest.cs` (`AndroidPackageQueries`) và `Editor/IosPhotoPlist.cs` (`IosPackageSchemes`).

## Cấu hình

`[package_guard]` của `data/world.toml`, sửa lúc chạy bằng khoá `package_guard` của trang quản trị (Theo dõi › Cảnh báo, tab
Nhóm app; quyền theo nhóm Theo dõi). Có hiệu lực ngay với kết nối mới; người đang ở màn Đăng nhập nhận danh sách mới khi nối lại.

| Khoá | Mặc định | Nghĩa |
|---|---|---|
| `enabled` | `false` | Công tắc chung. Tắt: không gửi danh sách, bỏ mọi báo cáo, không chặn ai, không ghi máy |
| `android` | (world.toml điền sẵn 4 nhóm) | Nhóm của Android, gói là tên gói (`com.example.app`) |
| `ios` | (world.toml điền sẵn 1 nhóm) | Nhóm của iOS, gói là tên đường dẫn không có `://` (`cydia`) |

Mỗi nhóm (`[[package_guard.android]]`, `[[package_guard.ios]]`):

| Khoá | Nghĩa |
|---|---|
| `name` | Tên nhóm, chỉ trang quản trị thấy; bắt buộc, tối đa 40 ký tự, một dòng |
| `allow` | `true` cho vào game: hộp có nút OK. `false`: hộp không có nút, server từ chối đăng nhập và vào game |
| `message` | Lời game hiện; bắt buộc, tối đa 200 ký tự và 6 dòng (`\r\n` coi như `\n`) |
| `packages` | Tối đa 50 gói, không trùng trong nhóm. Nhóm không có gói: không gửi xuống game |

Tối đa 20 nhóm mỗi nền tảng. Tên gói Android: ít nhất hai đoạn cách bằng dấu chấm, mỗi đoạn chữ, số, gạch dưới ASCII, tối đa 100 ký
tự; so đúng từng chữ (phân biệt hoa thường). Tên đường dẫn iOS: chữ thường đầu, rồi chữ thường, số, `+`, `-`, `.`, tối đa 64 ký tự;
so không phân biệt hoa thường. Một gói có thể nằm trong nhiều nhóm. Danh sách của một nền tảng trong PackageCheck tối đa 48 KiB
(`CHECK_BYTES_MAX`; mỗi phần trong giới hạn mà cộng lại vẫn có thể vượt khung 64 KiB); server vẫn gặp danh sách quá dài thì không
gửi PackageCheck (ghi log) chứ không cắt kết nối.

Các tên gói, tên đường dẫn điền sẵn trong world.toml lấy từ bản phát hành công khai của các app, **chưa thử trên máy thật**; kiểm
lại trước khi bật.

### Giới hạn của iOS

iOS không cho app xem app khác. Game chỉ hỏi được "máy có mở được `tên://` không" (`canOpenURL`), và iOS chỉ trả lời đúng cho tên
khai sẵn trong `LSApplicationQueriesSchemes` của bản game (tối đa 50); tên khác luôn là không có. Danh sách đang khai:
`PackageGuardSpec.IosSchemes` (games) và `IOS_SCHEMES` (admin/src/lib/packageGuard.ts, trang quản trị cảnh báo vàng khi nhóm iOS có
tên ngoài danh sách). Thêm tên: sửa cả hai và ra bản game mới.

### Giới hạn của Android

Từ Android 11 app chỉ thấy app khác khai trong `<queries>` của manifest. Bản game khai các app có Activity MAIN/LAUNCHER (app có biểu
tượng ở màn hình chính; Google Play cho phép, không cần quyền `QUERY_ALL_PACKAGES`), và hỏi từng gói bằng `getLaunchIntentForPackage`:
app không có biểu tượng ở màn hình chính không thấy được. App đổi tên gói ngẫu nhiên (chế độ ẩn của GameGuardian) cũng không bắt
được. Thêm gói mới trên trang quản trị có tác dụng ngay, không cần bản game mới.

Trên Google Play phải khai "Ứng dụng đã cài" (Installed apps) trong mục An toàn dữ liệu: game gửi lên server tên các gói khớp.

## Gói

Gói thêm, không tăng giao thức. Vector byte: `tests/vectors/protocol.txt` (`s2c PackageCheck`, `c2s PackageReport`,
`c2s PackageReport(none)`).

| Gói | Bố cục | Luật |
|---|---|---|
| S2C 360 PackageCheck | `u8 n, n × (str lời nhắn, u8 cho vào game, u8 m, m × str gói)` | Gửi trong nhánh Hello ngay sau Welcome (và RegisterGuard), **trước** LoginNotice, cho mọi kết nối kể cả nối lại, khi `enabled` và nền tảng máy (máy trong Hello: 1 Android, 2 iOS) có nhóm có gói. Lời nhắn đã bỏ khoảng trắng hai đầu. Client cũ bỏ qua; client không gửi máy trong Hello thì không được mời |
| C2S 360 PackageReport | `u8 n (≤ 64), n × str gói` | Chỉ gói trong PackageCheck mà máy có; n = 0: máy sạch. Gửi mỗi lần quét: lúc nhận PackageCheck và mỗi lần app quay lại (có focus) khi chưa vào map (trong map, trong trận không quét). Dùng được trước khi đăng nhập. Báo cáo nào cũng thay danh sách của kết nối; quá 20 báo cáo (`REPORTS_PER_CONN`) thì không ghi `package_hits` lúc nhận nữa (đăng nhập, vào game vẫn ghi). Server không trả lời. Chưa được mời: bỏ im lặng. Quá 64 gói hay sai bố cục: Error rồi đóng kết nối |

Server so báo cáo với cấu hình **lúc dùng** (lúc nhận báo cáo, lúc đăng nhập, lúc vào game), không phải lúc gửi PackageCheck: gói
không thuộc nhóm nào bị bỏ; quản trị viên đổi nhóm sang chặn thì lần đăng nhập, vào game sau bị chặn.

## Chặn

Có nhóm khớp với `allow = false`:

- **Login** (mật khẩu đúng) và **LoginToken** (mã ghi nhớ đúng, tài khoản không khoá): LoginResult lỗi với lời nhắn của các nhóm
  chặn (không trùng, cách nhau một dòng trống; nhóm không có lời thì câu dự phòng `package-guard.blocked`). Kiểm trước khi hỏi xác
  minh Gmail. Không tính là lần sai mật khẩu, kết nối không đóng. Dòng lịch sử đăng nhập kết quả `app_blocked` ("Máy có app bị chặn").
- **EnterGame** (chốt cuối: máy báo app chặn sau lúc đăng nhập, hay quản trị viên vừa đổi nhóm): Error với cùng lời rồi đóng kết nối.
- Đăng ký trong game không bị chặn (game không cho bấm khi đang có hộp chặn); tài khoản vừa đăng ký vẫn dừng ở EnterGame.

Client không gửi báo cáo (bản cũ, bản sửa) thì server không biết gì: cho vào như trước. Đây là cách răn đe, không chặn tuyệt đối.

## Phía game

- Nhận PackageCheck: hỏi máy từng gói trên luồng chính (`PackageProbe.Installed`; mỗi gói một lần mỗi lượt quét, lỗi coi như không
  có), gửi PackageReport.
- Màn Đăng nhập: có nhóm khớp thì hiện hộp tiêu đề "Cảnh báo" với lời nhắn của các nhóm khớp (không trùng, theo thứ tự nhóm, cách
  nhau một dòng trống), **trước** hộp Thông báo ở màn Đăng nhập (hộp Thông báo chờ tới khi đóng hộp cảnh báo).
  - Mọi nhóm khớp cho vào: nút OK; bấm xong thì hiện Thông báo. Cùng cảnh báo đã bấm OK thì quét lại không hiện nữa.
  - Có nhóm chặn: thêm dòng "Gỡ ứng dụng rồi quay lại game để tiếp tục.", không nút, Enter/Esc không đóng; bấm Đăng nhập (phím Enter)
    chỉ hiện lại hộp.
- App quay lại (`GameApp.OnApplicationFocus`) khi chưa vào map: quét lại và gửi lại. Trong map, trong trận không quét (server chỉ xét lúc đăng nhập, vào game). Gỡ hết app chặn thì hộp tự đóng (còn app cho vào thì đổi sang hộp
  có nút OK); cài thêm app chặn thì hộp chặn hiện.
- Editor, nền tảng khác Android, iOS: không có gói nào. Chế độ Offline: không có.

## Trang quản trị

- Theo dõi › Cảnh báo, tab **Nhóm app** (`/alerts/apps/groups`): công tắc chung, thẻ Android / iOS, mỗi nhóm tên, công tắc Cho vào game, lời nhắn, ô gói
  (mỗi dòng một gói), xem trước hộp của game.
- Tab **App nguy hiểm** (`/alerts/apps`; `GET /package-hits?blocked=&search=&limit=&offset=`, quyền xem nhóm Theo dõi): mỗi máy có gói khớp một dòng
  (`package_hits`), mới thấy trước. Khoá là mã máy đã băm ([Kiểm tra thiết bị](device.md#mã-máy)), hay `ip:<IP>` khi client không có
  mã máy. Dòng giữ: nền tảng, tên máy, hệ điều hành, IP gần nhất, tài khoản gần nhất đăng nhập (đúng mật khẩu hay mã ghi nhớ) trên
  máy khi có gói khớp (trống: bị chặn từ màn Đăng nhập, chưa ai đăng nhập), các nhóm khớp ở lần gần nhất (tên, cho vào hay không, gói
  khớp), lần gần nhất có bị chặn không, lần đầu, lần gần nhất, số kết nối đã thấy. Lọc Bị chặn / Được vào; tìm theo tài khoản, tên
  máy, mã máy, IP, tên gói, tên nhóm.
- Mỗi kết nối ghi dòng của máy khi báo cáo có gói khớp, và khi tài khoản hay kết quả đổi (giống lần ghi trước thì thôi); số lần cộng một
  mỗi kết nối. Máy sạch không ghi gì. Lỗi cơ sở dữ liệu chỉ ghi log, không đóng kết nối.

## Triển khai

Thứ tự: server (migration 0006) → admin → bản game mới (Android, iOS) + Game publish. Server mới với game cũ: game bỏ qua
PackageCheck, không ai bị chặn. Game mới với server cũ: không nhận PackageCheck nên không quét, không gửi gì.

## Chưa thử trên máy thật

Mới chạy test logic (Rust, dotnet, Unity EditMode) và ảnh mẫu. Chưa chạy trên điện thoại Android (có cài app trong danh sách) hay
iPhone; chưa build Android để xem `<queries>` có trong manifest cuối, chưa build iOS để xem Info.plist.
