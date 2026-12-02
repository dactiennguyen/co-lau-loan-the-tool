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
theo server, client chỉ hoạt cảnh); bước 6 mới có mã quà tặng (tab Giftcode của Phúc lợi). Thư, chợ… vẫn là dữ liệu giả
ở cả hai chế độ cho tới bước 6.

| Chế độ | Dữ liệu | Khi nào |
|---|---|---|
| **Offline** | dữ liệu giả của `Games.Dev` (tài khoản lưu trên máy, HUD, trận), không cần server | mặc định trong Editor và bản build dev: thử giao diện, mock-ui, test EditMode |
| **Online** | nối game server theo URI `tcp://host:port`: tài khoản và nhân vật trên server (luật do server kiểm, `skipValidation` không có tác dụng) | bản build production; Editor/bản dev chọn ở menu hay nút ở màn Đăng nhập |

- Chọn trong Editor: menu **Games › Mạng**: Offline, server Local (`tcp://127.0.0.1:7777`, sau `docker compose up` ở gốc
  repo hay `cargo run` trong `game-server/`), server Dev (`tcp://game-dev.anhhungloanthe.com:17777`), hay URI khác.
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
- Online, đã đăng nhập mà mất kết nối (đứt mạng, Kicked, Error): về màn Đăng nhập, báo lý do. Đăng xuất đóng kết nối
  (server lưu nhân vật); lần đăng nhập sau nối lại.

Mã (namespace `Games.Core.Net`, không phụ thuộc Unity):

| Lớp | Làm gì |
|---|---|
| `Opcodes` | mã gói, sinh từ hai bảng gói của game-server/README.md |
| `FrameCodec`, `FrameDecoder` | khung `[u32 N][u16 opcode][dữ liệu]`, 2 ≤ N ≤ 65 536; ghép gói bị TCP cắt nhỏ, tách gói bị gộp |
| `ServerUri` | đọc `tcp://host:port` (mặc định cổng 7777) |
| `ITransport`, `TcpTransport` | mở luồng byte; sau này thêm TLS hay WebSocket ở đây |
| `GameConnection` | bắt tay Hello/Welcome, luồng đọc riêng đưa gói vào hàng đợi, gửi an toàn nhiều luồng, Ping như game gốc (`PingMeter`: ngoài bản đồ mỗi 2 s khi không có Ping đang chờ, trên bản đồ mỗi 30 s; số Ping trên màn = lần đo gần nhất, tăng dần khi trả lời trễ), đóng với lý do (Error 255, Kicked 56, đứt mạng) |
| `PacketRouter` | gói → handler; gói chưa ai nhận thì bỏ qua (nối dần không làm lỗi phần khác) |
| `SessionMessages` | Hello, Welcome, Ping, Pong, lý do của Error/Kicked |
| `AuthMessages` | Register, Login, CreateCharacter; RegisterResult/LoginResult, EnterResult, CharacterOptions, CreateResult, khối nhân vật (đầu CharacterInfo) |
| `NetClient` | một kết nối dùng chung: nối khi cần (lần đầu, sau khi rớt), `Pump()`, báo `Closed` trên luồng gọi Pump |
| `NetRequests` | gửi rồi chờ gói trả lời theo mã; Error/Kicked/mất kết nối làm lần chờ thất bại kèm lý do; quá 10 s thì hết giờ |

`Games.Core.Auth.RemoteAuthService` (bước 1) dùng `NetClient`: Đăng ký/Đăng nhập gửi gói 2/3; `Characters` gửi
EnterGame (có nhân vật thì server vào game luôn, client đọc khối nhân vật ở đầu CharacterInfo); `CreateCharacter` gửi
gói 7 (chỉ số lựa chọn theo bảng của client, server có cùng số lựa chọn mỗi hàng), xong thì màn Tạo nhân vật gọi
`GameApp.EnterGame` như lúc đăng nhập.

