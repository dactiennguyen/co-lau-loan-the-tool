# Kiểm tra thiết bị

Client (bản Unity, `games/`) tự kiểm máy đang chạy game: root, jailbreak, giả lập, Frida, hook, debugger, thư viện lạ, công cụ
gian lận. Kết quả gửi về server, server lưu báo cáo mới nhất của từng nhân vật và mở cảnh báo cho admin. Luật thuần ở
`crates/core/src/device/` (cờ, làm sạch, chặn tần suất, chọn cảnh báo), gói ở `crates/server/src/packets/device.rs`, xử lý ở
`crates/server/src/handlers/device.rs`, lưu ở `crates/storage/src/{memory,postgres}/device.rs` (bảng `device_reports`, migration
0063). Lời cho người chơi: `crates/i18n/locales/device/vi.toml`. Phía client: `games/Assets/Games/Core/Device/` (luật, gói, phiên),
`games/Assets/Games/Runtime/App/DeviceProbe.cs` (phần quét từng nền tảng), plugin `games/Assets/Plugins/Android/GamesDevice.cpp`
và `games/Assets/Plugins/iOS/GamesDevice.mm`.

**Không có trong game gốc, chủ game đặt 09/12:**

- Chỉ **báo**: không bao giờ tự đá hay tự khoá tài khoản. Admin xem rồi tự quyết.
- Root, jailbreak, giả lập: chỉ admin thấy, người chơi không thấy gì.
- Frida, hook, thư viện lạ, debugger, công cụ gian lận: cảnh báo cho admin, và người chơi thấy **một** lời nhắc chung mỗi phiên, không
  nói thấy gì: "Phát hiện công cụ can thiệp vào game. Tài khoản có thể bị kiểm tra."
- Kiểm mọi thứ hệ điều hành cho phép, kể cả danh sách tiến trình.

## Gói

Không đổi số giao thức (vẫn 16), không đổi Login. Server mời, client mới trả lời:

| Gói | Bố cục | Luật |
|---|---|---|
| S2C 260 DeviceCheck | `u8 bật, u16 giây kiểm lại` | gửi lúc vào game, ngay sau Durability, trước Config của Sứ quân. `bật` = `[alerts] device_checks`; giây kiểm lại = 300 (`device::RECHECK_SECS`). Client cũ không đăng ký gói này nên bỏ qua |
| C2S 260 DeviceReport | `u8 nền tảng, u32 cờ thấy, u32 cờ đã kiểm, str phiên bản app, str máy, str hệ điều hành, str mã máy đã băm, u8 n (≤ 16), n × str bằng chứng` | chỉ gửi sau DeviceCheck (bật: báo cáo có kết quả kiểm; tắt: một báo cáo chỉ có thông tin máy, cờ đã kiểm = 0), nên client mới không gửi gói lạ cho server cũ (server cũ đóng kết nối khi gặp mã lạ). Cần đã vào game; dùng được trong trận. Server không trả lời |

Nền tảng: 0 khác, 1 Android, 2 iOS, 3 Windows, 4 macOS, 5 Linux.

### Cờ

