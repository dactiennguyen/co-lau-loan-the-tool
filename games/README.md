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

## Kết nối server

Plan nối dần từng phần: [docs/remake/client-server-plan.md](../docs/remake/client-server-plan.md). Đã xong (02/12):
bước 0 (lớp mạng, chọn chế độ, kết nối thử, vector byte), bước 1 (Online: đăng ký, đăng nhập, tạo nhân vật, vào game
trên server), phần lớn bước 2 (Online: bản đồ, chỗ đứng, đi lại, quái, NPC, nhiệm vụ theo server; chưa có nút qua
cổng trong game), phần lớn bước 3 (Online: chỉ số, túi đồ, đồ mặc và các thao tác túi theo server) và phần lớn bước 5
(Online: người chơi khác trong khu, chat, khu theo server; chưa vẽ đồ trên đất), phần lớn bước 4 (Online: trận đánh quái
theo server, client chỉ hoạt cảnh); bước 6 có mã quà tặng (tab Giftcode của Phúc lợi), Hòm thư, Chợ trời, cửa hàng NPC,
mở vật phẩm, bạn bè và chat riêng, Bảng xếp hạng, Lật hình may mắn, Pháp sư (nâng cấp, chuyển hoá, tách đá, luyện đá, chế tạo), Đổi
Kim và Điểm năng động của Hương Lão, Sứ quân (06/12, giao thức 9: bảng Sứ quân, lời mời, chat kênh Sứ quân, thẻ trên đầu;
07/12, giao thức 10: Doanh Trại (hộp khu ghi tên sứ quân, không đổi khu) và bảng Hậu cần `LogisticsWindow` (Binh pháp, Quân nhu);
`Core/Clan/RemoteClan.cs`, luật `Core/Clan/ClanCamp.cs`, Offline là server giả `Dev/MockClan.cs`), Sổ danh hiệu (09/12, giao thức 14: cửa sổ Danh hiệu theo
gói Titles của server, Đeo / Tháo gửi TitleWear, sổ đang mở vẽ lại khi gói về; `Core/Character/RemoteCharacter.cs`,
`RemoteWorldSource.ApplyTitle`),
thanh vàng (09/12, giao thức 15:
thanh thứ ba của Bản thân và của hộp Thưởng theo server, xem [Thanh vàng](#thanh-vàng)), thưởng mốc lượt lật của Lật hình (giao
thức 16: thanh mốc và rương trong cửa sổ Sự kiện, quà gửi Hòm thư, xem [Thưởng mốc lượt lật](#thưởng-mốc-lượt-lật)), Tranh Bá Sứ Quân
(giao thức 18: khung trên bản đồ M32 theo gói ClanWarState, cửa sổ xếp hạng theo ClanWarBoard, Tàn Sát vào trận ngay không hộp gửi, tên đỏ /
xanh theo sứ quân; `Core/ClanWar/RemoteClanWar.cs`, luật `Core/ClanWar/ClanWarRules.cs`, [kế hoạch](../docs/remake/clan-war-plan.md).
Đồng hồ và giai đoạn của khung tính theo giờ server của gói ClanWarClock đi ngay trước ClanWarState (`ClanWarStatus.ServerNowMs` trừ giờ máy lúc nhận,
`ClanWarRules.ClockOffset`), nên máy chỉnh sai giờ vẫn đổi giai đoạn đúng lúc; gói không có giờ server (0) thì ước từ giai đoạn như Đấu
Trường. Hộp khu ở M32 ghi "Tranh Bá · Khu N", N là số khu của gói (từ 0, cùng số với hộp khu thường và lời vào chiến trường của server),
không đổi khu được. Tự động đang chạy mà bị kéo vào trận ở Tàn Sát thì máy đánh trận đó ở bước nào của tự động cũng được, kể cả lúc còn
nhặt đồ sau trận trước (`AutoFarmController.EnteredBattle(forced)`); hộp VS quái bị trận đó thay không tính là thách đấu hỏng). Các hệ thống còn lại (nhiệm vụ ngày, điểm danh, boss…) vẫn là dữ liệu giả
ở cả hai chế độ cho tới khi xong bước 6.

| Chế độ | Dữ liệu | Khi nào |
|---|---|---|
| **Offline** | dữ liệu giả của `Games.Dev` (tài khoản lưu trên máy, HUD, trận), không cần server | mặc định trong Editor và bản build dev: thử giao diện, mock-ui, test EditMode |
| **Online** | nối game server theo URI `tcp://host:port`: tài khoản và nhân vật trên server (luật do server kiểm, `skipValidation` không có tác dụng) | bản build production; Editor/bản dev chọn ở menu hay nút ở màn Đăng nhập |

- Chọn trong Editor: menu **Games › Mạng**: Offline, server Local (`tcp://127.0.0.1:7777`, sau `docker compose up` ở gốc
  repo hay `cargo run` trong `game-server/`), server Dev (`tcp://server-dev.thapnhisuquan.com:39218`), hay URI khác.
  Lựa chọn lưu trong PlayerPrefs; đang Play thì đổi ngay (về màn Đăng nhập). Bản production bỏ qua
  (`NetConfig.CanOverride`).
- Màn Đăng nhập của Editor và bản dev có dòng chữ góc dưới bên trái "Chế độ: Offline ▸ bấm để đổi": mỗi lần bấm đổi
  Offline → server ghi trong bản build (`-serverUri`; Editor: Local) → Dev → Local → Offline, bỏ mục trùng
  (`NetModeSwitch`, không có trong game gốc; ẩn khi chụp mock-ui). Đang đăng nhập thì bấm không có tác dụng. Bản
  production không có.
- **Games › Mạng › Kết nối thử server**: Hello → Welcome rồi Ping → Pong, báo tên server và độ trễ. Dòng lệnh:
  `Unity -batchmode -quit -projectPath games -executeMethod Games.EditorTools.NetTools.ProbeBatch -serverUri tcp://127.0.0.1:7777`.
- Bản build: `CiBuild` ghi `Assets/Games/Resources/NetConfig.json` (không lên git) theo `-flavor` và `-serverUri`;
  không có file thì Offline, server Local. Chạy Online thì `GameApp` nối server lúc mở game và ghi kết quả vào log; bấm
  Đăng nhập khi chưa nối được thì nối lại, không được thì báo "Không kết nối được máy chủ (…)" trên form.
- Online, đã đăng nhập mà mất kết nối: đang trong game và chỉ đứt mạng thì tự nối lại ([Kết nối lại](#kết-nối-lại)), kể cả server
  khởi động lại hay bảo trì (server dừng không gửi Kicked, chỉ đóng); còn lại (Kicked: vào game ở nơi khác, khoá tài khoản, quản
  trị viên đẩy ra, đổi mật khẩu; Error; chưa vào game; hết lần thử) về màn Đăng nhập, báo lý do. Đăng xuất đóng kết nối (server lưu nhân vật); lần
  đăng nhập sau nối lại.

### Kết nối lại

Tắt màn hình (Android, iOS dừng game, không gửi gói nào), đổi mạng, rớt sóng: server đóng phiên sau `IDLE` = 120 s không nhận
gói ([limits.md](../game-server/docs/rules/limits.md#kết-nối)). Bản làm lại tự nối lại, không đưa người chơi về màn Đăng nhập.
Game gốc 1.1.2 thì không: mất kết nối là hộp "Thông báo / Mất kết nối với máy chủ! / Đóng" (`com.f.sqa` 0x24ca3e0), bấm Đóng thì
`com.f.sqa.v()` 0x24c0e8c xoá hết (tự động `com.mh.a.sqb.reset()`, …) và về màn đầu [Đo: hộp thấy trên máy 30/11 và sau 90 s ở
nền, events/08-server-map-zone.md; chuỗi gọi đọc bằng JNI trace, không chạy]. Bản 1.1.0 có hai chữ "Mất kết nối, đang kết nối
lại..." và "Không kết nối lại được với máy chủ. Vui lòng đăng nhập lại.", 1.1.1 bỏ ([apk-1.1.1](../docs/app/apk-1.1.1.md)); thư
viện 1.1.0 không còn để đọc số lần thử. Bản làm lại dùng chữ đầu cho hộp chờ.

**Khi nào nối lại** (`ReconnectPolicy`, `CloseCause` của `GameConnection`/`NetClient.LastCause`): chỉ khi cả bốn điều sau đúng:

| Điều kiện | Không thì |
|---|---|
| Đóng vì đứt mạng (`CloseCause.Transport`): server đóng không kèm câu (hết `IDLE`, ghi quá hạn), socket lỗi, gửi lỗi, hết giờ chờ trả lời, gói giữ kết nối hay gói thử không được trả lời | Kicked/Error (`Server`: vào game ở nơi khác, khoá tài khoản, quản trị viên đẩy ra, server đầy, gửi quá nhanh, sai phiên bản), gói sai khung (`Protocol`), client tự đóng (`Client`: đăng xuất, đổi chế độ, thoát): như cũ |
| Chế độ Online | Offline không có kết nối |
| Đã vào game (`GameApp.Character`): bản đồ hay trận | màn Đăng nhập, Tạo nhân vật: như cũ |
| Còn tài khoản và mã ghi nhớ của phiên, hay mật khẩu trong bộ nhớ khi phiên chưa có mã (server cũ hơn giao thức 19, hay server không cấp mã) (`RemoteAuthService.CanRelogin`; [Ghi nhớ đăng nhập](#ghi-nhớ-đăng-nhập)) | như cũ |

Không nối lại sau "vào game ở nơi khác" là cố ý: nối lại sẽ đẩy máy kia ra rồi bị máy kia đẩy lại.

**Phát hiện sớm kết nối chết** (`ConnectionWatch`):

- Trên bản đồ, như `com.mh.x.sqe` của game gốc: tới giờ gửi gói giữ kết nối (30 s) mà đã có 3 gói gửi đi không có gói nào về thì
  đóng ("keep-alive het han" của game gốc [Đo-bin: captures/evidence-ping-0212/README.md]). Game gốc xoá bộ đếm từ một sự kiện của
  luồng đọc chưa rõ; bản làm lại tính mọi gói nhận được [Suy luận].
- Ngoài bản đồ, kể cả **trong trận** (bản làm lại thêm): ở đó Ping chỉ gửi khi cái trước đã có trả lời nên luật trên không bao giờ đếm đủ,
  mạng chết im thì trận tự động đứng chờ mãi. Còn Ping chưa trả lời mà `ReconnectSpec.SilenceTimeout` = 30 s không có gói nào về thì
  đóng như đứt mạng. App vừa bị ngừng (ở nền) thì tính lại trọn 30 s.
- App quay lại (`OnApplicationPause(false)`, `OnApplicationFocus(true)`): `NetClient.CheckAlive` gửi một Ping, không có gói nào
  về trong `ReconnectSpec.ProbeTimeout` = 8 s thì đóng như đứt mạng. Server đã đóng thì socket báo ngay khi app chạy lại; gói thử
  dành cho lúc socket chết im (đổi mạng, NAT quên). Game gốc không có bước này.

**Luồng** (`Reconnector` trong Core, ba bước do `GameApp` làm):

1. Dừng tự động không gửi gói (`AutoFarmController.Suspend`, giữ cài đặt trong trận, giờ, số trận), đóng hộp kết quả trận, xoá
   dữ liệu server của phiên (`RemoteWorld`, túi, người chơi…, `RemoteBattleSession.Clear`: trận đang đánh mất cùng kết nối cũ).
   Kết nối mới chưa vào game (chưa có EnterResult thành công) thì `NetClient.Send` chỉ gửi các gói của `Opcodes.BeforeGame`, gói
   trong game trả false như lúc mất mạng: hết giờ lời mời khiêu chiến, Enter ở ô chat… mà gửi đi thì server đóng kết nối kèm câu
   "Chưa đăng nhập" hay "Chưa vào game" và người chơi về màn Đăng nhập. Nhân vật trên màn bản đồ cũ cũng không bước tới khi server gửi bản đồ
   (`WorldScreen.Rejoining`).
   Màn đang hiện (bản đồ hay trận) đứng yên dưới hộp chờ riêng (`UiWait.Own`, modal) "Mất kết nối, đang kết nối lại..." có vòng quay và
   nút "Hủy" ngay từ lần thử đầu (về màn Đăng nhập như đăng xuất; chủ game 29/12, trước là từ lần thứ hai) cho ai không muốn chờ. Tự động đang chạy thì trong lúc nối lại vẫn giữ màn hình sáng,
   cửa sổ nổi Android và chặn ngủ trên máy tính (`GameApp.AutoReturning`): để máy tắt màn là game dừng, không nối lại được.
2. Mỗi lần thử: nối + bắt tay → `RemoteAuthService.Relogin()` (gửi LoginToken: tài khoản và mã ghi nhớ của phiên, không gửi mật khẩu,
   [Ghi nhớ đăng nhập](#ghi-nhớ-đăng-nhập); phiên chưa có mã (server cũ hơn giao thức 19, hay server không cấp mã) thì tài khoản, mật
   khẩu của lần đăng nhập trước, chỉ trong bộ nhớ, không log; `ForgetLogin` khi về màn Đăng nhập hay đăng xuất) → EnterGame như lúc đăng nhập (`GameApp.TryEnterGame`,
   hiện lại màn bản đồ). Server thấy nhân vật còn ở kết nối cũ thì đẩy kết nối cũ ra (Kicked tới socket đã chết) và chờ nó lưu
   xong, tối đa 15 s (`presence::claim`); quá hạn thì Error "Nhân vật đang thoát ở nơi khác, hãy thử lại".
3. Thử trong `ReconnectSpec.Window` = 5 phút (chỉ tính lúc app chạy, không tính lúc tắt màn hình hay ẩn app), lần đầu ngay, sau cách
   `RetryDelay` = 3 s cộng ngẫu nhiên tới 1 s (mỗi lần nối tối đa 10 s) [số của bản làm lại]. Bước nào đứt mạng thì thử lần sau; server từ
   chối (đăng nhập sai vì mật khẩu đã đổi, khoá, server đầy, sai phiên bản) thì về màn Đăng nhập ngay với câu của server (hộp thông báo).
   Riêng từ chối ở bước vào game (nhân vật chưa thoát xong, lỗi database) thường là tạm thời: thử lại, `EnterRefusals` = 3 lần liền mới
   thôi. Bị đẩy ra (gói Kicked: máy khác vừa vào game, quản trị viên) hay bộ ảnh trên máy hỏng thì thôi ngay (`ReconnectStepOutcome.Final`).
   Vào lại được mà rớt tiếp trong `StableAfter` = 10 s thì chờ `RetryDelay` rồi mới thử và đếm tiếp số lần (hộp chờ có nút về màn Đăng
   nhập). Hết 5 phút: về màn Đăng nhập với câu "Mất kết nối máy chủ: …" như cũ.
   Server bật mã xác nhận khi đăng nhập ([register-guard.md](../game-server/docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập)):
   `Relogin` (bằng mã ghi nhớ hay mật khẩu) kèm vé đăng nhập server cấp ở lần vào được trước đó (gói LoginTicket, giữ trong bộ nhớ
   theo tên tài khoản), nên không bị hỏi mã. Chỉ tự nối lại mới gửi vé: người chơi bấm Đăng nhập (mở app lại, đăng xuất rồi vào lại,
   cả khi "Ghi nhớ đăng nhập") thì nhập mã như thường; ngoại lệ là lần đăng nhập lại sau hộp xác minh Gmail và lần đăng nhập đầu ngay
   sau khi đăng ký. Vé hết dùng được (server khởi động lại, quá 24 giờ) thì server từ chối kèm ảnh mã: về màn Đăng nhập với hộp "Mất
   kết nối, cần đăng nhập lại. …", hàng mã đã có ảnh (`AuthResult.Captcha`), không thử lại. Mã ghi nhớ bị thu hồi hay hết hạn
   (`AuthResult.PasswordNeeded`) cũng về màn Đăng nhập với hộp đó, không thử lại.
4. Vào lại được và đã nhận đủ khu, túi, độ bền (`WorldScreen.EntryArrived`: server gửi Map trước, mạng chậm thì các gói kia về sau):
   tự động đang chạy lúc mất kết nối thì màn bản đồ gửi lại gói bắt đầu nếu vẫn ở bản đồ đó
   (`AutoFarmController.Restore`, lấy khu đang đứng vì server chọn lại khu); khác bản đồ thì thôi. Đang tạm dừng lúc mất kết
   nối thì về lại tạm dừng, không gửi gói, thanh còn nút Tiếp tục (09/12: bật màn hình rồi chạm màn bản đồ thì tự động tạm
   dừng, gói dừng gửi trên kết nối đã chết mới làm lộ ra mất kết nối; trước đây trường hợp này mất hẳn tự động).

Test: `Tests/EditMode/Net/ReconnectorTests.cs` (luật, thử lại, bỏ cuộc, từ chối, huỷ), `Net/ConnectionWatchTests.cs`,
`AutoFarm/AutoResumeTests.cs`, `NetConnectionTests` (`LastCause` của Kicked / server đóng / đăng xuất, gói thử, `Relogin` gửi
đúng tài khoản; `NetLoginTokenTests.cs`: `Relogin` bằng mã ghi nhớ). Chưa thử trên máy thật.

Mã (namespace `Games.Core.Net`, không phụ thuộc Unity; gói của từng nghiệp vụ nằm trong thư mục nghiệp vụ, ví dụ `AuthMessages` ở `Games.Core.Auth`):

| Lớp | Làm gì |
|---|---|
| `Opcodes` | mã gói, sinh từ hai bảng gói của game-server/README.md |
| `FrameCodec`, `FrameDecoder` | khung `[u32 N][u16 opcode][dữ liệu]`, 2 ≤ N ≤ 65 536; ghép gói bị TCP cắt nhỏ, tách gói bị gộp |
| `ServerUri` | đọc `tcp://host:port` (mặc định cổng 7777) |
| `ITransport`, `TcpTransport` | mở luồng byte; sau này thêm TLS hay WebSocket ở đây |
| `GameConnection` | bắt tay Hello/Welcome (chào bằng `Opcodes.ProtocolVersion`, số đã bắt tay ở `ServerVersion`; server trả Error, kể cả câu "Phiên bản giao thức không hỗ trợ…" (`ServerTextSpec.Session.UnsupportedProtocol`) của server chưa lên số đó, thì báo lời đó và không chào lại: `Opcodes.MinServerProtocol` bằng `ProtocolVersion` = 1; số đặt lại về 1 ngày 26/12/2026 trước khi mở game, các chỗ "giao thức N" với N từ 2 tới 21 trong README này là lịch sử lúc làm, nay đều nằm trong giao thức 1), luồng đọc riêng đưa gói vào hàng đợi, gửi an toàn nhiều luồng, Ping như game gốc (`PingMeter`: ngoài bản đồ mỗi 2 s khi không có Ping đang chờ, trên bản đồ mỗi 30 s; số Ping trên màn = lần đo gần nhất, tăng dần khi trả lời trễ), đóng với lý do (Error 255, Kicked 56, đứt mạng) |
| `PacketRouter` | gói → handler; gói chưa ai nhận thì bỏ qua (nối dần không làm lỗi phần khác) |
| `SessionMessages` | Hello, Welcome, Ping, Pong, lý do của Error/Kicked, Refused |
| `PendingRequests` | các yêu cầu một tính năng đã gửi mà chưa có trả lời, theo opcode: hết chờ khi có gói kết quả, Refused 254 đúng opcode (lời là Notice ngay trước), quá hạn an toàn trong Spec của tính năng, hay mất kết nối; Notice không bao giờ làm hết chờ ([Lời từ chối của server](#lời-từ-chối-của-server)) |
| `AuthMessages` | Register, Login, CreateCharacter; RegisterResult/LoginResult, EnterResult, CharacterOptions, CreateResult, khối nhân vật (đầu CharacterInfo) |
| `NetClient` | một kết nối dùng chung: nối khi cần (lần đầu, sau khi rớt), `Pump()`, báo `Closed` trên luồng gọi Pump kèm `LastCause`; `CheckAlive()` gửi gói thử khi app quay lại |
| `CloseCause`, `ConnectionWatch`, `ReconnectPolicy`, `Reconnector`, `ReconnectSpec` | vì sao kết nối đóng, gói giữ kết nối / gói thử, khi nào và cách tự nối lại ([Kết nối lại](#kết-nối-lại)) |
| `NetRequests` | gửi rồi chờ gói trả lời theo mã; Error/Kicked/mất kết nối làm lần chờ thất bại kèm lý do; quá 10 s thì hết giờ |

`Games.Core.Auth.RemoteAuthService` (bước 1) dùng `NetClient`: Đăng ký/Đăng nhập gửi gói 2/3; `Characters` gửi
EnterGame (có nhân vật thì server vào game luôn, client đọc khối nhân vật ở đầu CharacterInfo); `CreateCharacter` gửi
gói 7 (chỉ số lựa chọn theo bảng của client, server có cùng số lựa chọn mỗi hàng), xong thì màn Tạo nhân vật gọi
`GameApp.EnterGame` như lúc đăng nhập.

`Games.Core.Map.RemoteWorld` (bước 2, dựng cùng `NetClient` nên nghe được Map/Mobs/Quests gửi ngay sau EnterGame):

| Gói | Client làm gì (chế độ Online) |
|---|---|
| Map 14 | `WorldScreen` dựng bản đồ và chỗ đứng theo server (vào game, qua cổng) |
| Move 9 | `WorldScreen.StepHero` báo chỗ chân (đơn vị client / 1,5), trạng thái (`MoveState`, đánh gửi là đứng), hướng; chỉ khi đổi, tối đa mỗi 100 ms |
| Position 15 | server từ chối Move: `MapView.Teleport` → `PlatformBody.Place` đưa nhân vật về, bỏ đà nhảy/rơi, thang |
| Mobs 16 | `MapEntityLayer.SetServerMobs`: quái theo mã spawn (giữ con cũ, thêm/bỏ), chưa hồi sinh thì ẩn, đang bị đánh thì tư thế đánh; hình theo tên trong `MapEntities.json`, không có thì hình tròn theo hệ |
| TalkNpc 8 → NpcSay 11 | bấm NPC gửi TalkNpc (`TalkOverride`), lời và các nút của server hiện trong hộp thoại của NPC đó |
| NpcChoose 23 → NpcSay 11, Notice 13, NpcClose 26 | bấm nút của hộp thoại: hộp thoại ẩn, gửi NpcChoose (`ChooseOverride`, mã dòng của nút), hiện "Vui lòng chờ..." (`UiWait`) như game gốc; NpcSay tắt hộp chờ và vẽ lại nút trong cùng hộp thoại, Notice và NpcClose chỉ tắt hộp chờ ([npc-menu.md](../game-server/docs/rules/npc-menu.md#client)) |
| Quests 10, QuestGoals 27, QuestDone 12, Notice 13 | nhiệm vụ đầu lên bảng nhiệm vụ HUD và cửa sổ Nhiệm vụ; QuestGoals (ngay sau Quests) gộp theo mã nhiệm vụ cho dấu hỏi trên NPC và "Ấn để tìm đường" ([quest-pathfind](../docs/app/quest-pathfind.md)); QuestDone, Notice hiện toast (đến lúc đang trong trận thì giữ lại tối đa 20 câu, hiện khi về bản đồ); nhiều NpcSay liền nhau của một NPC gộp vào một hộp thoại |
| UsePortal 10 | `WorldScreen.UseNearestPortal()`; chưa có nút trong game (checklist 07 mục 17b), tạm dùng menu **Games › Mạng › Qua cổng gần nhất** khi đang Play |

`Games.Core.Character.RemoteCharacter` (bước 3) giữ bản mới nhất của CharacterInfo, Bag (cộng các BagSlots), Equipment,
Durability, Effects. Ở chế độ Online `GameApp` đặt `WorldData.Source = RemoteWorldSource` (Offline: nguồn giả của
`Games.Dev`), nên các cửa sổ HUD không phải sửa:

| HUD | Online |
|---|---|
| Thanh HP/EXP, tiền, cửa sổ Bản thân (chỉ số, tiềm năng, điểm) | CharacterInfo 8. Tiềm năng của server theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực; client là Cường Lực, Nội Lực, Thân Pháp, Thể Lực (`RemoteWorldSource` đổi) |
| Thanh vàng (thanh thứ ba của Bản thân) | hai trường cuối của CharacterInfo 8, `u64 thanh vàng, u64 mức đầy` (giao thức 15) → `HudState.Character.GoldBar` / `GoldBarCap` ([Thanh vàng](#thanh-vàng)) |
| Túi đồ | Bag 9 / BagSlots 42 (đúng ô, ô trống là null), độ bền từ Durability 41. Mã 10001–10004 của server là mã 1–4 của game; đồ mẫu 1–4 của server không có trong bảng của game nên client tự dựng định nghĩa (bình dùng được, Kiếm gỗ/Áo vải mặc được) và hiện tên server gửi (`ItemCatalog.Remember`), hình lấy món gần nghĩa (`ItemSpec.SampleIcon`); độ bền tối đa lấy của server |
| Đồ mặc, hình trên người | Equipment 21: ô của client theo loại món trong catalog |
| Mặc / Cởi / Dùng / Vứt / Sửa / Xếp túi / Cộng điểm | gói 15 / 16 / 14 / 41 / 40 / 42 / 17; Dùng nhiều = UseMany 32, chỉ khi SmithFeatures 117 có bit 1 (`RemoteCharacter.CanUseMany`), món loại 23 có từ 2 cái, qua hộp chọn số (`OpenQuantityWindow.Use`); trả chuỗi rỗng, cửa sổ Bản thân vẽ lại khi gói server về (`WorldHud.ServerUpdated`), lỗi hiện qua Notice |
| Kỹ năng | Skills 24 vào tab Kỹ năng, "Nâng cấp" gửi LearnSkill 21 |
| Mở vật phẩm (đập trứng, mở rương) | `RemoteOpen` (bước 6, bảng dưới) |
| Hòm thư, Chợ trời | `RemoteMailMarket` (bước 6, bảng dưới) |
| Cửa hàng NPC, Pháp sư, Chế tạo, Lật hình | `RemoteShop`, `RemoteSmith`, `RemoteCraft`, `RemoteLuckyFlip` (bước 6, bảng dưới) |

`Games.Core.Battle.Net.RemoteBattleSession` (bước 4) đổi gói trận của server thành sự kiện của `IBattleSource`; ở chế độ Online
`GameApp` đặt `BattleData.Source = RemoteBattleSource` (Offline: `OfflineBattleSource`), nên `BattleFlow` và màn trận
không đổi cách chạy. Server là chuẩn: bàn, sát thương, nội lực, nộ, viên rơi, đồ rơi đều theo gói server; client chơi lại
viên rơi server gửi (`ListRefill`) trên cùng luật match-3, nên bàn client ra đúng CRC32 server gửi sau mỗi lượt.

| Gói | Client làm gì (chế độ Online) |
|---|---|
| Challenge 11 → BattleStart 17 | bấm quái: gửi Move ngay (bỏ nhịp 100 ms, server so chỗ đứng với điểm sinh của quái, cách tối đa 96 đơn vị) rồi Challenge(mã spawn); hộp VS chờ BattleStart. Server từ chối thì chỉ có Notice: hộp VS tắt, Notice hiện toast. BattleStart tự tới (tỷ thí NPC, spawn 0) cũng mở hộp VS |
| BattleMove 12, BattleSkill 22, UseItem 14 → BattleTurn 18, BattleCast 25, BattleItem 23 | đổi viên, kỹ năng, uống bình (ô túi bên server; bình máu mã 0, 1, bình nội lực 10001, 2). Server gửi lượt mình và mọi lượt quái liền một lúc; lượt quái được giữ và đưa ra từng lượt khi `BattleFlow` xin (`RequestMobMove`), để hoạt cảnh đi đúng thứ tự. Server từ chối (Notice rồi Refused của đúng gói đang chờ, [Lời từ chối của server](#lời-từ-chối-của-server); server cũ chỉ có Notice: tính là từ chối nếu sau khoảng 1,8 s (`RemoteBattleSpec.RejectWaitTicks` 45 tick) kết quả chưa về) thì `BattleFlow.Reject()`: đổi viên trả về chỗ cũ, tự đánh không thử lại kỹ năng/bình trong lượt đó |
| BattleSkip 19 | hết giờ lượt: lượt sang bên kia. Mọi gói trận mang `seq`; nước, kỹ năng, bình gửi lại `seq` mới nhất (`RemoteBattleSession.Seq`). BattleSkip tới khi nước của mình đang chờ: server sẽ bỏ nước đó, client trả nước lại ngay ([số thứ tự gói trận](../docs/app/battle-screen.md#số-thứ-tự-gói-trận)) |
| Flee 13 → BattleEnd 20 | Đầu hàng gửi Flee, bỏ các lượt còn lại |
| BattleEnd 20, CharacterInfo 8 | kết quả trận giữ lại tới BattleEnd để có EXP, điểm thanh vàng, đồ rơi; hộp Thưởng lấy cấp/EXP/thanh vàng mới từ CharacterInfo server gửi sau trận ([Thanh vàng](#thanh-vàng)). Về bản đồ không rắc đồ rơi giả (đồ trên đất của server, bước 5) |

Server chưa có: chat trong trận, điểm phạt khi thua (server không gửi EXP bị trừ), đồng hồ lượt theo giờ server (client
đếm 30 s từ lúc nhận gói nên chậm hơn server một chút).

`Games.Core.Players.RemotePlayers` (bước 5) giữ người chơi khác trong khu, khu đang đứng, danh sách khu và đồ trên đất;
gói Map xoá người và đồ của chỗ cũ, gói Players là cả danh sách mới (vào bản đồ, qua cổng, đổi khu):

| Phần | Online |
|---|---|
| Người chơi khác trên bản đồ | `RemoteWorldSource.Players` trả `RemotePlayerFeed`: so danh sách mỗi khung hình ra vào/đi/ra cho `MapPlayerLayer` (Players 50, PlayerEnter 51, PlayerLeave 52, PlayerMove 53, PlayerUpdate 54, PlayerLook 57). Server gửi chỗ chân, đổi sang góc trái/đỉnh của `MapPlayer`; người đang trong trận bị ẩn (như game gốc); hình theo ngoại hình, đồ và thú đang mặc, đổi đồ thì dựng lại hình tại chỗ ([Đồ người khác](../docs/app/map-players.md#đồ-người-khác)) |
| Chat | `WorldHud.ChatHandler`: Lân cận → kênh 0, Thế giới → kênh 1 (Chat 50); tin hiện khi server gửi lại (Chat 55), kênh 2 của server vào tab Hệ thống; tin tới lúc không ở bản đồ thì giữ lại tối đa 50 tin. Sứ quân: "Chưa nối máy chủ"; Riêng: xem `RemoteFriends` dưới |
| Khu vực | mở cửa sổ thì gửi ZoneList 180, Zones 180 điền dân số và độ đông (2 là chữ đỏ); bấm khu thì `WorldHud.ZoneHandler` gửi ZoneSwitch 181, khu đổi khi server trả Zone 181 (cũng tới ngay sau Map) |
| Đồ trên đất | GroundList 100 / GroundAdd 101 / GroundRemove 102 vào `RemotePlayers.Ground`, `PickUp(id)` gửi PickUp 100; chưa vẽ lên bản đồ |

`Games.Core.Welfare.RemoteWelfare` (bước 6) gửi mã quà tặng (GiftCode 123) và nhận kết quả (GiftCodeResult 123). Tab Giftcode
chạy theo `GiftCodeBox` (luật của `com.g.g.sqn` game gốc, [hud-windows.md](../docs/app/hud-windows.md#giftcode-nhập-mã)):
ô trống báo lời đỏ, đang chờ hay 2 s sau kết quả thì nút mờ, lời server thay dòng "Phần thưởng…" (xanh khi được, đỏ khi
không), được thì xoá ô; quà vào hòm thư (hòm thư chưa nối).

`Games.Core.Mail.RemoteMail`, `RemoteMarket` (bước 6) giữ thư, nội dung thư đã mở, chấm Thư, Thư đã gửi, luật và trang của Chợ trời;
`RemoteMailMarket` (Runtime/App) biến việc của cửa sổ thành gói và đổ dữ liệu server vào `HudState` (`WorldScreen.ApplyMailMarket`
mỗi khung hình khi có gói mới, cửa sổ đang mở vẽ lại giữ tab, thư đang chọn, chỗ cuộn; đang có hộp hỏi, bảng chi tiết hay đang gõ thì
chờ). Offline: `OfflineMailMarket` chạy trên dữ liệu giả của `Games.Dev` (nhận quà, rao bán vẫn qua `IWorldDataSource`).

| Cửa sổ | Online |
|---|---|
| Hòm thư, Danh sách thư | mở: MailList 80; chọn thư: MailOpen 81, chưa có MailContent thì "Đang tải nội dung…"; Nhận 82, Nhận hết 83; Xóa 84 (hỏi "Bạn có muốn xóa thư này không?"; thư còn quà thì báo luôn lời của server, không gửi); **Xóa hết 85 = MailDeleteSpent**, chỉ xoá thư không còn gì để nhận (khác `c2s/1221` của game gốc). MailNew: toast "Bạn có thư mới: <tiêu đề>"; MailUnread: chấm đỏ nút Thư |
| Thư đã gửi | mở tab: MailSentList 87; "chưa nhận" / dấu ĐÃ NHẬN |
| Gửi thư | người nhận, chủ đề, nội dung, 6 ô đính kèm chọn từ túi bên phải (món xếp chồng hỏi số lượng; món khoá "Vật phẩm không thể gửi!"), phí 1.000 Xu; hỏi "Gửi thư cho X kèm N món, phí 1.000 Xu?" rồi MailSend 86. MailSendResult 0: toast, xoá các ô, xin lại Thư đã gửi; lỗi: Notice của server. Bố cục tab chưa đo game gốc (`HudMailSendSpec`) |
| Chợ trời, Mua | mở: MarketOpen 90 rồi MarketPage 91 của mục đang chọn; chip mục, mũi tên trang, Làm mới: MarketPage; chạm món: bảng chi tiết, Mua (hỏi "Mua X với giá N Xu?") → MarketBuy 93, MarketBought: toast "Mua vật phẩm thành công!" |
| Bán | hộp Rao bán → MarketSell 92 (phí, giờ, luật từ MarketInfo); MarketListed thì xin lại Đang bán |
| Đang bán | mở tab: MarketPage 255; chạm món: Gia hạn 95, Thu hồi 94 ("Thu hồi X về hành trang?"); nút "Rút về" = Thu hồi |

`Games.Core.Friends.RemoteFriends` (bước 6, [friends.md](../game-server/docs/rules/friends.md)) giữ danh sách bạn của gói
Friends 170 gần nhất và tin chat riêng Whisper 171 (tới lúc không ở bản đồ thì giữ lại tối đa 50 tin). HUD đi qua
`IFriendHandler` (`WorldHud.FriendHandler`; Online là `RemoteFriendHandler`, Offline null: sửa trên máy như trước):

| Phần | Online |
|---|---|
| Mở cửa sổ Bạn bè | gửi FriendList 170 (như `c2s/1196`); cửa sổ vẽ lại khi Friends 170 về. Bạn mẫu của nguồn giả không hiện (`RemoteWorldSource.Seed`) |
| Xóa (popup của dòng bạn) | hỏi lại rồi gửi FriendRemove 172; server trả Notice và Friends |
| Kết bạn | FriendAdd 171 (như `c2s/1197`); server trả Notice "Đã thêm X vào danh sách bạn bè." và Friends. Game gốc kết bạn từ menu ô mục tiêu, bản làm lại chưa có menu đó: tạm dùng **Games › Mạng › Kết bạn với người gần nhất** khi đang Play |
| Chat với X (popup của dòng bạn), chạm một tin ở tab Riêng | hộp "Chat với X" (ô chữ, OK, Đóng), OK gửi Whisper 173. Server gửi Whisper cho cả hai bên; tin vào tab Riêng của cửa sổ Trò chuyện (tên người gửi; tin của mình "mình → người nhận"), lỗi (không trực tuyến, chat quá nhanh) bằng Notice |

Các hệ thống khác của bước 6 (mỗi hệ một lớp `Games.Core.<NghiệpVụ>.Remote*`, một thuộc tính của `Services`, xoá khi đổi phiên
trong `GameApp`, gắn vào HUD trong `WorldScreen`; Offline chạy bản giả trong `Games.Dev`):

| Hệ | Online | Offline |
|---|---|---|
| Cửa hàng NPC | bấm dòng cửa hàng của NPC (Lái Buôn, Bà Tư Hạnh…; server trả "chưa mở" cho NpcChoose nên `MapEntityLayer.PickOverride` chặn lại) → OpenShop 18; Shop 22 mở `ShopWindow` (theo `com.g.e.sqhr`); Mua: trang bị 1 cái, món chồng hỏi số lượng, gửi Buy 19, hộp chờ 10 s tới Notice. Sell 20 chỉ có gói (game gốc không có cửa sổ bán cho NPC) | `MockShopSource` chép hàng từ world.toml |
| Mở vật phẩm | `RemoteOpen` hỏi OpenFees 141 một lần mỗi phiên; nút Mở của `ItemInfoWindow` hỏi phí như `com.mh.i.sqa` rồi gửi OpenItem 140; hộp chờ `UiTimedWait` ("Vui lòng chờ...", quá 10 s toast "Máy chủ chưa phản hồi") tắt khi có OpenResult / OpenBatch hay Refused của OpenItem / OpenChoose / OpenPick (server cũ: Notice + 0,75 s). Hộp chọn loại đồ (OpenChoosers 143 → `HudState.Items.Choosers`): nút Mở hiện `ChooseGearWindow` với các loại có trong hộp, chọn loại, hỏi lại rồi gửi OpenChoose 142. Hộp chọn món (OpenPickers 144 → `HudState.Items.Pickers`): nút Mở hiện `PickItemWindow` với icon, tên từng quà, chạm một món, hỏi lại rồi gửi OpenPick 143 | `MockWorld.Open`, `MockWorld.Pick` trên dữ liệu giả |
| Lật hình may mắn (Sự kiện) | `EventsWindow` theo `com.g.e.sqcp`: chọn một ô rồi Chọn (1 lượt) hay Lật x10 (10 lượt) gửi LuckyFlip 200, LuckyResult 200 lật ô và hiện quà; mỗi lượt tốn 1 Vé may mắn (cửa hàng Kim bán 5 Kim). Có đợt sự kiện thì nửa dưới khung chi tiết hiện thanh mốc lượt lật (LuckyMilestones 201, [Thưởng mốc lượt lật](#thưởng-mốc-lượt-lật)). Luật và bảng quà tạm: [lucky.md](../game-server/docs/rules/lucky.md) | `MockLuckyFlip` |
| Mốc tiêu Kim (Phúc lợi › Mốc tiêu, trước 24/12 tên Quà tri ân) | `RemoteSpend` giữ SpendInfo 270 mới nhất; tab chỉ hiện khi server có đợt, nút Nhận từng mốc và Nhận tất cả gửi SpendClaim 270 ([hud-windows.md](../docs/app/hud-windows.md#tab-mốc-tiêu)). Server chưa có tính năng này thì không có tab |
| Mốc nạp (Phúc lợi › Mốc nạp) | `RemoteSpend` loại `SpendKind.Topup`: cùng trang với Mốc tiêu, gói TopupInfo / TopupClaim 271, số tiền tính bằng đồng ([hud-windows.md](../docs/app/hud-windows.md#tab-mốc-nạp)). Server chưa có tính năng này thì không có tab |
| Sự kiện Noel | `RemoteSnow` giữ SnowInfo 290 mới nhất; có sự kiện thì `WorldScreen.Snow` đặt Cây Thông Noel lên bản đồ, chọn dòng của NPC mở `SnowWindow` (Chế tạo, Quà mốc, Người Tuyết); mỗi việc là một gói Snow 290 ([hud-windows.md](../docs/app/hud-windows.md#sự-kiện-noel), luật [snow.md](../game-server/docs/rules/snow.md)). Server chưa có tính năng này thì không có NPC | không có sự kiện; mock `hud-snow-*` dùng dữ liệu mẫu |
| Pháp sư | nút lá của menu NPC Pháp sư mở `SmithWindow` ở client (`WorldScreen.HookSmith`): Nâng cấp [Thường]/[Cẩn thận], Chuyển hoá, Tách đá (`com.g.e.sqjf`), Luyện đá (`com.g.e.sqad`); mỗi lần đặt / bỏ món gửi lại đủ ô (110–113, bắt đầu = 1), nhận SmithQuote 110, SmithResult 111, UpgradePreview 151 | `MockSmith` |
| Chế tạo (Pháp sư) | `RemoteCraft` hỏi CraftList 160 một lần mỗi phiên (khi nói chuyện với Pháp sư hay chọn Chế tạo); `WorldScreen.HookCraft` bắt nút lá: Nón/Áo/Vũ khí/Nhẫn/Giày/Dây chuyền hiện menu bậc "Bậc I (Lv 21)"… dựng từ các công thức cùng tên loại trong CraftList (mỗi loại có thêm "Bậc IV (Lv 151)", project đặt), Đổi Băng Tâm hiện menu "Đổi 1 bình / 5 bình / hết" (lời như `s2c/57` game gốc), bậc, Chế tạo cánh, Chế Băng Kiếm mở `CraftWindow` (`com.g.e.sqad` n = 2 / 3 ô): đặt cả chồng ở Hành trang, chữ công thức và cờ sẵn sàng do client tính (`CraftBench`), Kết hợp gửi Craft 161 và chờ CraftResult 161 hay Refused của Craft ([Lời từ chối của server](#lời-từ-chối-của-server); server cũ: Notice, tính là từ chối khi kết quả không về sau 0,75 s); nút đổi gửi Craft (16, 1 / 5 / 0) ngay | `MockCraft` chép công thức từ world.toml |
| Bảng xếp hạng | `RemoteRanking`: mở cửa sổ BXH gửi RankingOpen 130 (server trả RankingTabs 130 rồi RankingList 131 của tab 0; đang ở tab khác thì xin thêm tab đó), bấm tab gửi RankingTab 131. `WorldScreen` (`WorldRanking`) đổ bảng vào `HudState` bằng `HudRanking.Apply` rồi vẽ lại cửa sổ đang mở; tab chưa về hiện "Đang tải..." (bảng mẫu của nguồn giả không hiện), tab đã tải lần trước hiện ngay trong lúc chờ số mới. Hạng của mình 0 của server là "Bạn chưa có tên trong bảng". Danh sách tab là của server: RankingTabs khác hàng tab đang vẽ thì cửa sổ dựng lại hàng tab, nên tab server thêm (11 "Danh vọng") hiện ngay; tab Đấu Trường là mã 7–10. Luật: [ranking.md](../game-server/docs/rules/ranking.md) | `MockWorld.Ranking` (bảng mẫu) |
| Hương Lão: Đổi Kim, Điểm năng động | không có gói riêng, không có cửa sổ (như game gốc: menu con `s2c/57`): server dựng menu con cho NpcChoose của hai dòng này và làm việc khi chọn (Notice, CharacterInfo), client vẽ NpcSay như mọi menu NPC. Đổi Kim: "Con muốn đổi gì." với hai dòng đổi, chọn là đổi ngay. Điểm năng động: lời điểm tuần / hạn mức / suất, Đổi Xu, Cách tính điểm (lời với nút OK), Đóng. Luật: [activity.md](../game-server/docs/rules/activity.md) | `MockElder` qua `WorldScreen.AttachElder` (`HookElder`, chỉ Offline): đổi trên ví giả, điểm tĩnh `MockElder.Points` (0) |

Phía Unity: `NetConfig` (chế độ, URI), `NetSession` (bọc `NetClient`, ghi log; `Pump()` mỗi khung hình trong
`GameApp.Update` để handler chạy trên luồng chính), `Services.Create` (Online: `RemoteAuthService`), `GameApp.SwitchNet`.

Test (`Tests/EditMode/Net*Tests.cs`, chạy cả trong Unity lẫn `dotnet`):

```sh
export DOTNET_ROOT=/Volumes/D/dotnet
/Volumes/D/dotnet/dotnet test games/dotnet/NetTests/Games.Net.Tests.csproj                    # không cần server
GAME_SERVER_URI=tcp://127.0.0.1:7777 /Volumes/D/dotnet/dotnet test games/dotnet/NetTests/Games.Net.Tests.csproj
```

`NetConnectionTests` dựng một server giả trong test (bắt tay, Ping/Pong, gói cắt từng byte, Error, Kicked);
`NetVectorTests` so gói C# với vector byte server Rust sinh ra (`game-server/tests/vectors/protocol.txt`: giải mã đúng
giá trị mẫu, mã hoá lại đúng byte, mỗi vector phải có ca bên C#; server đổi gói mà quên client thì đỏ);
`NetLiveTests`, `NetAuthTests`, `NetWorldTests`, `NetCharacterTests` nối server thật khi có `GAME_SERVER_URI` (đăng ký, tạo nhân vật, vào
game, sai mật khẩu, lỗi luật; nhận Map/Mobs/Quests, Move bị kéo về, nói chuyện NPC, qua cổng; server cần
`GAME_REGISTERS_PER_IP=0`. CI: job Net build game-server của chính commit rồi nối vào). `NetCharacterTests` ghép túi
từ Bag/BagSlots và trên server thật: nhân vật mới tay trắng, mặc từ ô trống, xếp túi, cộng điểm khi hết điểm đều có trả lời. `MapServerTests`,
`HudServerTests` (chỉ Unity) dựng `MapView` và `HudState` từ dữ liệu kiểu server: quái theo gói Mobs, Position, lời NPC;
chỉ số, túi, đồ mặc, độ bền, và thao tác HUD thành gói. `NetMailMarketTests` (gói thư, chợ; trên server thật hai nhân vật nhận quà
quản trị, gửi thư kèm món cho nhau, Xóa hết không xoá thư còn quà, rao bán, mua, gia hạn, thu hồi) cần thêm trang quản trị để gửi vốn:
`GAME_ADMIN_URI=http://127.0.0.1:7780 GAME_ADMIN_USER=… GAME_ADMIN_PASSWORD=…`, không có thì bỏ qua. `HudMailMarketTests` (chỉ Unity):
thư, chợ của server vào `HudState`, việc của cửa sổ thành gói, Offline trên dữ liệu giả. `NetShopTests`, `NetOpenTests`,
`NetFriendsTests`, `NetLuckyTests`, `NetSmithTests` chạy trên server thật cùng cách (cổng quản trị đặt tiền, chỗ đứng, bỏ
đồ vào túi rồi mở cửa hàng, mua bán, đập trứng, kết bạn và chat riêng hai nhân vật, lật hình, nâng cấp, luyện đá).

### Lời từ chối của server

Một yêu cầu không được làm thì server gửi Notice mang lời từ chối. Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu của
sứ quân, báo toàn server), nên một Notice tới lúc đang chờ chưa chắc là lời từ chối. Trước giao thức 19 client đoán theo thời gian
(Notice + kết quả không về trong 0,75 s là từ chối): mạng chậm thì đoán sai, hộp bận của Pháp sư đóng, người chơi bấm Bắt đầu lần
nữa và trả đá, tiền hai lần. Từ giao thức 19 server gửi **Refused 254** (`u16 opcode c2s`) ngay sau Notice từ chối
([protocol.md](../game-server/docs/rules/protocol.md#từ-chối-một-yêu-cầu)); `Core/Net/PendingRequests` giữ các yêu cầu đang chờ của
một tính năng theo opcode, và một yêu cầu chỉ hết chờ khi:

| Việc | Ai báo | Lời |
|---|---|---|
| gói kết quả của nó về | tính năng gọi `Answered` | |
| Refused đúng opcode | `PendingRequests.Refused` | Notice ngay trước Refused (đã hiện qua `RemoteWorld`, cửa sổ không báo lại: `RefusalShown` true) |
| quá hạn an toàn, không có gì về | `PendingRequests.TimedOut` | "Máy chủ chưa phản hồi. Vui lòng thử lại!" (`common.error.timeout`), cửa sổ tự báo |
| mất kết nối, đăng xuất | `Reset()` của tính năng (`GameApp.ResetServices`) | không báo; cửa sổ Pháp sư, Chế tạo đang mở nhả hộp bận ở khung kế |

| Tính năng | Opcode chờ | Hạn an toàn |
|---|---|---|
| `RemoteSmith` | mọi gói Pháp sư 110–113, 116–119, 124 | `CraftSpec.AnswerWait` 10 s (như hạn chờ server của Ghép nhiều, Ghép nhanh) |
| `RemoteCraft` | Craft 161 (CraftList 160 bị Refused thì lần sau hỏi lại) | `CraftSpec.AnswerWait` |
| `RemoteOpen` | OpenItem 140, OpenChoose 142, OpenPick 143 | `CraftSpec.AnswerWait` (hộp chờ của nút Mở tự tắt sau 10 s như game gốc) |
| `RemoteBattleSession` | Challenge 11, BattleMove 12, BattleSkill 22, UseItem 14 trong trận | `RemoteBattleSpec.AnswerWaitTicks` 375 tick (khoảng 15 s) |

Refused của opcode không có yêu cầu nào đang chờ ở tính năng đó là của tính năng khác, bỏ qua. Hạn an toàn dài có chủ ý: thôi chờ
sớm lúc mạng đứng thì người chơi bấm lại và cả hai lần gửi cùng tới server khi mạng thông.

Server chưa lên giao thức 19 (`NetClient.ServerVersion` < `Opcodes.RefusedProtocol`, xem `GameConnection` ở bảng trên) không gửi
Refused: mỗi tính năng giữ cách đoán cũ trong lớp `NoticeGuess` của nó (trận: `RemoteBattleSession.OnNotice`), dùng
`CraftSpec.RejectWait` / `RemoteBattleSpec.RejectWaitTicks`. Từ giao thức 20 `Opcodes.MinServerProtocol` là 20 và đoạn chào lại của
`GameConnection` đã bỏ, nên các lớp `NoticeGuess` và hai hằng số đó không còn chạy trên server thật (test còn gọi bằng số giao thức
giả `RefusedProtocol − 1`); việc còn lại: xoá chúng cùng các test đó. Test: `Net/PendingRequestsTests`, `Smith/RemoteSmithTests`,
`CraftTests`, `NetOpenTests`, `NetBattleTests`.

Tính năng mới có nút bận chờ server: dùng `PendingRequests`, không nghe Notice; server phải từ chối gói đó bằng `refuse_with` hay
qua `act()`.

### Ghi nhớ đăng nhập

Luật và gói ở server: [game-server/docs/rules/remember.md](../game-server/docs/rules/remember.md) (giao thức 19). Trước đây bản này giữ
mật khẩu thật: trong bộ nhớ của phiên để tự nối lại, và trong PlayerPrefs (mã hoá bằng khoá suy ra từ mã máy và một chuỗi nằm trong mã
nguồn công khai) khi bật "Ghi nhớ đăng nhập"; mỗi lần nối lại gửi lại mật khẩu. Từ giao thức 19 máy chỉ giữ **mã ghi nhớ**: 64 chữ số
hex server cấp riêng cho máy, thu hồi được, hết hạn sau 30 ngày không dùng.

- **Lấy mã**: `RemoteAuthService.Login` (mật khẩu) được thì gửi ngay RememberDevice kèm mã máy đã băm (`DeviceMachine.HashId`, như
  DeviceReport), nhận LoginToken; có mã là **bỏ mật khẩu khỏi bộ nhớ**. Mã là của phiên (`Relogin` khi tự nối lại) và được đưa cho nơi
  giữ mã `ILoginTokenStore`. Server không cấp (trả rỗng: lỗi database, mật khẩu vừa đổi ở nơi khác) thì mật khẩu ở lại **trong bộ nhớ
  của phiên** để tự nối lại như với server cũ (lần nối lại xin mã lần nữa, được thì bỏ mật khẩu), nhưng **không ghi ra máy**: lần đăng
  nhập đã chạy trên giao thức 19 trở lên (`RemoteAuthService.TokenServer`) thì `RememberedLogin.Keep` không bao giờ ghi `lastPassword`,
  có mã hay không (mật khẩu bản trước còn lưu cũng bị xoá); khoá đó chỉ được ghi với server giao thức 18.
- **Nơi giữ mã** (`PrefsLoginTokens` trong `Runtime/App/AppPrefs.cs`): chỉ ghi khi "Ghi nhớ đăng nhập" đang bật, vào khoá PlayerPrefs
  mới `loginToken` (mã hoá bằng `RememberVault` như trước, coi là lớp chắn thêm), cho một tài khoản (`lastUser`). Lần ghi mã đầu tiên
  xoá khoá mật khẩu cũ `lastPassword`. Không bật thì không ghi gì: mã chỉ sống trong phiên, đăng xuất là báo server xoá (ForgetDevice
  gửi ngay trước khi đóng; `GameConnection` khi client tự đóng mà còn gói chưa ghi xong (`Unsent`) thì chờ luồng ghi gửi nốt, tối đa
  `CloseFlushTimeout` = 0,5 s; không còn gói nào thì đóng ngay). Mất mạng lúc đó thì gói không tới: mã không ai giữ nữa tự hết hạn sau
  30 ngày. Máy chỉ có một chỗ giữ mã: `Save` trả về mã mà lần ghi này làm máy thôi giữ (mã trước của tài khoản, hay mã của tài khoản
  khác đang được ghi nhớ, cả khi không bật và chỗ đó chỉ bị xoá), `RemoteAuthService` gửi ForgetDevice cho mã đó.
- **Màn Đăng nhập** (`Core/Auth/RememberedLogin.cs`, `LoginScreen`): máy có mã của tài khoản đã ghi nhớ thì ô Mật khẩu để trống, chữ
  gợi ý là dấu che `LoginScreenSpec.RememberedMask` (không phải ký tự của mật khẩu); bấm Đăng nhập gửi LoginToken
  (`RemoteAuthService.LoginRemembered`). Người chơi sửa ô tên hay ô mật khẩu là quay về đăng nhập bằng mật khẩu gõ trong ô. Server bật
  mã xác nhận khi đăng nhập thì đăng nhập bằng mã ghi nhớ cũng phải nhập mã (LoginToken kèm mã và đáp án, như Login), chỉ lần tự nối
  lại kèm vé là không. Server chỉ
  nhắc xác minh Gmail (EmailVerify rồi LoginResult được) thì hộp nhắc hiện như khi đăng nhập bằng mật khẩu. Đăng nhập được là ô Mật khẩu
  bị xoá (màn này được giữ lại khi vào game); tài khoản, mật khẩu `RemoteAuthService` giữ riêng cho hộp xác minh Gmail chỉ tồn tại
  trong lúc một lần đăng nhập đang bị giữ lại vì phải xác minh (`EndVerify` khi hộp đóng; hộp chỉ nhắc mà rớt mạng thì đăng nhập lại
  như tự nối lại).
- **Bản cũ nâng lên**: máy còn `lastPassword` mà chưa có mã thì màn Đăng nhập điền mật khẩu đó như trước; lần đăng nhập ấy nhận mã và
  xoá mật khẩu đã lưu.
- **Server từ chối mã** (đổi mật khẩu ở máy khác hay trên web, quản trị viên đặt lại, khoá tài khoản, quá 30 ngày, quá 5 máy): server
  gửi LoginToken rỗng trước LoginResult lỗi; mã bị xoá khỏi máy, kết quả có `AuthResult.PasswordNeeded` và câu `login.device.expired`,
  ô Mật khẩu trở lại bình thường chờ gõ. Lúc tự nối lại thì về màn Đăng nhập với hộp "Mất kết nối, cần đăng nhập lại. …". Lỗi khác
  (tài khoản khoá mà mã còn, lỗi máy chủ, chưa xác minh Gmail) thì giữ mã.
- **Bỏ ghi nhớ**: đăng nhập được khi không tick "Ghi nhớ đăng nhập" thì máy thôi giữ mã (`StopRemembering`; phiên còn dùng nó để tự nối
  lại, hết phiên thì báo server xoá). Đăng nhập **tài khoản khác** với tài khoản đang ghi nhớ (`RememberedLogin.Forgets`): mã của tài
  khoản cũ bị bỏ ở máy và ở server, do `Save` trả về lúc mã mới ghi đè hay xoá nó, hay do `StopRemembering` khi server không cấp mã
  mới. Nút "Xóa dữ liệu" ở màn Đăng nhập (cả bản có ảnh lẫn bản không ảnh) gửi ForgetDevice rồi xoá trên máy
  (`RemoteAuthService.ForgetDevice`; `AppPrefs.Forget`, bản không ảnh xoá cả PlayerPrefs) và đưa màn về trạng thái chưa ghi nhớ: hai ô
  trống, không còn dấu che. Đăng xuất khi đang ghi nhớ thì giữ mã, như trước đây giữ mật khẩu.
- **Đổi mật khẩu trong game**: server xoá mọi mã của tài khoản; `RemoteAuthService.PasswordChanged` bỏ mã cũ và xin mã mới ngay trên kết
  nối đang chơi; mật khẩu mới chỉ nằm trong bộ nhớ tới khi mã mới về, không ghi ra máy (mật khẩu bản trước còn lưu thì bị xoá).
- **Server cũ hơn bản game**: từ giao thức 20 (gói cũ đổi byte) bản game chỉ chào bằng `Opcodes.ProtocolVersion`; server chưa lên số
  đó trả Error mang câu `accounts.unsupported_protocol` ("Phiên bản giao thức không hỗ trợ (server dùng N)") rồi đóng, client báo
  nguyên câu đó và không chào lại bằng số cũ. Vì thế mọi kết nối bắt tay được đều từ `Opcodes.LoginTokenProtocol` = 19 trở lên và
  nhánh `RemoteAuthService.OlderServer` (kết nối dưới 19: không gửi gói ghi nhớ máy, giữ mật khẩu trong bộ nhớ của phiên, màn Đăng
  nhập hỏi mật khẩu thay cho mã) không còn xảy ra với server thật; mã còn trong code, việc còn lại là xoá.
- Mật khẩu và mã không vào log, báo crash hay lời ngoại lệ (log lỗi đọc, ghi PlayerPrefs chỉ ghi tên khoá và loại lỗi).

Test: `NetLoginTokenTests.cs` (server giả: xin mã sau khi đăng nhập, nối lại chỉ gửi mã, từ chối thì xoá mã, server 19 không cấp mã, đổi tài khoản thì bỏ mã cũ ở server, lời nhắc xác minh Gmail, đổi mật khẩu, bỏ ghi nhớ; một ca
trên server thật), `NetConnectionTests.cs` (Error thay cho Welcome là lời từ chối, chỉ chào một lần), `NetLoginTokenVectorTests.cs` (byte của gói),
`Auth/RememberedLoginTests.cs` (màn Đăng nhập điền gì, gửi gì, ghi gì), `Auth/PrefsLoginTokensTests.cs`
(PlayerPrefs, chỉ chạy trong Unity).

### Thanh vàng

Giao thức 15 (`Opcodes.ProtocolVersion`; server và client phải cùng số, nên deploy server và Game publish cùng lúc). Viên vàng
phá được trong trận đánh quái không còn trả Xu: thắng trận thì cộng điểm vào thanh vàng của nhân vật. Thanh đầy thì server tự
đổi lấy thưởng (trừ một mức đầy, phần dư giữ lại) và báo bằng một Notice thường; người chơi không bấm gì, trong game không có
cửa sổ lịch sử. Luật của server (điểm mỗi viên, mức đầy, thưởng lần đầu trong kỳ và các lần sau, lịch sử cho quản trị):
[game-server/docs/rules/gold-bar.md](../game-server/docs/rules/gold-bar.md).

| Gói | Trường mới (ở cuối gói) | Client |
|---|---|---|
| CharacterInfo 8 | `u64 thanh vàng, u64 mức đầy` sau `u64 hạn danh hiệu` (`CharacterInfo.GoldBar`, `GoldBarCap`; mức đầy > 0) | `RemoteWorldSource.Apply` đổ vào `HudState.Character.GoldBar` / `GoldBarCap`; cửa sổ Bản thân vẽ thanh thứ ba (`SelfWindow`, hình `hud_bar_gold`, biểu tượng hạt đậu) với chữ `điểm/mức đầy`. Gói tới lúc vào game và sau mỗi trận nên thanh tự cập nhật |
| BattleEnd 20 | `u64 điểm thanh vàng` sau danh sách đồ rơi (`BattleEndInfo.GoldBar`; 0 khi thua, bỏ chạy, đấu người, trận không thưởng). `u64 Xu` chỉ còn Xu riêng của quái (hầu hết là 0) | `BattleWireMapper.Reward`: dòng hạt đậu của hộp Thưởng (`BattleReward.Money`) là điểm thanh vàng; Xu riêng của quái không có dòng trong hộp |
| Notice 13 | câu báo đổi thưởng, server đã dịch | toast như mọi Notice; tới lúc màn trận còn hiện thì giữ lại và hiện khi về bản đồ (`RemoteWorld.TakeBacklog`) |

- **Điểm lớn hơn mức đầy.** Server chưa đổi được (ví tiền đã chạm trần) thì giữ nguyên điểm: phần đầy của thanh kẹp ở đầy,
  chữ vẫn là số thật (`10050/10000`). `HudState` chưa có dữ liệu server (Offline, mock) giữ mức đầy mặc định 10000 để thanh vẫn vẽ.
- **Hộp Thưởng.** Thanh thứ ba chạy từ thanh vàng trước trận (CharacterInfo lúc thách đấu) thêm điểm của BattleEnd, như thanh
  thứ ba của game gốc. CharacterInfo tới sau BattleEnd cho số thật sau trận (`BattleWireMapper.Settle` → `BattleReward.PointsEnd`):
  thanh chỉ quấn đúng số lần server đã đổi (trước + điểm − sau, chia mức đầy), không đổi thì không quấn dù vượt mức đầy (thanh
  đầy), và tick cuối luôn dừng ở số của server (kể cả khi mức đầy vừa đổi). Phần đầy tính 64 bit, kẹp trong rãnh. Chưa có
  CharacterInfo sau trận lúc hộp mở (hay Offline, gói của game gốc) thì `PointsEnd` rỗng: quấn theo phép chia dư của game gốc
  ([battle-ui](../docs/app/battle-ui.md#đếm-dần-commhsqeh)).
- Test: `Character/CharacterMessagesTests`, `Battle/BattleMessagesTests`, `Battle/BattleWireMapperTests`, `BattleResultTests`
  (`dotnet test`), vector `NetVectorTests`, `NetBattleVectorTests`, `NetBattleTests`, và `HudServerTests` (Unity).

### Thưởng mốc lượt lật

Giao thức 16 (deploy server và Game publish cùng lúc). Trong một đợt sự kiện Lật hình, lật đủ số lượt của một mốc thì server
gửi quà mốc vào Hòm thư. Luật, đợt và bảng mốc do server giữ: [lucky.md](../game-server/docs/rules/lucky.md).

| Gói | Nội dung | Client |
|---|---|---|
| c2s LuckyMilestones 201 | rỗng | `RemoteLuckyFlip.RequestMilestones`, gửi mỗi lần mở cửa sổ Sự kiện (`WorldHud.LuckyOpened`) |
| s2c LuckyMilestones 201 | `u8 trạng thái (0 tắt, 1 sắp mở, 2 đang chạy, 3 đã hết), u64 bắt đầu, u64 kết thúc (ms, 0 khi tắt), u32 lượt đã lật trong đợt, u8 n, n × {u32 id, u32 số lượt cần, u8 đã gửi, u8 m, m × thẻ}`; thẻ như LuckyResult (`u32 món, str tên, u32 số lượng, u8 khoá`). Server gửi khi được hỏi, sau mỗi LuckyResult thành công và lúc vào game nếu có đợt | `LuckyMessages.Milestones` → `RemoteLuckyFlip.Event` + `MilestonesChanged`; `WorldScreen.Lucky` đổi id món sang client (`Event`) rồi `LuckyBoard.SetEvent`. Gói về trước khi HUD gắn thì giữ ở `Event` và áp lúc gắn |
| LuckyResult 200 | chữ có thể thêm dòng `Đạt mốc N lượt: quà đã gửi vào Hòm thư`; MailUnread(true) theo sau khi có thư | dòng chữ kết quả đã xuống dòng và tự cao lên |

- **Giao diện** (`EventsWindow.Milestones`, số trong `HudEventsSpec`): khi có đợt (trạng thái khác tắt và có mốc), nửa dưới
  khung chi tiết bên phải có từ trên xuống: các rương đứng trên thanh đúng điểm mốc (rương i ở (i+1)/n, rộng tới 32 đơn vị khi
  ít mốc, nhỏ lại khi mốc dày; đã đạt: rương mở, không dấu tích; chưa đạt: rương đóng xám; đang chọn: lớn hơn và có viền
  vàng ôm theo hình rương), một thanh tiến độ mảnh gần hết bề ngang khung (rãnh bạc sáng, phần đầy vàng cam của thanh
  Điểm danh, nội suy từng đoạn giữa các rương, mỗi mốc một vạch), số lượt trong pill dưới thanh (mốc dày thì chỉ hiện các pill
  không chồng nhau, ưu tiên rương đang chọn, mốc kế, mốc cuối), dưới cùng một dòng "Đã lật 23/50 lượt · Kết thúc: HH:mm dd/MM"
  (`lucky.event.progress`; số lượt màu cam; không vừa thì xuống 2 dòng `lucky.event.progress_wrap`, rồi chữ nhỏ dần; giờ Việt
  Nam, hay "Chưa bắt đầu, mở lúc …", "Đợt sự kiện đã kết thúc"). Phần chữ mô tả phía trên thu ngắn lại cho vừa. Khi ô đang
  chọn chưa có món (mới mở cửa sổ), khung chi tiết hiện quà của mốc kế chưa đạt (đạt hết thì mốc cuối); bấm một rương thì hiện
  quà của rương đó: "Quà mốc N lượt" (số màu cam; hay "…: đã gửi vào Hòm thư"), các ô quà (5 ô một hàng, hai hàng thì ô nhỏ
  lại; chạm ô mở bảng chi tiết món `Host.ItemInfo`) và ngay dưới là tên các món "tên x số lượng" (chữ nhỏ dần, không vừa thì
  bớt món cuối và thêm "…"); cả khối quà nằm giữa khoảng từ mép trên khung tới cụm rương. Bấm lại rương hay chọn một ô thẻ có
  món thì về mô tả quà thẻ. Không có đợt thì cửa sổ như trước.
- **Offline**: `MockLuckyFlip` tạo một đợt đang chạy (từ hôm qua tới 6 ngày sau, mốc 20 / 50 / 100) khi mở cửa sổ, mỗi lượt lật
  cộng vào đợt và thêm dòng "Đạt mốc…" khi chạm mốc.
- Test: `NetLuckyTests` (bàn giữ đợt và rương chọn, thanh nội suy từng đoạn, giờ UTC+7, Remote giữ gói mới nhất), vector
  `NetVectorTests` (`c2s LuckyMilestones`, `s2c LuckyMilestones`, `s2c LuckyMilestones(off)`, `s2c LuckyResult(milestone)`),
  `LuckyWindowTests` (Unity: mock đếm lượt vào mốc, rương vừa nửa dưới khung, các phần không chồng nhau). Mock:
  `hud-events-milestones`, `hud-events-milestones-next`, `hud-events-milestones-many`, `hud-events-milestones-gift` (chạm ô
  quà đầu, bảng chi tiết món mở), `hud-events-milestones-x10`.

### Kiểm tra thiết bị

Không đổi giao thức (vẫn 16). Server gửi S2C 260 DeviceCheck lúc vào game (`u8 bật, u16 giây kiểm lại`); bật thì client quét
máy trên luồng nền (root, jailbreak, giả lập, Frida, hook, debugger, thư viện lạ, công cụ gian lận) và gửi C2S 260 DeviceReport.
Chỉ báo cho admin, không khoá ai; lời nhắc chung cho người chơi là Notice của server. Luật, bố cục, từng nền tảng làm được gì:
[device.md](../game-server/docs/rules/device.md).

- **Code**: `Core/Device/` (cờ `DeviceFlag`, `DeviceReport`/`DeviceScan`, gói `DeviceMessages`, dấu vết `DeviceSignatures`, chốt
  chặn crash `DeviceCrashPolicy`, phiên `RemoteDevice`), phần quét `Runtime/App/DeviceProbe.cs` (`DeviceChecks.Create` dựng ở
  `Services.Create`, `GameApp.Update` gọi `Tick` sau `Network.Pump`, `ResetServices` gọi `Reset`), plugin
  `Assets/Plugins/Android/GamesDevice.cpp` (IL2CPP biên dịch, `[DllImport("__Internal")]`) và `Assets/Plugins/iOS/GamesDevice.mm`.
- **Không kiểm** ở Editor, bản Development và bản Dev (`CLLT_MOCK`).
- **Chốt chặn crash**: PlayerPrefs `dev_chk_running` = 1 trong lúc phần native chạy; mở game mà còn 1 thì phiên đó bỏ native, chỉ
  đọc file bằng C#, báo cờ `check_crashed`; chết 2 lần ở cùng bản app thì thôi native tới bản sau.
- **Công tắc từ xa**: `[alerts] device_checks` của server (admin: Ngưỡng cảnh báo → Kiểm tra thiết bị), không cần bản mới.
- Test: `Tests/EditMode/Device/` (gom cờ, làm sạch bằng chứng, dấu vết, phiên, công tắc, chốt chặn crash), vector `NetVectorTests`
  (`s2c DeviceCheck`, `s2c DeviceCheck(off)`, `c2s DeviceReport`).

### Đổi tên, Ngoại hình

Không đổi giao thức (opcode mới, server cũ không biết thì ngắt kết nối khi nhận C2S 340: deploy server trước Game publish). Hai mục
trong Menu › Nhân vật, ngay sau Nhiệm vụ, như game gốc 1.2.1 (`com.g.f.sqbi`: Đổi tên `com.g.r.sqm`, Ngoại hình `com.g.r.sqa`).
Nhóm có 6 mục nên xuống hàng thứ hai (lưới 4 cột `com.g.t.sqcc`); khung dọc cao thêm một hàng. Luôn có mặt: client chỉ biết tính
năng bật hay tắt sau khi hỏi. Tiền trả do quản trị chọn (Xu hay Kim); không có lựa chọn Thẻ của game gốc.

| Gói | Nội dung | Client |
|---|---|---|
| c2s Profile 340 | `u8 việc`: 0 hỏi giá; 1 đổi tên `str tên mới`; 2 đổi ngoại hình `u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc` | `RemoteProfile.Ask` (mỗi lần mở một trong hai cửa sổ), `Rename`, `Look` |
| s2c ProfileInfo 340 | `u8 đổi tên bật, u8 loại tiền, u32 giá, u8 ngoại hình bật, u8 loại tiền, u32 giá`; loại tiền như gói Shop (0 Xu, 2 Kim) | `ProfileMessages.Info` → `RemoteProfile.Info` + `InfoChanged` → cửa sổ đang mở vẽ lại |
| s2c ProfileDone 341 | `u8 việc (1, 2), str tên, u8×6 ngoại hình` (thứ tự khối nhân vật) | `WorldScreen.Profile` sửa cả CharacterInfo đang giữ, `WorldHud.ProfileChanged` sửa nhân vật, đóng cửa sổ, vẽ lại HUD và hình trên bản đồ |

- **Dòng tiền** (`ProfileMoneyLine`, `HudProfileSpec.Money`; gốc `com.g.r.sqj.draw` 0x3675528): nhãn "Giá:" / "Đang có:" bên trái
  (regular16, DARK_GRAY), số căn phải (giá màu `sqb.s` ff7f00; thiếu tiền thì số đang có đỏ), icon loại tiền ở mép phải, số cách icon 4.
  Icon theo loại tiền quản trị chọn: `m-xu`, `m-kim` (gốc chỉ có `m-gold` vì chỉ trả Lượng hay Thẻ). Tấm nền quanh hai
  dòng là project đặt. Nút chính màu vàng, nút phụ xám (`btn-yellow-bd-16`, `btn-gray-bd-16`).
- **Đổi tên** (`RenameWindow`, số trong `HudProfileSpec.Rename`): tên hiện tại (chelthm14 DARK_GRAY), ô tên mới (chỉ chữ không dấu
  và số, tối đa 15), luật "Tên dài 5 - 15 ký tự, chỉ gồm chữ không dấu (a-z, A-Z) và số." (regular14, `sqb.a` 666666, câu của gốc bỏ
  phần Thẻ), hai dòng tiền, Đổi tên / Hủy. Bấm Đổi tên: kiểm trên máy (`ProfileRules.CheckName`: 5–15, chữ và số, khác tên đang
  dùng; `CheckPay`: đang bật, đủ tiền) rồi hỏi xác nhận một lần.
- **Ngoại hình** (`LookWindow`, `HudProfileSpec.Look`): bốn hàng như gốc, danh sách của màn tạo nhân vật (`LookDraft`; giới tính, hệ
  giữ nguyên). Kiểu tóc và Khuôn mặt chọn bằng mũi tên `pointer_arrow`. **Màu tóc và Màu da là dãy ô màu tròn** (`com.g.r.squ`,
  `squ.draw` 0x369e9cc): ô 36 cách 8, số cột = (rộng + 8) / 44 (cột 260 khi ngang: 6 ô; 300 khi dọc: 7 ô), bấm ô là chọn, tên màu
  đang chọn hiện dưới nhãn. Mỗi ô vẽ theo nhánh không có ảnh của gốc: vành nâu ⌀34 (0,17; 0,06; 0), lòng ⌀28, ô đang chọn thêm
  vành vàng ⌀42 (1; 0,85; 0,3). Màu lòng tính từ bảng màu của lựa chọn (`LookSwatch.Fill`, gốc `com.mh.ad.sqf.a` 0x22d9104): tóc
  lấy trung bình nửa tối hơn, da bỏ các màu sáng hơn 225 rồi lấy trung bình. Mặc định về ngoại hình đang có; Lưu chỉ bấm được khi
  đã đổi, hỏi xác nhận một lần.
- **Hình xem trước** (gốc `com.g.r.sqf.draw` 0x363897c): chính nhân vật đang chơi với áo, vũ khí, cánh đang mặc, đứng trên bệ đá
  `stone`, có bóng dưới chân; ẩn nón như gốc (`sqa.a` 0x365d564) và bỏ cải trang vì hai thứ này che tóc, mặt, da. Project đặt: hình
  phóng 1,3 lần so với gốc (`Look.PreviewZoom`), có tấm nền, khi ngang ô hình cao bằng cột hàng bên phải, phần tràn bị cắt ở mép ô.
- **Còn mở so với gốc**: ảnh `pe_swatch`, `pe_swatch_sel`, `pe_swatch_lock` (vành ô màu và dấu ở màu đang lưu) chỉ có trên máy
  thật, chưa lấy về nên dùng nhánh vẽ bằng đĩa tròn của chính code gốc; chưa đọc được gốc có vẽ cánh, cải trang trong hình hay
  không; câu "Giá đã đổi, hãy mở lại" của gốc chưa biết lúc nào hiện.
- **Chờ và từ chối**: chưa có giá thì câu "Đang tải..." và nút tắt; tắt thì "Tính năng đang tắt"; Offline "Chưa nối máy chủ". Gửi
  xong hiện hộp chờ (`UiTimedWait`); server từ chối bằng Notice (như `RemoteOpen`: Notice tới lúc chờ là lời từ chối khi ProfileDone
  không về trong `ProfileSpec.RejectWait` giây) và cửa sổ giữ nguyên để sửa.
- Test: `Profile/ProfileMessagesTests`, `Profile/LookDraftTests` (`dotnet test`), vector `NetProfileVectorTests`, `Profile/ProfileWindowsTests`
  (Unity). Mock: `hud-profile-menu`, `hud-profile-rename`, `-rename-xu`, `-rename-confirm`, `-rename-wait`, `-rename-off`, `hud-profile-look`.

## Build trên CI

Workflow `.github/workflows/game.yml` ("Game" trong tab Actions) chạy khi push lên `main` có đổi `games/Assets`,
`games/Packages`, `games/ProjectSettings`, `games/installer`; chạy tay được (Run workflow).

| Job | Làm gì |
|---|---|
| Net | `dotnet test games/dotnet/NetTests` (lớp mạng), gồm vector byte chung với server và đăng ký/đăng nhập/tạo nhân vật trên game server build từ chính commit (kho bộ nhớ) |
| Build | GameCI (`game-ci/unity-builder`, Unity 2022.3.62f3 trong Docker trên runner Linux) gọi `Games.EditorTools.CiBuild.Build` cho Android, Windows 64 bit, macOS, mỗi nền tảng hai bản: **production** (Online, server `GAME_SERVER_URI_PRODUCTION`, mặc định `tcp://server.thapnhisuquan.com:39217`) và **dev** (`CLLT_MOCK`: có dữ liệu giả, mặc định Offline, đổi sang server `GAME_SERVER_URI_DEV`, mặc định `tcp://server-dev.thapnhisuquan.com:39218`; tên "Thập Nhị Sứ Quân Dev", bundle id `.dev`). Phần build nằm ở `.github/workflows/game-build.yml`, `game.yml` gọi hai lần (`build-production`, `build-dev`): hai nhóm chạy song song, không chờ nhau. Cache `games/Library` theo nền tảng. Windows ra cả `.zip` và bộ cài `-Windows-Setup-<phiên bản>.exe` (mục [Bộ cài Windows](#bộ-cài-windows)) |
| iOS | **chỉ kiểm biên dịch, chưa ký** trên mỗi lần push. Job `ios-project`: GameCI build iOS trên Linux ra project Xcode (bản thường, server Production, `CFBundleVersion` = số lần chạy), artifact `ios-xcode` giữ 1 ngày. `GoogleService-Info.plist` lấy từ secret `GAME_FIREBASE_IOS_PLIST`. Job `ios`: trên runner macOS, chọn Xcode ổn định mới nhất (firebase-ios-sdk 13.2.0 cần Xcode 26.2 trở lên, thấp hơn thì job dừng), `xcodebuild build` cho `generic/platform=iOS` với `CODE_SIGNING_ALLOWED=NO` (Firebase Crashlytics iOS là Swift Package, Xcode tự tải); lỗi thì có artifact `ios-xcodebuild-log`. Không nằm trong `needs` của Release nên iOS lỗi không chặn các nền tảng khác. Bản phát lên TestFlight: workflow riêng, xem [TestFlight](#testflight) |
| macOS | runner Linux không ký được: đổi file chạy sang tên không dấu rồi ký ad-hoc (`codesign --sign -`) trên runner macOS, nén bằng `ditto` |
| Release | chỉ trên `main`. Job `release` chạy sau Net và nhóm production (**không chờ bản dev**): release `game-v<phiên bản>` ở repo tải game `songlonghatho/tnsq-release` (prerelease, không đánh dấu Latest; repo này không còn release từ 26/12/2026) gồm `ThapNhiSuQuan-<nền tảng>-<phiên bản>` (`.apk`, `.zip`, bộ cài Windows `.exe`); kèm dữ liệu tải sau của bản thường `content-<nền tảng>.tar` (để Game publish đăng, mục dưới); tạo xong thì **xoá mọi release và tag `game-v*` cũ**, chỉ giữ bản mới nhất. Bản dev không vào release này. Bản dev cho người thử không đi qua artifact: mỗi job build của flavor dev (`game-build.yml`) build xong thì đăng thẳng dữ liệu tải sau và bản cài tên cố định (`ThapNhiSuQuan-Dev-Android.apk`, `-Windows-Setup.exe`, `-Windows.zip`, `-macOS.zip`) vào release `game-dev` của repo công khai `songlonghatho/tnsq-release`, nơi nút tải của https://dev.thapnhisuquan.com trỏ tới; **không chờ Net hay bản production**. Lý do: repo này riêng tư trên gói Free, dung lượng artifact của Actions chỉ 500 MB mỗi tháng, còn release của repo công khai không tính (cần secret `GAME_PUBLIC_RELEASE_TOKEN`). Job `release` dùng cùng secret `GAME_PUBLIC_RELEASE_TOKEN` (`GITHUB_TOKEN` của repo này từng bị từ chối tạo release, HTTP 403) |
| Dữ liệu tải sau | push `main` **không đụng** chỗ người chơi đọc (`assets-<nền tảng>-<đời>` của repo công khai `songlonghatho/tnsq-release`): đổi danh mục ở đó là mọi người chơi cùng đời bị hỏi tải ngay (21/12 21:38 đã xảy ra). Các job build của flavor dev chỉ đăng dữ liệu của bản dev vào `assets-<nền tảng>-<đời>-dev` (bản dev đọc chỗ đó, `ContentSpec.DevRemoteUrl`). Dữ liệu của bản thường đi theo bản cài: Game publish đăng (mục [Dữ liệu tải sau](#dữ-liệu-tải-sau)). Secret `GAME_PUBLIC_RELEASE_TOKEN` |
| Đăng cho người chơi | **không tự chạy**: thử bản `game-v*` ở trên xong thì chạy tay workflow **Game publish** (`.github/workflows/game-publish.yml`; để trống phiên bản là bản `game-v*` mới nhất ở repo tải game). Nó tải đúng các file của bản đó (không build lại), **trước hết đăng dữ liệu tải sau** `content-<nền tảng>.tar` của bản đó vào `assets-<nền tảng>-<đời>` (gói chưa có, danh mục `.json`, `.hash`, rồi xoá gói không dùng; `.github/scripts/upload-content.sh`), rồi đăng các bản thường với tên cố định (`ThapNhiSuQuan-Android.apk`, `-Windows-Setup.exe`, `-Windows.zip`, `-macOS.zip`) thành release `v<phiên bản>` đánh dấu Latest ở repo tải game, rồi xoá mọi release `v*` cũ. Nút tải trên web trỏ vào `releases/latest/download/<file>` nên không phải sửa web khi ra bản mới. Kèm theo là file kiểm tra phiên bản (mục [Kiểm tra phiên bản](#kiểm-tra-phiên-bản)). Ô `assets_only`: chỉ đăng dữ liệu tải sau, chưa đăng bản cài (để thử bản `game-v*` thường khi nó đã sang đời mới; bản `game-v*` thường chưa đăng dữ liệu thì màn tải báo lỗi `M-H404`). Release `game-v*` build trước khi có `content-*.tar` thì không đăng được: build lại |

### TestFlight

Người chơi iOS không cài được file tự do như APK: bản iOS phát qua **TestFlight** (app TestFlight trên iPhone, link mời
công khai tối đa 10.000 người; nút iOS trên web trỏ vào link đó: `IOS_URL` trong `web/src/lib/game.ts`, đang để trống nên nút ghi "Sắp ra mắt" cho tới khi có
app mới của bundle id mới trên App Store Connect và link mời TestFlight của nó).

**Bundle id của game đổi thành `com.thapnhi.suquan.vn.org` trên mọi nền tảng (chủ game, 23/12/2026)**; bản Dev thêm đuôi `.dev`. App Cẩm nang Android (`android-games/`) dùng
chung mã này theo lựa chọn của chủ game: trên Android hai app không cài song song được. Trước đó Android, PC và iOS
dùng hai bundle id cũ (iOS tách riêng từ 10/12/2026). Id mới cần app Android và app iOS mới trong Firebase (hai file
cấu hình trong secret của CI), app mới trên App Store Connect và profile App Store mới; phần dưới đây tả lần đổi 10/12 (`CiBuild.IosBundleId`,
dòng `iPhone` của ProjectSettings). Apple không đổi bundle id của app đã có, nên bản TestFlight với id mới cần: app mới trên App
Store Connect, App ID + profile App Store mới (đặt `IOS_PROFILE_B64`), app iOS mới trong Firebase (đặt
`GAME_FIREBASE_IOS_PLIST`); người thử phải cài lại từ link mời mới. Chưa có các thứ đó thì chỉ chạy được bản IPA chưa ký
(bỏ chọn `testflight`), Crashlytics của bản đó không gửi được.

- Ra bản: Actions › **Game iOS TestFlight** (`.github/workflows/game-ios-testflight.yml`) › Run workflow, nhập phiên bản
  `x.y.z`. Số build là số lần chạy workflow đó (TestFlight bắt mỗi bản tải lên một số lớn hơn).
- Job `project` (Linux): GameCI build iOS bản thường (server Production), `CiBuild` ghi ký tay vào target app
  (`-iosTeamId`, `-iosProfileId` = UUID profile), dữ liệu tải sau iOS lên artifact `ios-content`.
- Job `assets` (Linux, sau `upload`): đăng dữ liệu đó vào `assets-iOS-<đời>` của repo tải game (`upload-content.sh`). Chỉ chạy
  khi chọn `testflight`, hay chọn ô `assets` (IPA chưa ký phát cho người chơi): đổi danh mục ở đó là người chơi iOS cùng đời
  bị hỏi tải ngay, nên bản chỉ build thử không đụng tới. Archive/upload lỗi thì không đăng.
- Job `upload` (macOS, image `xcode-27`: từ 04/2027 App Store Connect chỉ nhận bản build bằng iOS 27 SDK trở lên):
  chọn Xcode mới nhất, khai `ITSAppUsesNonExemptEncryption = false` (game chỉ mã hoá gói dữ liệu của mình), bỏ kênh alpha khỏi icon, archive, ký bằng chứng chỉ Apple Distribution trong keychain tạm, `-exportArchive`
  với `destination = upload` (xác thực bằng API key) để tải thẳng lên App Store Connect, kèm dSYM.
- **UIScene bắt buộc từ iOS 27 SDK** (13/12): bản build bằng iOS 27 SDK mà Info.plist không có `UIApplicationSceneManifest`
  thì iOS 27 giết app ngay lúc mở, trước khi Unity chạy (crash `_UIApplicationEvaluateRuntimeIssueForNoSceneLifecycleAdoption`,
  build 16–17). Unity 2022.3 không tự khai, nên `Assets/Games/Editor/IosSceneManifest.cs` ghi khoá đó trỏ tới
  `GamesSceneDelegate` trong `Assets/Plugins/iOS/GamesScene.mm`. File này hoãn khởi động Unity tới khi scene sáng lên
  (`GamesAppController`), rồi chuyển sự kiện scene (ra/vào nền, focus, mở link) sang `UnityAppController`. Nâng Unity lên bản tự
  hỗ trợ UIScene thì bỏ hai file này.
- IPA chưa ký: mỗi lần chạy có artifact **`ios-unsigned`** (giữ 1 ngày), `TNSQ-<phiên bản>-<build>-unsigned.ipa` lấy từ
  archive rồi gỡ chữ ký (app, framework, dylib) và bỏ profile, để tự ký lại bằng Sideloadly, ESign, zsign... Tải ở mục
  Artifacts cuối trang run hoặc `gh run download <run-id> -n ios-unsigned`. Bỏ chọn `testflight` khi Run workflow thì chỉ ra
  IPA này: archive không ký (`CODE_SIGNING_ALLOWED=NO`, không nạp chứng chỉ), không tải lên App Store Connect, plist Firebase
  khác bundle id chỉ cảnh báo; dữ liệu tải sau iOS chỉ đăng khi chọn thêm ô `assets`. Repo nguồn public nên tài
  khoản GitHub nào đăng nhập cũng tải được artifact. Ký bằng Apple ID miễn phí: chạy 7 ngày; công cụ ký đổi bundle id thì
  Crashlytics không gửi được (plist Firebase theo bundle id gốc).
- Secret: `APPLE_TEAM_ID`, `APPSTORE_KEY_ID`, `APPSTORE_ISSUER_ID`, `APPSTORE_KEY_P8` (App Store Connect API key,
  vai trò Admin); `IOS_DIST_P12_B64`, `IOS_DIST_P12_PASSWORD` (chứng chỉ Apple Distribution kèm khoá riêng),
  `IOS_PROFILE_B64` (profile App Store của bundle id); và `GAME_FIREBASE_IOS_PLIST`, `GAME_CONTENT_KEY`,
  `GAME_PUBLIC_RELEASE_TOKEN` như các bản khác. Chứng chỉ và profile tạo bằng API key (03/12/2026), **hết hạn 03/12/2027**:
  tạo lại (CSR mới, `POST /v1/certificates` loại `DISTRIBUTION`, `POST /v1/profiles` loại `IOS_APP_STORE`) rồi đặt lại ba
  secret `IOS_*`.
- Sau khi tải lên: App Store Connect › TestFlight. Lần đầu điền Beta App Description, Feedback Email, link chính sách
  `https://thapnhisuquan.com/chinh-sach-rieng-tu`, tài khoản demo cho Beta App Review; tạo nhóm người thử bên ngoài và
  bật Public Link. Bản đầu cho nhóm bên ngoài phải qua duyệt (khoảng một ngày).

`CiBuild` (`Assets/Games/Editor/CiBuild.cs`) chỉ đặt cho lần build trên CI, không đổi ProjectSettings trên máy:

- tên game `Thập Nhị Sứ Quân`, bundle id `com.thapnhi.suquan.vn.org` (Android, Standalone, iOS; ProjectSettings đặt đúng các id này nên build trên máy cùng id), phiên bản `1.0.<số lần chạy workflow − 182>` (job `version` của game.yml; trước 26/12/2026 là `0.1.<số lần chạy>`); bản dev thêm
  hậu tố ` Dev` / `.dev` và define `CLLT_MOCK`;
- `-flavor dev|production`, `-serverUri tcp://host:port` (qua `customParameters`): ghi `Resources/NetConfig.json`;
- Android: IL2CPP, ARM64 + ARMv7, API 24 (Android 7.0) trở lên vì Firebase, APK, versionCode = số lần chạy, ký bằng
  keystore riêng của game (không dùng chung khoá của app Tauri), kèm file symbols IL2CPP cho Crashlytics. Thiếu keystore
  thì ký bằng khoá debug và ghi cảnh báo;
- Windows, macOS: Mono, cửa sổ 1280×720 như **Games → Build macOS**. Bản macOS chưa notarize: lần đầu mở phải chuột phải ›
  Open;
- trước bản cài, build dữ liệu tải sau (`ContentBuild.Build`) ra `ServerData/<nền tảng>`, danh mục trỏ vào
  `ContentSpec.RemoteUrl` (bản thường) hay `ContentSpec.DevRemoteUrl` (bản dev, `…-dev`); `-contentUrl <url>` đổi chỗ để
  dữ liệu (thử trên máy, `http://` thì bản đó cho phép tải qua http thường).

### Bộ cài Windows

Bước "Đóng gói" của job Build gọi `games/installer/build-windows.sh <thư mục build> <file .exe> <phiên bản> <flavor>`:
NSIS (`makensis`, gói `nsis` của Ubuntu) chạy ngay trên runner Linux, không cần máy Windows. Script NSIS ở
`games/installer/windows.nsi`.

- Cài cho người dùng hiện tại, không hỏi quyền admin: mặc định `%LOCALAPPDATA%\Programs\ThapNhiSuQuan` (bản Dev:
  `ThapNhiSuQuan-Dev`, tên "Thập Nhị Sứ Quân Dev", cài được cạnh bản thường), chọn được thư mục khác.
- Lối tắt ở Start Menu và Desktop, trang cuối có ô "Mở Thập Nhị Sứ Quân"; mục gỡ cài đặt trong Settings › Apps
  (`HKCU\...\Uninstall\ThapNhiSuQuan`), giao diện tiếng Việt, icon lấy từ `ThapNhiSuQuan.exe` (`wrestool`, gói `icoutils`).
- Bản mới cài đè vào chỗ đã cài: xoá rồi chép lại đúng các file, thư mục cấp đầu của bản build (danh sách CI sinh từ thư
  mục build, không xoá cả thư mục cài). Dữ liệu người chơi (tài khoản đã lưu, dữ liệu tải sau) ở
  `AppData\LocalLow\Thap Nhi Su Quan\<tên game>`, cài lại hay gỡ đều giữ.
- Chưa ký số: SmartScreen báo "Windows protected your PC", bấm More info › Run anyway. Muốn hết cần chứng chỉ ký code
  (Azure Trusted Signing hay chứng chỉ OV/EV) rồi ký file bộ cài sau bước `makensis`.
- Thử trên máy (Docker, như CI): `docker run --rm -v <thư mục build>:/b -v $PWD/games/installer:/i ubuntu:24.04 bash -c
  'apt-get update -qq && apt-get install -y -qq nsis icoutils && bash /i/build-windows.sh /b /b/Setup.exe 0.1.0 production'`.

## Kiểm tra phiên bản

Như bước "Đang kiểm tra phiên bản..." của game gốc ([loading-screen.md](../docs/app/loading-screen.md#kiểm-tra-phiên-bản)):
lần đầu mở game, màn splash tải `version-<nền tảng>.json` của release Latest ở repo tải game, trước bước dữ liệu tải sau.

- **Chỉ bản production Android, Windows, macOS.** iOS không kiểm (cập nhật qua TestFlight, App Store; người dùng 04/12). Bản
  dev và Editor không kiểm.
- **File:** `https://github.com/songlonghatho/tnsq-release/releases/latest/download/version-<android|windows|macos>.json`,
  trường như game gốc: `schema` 1, `platform`, `minimumVersion`, `latestVersion`, `updateUrl`, `message` (trống thì dùng chữ
  của game). Link tải file không bị giới hạn 60 lần mỗi giờ như API của GitHub.
- **Ai viết:** workflow **Game publish** sinh ba file cho mỗi lần đăng: `latestVersion` là bản đang đăng, `updateUrl` là
  link `releases/latest/download/` của `.apk`, `-Windows-Setup.exe`, `-macOS.zip`. Ô **minimum_version** lúc Run workflow là bản
  thấp nhất còn chơi được; để trống thì giữ như lần đăng trước (lần đầu `0.0.0`). Không cho đặt cao hơn bản đang đăng.
- **So phiên bản** từng số (`0.1.100` > `0.1.99`) với `Application.version` (`1.0.<số lần chạy của game.yml − 182>`; 1.0.x lớn hơn mọi bản 0.1.x cũ).
- **Thấp hơn `minimumVersion`:** hộp "Đã có phiên bản mới, vui lòng cập nhật để tiếp tục chơi." với **Cập nhật** (mở
  `updateUrl` rồi thoát game) và **Thoát**, như game gốc; không vào được game.
- **Thấp hơn `latestVersion`** (project đặt 04/12; game gốc chỉ ghi log): hộp "Đã có phiên bản X. Bạn có muốn cập nhật ngay
  không?" với **Cập nhật** (mở link, vẫn vào game) và **Để sau** (không hỏi lại bản X).
- **Không tải được** (mất mạng, 404 khi release chưa có file, JSON hỏng, sai nền tảng): bỏ qua, vào game như thường. Mỗi lần chờ
  4 s, thử 2 lần (404 không thử lại).
- Bắt buộc cập nhật vì đổi gói: server vẫn từ chối client cũ giao thức ("Phiên bản game đã cũ…"), không phụ thuộc file này.
- Code: `Runtime/App/AppVersion.cs`, `Runtime/UI/Specs/VersionSpec.cs`, bước `Version` của `SplashScreen`; test
  `Tests/EditMode/AppVersionTests.cs`.

## Dữ liệu tải sau

Các bộ ảnh lớn (bản đồ, quái, nhân vật, hiệu ứng, HUD, vật phẩm: hơn 300 MB ảnh gốc) không nằm trong bản cài mà tải khi
mở game, bằng Addressables (`com.unity.addressables`).

- Mười bộ ảnh cùng các cảnh nền trận `BattleScene*` (`BattleSceneSpec`, chỉ nạp cảnh của bản đồ đang đứng) ở `Assets/Games/Content/` (`AttackArt`, `BattleArt`, `CharacterCreateArt`, `CharacterExtraArt`,
  `CharacterFxArt`, `CharacterSheets`, `HudArt`, `ItemArt`, `MapArt`, `MapEntityArt`), liệt kê trong `ContentSpec.Addresses`;
  địa chỉ Addressables là tên file, nhãn `game`. Ảnh màn khởi động, đăng nhập, đăng ký (`GameLogin`, `GameRegister`) và
  dữ liệu nhỏ (`ItemCatalog.txt`, `MapEntities.json`, `OfflineMap.bytes`, `CamNang.json`) vẫn ở `Resources`, trong bản
  cài. Thêm bộ ảnh mới vào `Content` thì thêm vào `ContentSpec.Addresses` (`ContentTests` kiểm tra).
- Code đọc qua `GameContent.Load<T>(địa chỉ)`. Trong Editor (Play, test, UiMock) đọc thẳng file trong project, không cần
  build dữ liệu.
- `ContentBuild` (`Assets/Games/Editor/ContentBuild.cs`, menu **Games → Dữ liệu tải sau**) đặt lại cấu hình từ code:
  nhóm `GameArt`, mỗi bộ ảnh một gói, nén **LZMA** (nhỏ nhất khi tải), danh mục từ xa `catalog_<đời>.json`, không để
  Addressables tự build lại lúc build bản cài (sẽ ghi đè gói đã mã hoá). `Assets/AddressableAssetsData/` là file nó sinh
  ra, không sửa tay.
- Ảnh trong gói nén cho GPU (`ProjectTools`, `CompressArt`): **ASTC 4×4** cho Android và iOS, **BC7** cho Windows/macOS
  (font để nguyên). Bản PC tải 164 MB thay vì 218 MB, ảnh chiếm RAM ít hơn khoảng 4 lần. iOS chỉ nén từ build 8 (06/12):
  trước đó ảnh để RGBA32, hơn 1,5 GB RAM lúc vào bản đồ, iPhone 4 GB bị iOS đóng app.
- Gói được mã hoá **AES-128-CTR** (`ContentCrypto`; nonce từ tên gói, không thêm byte, đọc nhảy chỗ được) ngay sau khi
  build, như game gốc mã hoá ảnh bằng AES với khoá trong lib: chỉ chặn công cụ đọc gói có sẵn, không chặn người dịch
  ngược app. Khoá: secret `GAME_CONTENT_KEY` (32 ký tự hex), CI sinh `Runtime/App/ContentKey.Build.cs` (không commit)
  trước khi build; không có secret thì dùng khoá dev trong code (ai đọc repo cũng thấy).
- Sang đời mới mà cùng khoá: trước khi tính phần phải tải, `ContentCache.Adopt` chuyển (đổi tên, không được thì chép) các
  gói còn thiếu mà kho đời cũ (`<đời cũ>-<mã khoá>`) có đúng tên sang kho đời mới, rồi `Prune` mới xoá kho cũ. Tên gói có mã
  băm nội dung, mã hoá theo tên + khoá, nên cùng tên là cùng file: tăng đời chỉ bắt tải các gói đã đổi.
- App tự tải gói vào kho riêng (`ContentCache`, `persistentDataPath/content/<đời>-<mã khoá>`) chứ không qua cache của
  Addressables: mỗi gói tải về, giải mã, chuyển sang **LZ4** kèm kiểm CRC (`AssetBundle.RecompressAssetBundleAsync`), mã
  hoá lại rồi mới đổi tên vào kho; kho chiếm khoảng gấp đôi lúc tải (LZ4) nhưng nạp nhanh. Nạp bằng
  `EncryptedBundleProvider` qua luồng giải mã (`ContentCrypto.DecryptStream`), không bung gói ra đĩa. Gói nạp không được
  thì bị xoá để Thử lại tải lại. Log ghi thời gian từng bước mỗi gói (`ContentCache: … tải …s, giải mã …s, LZ4 …s`).
- Chỗ để: release `assets-<nền tảng>-<đời>` (`Android`, `StandaloneWindows64`, `StandaloneOSX`, `iOS`) của repo tải game,
  `ContentSpec.RemoteUrl`; bản dev đọc `assets-<nền tảng>-<đời>-dev` (`ContentSpec.DevRemoteUrl`). Chỉ workflow **Game
  publish** (và Game iOS TestFlight cho iOS) ghi chỗ của bản thường, cùng lúc đăng bản cài; push `main` chỉ ghi chỗ `-dev`.
  Đời (`ContentSpec.Generation`, hiện `g6`; `g2`: gói mã hoá, `g3` 14/12: bỏ bốn nền trận `bkplay*`, `g4` 16/12: bỏ danh hiệu gốc, thêm cải trang, `g5` 22/12: tách chỗ của bản mới khỏi bản 0.1.158, `g6` 29/12: ảnh mới ở HudArt, bản 1.0.9 không bị hỏi tải): đổi kiểu dữ liệu của bộ ảnh (thêm lớp, đổi hay bỏ
  trường đang dùng) thì tăng đời; publish đăng sang release mới, app cũ vẫn đọc release cũ.
- **Ra bản có ảnh mới mà bản cũ không bị hỏi tải:** tăng đời. Người chơi bản cũ đọc danh mục đời cũ, không đổi. Bản mới chỉ
  tải các gói đổi tên (bộ ảnh có sửa), gói không đổi lấy lại từ kho đời cũ trên máy (`ContentCache.Adopt`). Đăng bản mới cùng
  đời thì người chơi bản cũ cùng đời thấy danh mục mới ngay lúc publish và được hỏi tải phần đã đổi.
- Màn khởi động (`ContentUpdater`, `SplashScreen`) làm như bước tải dữ liệu của game gốc (`com.mh.c.sqd`, `com.d.sqa`,
  đọc từ lib, docs/app/loading-screen.md):
  - Hỏi danh mục mới, tính phần còn thiếu; khung tải hiện chữ "Đang tải thông tin dữ liệu..." (game gốc ẩn khung lúc
    này, chỉ còn nền; project đặt 03/12 hiện khung suốt màn, trừ lúc có hộp hỏi tải hay hộp lỗi). Mất mạng mà máy đã nạp
    xong dữ liệu lần nào thì chơi tiếp bằng dữ liệu đó.
  - Thiếu thì hộp hỏi kiểu `sqam` (như hộp OK/Hủy): "Cần tải dữ liệu game!" (hay "Phát hiện có bản cập nhật mới!" khi
    máy đã có dữ liệu cùng đời, hay vừa lấy lại gói từ kho đời trước), "Dung lượng cần tải: 12,04 MB", nút **Đồng ý** / **Từ chối**; từ chối thì thoát game.
  - Đang tải: khung tải (`UiLoadingBox`) có chữ "Đang tải dữ liệu...", thanh tiến trình rộng 360 (viên xanh `scroll-e`,
    núm và phần còn lại xanh nhạt `scroll-d`) và chữ cam `33%  (0,33/1,00 MB)` (`ContentSpec.PercentText`). Thanh tính cả
    phần xử lý sau khi tải mỗi gói (tải 60%, giải mã 10%, LZ4 20%, mã hoá lại 10%), nên vẫn nhích lúc đang chuyển LZ4.
    Không nhận thêm byte nào trong 30 giây thì tính một lần tải hỏng (thử lại tối đa 3 lần).
  - Lỗi: hộp "Không thể kết nối tới máy chủ…" kèm mã lỗi (`M-H404`, `M-DNS`, `M-TO`, `M-CONN`, `M-SSL`, `M-NET`), hay
    "Tải dữ liệu thất bại…", nút **Thử lại** / **Thoát**. Gói đã tải xong được giữ, Thử lại chỉ tải phần còn thiếu.
  - Xong thì nạp các bộ ảnh màn trước bản đồ cần (`ContentSpec.BootLoad`: HudArt, ItemArt, BattleArt có vòng quay hộp
    chờ, CharacterCreateArt, CharacterSheets, CharacterExtraArt; khung tải "Đang nạp dữ liệu..." và `3/6`; game gốc
    không có bước này nên chữ là của bản làm lại) rồi sang màn đăng nhập. Bốn bộ còn lại (bản đồ, vật thể bản đồ, hiệu
    ứng nhân vật, đánh thường) nạp nền (`GameContent.LoadInBackground`) lúc người chơi ở màn Đăng nhập; vào bản đồ
    (`GameApp.EnterGame`) chờ chúng xong trước khi gửi EnterGame, hộp chờ vẫn quay (project đặt 03/12); bộ nào lỗi (hay chờ quá
    60 giây) thì nạp lại một lần, vẫn lỗi thì ngắt kết nối, về màn tải với "Không nạp được dữ liệu game. Hãy thoát và mở lại game.".
    Ưu tiên nạp cao giữ tới khi bốn bộ này xong. Mỗi lần mở app đều nạp lại (bộ nhớ),
    nhưng không tải lại: lần sau chỉ tải gói đã đổi (tên gói có mã băm).
  - Trước khi tải xong, khung tải và các hộp vẽ bằng bộ ảnh khởi động `Resources/BootArt` (vài ảnh trong
    `ContentSpec.BootKeys` cùng ba font, `ContentBuild` chép từ `HudArt`), `UiArt.Hud` (`HudArt.Current`) dùng bộ này tới khi có `HudArt` đầy đủ.
  - Khác game gốc: tải hỏng mà máy còn dữ liệu cũ thì game gốc chơi tiếp bằng dữ liệu cũ, ở đây báo lỗi (danh mục đã
    đổi, gói cũ không còn khớp).
- `.github/scripts/upload-content.sh` đăng gói `.bundle` chưa có trước, danh mục `.json` rồi `.hash` sau cùng, rồi xoá gói
  không còn dùng (Game publish, job build flavor dev của game-build.yml, Game iOS TestFlight).

Secret của repo: `UNITY_LICENSE` (nội dung `/Library/Application Support/Unity/Unity_lic.ulf` sau khi Unity Hub ›
Settings › Licenses › Add › Get a free personal license; hạn ghi trong file, hết hạn thì lấy lại), `UNITY_EMAIL`,
`UNITY_PASSWORD`, `GAME_CONTENT_KEY` (khoá mã hoá dữ liệu tải sau; đổi khoá thì máy người chơi tải lại toàn bộ). Firebase (mục [Báo crash](#báo-crash)):
`GAME_FIREBASE_ANDROID_JSON`, `GAME_FIREBASE_IOS_PLIST`, `GAME_FIREBASE_SERVICE_ACCOUNT` (không bắt buộc).

Khoá ký Android (từ 26/12/2026): game ký chung khoá với app Cẩm nang, `android-games/keys/camnang-release.jks`, mật khẩu
và tên khoá trong `android-games/keys/camnang-release.txt`. Chủ game chọn để khoá trong repo dù repo công khai (ai cũng ký
được APK mang khoá này). Bản build trước 26/12 ký bằng khoá riêng cũ (`~/.android-keys/tnsq-game-release.jks`, secret
`GAME_ANDROID_*` không còn dùng): Android không cho cài đè bản khác khoá, người chơi đang có bản cũ phải gỡ ra rồi cài bản mới.

## Báo crash

Bản thường trên Android gửi crash về **Firebase Crashlytics** (project Firebase `thap-nhi-su-quan` từ 24/12/2026, app
`com.thapnhi.suquan.vn.org`). Editor, bản Dev và bản Windows/macOS không gửi (Crashlytics không chạy trên PC; bundle id
`.dev` chưa đăng ký trong Firebase).

- Gói: Firebase Unity SDK 14.2.0 (`com.google.firebase.app`, `com.google.firebase.crashlytics`) và EDM4U 1.2.190
  (`com.google.external-dependency-manager`) nhúng trong `Packages/`, tải từ `dl.google.com/games/registry/unity/`. Đã bỏ
  thư viện native desktop (`Firebase/Plugins/x86_64`, khoảng 190 MB) và tvOS, để bản PC không mang thêm; bỏ cả
  `m2repository`: phần Android của hai gói (`firebase-app-unity`, `firebase-crashlytics-unity`, `.srcaar` đổi thành
  `.aar`) nằm ở `AndroidMaven/`, ngoài `Assets` nên Unity không import.
- Gradle: `Assets/Plugins/Android/mainTemplate.gradle`, `settingsTemplate.gradle`, `gradleTemplate.properties` là mẫu
  của Unity 2022.3.62f3 thêm dòng Firebase (khối `Android Resolver …`), viết tay theo `*Dependencies.xml` của hai gói.
  EDM4U không tự resolve hay sửa các file này (`ProjectSettings/GvhProjectSettings.xml`), vì chạy batch trên CI dễ hỏng.
  Đổi bản Firebase: thay ba gói, chép lại `m2repository` vào `AndroidMaven/` (đổi `.srcaar` thành `.aar`), sửa số phiên
  bản trong `mainTemplate.gradle`.
- `google-services.json` không commit: CI ghi từ secret `GAME_FIREBASE_ANDROID_JSON` vào `Assets/` trước khi build bản
  thường Android. Firebase Editor tự sinh `Assets/Plugins/Android/FirebaseApp.androidlib` (cần `python3`, image GameCI có
  sẵn) và Crashlytics Editor sinh `FirebaseCrashlytics.androidlib` (build id); đều trong `.gitignore`.
- Code: `Runtime/App/CrashReports.cs`. `GameApp` gọi `Init` lúc mở game; ngữ cảnh gửi kèm: `flavor`, `server`,
  `content` (đời dữ liệu), `level`, user id = tên nhân vật. Lỗi C# không bắt và crash native Crashlytics tự gửi; ghi thêm
  dòng log khi tải dữ liệu lỗi, khi mất kết nối, và báo non-fatal khi gói dữ liệu không mở được.
- App bị tắt khi đang ở tiền cảnh mà không có crash (iOS giết vì thiếu bộ nhớ hay treo): `CrashReports.Step` lưu bước đang
  làm xuống máy, và cứ 5 giây ở tiền cảnh lưu lại số đo mới. Lần mở sau gửi non-fatal `AbruptExitException` với dòng
  `bước | build 1.0.0 (8), alive 42 s, step 3 s | app 1530 MB (peak 1610), free 210 MB, Unity 177 MB / device 3758 MB,
  low-memory warnings 2`. `build` là bản của lần chạy bị tắt (iOS có số build CFBundleVersion). `alive` dừng ở lúc luồng
  chính treo. `app` là bộ nhớ thật của tiến trình (iOS `phys_footprint`, con số iOS xét để giết app; Android `VmRSS`).
  `free` là phần còn lại trước khi iOS giết (iOS 13+). `Unity` (Profiler) không đếm ảnh GPU. Số iOS đọc qua
  `Assets/Plugins/iOS/CrashReportsNative.mm`. App ở nền thì không lưu bước, vì bị tắt lúc đó không phải văng.
- Thử đường gửi mà không làm game crash: `adb shell am start -n com.thapnhi.suquan.vn.org/com.unity3d.player.UnityPlayerActivity --es crashlytics_test 1`
  gửi một lỗi non-fatal "Crashlytics test"; Firebase console › Crashlytics thấy sau vài phút.
- Symbols: `CiBuild` xuất `*.symbols.zip` (IL2CPP, public) cạnh APK; CI tải lên bằng `firebase crashlytics:symbols:upload`
  nếu có secret `GAME_FIREBASE_SERVICE_ACCOUNT` (khoá JSON của service account có vai trò Firebase Crashlytics Admin),
  không có thì crash native chỉ có địa chỉ, lỗi C# vẫn đủ stack trace.
- iOS: `GoogleService-Info.plist` từ secret `GAME_FIREBASE_IOS_PLIST`; job `ios` của game.yml chỉ kiểm biên dịch, bản
  lên TestFlight do workflow Game iOS TestFlight ra (dSYM tải lên cùng bản). Firebase 14 dùng Swift Package Manager, cần
  Xcode 26.2 trở lên.

## Các màn hình hiện có

| Màn | Làm gì |
|---|---|
| Khởi động | Tên game (hoặc logo), thanh tải; hỏi và tải dữ liệu tải sau ([Dữ liệu tải sau](#dữ-liệu-tải-sau)) |
| Đăng nhập | Tên tài khoản, mật khẩu, Ghi nhớ đăng nhập (máy giữ mã ghi nhớ, không giữ mật khẩu: [Ghi nhớ đăng nhập](#ghi-nhớ-đăng-nhập)), báo lỗi, Tab/Enter. Không có chọn máy chủ (game chỉ có một máy chủ); ô mã xác nhận hiện cả khi đăng nhập bằng mã ghi nhớ máy (ô Mật khẩu có dấu che) |
| Đăng ký | Các ô như form đăng ký của game (lớp `com.g.e.sqfx`, bản 1.1.1): tên đăng nhập 6–50 ký tự, mật khẩu 6–50, nhập lại, họ và tên 3–100, ngày sinh chọn ngày/tháng/năm (năm từ năm nay lùi 100 năm, lưu `yyyy-MM-dd`), email (chỉ nhận Gmail: đuôi `@gmail.com`, phần trước 6–30 ký tự gồm chữ không dấu, số và dấu chấm, không có hai dấu chấm liền nhau hay dấu chấm ở đầu/cuối; lưu chữ thường), đồng ý điều khoản. Không có số điện thoại (game gốc có, remake thay bằng email). Câu báo lỗi lấy từ game, trừ câu của ô email; hiện bằng dải chữ giữa màn như màn Đăng nhập (khác gốc: gốc ghi dòng chữ trắng dưới đáy khung, khó thấy). Bấm Đăng ký thì kiểm các ô trên máy trước, sai thì báo luôn, không gửi (server từ chối thì mã xác nhận vừa nhập cũng mất). Ô mã xác nhận luôn chữ hoa (gõ hay dán đều đổi thành hoa từng ký tự; ẩn ô nhập riêng của bàn phím điện thoại vì ô đó hiện chữ thường), cả ở màn Đăng nhập; nhập sai thì server gửi ảnh mới, ô mã đổi ảnh và xoá chữ cũ. Server bật mã sau khi game đã mở (kết nối mở từ trước): lần bấm đầu server trả câu cho bản cũ ("cập nhật bản mới") kèm RegisterGuard; bản này chờ ảnh tới rồi báo "Nhập mã xác nhận trong ảnh.". Vị trí các ô là ước lượng |
| Chọn máy chủ | Danh sách máy chủ, tình trạng (vắng/đông/bảo trì), nhân vật đã có ở từng máy chủ |
| Tạo nhân vật | Dựng như cửa sổ Ngoại hình, không theo bố cục màn tạo của game gốc (`CharacterCreateScreen`, số đo ở `CharacterCreateSpec`, lựa chọn đang có ở `CharacterDraft`): khung xanh giữa màn, hình nhân vật to trên bệ đá (ngang: bên trái; dọc: giữa, dưới ô tên), ô tên 5–15 ký tự kèm dòng luật đặt tên, nút Thoát và Vào game. Đủ sáu hàng, hàng nào cũng có hai mũi tên sang lựa chọn bên cạnh, không có ô nền (chủ game chọn; cửa sổ Ngoại hình thì có): Giới Tính, Hệ (Hỏa 1, Lôi 2, Thủy 4; icon hệ sát bên trái tên hệ), Kiểu Tóc, Khuôn Mặt ghi tên lựa chọn giữa hai mũi tên; **Màu Tóc và Màu Da là một dòng ô màu tròn cuộn ngang** giữa hai mũi tên (kéo để xem thêm, chạm ô để chọn, dãy tự cuộn tới ô đang chọn; `LookRows.Strip`). Đổi giới tính thì Khuôn Mặt và Kiểu Tóc về lựa chọn đầu. Dải 18+ ở góc trên trái: màn không đủ rộng thì khung lùi xuống dưới dải. Mỗi máy chủ một nhân vật. Danh sách lựa chọn ở `CharacterOptionSet` (trong game do server gửi bằng `s2c/8`; bộ hiện tại là bộ tạm). Hàng chọn dùng chung với cửa sổ Ngoại hình (`LookRows`) |
| Sảnh | Tên, cấp, máy chủ; đổi máy chủ, đăng xuất. Bản đồ và trận đấu sẽ nối vào đây |

Đăng nhập hoặc đăng ký xong thì vào thẳng màn nhân vật (`GameApp.EnterGame`): máy chủ chơi lần trước, hoặc máy chủ đầu tiên đang mở; có nhân vật thì vào Sảnh, chưa có thì vào Tạo nhân vật. Màn Chọn máy chủ mở bằng "Đổi máy chủ" ở Sảnh hoặc "Thoát" ở Tạo nhân vật.

### Tài khoản khi chạy thử

- Đăng ký và đăng nhập chạy trên máy (`LocalAuthService`), chưa có server.
- Tài khoản lưu ở `accounts.json` trong `Application.persistentDataPath`. Trên macOS là `~/Library/Application Support/DefaultCompany/games/` (đường dẫn in ra Console khi chạy).
- Mật khẩu chỉ lưu dạng băm PBKDF2-SHA256 có muối.

Nối server thật thì viết một lớp mới theo `IAuthService` (`Core/Auth/AuthService.cs`; bản ghi nhân vật `CharacterRecord` ở `Core/Common/CharacterRecord.cs`), rồi gán vào `GameApp.Auth`. Các màn hình không phải sửa.

## Hình giao diện thật

Kho dùng trong Unity nằm ở `Assets/GameAssets/`, chia thành các nhóm như `characters/`, `maps/`, `audio/` và `vfx/`. Hình, âm thanh và font giữ nguyên file nguồn. Bảng khung hình, metadata của game, dữ liệu nhị phân và mã shader gốc được lưu dưới dạng `TextAsset` với hậu tố `.bytes` (ví dụ `100009.fx.bytes`). Unity tạo file `.meta` riêng cho từng tài nguyên. Dữ liệu khung hình và shader nguồn cần được chuyển đổi khi dựng hoạt hình hoặc material.

### Màn đăng nhập và đăng ký

Màn đăng ký được dựng lại dưới dạng hộp thoại trên nền đăng nhập, theo các asset và ảnh tham chiếu phiên bản 1.1.2 đã lưu. Các ô nhập được đặt thành hai cột, bên dưới là ngày sinh, email Gmail và nút đăng ký.

Bấm **Play** để mở màn đăng nhập, rồi chọn **ĐĂNG KÝ** để tạo tài khoản. Mỗi màn có bộ tham chiếu hình và font trong Resources. `Assets/Games/Resources/GameLogin.asset` giữ tham chiếu trực tiếp vào kho `Assets/GameAssets/`. Menu **Games → Giao diện → Nhập assets đăng nhập** cho phép tạo lại các tham chiếu.

Login dùng nền `bg_login.jpg` (từ 24/12: ba nhân vật đồ cấp 51 trước trại và mười hai lá cờ sứ quân, phủ kín giữ tỉ lệ ở cả ngang và dọc; `design/ui-art/login/scripts/bg12.py`), khung `panel-login-3.png` (đã có thẻ tiêu đề), ô nhập `input-tf-0.png`, nút cam/xanh/đỏ, checkbox và ảnh cảnh báo độ tuổi. Font `chelthm_regular.ttf` dùng cho nội dung, `chelthm.ttf` cho tiêu đề/nút, `barmene_bold.ttf` cho ô nhập. Chữ trên nút có viền tối. Khung và nút hiển thị toàn ảnh để giữ cung góc khi thu nhỏ.

Mã xác nhận (game gốc không có; luật và gói ở [register-guard.md](../game-server/docs/rules/register-guard.md)): server bật thì màn Đăng ký
và màn Đăng nhập hiện thêm một hàng ô nhập + ảnh mã + nút Đổi mã (`CaptchaRowView` dùng chung; số đo `RegisterSpec.WithCaptcha`,
`LoginScreenSpec.Captcha`), không bật thì bố cục như cũ. Mỗi màn một `RemoteCaptcha` (`Services.RegisterCaptcha`, `Services.LoginCaptcha`;
Offline là null). Màn Đăng nhập: bấm Đăng nhập lúc chưa có hàng mã mà server đòi mã thì hàng mã hiện ra kèm câu "Nhập mã xác nhận trong
ảnh."; ảnh đang trên đường về thì chờ ảnh rồi mới gửi; sau mỗi lần đăng nhập lỗi server gửi ảnh mới. Ảnh mẫu UiMock: `register-captcha`,
`login-captcha`, `login-captcha-error`, `login-captcha-long` (mã 8 ký tự), `login-captcha-relogin`, `login-plain-captcha` (bản không ảnh
`AuthChrome`). Test: `NetCaptchaTests`, `NetLoginCaptchaTests`.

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

Code đang được refactor theo [docs/remake/unity-refactor.md](../docs/remake/unity-refactor.md) (bảng giai đoạn và trạng thái ở đó). Cấu trúc **hiện tại** (04/12):

```text
Assets/Games/
  Core/                       C# thuần, noEngineReferences (không dùng UnityEngine); bật nullable (csc.rsp)
    Common/                   Dùng chung nhiều nghiệp vụ: GameText, Palette, CharacterRecord (ngoại hình nhân vật)
    Text/                     Bảng chữ: L (L.T, L.F), TextTable (đọc JSON), TextList/TextMap (bảng hằng theo khoá),
                              ServerTextSpec (chữ của server, không dịch)
    Net/                      Chỉ lớp mạng chung: NetClient, GameConnection, Transport, Frame, Packet, PacketRouter, Opcodes…
    Match3/  Ai/  Auth/  Skills/  Items/  Art/  Controls/
    Map/                      Bản đồ và đi lại: PlatformBody, MapData, MapEntities, PathPlanner, đồ rơi, gói Map/World
    Battle/
      Rules/                  Luật trận: BattleFlow (máy trạng thái, chỉ điều phối) với TurnClock (đồng hồ lượt), HintTimer,
                              AutoDriver (tự đánh trong trận), ResultQueue, BattlePacing (nhịp hoạt cảnh); BattleModels,
                              BattleResult, SkillTargets, AutoPlayConfig, IBattleStage, IBattleAdvisor (tự đánh cài ở Ai);
                              chỉ dùng Common, Items, Match3, Skills
      Presentation/           Hoạt cảnh trận: BattleFx, BoardFx, FighterMotion, SkillScript, SoundMixer…
      Net/                    Gói trận và phiên trận Online: BattleMessages, RemoteBattleSession (máy trạng thái của
                              phiên), BattleWireMapper (gói → mô hình của BattleFlow)
    <Nghiệp vụ>/              AutoFarm, Character, Chat, Craft, Daily, Friends, GiftCode, Lucky, Mail, Market, Open, Pet,
                              Players, Privilege, Quest, Shop, Smith, Welfare: luật, <Tên>Spec (hằng số, số đo; chữ hiển thị
                              là thuộc tính đọc L.T), <Tên>Messages, Remote<Tên>, <Tên>Error (enum lỗi + <Tên>ErrorText)
  Runtime/
    App/                      GameApp (điểm vào, App.Show<T>), Services, NetConfig, ScreenRouter, TextLoader (nạp vi.json)
    UI/
      Kit/                    Bộ dựng UI duy nhất UiKit (đặt vị trí, ảnh, nine-slice, Txt theo TextStyle), UiArt,
                              TabStrip, ScrollList<T>, ClearChildren, FxView, Theme, hộp thoại dùng chung
      Framework/UiScreen.cs   Lớp cha của mọi màn: dựng một lần, hiện/ẩn, Tab/Enter
      Common/                 Phần dùng chung giữa các màn (CharacterRig, WeaponFxView…)
      Screens/<Màn>/          Splash, Auth, Login, Register, CharacterCreate, Lobby, World, Battle
        World/Hud/            HudWindows (router mở/đóng cửa sổ), HudWindowBase (gốc của cửa sổ), HudChrome (hàm dựng chung)
        World/Hud/Windows/    Cửa sổ HUD: đang tách khỏi partial HudWindows thành class <Tên>Window (giai đoạn H)
      Specs/                  Số đo giao diện
  Resources/i18n/vi.json      Bảng chữ tiếng Việt (gốc, luôn có trong bản cài)
  Dev/                        Dữ liệu giả cho chế độ Offline
  Editor/                     Menu Games, UiMock, build
  Tests/EditMode/             Test (Unity Test Runner)
dotnet/                       Biên dịch Core và chạy test không cần Unity
```

Phụ thuộc giữa các thư mục của Core (sau giai đoạn D2): bảng ở [unity-refactor-d-map.md](../docs/remake/unity-refactor-d-map.md#phụ-thuộc-giữa-các-thư-mục-sau-d2).
`Battle/Rules` chỉ dùng `Common`, `Items`, `Match3`, `Skills`; vòng còn lại duy nhất là `Craft` ↔ `Smith` (menu NPC dùng chung).

Cấu trúc **đích** (code mới viết theo cấu trúc này ngay): [Cấu trúc đích](../docs/remake/unity-refactor.md#cấu-trúc-đích).

## Quy tắc viết code

Áp dụng cho mọi code mới và mọi chỗ đang sửa, kể cả trước khi refactor xong. Người review (người hay AI) kiểm theo danh sách này.

**Chia theo nghiệp vụ**

- Nghiệp vụ mới (hay đang sửa lớn) nằm trong `Core/<NghiệpVụ>/`, namespace `Games.Core.<NghiệpVụ>`: luật `<Tên>.cs`, hằng số `<Tên>Spec.cs`, gói tin `<Tên>Messages.cs`, phiên Online `Remote<Tên>.cs`, lỗi `<Tên>Error.cs`. `Core/Net/` chỉ giữ phần mạng chung; không tạo lại thư mục gom nhiều nghiệp vụ (`Core/World/`, `Core/Specs/` đã bỏ ở giai đoạn D).
- Core không dùng `UnityEngine`. Core không gọi lên `Runtime`. Trong Core, luật trận (`Battle`) không gọi `Ai` hay `Net` trực tiếp: nhận interface qua constructor.
- `Kit` (bộ dựng UI) không gọi lên `Screens`.

**Trạng thái và phụ thuộc**

- Không có trường `static` đọc/ghi làm trạng thái (`public static int Phase`, `public static Action Send`). Trạng thái nằm trong instance; phụ thuộc truyền qua constructor hay `App.Services`.
- Không có service locator tĩnh mới.

**Tên**

- Tên theo nghĩa, tiếng Anh cho code (`TargetMobId`, `StoppedAtMs`). Tên riêng của game giữ tiếng Việt không dấu khi không có từ tương đương (`BachHo`, `LuyenNguc`).
- Không dùng tên dịch ngược làm tên trường/hàm (`Q`, `_w`, `S0`, `D()`); tên gốc để trong comment: `/// <summary>Hp còn lại (<c>sqdn.Q</c>).</summary>`.
- Không alias một chữ (`using T = …`), không viết tắt khó đoán (`Hu`, `_mk`).

**Kiểu**

- Trạng thái, chế độ, mã là `enum` (`BattleState`, `Element`, `Quality`), không phải `const int`. Giá trị enum giữ đúng số trên gói tin.
- Lỗi là `enum <Tên>Error` (hay kết quả có kiểu), không phải câu tiếng Việt; câu chữ sinh ở UI từ khoá chữ. Tới giai đoạn F: một hàm `<Tên>ErrorText.Of(lỗi)` duy nhất đổi lỗi thành câu (mẫu `SmithError`, `CraftError`, `AccountError`), tên thành viên ứng với khoá `<nghiệp vụ>.error.<tên>`.
- `Core` bật nullable cho cả assembly (`Core/csc.rsp` `-nullable:enable` cho Unity, `<Nullable>enable</Nullable>` trong `dotnet/Core`): thứ có thể null ghi `T?`; không thêm `!` để lấp null thật. `!` chỉ dùng khi bất biến bảo đảm khác null (vd. trạng thái `Skill` luôn có `_active`), `= null!` cho trường DTO luôn được gán lúc tạo. Cảnh báo `CS86xx` mới trong Core là lỗi cần sửa.
- Bảng hằng public dùng `IReadOnlyList<T>` / `IReadOnlyDictionary`, không để `static readonly T[]` (vẫn sửa được phần tử).

**Chữ hiển thị (i18n)**

- Không viết chữ người chơi thấy thẳng trong code. Khoá **đặt theo tính năng**: `<nghiệp vụ>.<chỗ>.<tên>`, chữ thường, ví dụ `smith.window.upgrade_word`, `smith.error.grid_full`, `common.button.ok`. Tham số có tên: `"Tối đa {max} viên đá"`.
- Thêm chữ: xem [Thêm một chữ hiển thị](#thêm-một-chữ-hiển-thị). Test `HardcodedTextTests` đỏ khi có chuỗi tiếng Việt có dấu viết thẳng trong `Core/`, `Runtime/`.
- Chữ dùng để so khớp với chữ server gửi (`"Chủ soái"`, `"Được đi tiếp"`) không phải chữ hiển thị: đặt trong `ServerTextSpec` (hay `<Tên>Spec` kèm comment "chữ của server, không dịch"), không đưa vào bảng chữ.
- Log, `[Tooltip]`/`[Header]`, comment và dữ liệu giả trong `Dev/`, `Editor/` không cần qua bảng chữ. Lời ngoại lệ chỉ người lập trình thấy (lỗi đọc file dữ liệu, giải mã gói, bất biến) chỉ được để tiếng Việt ở các file trong danh sách `ExceptionMessageFiles` của test; lời ngoại lệ người chơi có thể thấy (lý do mất kết nối…) đi qua bảng chữ.

**Số đo và comment**

- Số đo đối chiếu binary đặt trong `<Tên>Spec` với tên rõ, kèm một dòng nguồn ngắn. Bằng chứng dài (địa chỉ `0x…`, chuỗi hàm `sqxx`, giả lập) để trong `docs/app/` hay `docs/remake/`, comment chỉ trỏ link.
- Comment nói "vì sao", không kể lại code. Không ghi ngày hay "người dùng bảo" trong comment; quyết định ghi vào docs.

**Giao diện**

- Cửa sổ HUD mới là một class riêng (`<Tên>Window`), giữ state của mình; không thêm method vào `partial class HudWindows`. Sau giai đoạn H: kế thừa `HudWindowBase`.
- Bố cục dọc/ngang: một struct geometry cho cửa sổ (mẫu `SmithGeo` trong `SmithWindow.cs`), chọn một lần theo `StageMode`; không rải `portrait ? a : b` từng dòng.
- Dựng bằng bộ hàm trong `Kit`; không tạo bộ dựng mới. Chữ tạo bằng `UiKit.Txt(…, TextStyle…)`. Tab, danh sách, xoá con dùng component chung `TabStrip`, `ScrollList<T>`, `ClearChildren()`.
- Không tra node bằng `.Find("tên")`: giữ tham chiếu. Có dữ liệu mới thì cập nhật view, không huỷ và dựng lại cả trang.
- UI không phân nhánh `is Remote…` / Online-Offline và không tự ánh xạ dữ liệu gói: service trả model của Core.
- `OnShow` đăng ký gì thì `OnHide` gỡ đúng như vậy.

**Test**

- Test đặt ở `Tests/EditMode/<NghiệpVụ>/<Class>Tests.cs`, tên theo class/nghiệp vụ, không theo đợt sửa (`Fix789Tests`, `VerifyFixV3`).
- Test luật thuần không dùng `UnityEngine`, `Runtime`, `Dev`, `Editor`, để chạy được bằng `dotnet test`.
- Fake dùng chung (stage trận, transport, clock) để ở `Tests/EditMode/Support/`, không viết lại trong từng file.
- Sửa giao diện: chụp UiMock trước/sau (skill `mock-ui`).

**Dời file**

- Dời bằng `git mv` cả file `.cs` lẫn `.cs.meta` để giữ GUID; không tạo `.meta` tay.

**Trước khi xong**

1. Unity EditMode xanh, chạy trên mirror bằng `.claude/skills/mock-ui/scripts/unity-tests.sh` (không chạy trong project đang mở).
2. `dotnet test` xanh (khi giai đoạn A đã sửa xong project này).
3. Không có chữ hiển thị mới viết thẳng trong code; không có `static` đọc/ghi mới.
4. Giao diện đổi thì có ảnh UiMock so sánh.
   Refactor không đổi hành vi (đổi tên, bỏ alias, tách hàm tại chỗ): `games/dotnet/IlCompare/ilcmp.sh <rev-trước>` phải ra `differences: 0` (so IL của Core, Runtime, Dev theo vị trí, không theo tên). Dời file, đổi namespace: `ilcmp.sh --ignore-namespace <rev-trước>` (ghép kiểu theo tên đơn giản, thành viên theo tên + chữ ký).
5. Cập nhật README này và `docs/remake/unity-refactor.md` nếu đổi cấu trúc.

## Thêm một tính năng mới

Ví dụ: tính năng **Bạn bè** (danh sách, kết bạn, xoá). Mỗi bước biên dịch và qua test.

1. **Luật và số đo.** Tài liệu điều tra ở `docs/app/` (REA, số đo game gốc). Luật server ở `game-server/docs/rules/friends.md`.
2. **Core.** Tạo `Core/Friends/`:
   - `FriendsSpec.cs`: hằng số, số đo (giới hạn số bạn…).
   - `FriendList.cs`: luật thuần, trả `FriendsError` khi từ chối.
   - `FriendsError.cs`: `enum`.
   - `FriendMessages.cs`: đọc/ghi gói bằng `PacketReader`/`PacketWriter`, opcode trong `Net/Opcodes.cs`.
   - `RemoteFriends.cs`: interface `IFriendsService` + bản Online (đăng ký handler trên `PacketRouter`). Bản Offline ở `Dev/`.
3. **Chữ.** Thêm khoá `friends.*` vào `Resources/i18n/vi.json`, gọi `L.T`/`L.F` (xem [Thêm một chữ hiển thị](#thêm-một-chữ-hiển-thị)).
4. **Service.** Đăng ký `IFriendsService` trong `App.Services` (Online/Offline chọn ở đây, không ở UI).
5. **Giao diện.** `Runtime/UI/Screens/World/Hud/Windows/Friends/FriendsWindow.cs` (class riêng) + `FriendsGeo.cs` (bố cục dọc/ngang) + số đo trong `Runtime/UI/Specs/` nếu dùng chung. Mở từ HUD qua router cửa sổ.
6. **Test.** `Tests/EditMode/Friends/FriendListTests.cs` (luật, không Unity), `FriendMessagesTests.cs` (byte gói, dùng vector chung với server nếu có), test cửa sổ nếu có hành vi giao diện.
7. **Mock.** Thêm màn vào UiMock, chụp và so với game gốc (skill `mock-ui`).
8. **Tài liệu.** Cập nhật mục Kết nối server ở README này và `docs/remake/roadmap.md`.

### Thêm một chữ hiển thị

Mọi chữ người chơi thấy nằm trong `Assets/Games/Resources/i18n/vi.json` (bảng gốc, JSON lồng nhau, đọc thành khoá phẳng). `Runtime/App/TextLoader` nạp nó vào `Core/Text/L` trước cảnh đầu; Editor ngoài Play Mode, UiMock, test EditMode và `dotnet test` đọc thẳng file trên đĩa.

1. **Đặt khoá** theo tính năng: `<nghiệp vụ>.<chỗ>.<tên>`, chữ thường, gạch dưới trong một đoạn: `smith.window.upgrade_word`, `smith.error.grid_full`, `mail.send.to_hint`. Chữ dùng nhiều nơi (nút OK, Hủy, Đóng, "Vui lòng chờ...") lấy sẵn dưới `common.` (`common.button.cancel`, `common.text.please_wait`); chỉ dùng chung khi nghĩa giống hệt.
2. **Thêm vào `vi.json`** đúng chỗ trong cây: `{"smith": {"window": {"upgrade_word": "Nâng cấp"}}}`. Tham số có tên trong ngoặc nhọn: `"Tối đa {max} viên đá"` (có thể kèm định dạng `{n:N0}`; `{{`/`}}` là dấu ngoặc). Không trùng khoá, lá chỉ là chuỗi.
3. **Gọi trong code**: `L.T("smith.window.upgrade_word")`, `L.F("smith.error.grid_full", ("max", 9))`. Chữ của một `<Tên>Spec` là thuộc tính `public static string UpgradeWord => L.T("smith.window.upgrade_word");` (không `const`: `const` thì bảng chữ không đổi được; vì vậy không dùng chữ trong `case`, tham số mặc định hay thuộc tính attribute). Bảng hằng nhiều chữ: `new TextList("item.quality.common", …)` (thay `string[]`), bảng số → chữ: `new TextMap { { 0, "item.type.hat" } }`; hai lớp này đọc chữ mỗi lần lấy nên để trong `static readonly` vẫn được.
4. **Lỗi**: một `<Tên>ErrorText.Of(lỗi)` trả `L.T("<nghiệp vụ>.error.<tên>")`, tên khoá là tên thành viên enum viết thường, gạch dưới.
5. **Chữ so với chữ server gửi** (nhãn nút menu NPC, tên công thức, chức trong sứ quân, mô tả kỹ năng) không phải chữ hiển thị: để trong `Core/Text/ServerTextSpec`, không đưa vào `vi.json`.
6. **Câu ghép**: cả câu trong một biểu thức thì viết một mẫu `L.F` (`"Cấp {level}, {members} / {capacity} quân"`), không ghép nhiều khoá bằng `+`; giữ đúng dấu cách. Chữ cũng là tên GameObject mà code khác tìm theo tên (tab Phúc lợi, ô menu) thì hai bên gọi cùng một khoá.
7. **Test chặn** `Tests/EditMode/Text/HardcodedTextTests.cs`: chuỗi có dấu tiếng Việt trong `Core/`, `Runtime/` (ngoài comment, log, `[Tooltip]`/`[Header]`, `ServerTextSpec`) là đỏ. Chuỗi buộc phải giữ thì thêm vào `ExceptionMessageFiles` (lời ngoại lệ) hay `Allowed` (chuỗi lẻ) kèm lý do; mục không còn dùng cũng đỏ.
8. **Test** `Tests/EditMode/Text/TextTableTests.cs` kiểm: JSON hợp lệ, không trùng khoá, khoá đúng dạng; mọi khoá trong `L.T`/`L.F`/`TextList`/`TextMap` có trong `vi.json`; mọi khoá của `vi.json` có code dùng (khoá thừa là đỏ); placeholder của mọi ngôn ngữ khác (`en.json`… khi có) khớp `vi`.

Thêm một màn mới (cả màn hình, không phải cửa sổ HUD): tạo `Screens/<Tên>/<Tên>Screen.cs` kế thừa `UiScreen`, dựng giao diện trong `Build`, số đo trong `Runtime/UI/Specs/<Tên>Spec.cs`, chuyển tới bằng `App.Show<TênScreen>()`.

## Test không cần Unity

.NET SDK cài ở `/Volumes/D/dotnet`:

```sh
export DOTNET_ROOT=/Volumes/D/dotnet
/Volumes/D/dotnet/dotnet test games/dotnet/Tests/Games.Core.Tests.csproj
```

Lệnh này biên dịch `Core` với C# 9, .NET Standard 2.1 (giống Unity 2022.3) và chạy các test trong `Tests/EditMode` không dùng Unity. Phần `Runtime`, `Editor` cần thư viện của Unity nên chỉ biên dịch được trong Unity.

- `dotnet/Tests`: mọi file trong `Tests/EditMode` (cả `Support/`) trừ `Net*Tests*.cs` và các file test dùng `UnityEngine`, `Runtime`, `Dev`, `Editor` (danh sách `Compile Remove` trong csproj). Thêm một file test dùng Unity thì thêm một dòng `Remove`; file nào hết dùng Unity thì xoá dòng của nó. CI (job `net` của `game.yml`) chạy project này, biên dịch lỗi là đỏ và chặn Release.
- `dotnet/NetTests`: `Net*Tests.cs`, phần partial `Net*Tests.*.cs` và `Support/`. Không có `GAME_SERVER_URI` thì phần nối server thật bỏ qua.
- `DotnetSetup.cs` (chỉ có trong `dotnet/Tests`) đặt thư mục làm việc về `games/` như trong Unity, để test đọc được `Assets/Games/Resources/…`.

Các file trong danh sách `Compile Remove` (test dùng Unity) không chạy ở job `net`. Workflow `Game tests (Unity)` (`.github/workflows/game-tests.yml`) chạy cả bộ EditMode trong Unity mỗi đêm và khi bấm chạy tay; nó không chặn Release, nên test dùng Unity đỏ thì xem ở lượt đó.

## Việc tiếp theo

- Nối server thật cho đăng nhập (giao thức trong `docs/app/`) hoặc server mới.
- Màn bản đồ: lưới ô, tileset, nhân vật chạy/nhảy.
- Màn trận đấu: bàn cờ có hoạt hình rơi/nổ, dùng `Core/Match3` và `Core/Ai`.