`Games.Core.Net.RemoteWorld` (bước 2, dựng cùng `NetClient` nên nghe được Map/Mobs/Quests gửi ngay sau EnterGame):

| Gói | Client làm gì (chế độ Online) |
|---|---|
| Map 14 | `WorldScreen` dựng bản đồ và chỗ đứng theo server (vào game, qua cổng) |
| Move 9 | `WorldScreen.StepHero` báo chỗ chân (đơn vị client / 1,5), trạng thái (`MoveState`, đánh gửi là đứng), hướng; chỉ khi đổi, tối đa mỗi 100 ms |
| Position 15 | server từ chối Move: `MapView.Teleport` → `PlatformBody.Place` đưa nhân vật về, bỏ đà nhảy/rơi, thang |
| Mobs 16 | `MapEntityLayer.SetServerMobs`: quái theo mã spawn (giữ con cũ, thêm/bỏ), chưa hồi sinh thì ẩn, đang bị đánh thì tư thế đánh; hình theo tên trong `MapEntities.json`, không có thì hình tròn theo hệ |
| TalkNpc 8 → NpcSay 11 | bấm NPC gửi TalkNpc (`TalkOverride`), lời và các nút của server hiện trong hộp thoại của NPC đó |
| NpcChoose 23 → NpcSay 11, Notice 13, NpcClose 26 | bấm nút của hộp thoại: hộp thoại ẩn, gửi NpcChoose (`ChooseOverride`, mã dòng của nút), hiện "Vui lòng chờ..." (`UiWait`) như game gốc; NpcSay tắt hộp chờ và vẽ lại nút trong cùng hộp thoại, Notice và NpcClose chỉ tắt hộp chờ ([npc-menu.md](../game-server/docs/rules/npc-menu.md#client)) |
| Quests 10, QuestDone 12, Notice 13 | nhiệm vụ đầu lên bảng nhiệm vụ HUD và cửa sổ Nhiệm vụ; QuestDone, Notice hiện toast (đến lúc đang trong trận thì giữ lại tối đa 20 câu, hiện khi về bản đồ); nhiều NpcSay liền nhau của một NPC gộp vào một hộp thoại |
| UsePortal 10 | `WorldScreen.UseNearestPortal()`; chưa có nút trong game (checklist 07 mục 17b), tạm dùng menu **Games › Mạng › Qua cổng gần nhất** khi đang Play |

`Games.Core.Net.RemoteCharacter` (bước 3) giữ bản mới nhất của CharacterInfo, Bag (cộng các BagSlots), Equipment,
Durability, Effects. Ở chế độ Online `GameApp` đặt `WorldData.Source = RemoteWorldSource` (Offline: nguồn giả của
`Games.Dev`), nên các cửa sổ HUD không phải sửa:

| HUD | Online |
|---|---|
| Thanh HP/EXP, tiền, cửa sổ Bản thân (chỉ số, tiềm năng, điểm) | CharacterInfo 8. Tiềm năng của server theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực; client là Cường Lực, Nội Lực, Thân Pháp, Thể Lực (`RemoteWorldSource` đổi) |
| Túi đồ | Bag 9 / BagSlots 42 (đúng ô, ô trống là null), độ bền từ Durability 41. Mã 10001–10004 của server là mã 1–4 của game; đồ mẫu 1–4 của server không có trong bảng của game nên client tự dựng định nghĩa (bình dùng được, Kiếm gỗ/Áo vải mặc được) và hiện tên server gửi (`ItemCatalog.Remember`), không hình; độ bền tối đa lấy của server |
| Đồ mặc, hình trên người | Equipment 21: ô của client theo loại món trong catalog |
| Mặc / Cởi / Dùng / Vứt / Sửa / Xếp túi / Cộng điểm | gói 15 / 16 / 14 / 41 / 40 / 42 / 17; trả chuỗi rỗng, cửa sổ Bản thân vẽ lại khi gói server về (`WorldHud.ServerUpdated`), lỗi hiện qua Notice |
| Mở vật phẩm, nhận thư, rao bán ở chợ | "Chưa nối máy chủ" (bước 6) |
| Kỹ năng, cửa hàng NPC | chưa có giao diện trong bản làm lại nên chưa nối (Skills 24, LearnSkill 21, OpenShop 18, Buy 19, Sell 20) |

`Games.Core.Net.RemoteBattle` (bước 4) đổi gói trận của server thành sự kiện của `IBattleSource`; ở chế độ Online
`GameApp` đặt `BattleData.Source = RemoteBattleSource` (Offline: `OfflineBattleSource`), nên `BattleFlow` và màn trận
không đổi cách chạy. Server là chuẩn: bàn, sát thương, nội lực, nộ, viên rơi, đồ rơi đều theo gói server; client chơi lại
viên rơi server gửi (`ListRefill`) trên cùng luật match-3, nên bàn client ra đúng CRC32 server gửi sau mỗi lượt.

| Gói | Client làm gì (chế độ Online) |
|---|---|
| Challenge 11 → BattleStart 17 | bấm quái: gửi Move ngay (bỏ nhịp 100 ms, server so chỗ đứng với điểm sinh của quái, cách tối đa 96 đơn vị) rồi Challenge(mã spawn); hộp VS chờ BattleStart. Server từ chối thì chỉ có Notice: hộp VS tắt, Notice hiện toast. BattleStart tự tới (tỷ thí NPC, spawn 0) cũng mở hộp VS |
| BattleMove 12, BattleSkill 22, UseItem 14 → BattleTurn 18, BattleCast 25, BattleItem 23 | đổi viên, kỹ năng, uống bình (ô túi bên server; bình máu mã 0, 1, bình nội lực 10001, 2). Server gửi lượt mình và mọi lượt quái liền một lúc; lượt quái được giữ và đưa ra từng lượt khi `BattleFlow` xin (`RequestMobMove`), để hoạt cảnh đi đúng thứ tự. Server từ chối (chỉ có Notice; Notice tới lúc chờ chỉ tính là từ chối nếu sau khoảng 0,75 s kết quả chưa về, vì Notice khác như thư thưởng boss cũng tới giữa trận) thì `BattleFlow.Reject()`: đổi viên trả về chỗ cũ, tự đánh không thử lại kỹ năng/bình trong lượt đó |
| BattleSkip 19 | hết giờ lượt: lượt sang bên kia |
| Flee 13 → BattleEnd 20 | Đầu hàng gửi Flee, bỏ các lượt còn lại |
| BattleEnd 20, CharacterInfo 8 | kết quả trận giữ lại tới BattleEnd để có EXP, Xu, đồ rơi; hộp Thưởng lấy cấp/EXP mới từ CharacterInfo server gửi sau trận. Về bản đồ không rắc đồ rơi giả (đồ trên đất của server, bước 5) |

Server chưa có: chat trong trận, điểm phạt khi thua (server không gửi EXP bị trừ), đồng hồ lượt theo giờ server (client
đếm 30 s từ lúc nhận gói nên chậm hơn server một chút).

`Games.Core.Net.RemotePlayers` (bước 5) giữ người chơi khác trong khu, khu đang đứng, danh sách khu và đồ trên đất;
gói Map xoá người và đồ của chỗ cũ, gói Players là cả danh sách mới (vào bản đồ, qua cổng, đổi khu):

| Phần | Online |
|---|---|
| Người chơi khác trên bản đồ | `RemoteWorldSource.Players` trả `RemotePlayerFeed`: so danh sách mỗi khung hình ra vào/đi/ra cho `MapPlayerLayer` (Players 50, PlayerEnter 51, PlayerLeave 52, PlayerMove 53, PlayerUpdate 54, PlayerLook 57). Server gửi chỗ chân, đổi sang góc trái/đỉnh của `MapPlayer`; người đang trong trận bị ẩn (như game gốc); hình theo ngoại hình, đồ và thú đang mặc, đổi đồ thì dựng lại hình tại chỗ ([Đồ người khác](../docs/app/map-players.md#đồ-người-khác)) |
| Chat | `WorldHud.ChatHandler`: Lân cận → kênh 0, Thế giới → kênh 1 (Chat 50); tin hiện khi server gửi lại (Chat 55), kênh 2 của server vào tab Hệ thống; tin tới lúc không ở bản đồ thì giữ lại tối đa 50 tin. Sứ quân, Riêng: "Chưa nối máy chủ" |
| Khu vực | mở cửa sổ thì gửi ZoneList 180, Zones 180 điền dân số và độ đông (2 là chữ đỏ); bấm khu thì `WorldHud.ZoneHandler` gửi ZoneSwitch 181, khu đổi khi server trả Zone 181 (cũng tới ngay sau Map) |
| Đồ trên đất | GroundList 100 / GroundAdd 101 / GroundRemove 102 vào `RemotePlayers.Ground`, `PickUp(id)` gửi PickUp 100; chưa vẽ lên bản đồ |

`Games.Core.Net.RemoteWelfare` (bước 6) gửi mã quà tặng (GiftCode 123) và nhận kết quả (GiftCodeResult 123). Tab Giftcode
chạy theo `GiftCodeBox` (luật của `com.g.g.sqn` game gốc, [hud-windows.md](../docs/app/hud-windows.md#giftcode-nhập-mã)):
ô trống báo lời đỏ, đang chờ hay 2 s sau kết quả thì nút mờ, lời server thay dòng "Phần thưởng…" (xanh khi được, đỏ khi
không), được thì xoá ô; quà vào hòm thư (hòm thư chưa nối).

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
chỉ số, túi, đồ mặc, độ bền, và thao tác HUD thành gói.

## Build trên CI

Workflow `.github/workflows/game.yml` ("Game" trong tab Actions) chạy khi push lên `main` có đổi `games/Assets`,
`games/Packages`, `games/ProjectSettings`; chạy tay được (Run workflow).

| Job | Làm gì |
|---|---|
| Net | `dotnet test games/dotnet/NetTests` (lớp mạng), gồm vector byte chung với server và đăng ký/đăng nhập/tạo nhân vật trên game server build từ chính commit (kho bộ nhớ) |
| Build | GameCI (`game-ci/unity-builder`, Unity 2022.3.62f3 trong Docker trên runner Linux) gọi `Games.EditorTools.CiBuild.Build` cho Android, Windows 64 bit, macOS, mỗi nền tảng hai bản: **production** (Online, server `GAME_SERVER_URI_PRODUCTION`, mặc định `tcp://game.anhhungloanthe.com:7777`) và **dev** (`CLLT_MOCK`: có dữ liệu giả, mặc định Offline, đổi sang server `GAME_SERVER_URI_DEV`, mặc định `tcp://game-dev.anhhungloanthe.com:17777`; tên "Anh Hùng Loạn Thế Dev", bundle id `.dev`). Cache `games/Library` theo nền tảng |
| macOS | runner Linux không ký được: đổi file chạy sang tên không dấu rồi ký ad-hoc (`codesign --sign -`) trên runner macOS, nén bằng `ditto` |
| Release | chỉ trên `main`, sau Net, Build, macOS: release `game-v<phiên bản>` (không đánh dấu Latest) gồm `AnhHungLoanThe-<nền tảng>-<phiên bản>` và `AnhHungLoanThe-Dev-<nền tảng>-<phiên bản>` (`.apk`, `.zip`); tạo xong thì **xoá mọi release và tag `game-v*` cũ**, chỉ giữ bản mới nhất. Cần secret `GAME_RELEASE_TOKEN` (fine-grained, Contents read and write trên repo này): `GITHUB_TOKEN` của repo bị từ chối tạo release (HTTP 403) |
| Repo tải game | cũng trên `main`, đăng lên repo công khai `anhhungloanthe/anhhungloanthe-release` (secret `GAME_PUBLIC_RELEASE_TOKEN`): trước hết dữ liệu tải sau vào release `assets-<nền tảng>-<đời>` (mục [Dữ liệu tải sau](#dữ-liệu-tải-sau)), rồi ba bản thường với tên cố định (`AnhHungLoanThe-Android.apk`, `-Windows.zip`, `-macOS.zip`) thành release `v<phiên bản>` đánh dấu Latest, và xoá mọi release `v*` cũ. Nút tải trên web trỏ vào `releases/latest/download/<file>` nên không phải sửa web khi ra bản mới |

`CiBuild` (`Assets/Games/Editor/CiBuild.cs`) chỉ đặt cho lần build trên CI, không đổi ProjectSettings trên máy:

- tên game `Anh Hùng Loạn Thế`, bundle id `com.anh.hung.loan.the.org` (mọi nền tảng; ProjectSettings cũng đặt id này cho Android, iOS, Standalone nên build trên máy cùng id), phiên bản `0.1.<số lần chạy workflow>`; bản dev thêm
  hậu tố ` Dev` / `.dev` và define `CLLT_MOCK`;
- `-flavor dev|production`, `-serverUri tcp://host:port` (qua `customParameters`): ghi `Resources/NetConfig.json`;
- Android: IL2CPP, ARM64 + ARMv7, API 24 (Android 7.0) trở lên vì Firebase, APK, versionCode = số lần chạy, ký bằng
  keystore riêng của game (không dùng chung khoá của app Tauri), kèm file symbols IL2CPP cho Crashlytics. Thiếu keystore
  thì ký bằng khoá debug và ghi cảnh báo;
- Windows, macOS: Mono, cửa sổ 1280×720 như **Games → Build macOS**. Bản macOS chưa notarize: lần đầu mở phải chuột phải ›
  Open;
- trước bản cài, build dữ liệu tải sau (`ContentBuild.Build`) ra `ServerData/<nền tảng>`; `-contentUrl <url>` đổi chỗ để
  dữ liệu (thử trên máy, `http://` thì bản đó cho phép tải qua http thường).

## Dữ liệu tải sau

Các bộ ảnh lớn (bản đồ, quái, nhân vật, hiệu ứng, HUD, vật phẩm: hơn 300 MB ảnh gốc) không nằm trong bản cài mà tải khi
mở game, bằng Addressables (`com.unity.addressables`).

- Mười bộ ảnh ở `Assets/Games/Content/` (`AttackArt`, `BattleArt`, `CharacterCreateArt`, `CharacterExtraArt`,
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
- Ảnh trong gói nén cho GPU (`ProjectTools`, `CompressArt`): **ASTC 4×4** cho Android, **BC7** cho Windows/macOS (font
  để nguyên). Bản PC tải 164 MB thay vì 218 MB, ảnh chiếm RAM ít hơn khoảng 4 lần.
- Gói được mã hoá **AES-128-CTR** (`ContentCrypto`; nonce từ tên gói, không thêm byte, đọc nhảy chỗ được) ngay sau khi
  build, như game gốc mã hoá ảnh bằng AES với khoá trong lib: chỉ chặn công cụ đọc gói có sẵn, không chặn người dịch
  ngược app. Khoá: secret `GAME_CONTENT_KEY` (32 ký tự hex), CI sinh `Runtime/App/ContentKey.Build.cs` (không commit)
  trước khi build; không có secret thì dùng khoá dev trong code (ai đọc repo cũng thấy).
- App tự tải gói vào kho riêng (`ContentCache`, `persistentDataPath/content/<đời>-<mã khoá>`) chứ không qua cache của
  Addressables: mỗi gói tải về, giải mã, chuyển sang **LZ4** kèm kiểm CRC (`AssetBundle.RecompressAssetBundleAsync`), mã
  hoá lại rồi mới đổi tên vào kho; kho chiếm khoảng gấp đôi lúc tải (LZ4) nhưng nạp nhanh. Nạp bằng
  `EncryptedBundleProvider` qua luồng giải mã (`ContentCrypto.DecryptStream`), không bung gói ra đĩa. Gói nạp không được
  thì bị xoá để Thử lại tải lại. Log ghi thời gian từng bước mỗi gói (`ContentCache: … tải …s, giải mã …s, LZ4 …s`).
- Chỗ để: release `assets-<nền tảng>-<đời>` (`Android`, `StandaloneWindows64`, `StandaloneOSX`) của repo tải game,
  `ContentSpec.RemoteUrl`. Đời (`ContentSpec.Generation`, hiện `g2`: gói mã hoá): đổi kiểu dữ liệu của bộ ảnh (thêm lớp, đổi hay bỏ
  trường đang dùng) thì tăng đời; CI đăng sang release mới, app cũ vẫn đọc release cũ.
- Màn khởi động (`ContentUpdater`, `SplashScreen`) làm như bước tải dữ liệu của game gốc (`com.mh.c.sqd`, `com.d.sqa`,
  đọc từ lib, docs/app/loading-screen.md):
  - Hỏi danh mục mới, tính phần còn thiếu; lúc này chỉ có nền, khung tải ẩn. Mất mạng mà máy đã nạp xong dữ liệu lần
    nào thì chơi tiếp bằng dữ liệu đó.
  - Thiếu thì hộp hỏi kiểu `sqam` (như hộp OK/Hủy): "Cần tải dữ liệu game!" (hay "Phát hiện có bản cập nhật mới!" khi
    máy đã có dữ liệu cùng đời), "Dung lượng cần tải: 12,04 MB", nút **Đồng ý** / **Từ chối**; từ chối thì thoát game.
  - Đang tải: khung tải (`UiLoadingBox`) có chữ "Đang tải dữ liệu...", thanh tiến trình rộng 360 (viên xanh `scroll-e`,
    núm và phần còn lại xanh nhạt `scroll-d`) và chữ cam `33%  (0,33/1,00 MB)` (`ContentSpec.PercentText`). Thanh tính cả
    phần xử lý sau khi tải mỗi gói (tải 60%, giải mã 10%, LZ4 20%, mã hoá lại 10%), nên vẫn nhích lúc đang chuyển LZ4.
    Không nhận thêm byte nào trong 30 giây thì tính một lần tải hỏng (thử lại tối đa 3 lần).
  - Lỗi: hộp "Không thể kết nối tới máy chủ…" kèm mã lỗi (`M-H404`, `M-DNS`, `M-TO`, `M-CONN`, `M-SSL`, `M-NET`), hay
    "Tải dữ liệu thất bại…", nút **Thử lại** / **Thoát**. Gói đã tải xong được giữ, Thử lại chỉ tải phần còn thiếu.
  - Xong thì nạp mười bộ ảnh vào bộ nhớ (khung tải "Đang nạp dữ liệu..." và `3/10`; game gốc không có bước này nên chữ
    là của bản làm lại) rồi sang màn đăng nhập. Lần sau chỉ tải gói đã đổi (tên gói có mã băm).
  - Trước khi tải xong, khung tải và các hộp vẽ bằng bộ ảnh khởi động `Resources/BootArt` (vài ảnh trong
    `ContentSpec.BootKeys` cùng ba font, `ContentBuild` chép từ `HudArt`), `Hu.Art` dùng bộ này tới khi có `HudArt` đầy đủ.
  - Khác game gốc: tải hỏng mà máy còn dữ liệu cũ thì game gốc chơi tiếp bằng dữ liệu cũ, ở đây báo lỗi (danh mục đã
    đổi, gói cũ không còn khớp).
- CI đăng gói `.bundle` trước, danh mục `.json` rồi `.hash` sau cùng, rồi xoá gói không còn dùng.

Secret của repo: `UNITY_LICENSE` (nội dung `/Library/Application Support/Unity/Unity_lic.ulf` sau khi Unity Hub ›
Settings › Licenses › Add › Get a free personal license; hạn ghi trong file, hết hạn thì lấy lại), `UNITY_EMAIL`,
`UNITY_PASSWORD`, `GAME_ANDROID_KEYSTORE_B64`, `GAME_ANDROID_KEYSTORE_PASSWORD`, `GAME_ANDROID_KEY_ALIAS`,
`GAME_ANDROID_KEY_PASSWORD` (keystore gốc ở `~/.android-keys/ahlt-game-release.jks` trên máy tạo, cần sao lưu),
`GAME_CONTENT_KEY` (khoá mã hoá dữ liệu tải sau; đổi khoá thì máy người chơi tải lại toàn bộ). Firebase (mục [Báo crash](#báo-crash)):
`GAME_FIREBASE_ANDROID_JSON`, `GAME_FIREBASE_IOS_PLIST`, `GAME_FIREBASE_SERVICE_ACCOUNT` (không bắt buộc).

## Báo crash

Bản thường trên Android gửi crash về **Firebase Crashlytics** (project Firebase `anh-hung-loan-the`, app
`com.anh.hung.loan.the.org`). Editor, bản Dev và bản Windows/macOS không gửi (Crashlytics không chạy trên PC; bundle id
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
- Thử đường gửi mà không làm game crash: `adb shell am start -n com.anh.hung.loan.the.org/com.unity3d.player.UnityPlayerActivity --es crashlytics_test 1`
  gửi một lỗi non-fatal "Crashlytics test"; Firebase console › Crashlytics thấy sau vài phút.
- Symbols: `CiBuild` xuất `*.symbols.zip` (IL2CPP, public) cạnh APK; CI tải lên bằng `firebase crashlytics:symbols:upload`
  nếu có secret `GAME_FIREBASE_SERVICE_ACCOUNT` (khoá JSON của service account có vai trò Firebase Crashlytics Admin),
  không có thì crash native chỉ có địa chỉ, lỗi C# vẫn đủ stack trace.
- iOS: đã có `GoogleService-Info.plist` (secret `GAME_FIREBASE_IOS_PLIST`) và phần iOS của gói, chưa có job build iOS
  (cần tài khoản Apple Developer, runner macOS, Xcode; Firebase 14 dùng Swift Package Manager).

## Các màn hình hiện có

| Màn | Làm gì |
|---|---|
| Khởi động | Tên game (hoặc logo), thanh tải; hỏi và tải dữ liệu tải sau ([Dữ liệu tải sau](#dữ-liệu-tải-sau)) |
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
    Net/                      Lớp mạng: khung gói, GameConnection, PacketRouter, mã gói (mục "Kết nối server")
  Runtime/
    App/GameApp.cs            Điểm vào, chuyển màn, lưu tài khoản ra file
    UI/
      Kit/                    UiKit (dựng phần tử), Theme + ThemeLoader (hình thật), UiSpec (kích thước chung)
      Framework/UiScreen.cs   Lớp cha của mọi màn: dựng một lần, hiện/ẩn, Tab/Enter
      Common/                 Phần dùng chung giữa các màn (CharacterPreview)
      Screens/                Mỗi màn một thư mục: <Tên>Screen.cs, và <Tên>Spec.cs nếu có số đo riêng
        Splash/  Auth/ (khung, logo, nút thoát dùng chung cho đăng nhập/đăng ký)
        Login/  Register/  CharacterCreate/  Lobby/  World/  Battle/ …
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
