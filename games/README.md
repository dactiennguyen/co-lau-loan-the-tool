# games: bản Unity

Project Unity (2022.3 LTS, dùng được với Unity 6). Mở thư mục `games/` bằng Unity Hub.

## Chạy thử

1. Unity Hub → **Add project from disk** → chọn `games/`.
2. Mở project, chọn menu **Games → Tạo hoặc mở scene chính**, rồi bấm **Play**.
   - Bấm Play ở scene trống cũng được: `GameApp` tự dựng camera và giao diện.
3. Build bản macOS: menu **Games → Build macOS**, ra file `games/Builds/macOS/Game.app`.
   - Build từ dòng lệnh:

     ```sh
     /Applications/Unity/Hub/Editor/<phiên bản>/Unity.app/Contents/MacOS/Unity \
       -batchmode -quit -projectPath games \
       -executeMethod Games.EditorTools.ProjectTools.BuildMac -logFile -
     ```

4. Chạy test: **Window → General → Test Runner → EditMode → Run All**.
   - Dòng lệnh: thêm `-runTests -testPlatform EditMode -testResults results.xml`, bỏ `-quit`.

## Các màn hình hiện có

| Màn | Làm gì |
|---|---|
| Khởi động | Tên game (hoặc logo), thanh tải |
| Đăng nhập | Tên tài khoản, mật khẩu, Ghi nhớ tài khoản, báo lỗi, Tab/Enter |
| Đăng ký | Kiểm tra tên ngay khi gõ, mật khẩu ≥ 6 ký tự, nhập lại phải khớp |
| Chọn máy chủ | Danh sách máy chủ, tình trạng (vắng/đông/bảo trì), nhân vật đã có ở từng máy chủ |
| Tạo nhân vật | Khuôn mặt, kiểu tóc, màu tóc, màu da, tên, nút Ngẫu nhiên; mỗi máy chủ một nhân vật |
| Sảnh | Tên, cấp, máy chủ; đổi máy chủ, đăng xuất. Bản đồ và trận đấu sẽ nối vào đây |

### Tài khoản khi chạy thử

- Đăng ký và đăng nhập chạy trên máy (`LocalAuthService`), chưa có server.
- Tài khoản lưu ở `accounts.json` trong `Application.persistentDataPath`. Trên macOS là `~/Library/Application Support/DefaultCompany/games/` (đường dẫn in ra Console khi chạy).
- Mật khẩu chỉ lưu dạng băm PBKDF2-SHA256 có muối.

Nối server thật thì viết một lớp mới theo `IAuthService` (`Core/Auth/AuthService.cs`), rồi gán vào `GameApp.Auth`. Các màn hình không phải sửa.

## Hình giao diện thật

Giao diện mặc định là màu tạm. Để dùng hình đã được cấp phép, chép vào `games/Assets/Licensed/Resources/Theme/`:

| File | Dùng cho |
|---|---|
| `background.png` | Nền toàn màn |
| `panel.png` | Khung đăng nhập/đăng ký/menu (cắt 9 mảnh) |
| `button.png` | Nút (cắt 9 mảnh) |
| `field.png` | Ô nhập (cắt 9 mảnh) |
| `logo.png` | Logo ở màn khởi động |
| `font.ttf` | Font chữ (cần có dấu tiếng Việt) |
| `theme.json` | Tuỳ chọn: viền cắt 9 mảnh và màu chữ/nút, xem `ThemeLoader.cs` |

- Hình trong `Assets/Licensed/` tự được nhập thành Sprite, không nén.
- **Thư mục `Assets/Licensed/` nằm trong `.gitignore`**, vì repo này công khai: hình và dữ liệu có bản quyền không được đưa lên git.

## Cấu trúc

```text
Assets/Games/
  Core/            C# thuần, không phụ thuộc Unity (test được bằng NUnit)
    Match3/        Bàn cờ: đoạn ≥3, rơi, lấp, chuỗi, thêm lượt, kiếm lửa nổ 3×3, nước hợp lệ, CRC32
    Ai/            Quái chọn nước bằng bốc thăm có trọng số (chưa nối vào trận)
    Auth/          Luật tài khoản, đăng ký/đăng nhập/tạo nhân vật trên máy
  Runtime/
    App/GameApp.cs Điểm vào, chuyển màn, lưu tài khoản ra file
    UI/            Bộ dựng giao diện bằng code (UiKit), Theme, ThemeLoader, các màn hình
  Editor/          Menu Games: scene chính, build macOS; nhập hình Licensed
  Tests/EditMode/  Test bàn cờ và tài khoản
```

## Việc tiếp theo

- Nối server thật cho đăng nhập (giao thức trong `docs/app/`) hoặc server mới.
- Màn bản đồ: lưới ô, tileset, nhân vật chạy/nhảy.
- Màn trận đấu: bàn cờ có hoạt hình rơi/nổ, dùng `Core/Match3` và `Core/Ai`.
