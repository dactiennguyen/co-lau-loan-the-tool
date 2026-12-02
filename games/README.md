# games: bản Unity

Project Unity (2022.3 LTS, dùng được với Unity 6). Mở thư mục `games/` bằng Unity Hub.

Đã có gì, còn phải làm gì (cả Unity và server): [docs/remake/roadmap.md](../docs/remake/roadmap.md).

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

## Build trên CI

Workflow `.github/workflows/game.yml` ("Game" trong tab Actions) chạy khi push lên `main` có đổi `games/Assets`,
`games/Packages`, `games/ProjectSettings`; chạy tay được (Run workflow).

| Job | Làm gì |
|---|---|
| Build | GameCI (`game-ci/unity-builder`, Unity 2022.3.62f3 trong Docker trên runner Linux) gọi `Games.EditorTools.CiBuild.Build` cho Android, Windows 64 bit, macOS. Cache `games/Library` theo nền tảng |
| macOS | runner Linux không ký được: ký ad-hoc (`codesign --sign -`) trên runner macOS rồi nén bằng `ditto` |
| Release | chỉ trên `main`: release `game-v<phiên bản>` (không đánh dấu Latest) gồm `AnhHungLoanThe-Android-<phiên bản>.apk`, `-Windows-<phiên bản>.zip`, `-macOS-<phiên bản>.zip`; tạo xong thì **xoá mọi release và tag `game-v*` cũ**, chỉ giữ bản mới nhất |

`CiBuild` (`Assets/Games/Editor/CiBuild.cs`) chỉ đặt cho lần build trên CI, không đổi ProjectSettings trên máy:

- tên game `Anh Hùng Loạn Thế`, bundle id `com.anhhungloanthe.game`, phiên bản `0.1.<số lần chạy workflow>`;
- Android: IL2CPP, ARM64 + ARMv7, APK, versionCode = số lần chạy, ký bằng keystore riêng của game (không dùng chung khoá
  của app Tauri). Thiếu keystore thì ký bằng khoá debug và ghi cảnh báo;
- Windows, macOS: Mono, cửa sổ 1280×720 như **Games → Build macOS**. Bản macOS chưa notarize: lần đầu mở phải chuột phải ›
  Open.

Secret của repo: `UNITY_LICENSE` (nội dung `/Library/Application Support/Unity/Unity_lic.ulf` sau khi Unity Hub ›
Settings › Licenses › Add › Get a free personal license; hạn ghi trong file, hết hạn thì lấy lại), `UNITY_EMAIL`,
`UNITY_PASSWORD`, `GAME_ANDROID_KEYSTORE_B64`, `GAME_ANDROID_KEYSTORE_PASSWORD`, `GAME_ANDROID_KEY_ALIAS`,
`GAME_ANDROID_KEY_PASSWORD` (keystore gốc ở `~/.android-keys/ahlt-game-release.jks` trên máy tạo, cần sao lưu).

## Các màn hình hiện có

| Màn | Làm gì |
|---|---|
| Khởi động | Tên game (hoặc logo), thanh tải |
| Đăng nhập | Tên tài khoản, mật khẩu, Ghi nhớ tài khoản, báo lỗi, Tab/Enter. Không có chọn máy chủ (game chỉ có một máy chủ) |
| Đăng ký | Các ô như form đăng ký của game (lớp `com.g.e.sqfx`, bản 1.1.1): tên đăng nhập 6–50 ký tự, mật khẩu 6–50, nhập lại, họ và tên 3–100, ngày sinh chọn ngày/tháng/năm (năm từ năm nay lùi 100 năm, lưu `yyyy-MM-dd`), email (chỉ nhận Gmail: đuôi `@gmail.com`, phần trước 6–30 ký tự gồm chữ không dấu, số và dấu chấm, không có hai dấu chấm liền nhau hay dấu chấm ở đầu/cuối; lưu chữ thường), đồng ý điều khoản. Không có số điện thoại (game gốc có, remake thay bằng email). Câu báo lỗi lấy từ game, trừ câu của ô email. Vị trí các ô là ước lượng |
| Chọn máy chủ | Danh sách máy chủ, tình trạng (vắng/đông/bảo trì), nhân vật đã có ở từng máy chủ |
| Tạo nhân vật | Sáu hàng chọn bằng ‹ › như màn của game (lớp `com.g.r.sqbp`, bản 1.1.1): Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (Hỏa 1, Lôi 2, Thủy 4); tên 5–15 ký tự; nút Thoát, Vào game; mỗi máy chủ một nhân vật. Danh sách lựa chọn ở `CharacterOptionSet` (trong game do server gửi bằng `s2c/8`; bộ hiện tại là bộ tạm), hình xem trước ghép khung đứng của tóc, mắt, trang phục từ atlas. Khuôn mặt nền và cách tô màu vẫn là bản tạm |
| Sảnh | Tên, cấp, máy chủ; đổi máy chủ, đăng xuất. Bản đồ và trận đấu sẽ nối vào đây |