| Bit | Mã | Loại | Cảnh báo |
|---|---|---|---|
| 0 | `root` | máy mở khoá | `device_rooted` |
| 1 | `jailbreak` | máy mở khoá | `device_rooted` |
| 2 | `emulator` | máy mở khoá | `device_rooted` |
| 3 | `frida` | can thiệp | `device_tamper` (Cao) |
| 4 | `hook` | can thiệp | `device_tamper` (Cao) |
| 5 | `debugger` | can thiệp | `device_tamper` (Vừa) |
| 6 | `injected_lib` | can thiệp | `device_tamper` (Cao) |
| 7 | `cheat_process` | can thiệp | `device_tamper` (Vừa) |
| 8 | `sip_off` | máy mở khoá | `device_rooted` |
| 9 | `system_debuggable` | máy mở khoá | `device_rooted` |
| 10 | `check_crashed` | chỉ để biết | không: lần kiểm trước chết giữa chừng nên phiên này bỏ phần kiểm native ([Chốt chặn crash](#chốt-chặn-crash)) |

"Cờ đã kiểm" cho admin phân biệt "đã kiểm, sạch" với "không kiểm được" (nền tảng không cho, bản client cũ hơn). Server luôn tính cờ thấy
vào cờ đã kiểm.

### Server làm sạch

- Bit lạ (ngoài 0x7ff) bỏ.
- Chữ: bỏ ký tự điều khiển, cắt khoảng trắng, cắt theo ký tự: bằng chứng 64, phiên bản 32, tên máy 64, hệ điều hành 64. Dòng bằng chứng
  rỗng bỏ, trùng giữ một.
- Mã máy: đúng 32 chữ số hex (đổi về chữ thường); sai dạng thì thành rỗng, báo cáo vẫn nhận.
- Quá 16 dòng bằng chứng hay sai bố cục: Error rồi đóng kết nối (`bad_layout`, như mọi gói sai).
- Lỗi cơ sở dữ liệu khi lưu hay mở cảnh báo: chỉ ghi log, không đóng kết nối người chơi.

### Chặn tần suất

`core::device::Guard` của từng kết nối, đặt lại mỗi lần vào game (lúc gửi DeviceCheck): báo cáo đầu luôn nhận; sau đó cách lần nhận
trước ít nhất 60 giây (`REPORT_GAP_MS`) và tối đa 30 báo cáo mỗi phiên (`REPORTS_PER_SESSION`). Báo cáo thừa bị bỏ im lặng.

## Thông tin máy

<a id="mã-máy"></a>

**Một máy một mã (26/12, chủ game đặt).** Bản game tính mã máy một lần (`DeviceIdentity`, `DeviceIds` trong
`Runtime/App/DeviceProbe.cs`) và dùng **cùng một mã** ở ba chỗ: Hello, DeviceReport, xin mã ghi nhớ đăng nhập (RememberDevice). Nền
tảng không đọc được mã máy thì tạo một lần mã ngẫu nhiên 128 bit, lưu ở PlayerPrefs `device_fallback_id` (không xoá khi đăng xuất), dùng
mãi trên bản cài đó.

**Máy trong Hello.** Hello (C2S 1) có thể kèm máy sau số giao thức: `u16 giao thức, u8 nền tảng, str tên máy, str hệ điều hành, str
mã máy` (không đổi số giao thức; Hello chỉ có `u16` vẫn nhận). Server làm sạch như DeviceReport (`packets::auth::read_machine`), giữ ở
`Conn::machine` và ghi vào **mọi** dòng lịch sử đăng nhập của kết nối: đăng ký, đăng nhập bằng mật khẩu hay mã ghi nhớ, sai mật khẩu,
bị mã xác nhận chặn, chưa xác minh Gmail, Hello cũ. Đuôi sai bố cục (thiếu ô, thừa byte) bị từ chối như giao thức lạ. Bản Dev (không
chạy Kiểm tra thiết bị) vẫn gửi máy qua Hello.

Mọi báo cáo kèm tên máy (`SystemInfo.deviceModel`), hệ điều hành (`SystemInfo.operatingSystem`) và **mã máy đã băm**: client tính
SHA-256 của `"thapnhisuquan-device:" + SystemInfo.deviceUniqueIdentifier` rồi chỉ gửi 32 chữ số hex đầu (128 bit). Mã gốc không rời
máy, server không lưu và không tính ngược được. Đổi muối hay cách băm thì mọi máy thành máy mới trong trang quản trị
(`DeviceMachine.HashId`, test cố định giá trị).

Mã gốc theo nền tảng (Unity): Android là ANDROID_ID (đổi khi khôi phục cài đặt gốc; từ Android 8 riêng cho mỗi khoá ký app), iOS là
`identifierForVendor` (đổi khi gỡ hết app cùng nhà phát hành rồi cài lại), Windows băm phần cứng, macOS UUID phần cứng. Nền tảng không
có (`n/a`) hay đọc lỗi thì mã rỗng. Người cố tình đổi được (máy root, giả lập), nên chỉ là manh mối như IP.

- Dòng đăng nhập có máy ngay lúc ghi khi client gửi máy trong Hello (`login_log`: `platform, device_model, device_os, device_id`).
  Báo cáo **đầu tiên của mỗi phiên** (`Guard::identify`) ghi lại máy vào dòng của phiên đó (`LoginUpdate::Device`), kể cả khi công
  tắc kiểm tắt; báo cáo không có mã máy thì giữ mã của Hello.
- Trang quản trị: cột **Máy** trong Lịch sử đăng nhập (bấm để lọc theo máy), lọc `device=`, thẻ **Cùng máy** (`GET /logins/devices`,
  [admin.md](admin.md#lịch-sử-đăng-nhập)) cạnh thẻ Cùng IP, nút **Cùng máy với tài khoản khác** ở tab Lịch sử → Đăng nhập của người
  chơi, và tab Thiết bị của người chơi: bảng **Các máy đã đăng nhập** (`GET /players/{id}` → `devices`, `devicesDays`: mỗi máy một dòng
  trong số ngày lịch sử còn giữ, gồm tên máy, hệ điều hành, mã máy, số lần vào được, số lần không vào được, lần đầu, lần cuối, số nick
  khác cùng máy), rồi báo cáo kiểm tra mới nhất.
- `GET /logins/devices` và bảng trên đếm riêng `count` (kết quả `ok`, `token`, `register`) và `fails` (mọi kết quả khác).
- [Khoá đồ](pin-lock.md) dùng mã máy của báo cáo đầu: đồ chỉ mở khoá trên máy đã nhập mã.

## Lưu và cảnh báo

- Bảng `device_reports` (migration 0063): một dòng mỗi nhân vật, `character_id` (khoá, xoá theo nhân vật), `platform, flags, checked,
  app_version, model, os, device_id, evidence TEXT[], first_at, at, reports`. Mỗi báo cáo có kết quả kiểm ghi đè dòng (giữ
  `first_at`, `reports` + 1); báo cáo chỉ có thông tin máy (cờ đã kiểm = 0) không ghi.
- Trang quản trị: `GET /players/{id}` có `device` (null khi client chưa gửi), trang nhân vật có tab **Thiết bị** (nền tảng, máy, bản,
  hệ điều hành, mã máy, cờ thấy, cờ đã kiểm mà sạch, bằng chứng, lần đầu, lần gần nhất, số báo cáo).
- Cảnh báo `device_tamper`, `device_rooted` ([admin.md](admin.md#cảnh-báo-bất-thường)) **không qua lần quét**: ghi ngay khi nhận gói.
  Mỗi phiên, mỗi loại chỉ mở hay cộng `hits` khi có cờ chưa báo trong phiên. Cảnh báo đang mở cùng luật, cùng nhân vật thì gộp vào
  (`hits` + 1, số liệu mới nhất); cảnh báo đã Bỏ qua thì 7 ngày sau mới mở lại (`ALERT_SPAN_MS`). Số liệu:
  `{platform, flags, checked, appVersion, model, os, deviceId, evidence, at}`. `check_crashed` không mở cảnh báo.
- Lời nhắc: báo cáo đầu tiên có cờ can thiệp trong phiên thì server gửi một Notice `device.tampered`. Sau đó trong phiên không nhắc nữa.

## Công tắc từ xa

`[alerts] device_checks` (world.toml, mặc định `true`; admin: Cấu hình → Ngưỡng cảnh báo, công tắc **Kiểm tra thiết bị**, khoá cấu
hình `alerts`, có hiệu lực ngay không cần khởi động lại). Tắt thì:

- DeviceCheck của các lần vào game sau gửi `bật = 0`: client không quét, chỉ gửi một báo cáo có thông tin máy.
- Server vẫn ghi máy vào dòng đăng nhập, nhưng bỏ kết quả kiểm của mọi DeviceReport tới (kể cả của người đang online đã được mời từ
  trước): không lưu `device_reports`, không cảnh báo, không nhắc.

Không cần bản client mới. Người đang online vẫn quét theo lệnh lúc vào game (gói của họ bị bỏ) tới lần vào sau.

## Phía client

`RemoteDevice` (`games/Assets/Games/Core/Device/RemoteDevice.cs`): nhận DeviceCheck bật thì quét ngay trên luồng nền rồi mỗi 300
giây (nhỏ nhất 60) quét lại; tắt thì ngừng, bỏ kết quả đang chờ và gửi một báo cáo chỉ có thông tin máy. Mỗi phiên gửi báo cáo đầu, sau đó chỉ gửi khi có cờ mới. Kết quả từ
luồng nền đặt vào một ô có khoá; luồng chính lấy ở `Tick` (sau `Network.Pump` trong `GameApp.Update`) rồi mới gửi. Luồng nền không gọi
API Unity nào (tên máy, hệ điều hành, mã máy, phiên bản đọc sẵn trên luồng chính lúc dựng; đọc lỗi thì rỗng). Client không tự hiện gì: lời nhắc là Notice của server.

Editor, bản Development (`Debug.isDebugBuild`) và bản Dev (`CLLT_MOCK`) không dựng `RemoteDevice`: không quét, không gửi, không bao giờ
có lời nhắc.

Mỗi phần kiểm bọc try/catch riêng (thiếu thư viện, thiếu hàm, bị từ chối, `Win32Exception`, tiến trình đã thoát…). Mỗi thuộc tính của
một tiến trình (tên, tiêu đề cửa sổ) đọc trong try/catch riêng.

### Từng nền tảng

| Nền tảng | Đọc file bằng C# (luôn chạy) | Native (sau chốt chặn crash) | Không làm được |
|---|---|---|---|
| Android | đường dẫn su, Magisk, KernelSU, APatch, frida-server; file của giả lập (QEMU, Nox, MEmu, LDPlayer, VirtualBox); tên máy giả lập; `/proc/self/status` TracerPid; `/proc/self/maps` (thư viện Frida, Xposed/LSPosed, Riru, Substrate); tên luồng `/proc/self/task/*/comm` (gum-js-loop, gmain); `/proc/self/mounts` (Magisk); `/proc/net/tcp` cổng 27042 | plugin `GamesDevice.cpp`: thuộc tính hệ thống (`ro.debuggable`, `ro.secure`, `ro.build.tags` test-keys, `ro.kernel.qemu`, `ro.boot.qemu`, `ro.hardware`, CPU x86); nối thử 127.0.0.1:27042 không chặn (250 ms); vài byte đầu của `open`, `read`, `connect`, `fopen`, `strstr`, `dlopen` (dlsym, chỉ khi vùng có quyền đọc theo maps) có lệnh nhảy kiểu inline hook không | danh sách tiến trình khác (Android 7 trở lên chặn); `/data/adb` (SELinux chặn); Magisk có DenyList/Shamiko ẩn được gần hết; `/proc/net/tcp` bị chặn từ Android 10 (cổng vẫn thử bằng connect) |
| iOS | đường dẫn jailbreak (Cydia, Sileo, Zebra, Filza, `/var/jb`, apt, bash, sshd), Substrate, TweakInject, frida-server | plugin `GamesDevice.mm`: thử ghi `/private/…` ra ngoài sandbox (không fork); `/Applications` là symlink; `sysctl` P_TRACED; `DYLD_INSERT_LIBRARIES`; tên thư viện dyld (Frida, Substrate, Substitute, libhooker, ElleKit, Cycript, SSL Kill Switch, FLEX); nối thử cổng 27042 | danh sách tiến trình (iOS không cho); kiểm URL scheme `cydia://` (cần UIKit trên luồng chính) |
| Windows | danh sách tiến trình và tiêu đề cửa sổ (Cheat Engine, ArtMoney, x64dbg, OllyDbg, IDA, Ghidra, dnSpy, Process Hacker, HTTP Debugger, Fiddler, WPE…); thư viện nạp vào game (speedhack, vehdebug, Frida); nối thử cổng 27042 | P/Invoke `IsDebuggerPresent`, `CheckRemoteDebuggerPresent` | giả lập/máy ảo PC không tính là "giả lập" |
| macOS | danh sách tiến trình; `DYLD_INSERT_LIBRARIES`; nối thử cổng 27042 | P/Invoke `sysctl` P_TRACED, tên thư viện dyld, `csr_get_active_config` (SIP tắt) | |
| Linux | như Android phần `/proc`; danh sách tiến trình; cổng 27042 | không có | |

Bằng chứng là dòng ngắn: `path:/system/xbin/su`, `maps:frida-agent-64.so`, `thread:gum-js-loop`, `port:27042`, `prop:ro.debuggable=1`,
`hook:open`, `proc:cheatengine-x86_64.exe`, `dyld:libsubstrate.dylib`, `sandbox:write`. Chỉ tên file, không gửi thư mục riêng của người chơi.

Luật an toàn của phần native: không `ptrace`, không `fork`, không đi con trỏ qua các vùng nhớ lấy từ `/proc/self/maps` hay dyld (maps
chỉ đọc như chữ để biết quyền của vùng chứa một con trỏ dlsym); mọi lời gọi file, socket kiểm lỗi; `connect` không chặn, chờ tối đa
250 ms; bộ đệm cỡ cố định, ghi có kiểm biên (C# đưa bộ đệm 2048 byte).

### Chốt chặn crash

Trước khi chạy phần native, client tạo file `dev_chk_running` trong thư mục dữ liệu của app; phần native xong thì chính luồng quét
xoá file (không chờ luồng chính). App mất focus (xuống nền) giữa lúc kiểm thì file được ghi đè thành "đã xuống nền": hệ điều hành
giết app nền (iOS, Android thiếu RAM) trước khi quét xong không bị tính. Mở game mà file còn và không phải "đã xuống nền" (lần
trước chết giữa lúc kiểm khi đang mở): lần này bỏ phần native, chỉ chạy phần đọc file bằng C#, báo thêm cờ `check_crashed`. Chết 2 lần ở cùng bản
app (PlayerPrefs `dev_chk_crashes`, `dev_chk_version`) thì thôi native hẳn tới bản app sau (`DeviceCrashPolicy`). Người chơi tắt app đúng lúc đang
kiểm (dưới một giây) cũng bị tính một lần: chỉ mất phần native một phiên và một cờ `check_crashed` không cảnh báo.

## Triển khai

Thứ tự: server (có migration 0063) → admin → bản client mới + Game publish. Server mới với client cũ: client bỏ qua DeviceCheck,
không có báo cáo (`device` null). Client mới với server cũ: không nhận DeviceCheck nên không gửi gì.

## Chưa thử trên máy thật

Mọi phần quét mới chỉ chạy test logic (dotnet test), plugin Android biên dịch bằng NDK cho 4 ABI, plugin iOS biên dịch cho arm64 và
chạy thử trên macOS. Chưa chạy trên điện thoại Android (root, Magisk, Frida, giả lập), iPhone (jailbreak), Windows (Cheat Engine).
