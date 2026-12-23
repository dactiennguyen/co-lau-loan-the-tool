# Đưa Cẩm nang lên Google Play

Thư mục này chứa mọi thứ cần đưa lên Play Console. Từng ô phải điền nằm ở [huong-dan-dien.html](huong-dan-dien.html): mở file bằng trình duyệt, mỗi ô có nút Copy.

## 1. Tài sản có sẵn

| Thứ | File | Kích thước | Yêu cầu của Google |
| --- | --- | --- | --- |
| Icon app | `graphics/app-icon-512.png` | 512×512 PNG 32-bit | 512×512, PNG 32-bit, tối đa 1 MB |
| Ảnh bìa | `graphics/feature-graphic-1024x500.png` | 1024×500, PNG 24-bit không alpha | 1024×500, JPEG hoặc PNG 24-bit |
| Ảnh điện thoại | `screenshots/phone/01–08*.png` | 1080×1920 (9:16) | 2 tới 8 ảnh, mỗi ảnh tối đa 8 MB |
| Ảnh máy tính bảng | `screenshots/tablet-10/01–08*.png` | 1440×2560 (9:16) | Từ 4 ảnh, cạnh từ 1080 px. Dùng chung cho ô 7" và 10" |
| Chữ trên store | `descriptions.txt` | Tên 26/30, mô tả ngắn 72/80, mô tả đầy đủ 1645/4000 | 30 / 80 / 4000 ký tự |
| Chính sách quyền riêng tư | [trang web](https://anhhungloanthe.com/chinh-sach-rieng-tu/cam-nang) | App có link ở cuối màn Hướng dẫn | Trang web công khai, và link hoặc chữ ngay trong app |

Thư mục `extra/` là ảnh dự phòng để thay ảnh chính, đừng tải lên cùng 8 ảnh kia.

Sửa mô tả thì sửa cả `descriptions.txt` và `huong-dan-dien.html`.

## 2. Việc còn thiếu trước khi nộp

1. **Deploy web production.** Trang chính sách của app là https://anhhungloanthe.com/chinh-sach-rieng-tu/cam-nang, mã ở [page.tsx](../../../web/src/app/chinh-sach-rieng-tu/cam-nang/page.tsx). Deploy xong thì mở link kiểm tra rồi mới dán vào Play Console. Trang https://anhhungloanthe.com/chinh-sach-rieng-tu là của game, không dùng cho app này.
2. **Chọn email liên hệ.** Email này hiện công khai trên trang store. Muốn hiện cả trên trang chính sách thì đặt biến `NEXT_PUBLIC_CONTACT_EMAIL` của repo rồi deploy web; chưa đặt thì trang ghi nhóm Zalo và Facebook.
3. **Giữ sẵn giấy tờ về quyền dùng hình.** App dùng hình, tên và nội dung của game. Google có thể hỏi bằng chứng là bạn được phép dùng.

## 3. Build file nộp

Play nhận AAB, không nhận APK. Workflow "Cẩm nang Android" hiện chỉ ra APK, nên build AAB trên máy có khoá ký:

```sh
cd android-games
python3.13 tools/export_content.py
khoa() { sed -n "s/^$1=//p" ~/.android-keys/camnang-release.properties; }
CAMNANG_KEYSTORE=~/.android-keys/camnang-release.jks \
CAMNANG_KEYSTORE_PASSWORD="$(khoa storePassword)" \
CAMNANG_KEY_ALIAS="$(khoa keyAlias)" \
CAMNANG_KEY_PASSWORD="$(khoa keyPassword)" \
./gradlew --no-configuration-cache :app:bundleRelease -PbuildNumber=2
# file: app/build/outputs/bundle/release/app-release.aab
```

- `buildNumber` là `versionCode`: mỗi lần nộp phải lớn hơn mọi bản đã tải lên Play.
- Mã gói `com.anhhung.loanthe.vn.org` không đổi được nữa sau khi đăng.
- App đang target API 36, đúng mức Google yêu cầu với app mới từ 31/8/2026.

## 4. Khoá ký: quyết định trước khi mở rộng

Mặc định Google tự tạo khoá ký mới cho bản trên Play, còn khoá của mình chỉ dùng để tải file lên. Khi đó APK phát qua Zalo hay GitHub và bản trên Play có chữ ký khác nhau: người chơi phải gỡ bản này mới cài được bản kia.

Nếu muốn phát cả hai nơi, hãy dùng luôn khoá của mình: Play Console › **Protected with Play › Play Store distribution › Manage Play app signing › Change key**, chọn cung cấp bản sao khoá `~/.android-keys/camnang-release.jks`. Chỉ đổi được trước khi phát hành ở Open testing hoặc Production.

## 5. Điền Play Console

Làm theo [huong-dan-dien.html](huong-dan-dien.html). Ba điều dễ vướng:

- **Tài khoản cá nhân tạo sau 13/11/2023** phải chạy Closed testing với ít nhất 12 người, liên tục 14 ngày, rồi mới xin được quyền lên Production. Ai rời ra rồi vào lại thì tính lại từ đầu.
- **Data safety vẫn phải điền** dù app không thu dữ liệu.
- **App phải khớp với lời khai.** Sau này thêm mạng, quảng cáo, thống kê hay báo lỗi thì khai lại Data safety, sửa trang chính sách trên web và sửa đoạn "Nhẹ và riêng tư" trong mô tả.

Các quy định trên tra ngày 20/12/2026: [ảnh trên store](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en), [target API](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en), [thử kín](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en), [chính sách dữ liệu](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en), [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en), [khoá ký](https://support.google.com/googleplay/android-developer/answer/9842756?hl=en).

## 6. Làm lại hình

- **Icon và ảnh bìa:** `python3.13 tools/make_store_graphics.py`, dựng từ [art/icon.png](../../art/icon.png).
- **Ảnh màn hình:** chụp bản release trên máy ảo. Điện thoại: `wm size 1080x1920`, `wm density 420`. Máy tính bảng: `wm size 1440x2560`, `wm density 340`. Thanh trạng thái dùng chế độ demo của Android (10:00, pin đầy, không thông báo). Lưu PNG không có kênh alpha. Nội dung trong app đổi nhiều thì chụp lại.