Đăng nhập hoặc đăng ký xong thì vào thẳng màn nhân vật (`GameApp.EnterGame`): máy chủ chơi lần trước, hoặc máy chủ đầu tiên đang mở; có nhân vật thì vào Sảnh, chưa có thì vào Tạo nhân vật. Màn Chọn máy chủ mở bằng "Đổi máy chủ" ở Sảnh hoặc "Thoát" ở Tạo nhân vật.

### Tài khoản khi chạy thử

- Đăng ký và đăng nhập chạy trên máy (`LocalAuthService`), chưa có server.
- Tài khoản lưu ở `accounts.json` trong `Application.persistentDataPath`. Trên macOS là `~/Library/Application Support/DefaultCompany/games/` (đường dẫn in ra Console khi chạy).
- Mật khẩu chỉ lưu dạng băm PBKDF2-SHA256 có muối.

Nối server thật thì viết một lớp mới theo `IAuthService` (`Core/Auth/AuthService.cs`), rồi gán vào `GameApp.Auth`. Các màn hình không phải sửa.

## Hình giao diện thật

Kho dùng trong Unity nằm ở `Assets/GameAssets/`, chia thành các nhóm như `characters/`, `maps/`, `audio/` và `vfx/`. Hình, âm thanh và font giữ nguyên file nguồn. Bảng khung hình, metadata của game, dữ liệu nhị phân và mã shader gốc được lưu dưới dạng `TextAsset` với hậu tố `.bytes` (ví dụ `100009.fx.bytes`). Unity tạo file `.meta` riêng cho từng tài nguyên. Dữ liệu khung hình và shader nguồn cần được chuyển đổi khi dựng hoạt hình hoặc material.

### Màn đăng nhập và đăng ký

Màn đăng ký được dựng lại dưới dạng hộp thoại trên nền đăng nhập, theo các asset và ảnh tham chiếu phiên bản 1.1.2 đã lưu. Các ô nhập được đặt thành hai cột, bên dưới là ngày sinh, email Gmail và nút đăng ký.

Bấm **Play** để mở màn đăng nhập, rồi chọn **ĐĂNG KÝ** để tạo tài khoản. Mỗi màn có bộ tham chiếu hình và font trong Resources. `Assets/Games/Resources/GameLogin.asset` giữ tham chiếu trực tiếp vào kho `Assets/GameAssets/`. Menu **Games → Giao diện → Nhập assets đăng nhập** cho phép tạo lại các tham chiếu.

Login dùng nền `bg_login.jpg`, khung `panel-login-3.png` (đã có thẻ tiêu đề), ô nhập `input-tf-0.png`, nút cam/xanh/đỏ, checkbox và ảnh cảnh báo độ tuổi. Font `chelthm_regular.ttf` dùng cho nội dung, `chelthm.ttf` cho tiêu đề/nút, `barmene_bold.ttf` cho ô nhập. Chữ trên nút có viền tối. Khung và nút hiển thị toàn ảnh để giữ cung góc khi thu nhỏ.

