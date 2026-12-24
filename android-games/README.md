# Cẩm nang Thập Nhị Sứ Quân (app Android)

App hướng dẫn chơi Thập Nhị Sứ Quân: bài hướng dẫn, mẹo, bản đồ có quái và NPC đứng đúng chỗ, tra cứu quái, vật
phẩm, kỹ năng, chế tạo. Kotlin + Jetpack Compose, chạy không cần mạng, không đăng nhập, không xin quyền nào.

## Chạy

```bash
python3.13 tools/export_content.py     # dữ liệu + hình từ game vào app/src/main/assets (cần Pillow)
./gradlew :app:testDebugUnitTest       # kiểm nội dung: đủ hình, cổng và quái trỏ đúng bản đồ, tìm kiếm
./gradlew :app:assembleDebug           # app/build/outputs/apk/debug/app-debug.apk
```

Cần JDK 17 và `local.properties` có `sdk.dir=<thư mục Android SDK>`. `assets/data` và `assets/img` không nằm trong git;
build thiếu chúng thì dừng và nhắc chạy script.

## Build trên CI

Workflow "Cẩm nang Android" ([android-guide.yml](../.github/workflows/android-guide.yml)) chạy khi `android-games/` đổi trên
main, hoặc bấm tay: Actions › Cẩm nang Android › Run workflow. Dữ liệu game đổi (`world.toml`, hình) thì bấm tay.

- Ra artifact `CamNang-Android`, bên trong là APK (cài thẳng) và AAB (nộp Google Play) bản phát hành. Phiên bản `1.0.<số lần chạy>`. Không tự đăng đi đâu.
- Mã gói `com.thapnhi.suquan.vn.org`, **trùng với mã của game** (chủ game chọn 23/12/2026): trên Android không cài song song với game được, và Google Play chỉ nhận một trong hai app dưới mã này. Đã phát cho người chơi thì không đổi nữa.
- Khoá ký nằm ngay trong repo: [keys/camnang-release.jks](keys/camnang-release.jks), mật khẩu và alias ở
  [keys/camnang-release.txt](keys/camnang-release.txt) (khoá mới tạo 24/12/2026, chủ game chọn để trong repo; repo public nên ai
  cũng ký được APK mang khoá này). `app/build.gradle.kts` tự đọc, CI không cần secret. Đổi khoá là bản mới không cài đè được
  bản cũ. Biến `CAMNANG_KEYSTORE` (+ `CAMNANG_KEYSTORE_PASSWORD`, `CAMNANG_KEY_ALIAS`, `CAMNANG_KEY_PASSWORD`) ghi đè khi cần.

## Đưa lên Google Play

Mọi thứ cần nộp (chữ, icon, ảnh bìa, ảnh màn hình, trang hướng dẫn điền từng ô) nằm ở [docs/google-play](docs/google-play/README.md).

## Icon app

Hình gốc [art/icon.png](art/icon.png) vẽ trên nền xanh lá `#00FF00`. `python3.13 tools/make_icon.py art/icon.png` tách nền, đặt lên nền
đêm có trăng rồi ghi đủ cỡ vào `app/src/main/res`. Thêm một thư mục ở cuối lệnh thì chỉ xuất thử ra đó.

## Sửa nội dung

| Muốn sửa | Ở đâu |
|---|---|
| Bài hướng dẫn | [content/guide.json](content/guide.json) |
| Mẹo | [content/tips.json](content/tips.json) |
| Hướng dẫn từng bản đồ | [content/maps.json](content/maps.json); dòng Hợp cấp, Đường đi và danh sách nhiệm vụ thì script tự tính |
| Mô tả vật phẩm và kỹ năng | [content/overrides.json](content/overrides.json) |
| Quái, bản đồ, NPC, công thức | `game-server/data/world.toml`, rồi chạy lại script |

Chỉ sửa chữ thì chạy `python3.13 tools/export_content.py text` cho nhanh. Khoá icon: `chess:0`, `element:0`, `art:i-map`,
`item:12`, `mob:100000`, `npc:110020`, `skill:1000`, `map:1`. Dùng icon không có thì script báo lỗi.

**Không ghi cứng số chỉnh trong admin** (tỉ lệ nâng cấp, tỉ lệ rơi, máu boss, tỉ giá Kim): `world.toml` chỉ là bản gốc,
server thật có thể khác. App cũng không ghi máu boss và hệ của trang bị vì lý do này.

## Mã nguồn

`app/src/main/java/com/thapnhi/suquan/vn/org/`

- `data/`: `Models` (kiểu dữ liệu), `ContentReader` (đọc JSON), `Icons` (khoá → file ảnh), `Search` (tìm không dấu).
- `ui/`: `Navigation` (các màn và thanh dưới), `GuideScreens`, `MapScreens`, `LookupScreens`, `MapView` (vẽ bản đồ),
  `MapCamera` (kéo, chụm), `Common` và `Theme` (thành phần chung, màu, chữ).