`LoginArt` nạp hình cho đăng nhập. `GameRegister.asset` giữ các tham chiếu đến khung, ô nhập, nút, checkbox và font dùng cho đăng ký. Các màn khác tiếp tục dùng `ThemeLoader`. Tên ở đầu màn lấy từ `GameApp.title` (hiện là “Tên Game”), phiên bản lấy từ `GameApp.Version`.

Đã chạy trên Unity 2022.3.62f3: render ở 1050×600, 1280×720 và 2306×1080; kiểm glyph tiếng Việt, mật khẩu ẩn, giới hạn độ dài, đồng ý điều khoản, trạng thái chờ, đăng nhập sai, chuyển đăng ký/quay lại và đăng nhập thành công với kho tài khoản trong bộ nhớ. Ảnh thử nằm ở `captures/unity-login-preview/` ngoài project (gitignore). Đây là bản ghép theo assets và ảnh tham chiếu 1.1.0: phần password/ghi nhớ trong ảnh tham chiếu bị thông báo che nên vị trí vẫn là ước lượng, font dùng TTF render bằng Unity thay cho bộ MSDF của game gốc. Đăng nhập vẫn qua `LocalAuthService`, chưa nối server game.

### Theme dùng chung

Để thay hình dùng chung cho các màn còn lại, chép vào `games/Assets/Licensed/Resources/Theme/`:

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
  Core/                       C# thuần, không phụ thuộc Unity
    Match3/                   Bàn cờ: đoạn ≥3, rơi, lấp, chuỗi, thêm lượt, kiếm lửa nổ 3×3, nước hợp lệ, CRC32
    Ai/                       Quái chọn nước bằng bốc thăm có trọng số (chưa nối vào trận)
    Auth/                     Luật tài khoản, đăng ký/đăng nhập/tạo nhân vật trên máy
  Runtime/
    App/GameApp.cs            Điểm vào, chuyển màn, lưu tài khoản ra file
    UI/
      Kit/                    UiKit (dựng phần tử), Theme + ThemeLoader (hình thật), UiSpec (kích thước chung)
      Framework/UiScreen.cs   Lớp cha của mọi màn: dựng một lần, hiện/ẩn, Tab/Enter
      Common/                 Phần dùng chung giữa các màn (CharacterPreview)
      Screens/                Mỗi màn một thư mục: <Tên>Screen.cs, và <Tên>Spec.cs nếu có số đo riêng
        Splash/  Auth/ (khung, logo, nút thoát dùng chung cho đăng nhập/đăng ký)
        Login/  Register/  ServerSelect/  CharacterCreate/  Lobby/
  Editor/                     Menu Games: scene chính, build macOS; nhập hình Licensed
  Tests/EditMode/             Test bàn cờ và tài khoản
dotnet/                       Chạy test Core không cần Unity
```

Thêm một màn mới:
1. Tạo `Screens/<Tên>/<Tên>Screen.cs`, kế thừa `UiScreen`, dựng giao diện trong `Build`.
2. Số đo riêng của màn đặt trong `<Tên>Spec.cs` (`partial class UiSpec`).
3. Chuyển tới bằng `App.Show<TênScreen>()`.

## Test không cần Unity

.NET SDK cài ở `/Volumes/D/dotnet`:

```sh
export DOTNET_ROOT=/Volumes/D/dotnet
/Volumes/D/dotnet/dotnet test games/dotnet/Tests/Games.Core.Tests.csproj
```

Lệnh này biên dịch `Core` với C# 9, .NET Standard 2.1 (giống Unity 2022.3) và chạy các test trong `Tests/EditMode`. Phần `Runtime`, `Editor` cần thư viện của Unity nên chỉ biên dịch được trong Unity.

## Việc tiếp theo

- Nối server thật cho đăng nhập (giao thức trong `docs/app/`) hoặc server mới.
- Màn bản đồ: lưới ô, tileset, nhân vật chạy/nhảy.
- Màn trận đấu: bàn cờ có hoạt hình rơi/nổ, dùng `Core/Match3` và `Core/Ai`.
