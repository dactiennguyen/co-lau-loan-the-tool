# Nối client Unity với server, giữ chế độ chơi không cần server

Plan cho mục 1–2 của [roadmap](roadmap.md) (mốc 5). Viết 02/12/2026 từ khảo sát code `games/` và giao thức trong
[game-server/README.md](../../game-server/README.md#giao-thức-phiên-bản-1).

**Tiến độ:**

- **Bước 0 xong 02/12:** lớp mạng (`Games.Core.Net`), chọn chế độ Offline/Online theo URI (menu Games › Mạng trong
  Editor, nút "Chế độ: …" ở màn Đăng nhập của Editor và bản dev), kết nối thử, hai loại bản build dev/production, vector
  byte Rust ↔ C# (`game-server/tests/vectors/protocol.txt`).
- **Bước 1 xong 02/12** (chưa thử bằng tay trong Play mode, chỉ qua test với server thật): `RemoteAuthService` đăng ký,
  đăng nhập, tạo nhân vật, vào game trên server; lỗi luật server hiện trên form; Online thì `skipValidation` không có
  tác dụng; mất kết nối khi đã đăng nhập thì về màn Đăng nhập kèm lý do; Đăng xuất đóng kết nối. Bảng lựa chọn nhân
  vật của server sửa cho cùng số lựa chọn với Unity (5 khuôn mặt, 3 kiểu tóc, 15 màu tóc).
- **Bước 2 phần lớn xong 02/12** (chưa thử bằng tay trong Play mode; test với server thật và test giao diện):
  `RemoteWorld` nhận Map (vào game, qua cổng), Position, Mobs, NpcSay, Quests, QuestDone, Notice; gửi Move (khi đổi,
  tối đa mỗi 100 ms), TalkNpc, NpcChoose (nút của hộp thoại NPC, menu con vẽ lại trong cùng hộp thoại), UsePortal. Online: bản đồ và chỗ đứng theo server, server từ chối Move thì kéo nhân vật
  về, quái theo gói Mobs (mã spawn, ẩn khi chưa hồi sinh; hình theo tên, vẫn tự đi qua lại như Offline), bấm NPC gửi
  TalkNpc rồi hiện lời server, nhiệm vụ đầu của gói Quests lên bảng nhiệm vụ HUD, Notice và QuestDone hiện toast.
  **Còn:** nút qua cổng trong game (checklist gameplay 07 mục 17b: nút "Vào" theo binary; tạm có menu Editor
  Games › Mạng › Qua cổng gần nhất), nhiệm vụ phụ/nhiều nhiệm vụ trên HUD, chỗ đứng của quái trong `world.toml` (đang
  tạm).
- **Bước 3 phần lớn xong 02/12** (chưa thử bằng tay trong Play mode; test với server thật và test HUD):
  `RemoteCharacter` giữ CharacterInfo, Bag (+ BagSlots), Equipment, Durability, Effects; `RemoteWorldSource` thay nguồn
  giả của HUD ở chế độ Online: HP, EXP, tiền, điểm tiềm năng/kỹ năng, tiềm năng, bảng chỉ số, túi (đúng ô), đồ mặc, độ
  bền, hình đồ trên người theo server; Mặc, Cởi, Dùng, Vứt, Sửa, Xếp túi, Cộng điểm gửi gói 15, 16, 14, 41, 40, 42, 17
  (kết quả về bằng gói server, lỗi bằng Notice); cửa sổ Bản thân tự vẽ lại khi server gửi. Cây kỹ năng nối 02/12:
  Skills 24 vào tab Kỹ năng (cấp đã học, kỹ năng chưa học cấp 0), "Nâng cấp" gửi LearnSkill 21 (một gói một cấp), giữ ô
  đang chọn khi cửa sổ vẽ lại; vector `c2s LearnSkill`, `s2c Skills`. **Còn:** cửa hàng NPC (OpenShop 18/Shop 22, Buy 19, Sell 20) vì bản làm lại chưa có giao diện;
  Effects (x2 EXP) chưa hiện; chỉ số riêng của từng món (server không gửi trong Bag); Mở vật phẩm, thư, chợ báo "Chưa nối
  máy chủ" (bước 6). Nhân vật mới vào tay trắng (`start_items = []` từ 02/12), đánh quái và boss cấp thấp để ra đồ.
  Đồ mẫu mã 1–4 của server (Bình máu nhỏ, Bình nội lực nhỏ, Kiếm gỗ, Áo vải) không có trong bảng vật phẩm của game:
  client tự dựng định nghĩa (dùng được, mặc được) và hiện tên server gửi, không có hình.
- **Bước 4 phần lớn xong 02/12** (test với server thật: đánh hết một trận với Gà Điên, 107 lượt kết quả, 51 lần CRC bàn
  khớp; bị từ chối kỹ năng chưa học; Đầu hàng; chưa thử bằng tay trong Play mode): `RemoteBattle` + `RemoteBattleSource`
  thay trận giả ở chế độ Online, `BattleFlow`/màn trận không đổi. Vector byte cho 14 gói trận (chuỗi lượt liên tiếp trên
  cùng một bàn: lượt mình, lượt quái, kỹ năng phá ô, lượt cuối, xếp lại bàn), client chơi lại viên rơi ra đúng CRC của
  server. **Còn / cần quyết:** server chỉ cho thách đấu khi đứng cách điểm sinh cố định của quái tối đa 96 đơn vị, còn
  quái trên client tự đi qua lại theo làn nên bấm quái ở xa điểm sinh bị từ chối ("quá xa"): server nên so theo làn của
  quái, hay nới khoảng cách; điểm phạt khi thua (server không gửi EXP bị trừ); đồng hồ lượt (server tính từ lúc gửi);
  chat trong trận; lên nhiều cấp trong một trận thì hộp Thưởng chỉ có mốc EXP của cấp cuối; đồ rơi trên đất chưa vẽ
  (bước 5).
- **Bước 5 phần lớn xong 02/12** (thử trong Play mode với một bot cùng khu trên server Local; test với server thật hai
  nhân vật): `RemotePlayers` giữ người chơi khác trong khu, chat, khu, đồ trên đất; `RemotePlayerFeed` thay người giả trên
  bản đồ ở chế độ Online (người đang trong trận ẩn như game gốc; hình chỉ theo ngoại hình vì server chưa gửi đồ mặc của
  người khác). Chat Lân cận và Thế giới gửi qua `WorldHud.ChatHandler` (không sửa thẳng `HudState`), tin hiện khi server
  gửi lại; kênh 2 của server vào tab Hệ thống. Mở cửa sổ Khu vực thì xin danh sách (100 khu, dân số, độ đông), bấm khu
  thì gửi ZoneSwitch, khu đổi khi server trả Zone. **Còn:** vẽ đồ trên đất và nhặt (`RemotePlayers.Ground`, `PickUp` đã
  có; chờ REA hình đồ rơi của game gốc và trận bước 4 để có đồ rơi); đồ mặc, cánh, thú cưng của người khác (server chưa
  gửi); game gốc mở cửa sổ Khu vực trước hay chờ danh sách rồi mới mở: OPEN.
  **Sẽ làm (người dùng dặn 02/12): bong bóng chat trên đầu.** Game gốc: người trong khu nói (`s2c/1174` id + chữ đã
  che) thì hiện bong bóng trên đầu người đó 65 tick (2,6 s), hàng đợi 5 câu, ba kiểu mình / người khác / cùng sứ quân;
  bóng của mình cũng vẽ từ chữ server gửi lại ([09-players-chat](../app/events/09-players-chat.md#c2s-1174),
  `docs/app/map-players.md` › Bóng chat trên bản đồ ở nhánh integ-gameplay). Phần vẽ (`ChatBubble`, `ChatBubbleView`,
  `MapView.Say`) chỉ có ở nhánh integ-gameplay, lấy tin từ `WorldHud.ChatSent` và người giả. Khi integ-gameplay vào
  main: `WorldScreen.OnChat` kênh Map gọi `MapView.Say(id người nói, chữ)`, tin của mình thì `MapView.HeroSpeaker`;
  Online bỏ bóng hiện ngay từ chữ đã gõ. OPEN: bản 1.1.2 có đưa tin Lân cận vào cửa sổ chat không (đo 01/11 thấy không
  vào bảng Tin nhắn).

- **Bước 6, mã quà tặng xong 02/12** (test với server thật: mã không có bị từ chối): `RemoteWelfare` gửi GiftCode 123,
  nhận GiftCodeResult 123; tab Giftcode theo `com.g.g.sqn` của game gốc (REA 02/12,
  [hud-windows.md](../app/hud-windows.md#giftcode-nhập-mã)). **Còn:** gói 1277 game gốc gửi sau khi nhập được (chưa rõ);
  danh sách mã bên phải (game gốc có trang `< n / N >`, server chưa có gói); quà vào hòm thư nhưng hòm thư chưa nối.

Chi tiết: [games/README.md › Kết nối server](../../games/README.md#kết-nối-server).

## Mục tiêu

- Client chơi được với server thật, nối dần **từng phần** (đăng nhập → bản đồ → nhân vật → trận → nhiều người → hệ
  thống khác). Phần nào chưa nối vẫn chạy bằng dữ liệu giả, không chặn phần đã nối.
- **Giữ chế độ Offline**: chạy trong Editor và trong bản build thử mà không cần server, để thử giao diện, chụp màn hình
  (mock-ui), chạy test EditMode. Mọi tính năng mới phải chạy được ở cả hai chế độ.
- Bản phát hành cho người chơi chỉ có chế độ Online.

## Hiện trạng (khảo sát 02/12)

| Phần | Lấy dữ liệu từ | Đã có interface? |
|---|---|---|
| Đăng nhập, đăng ký, tạo nhân vật | Offline: `LocalAuthService` + `FileAccountStore`; Online: `RemoteAuthService` (bước 1) | có: `IAuthService` |
| Bản đồ, NPC, cổng | Offline: `Resources/OfflineMap.bytes`; Online: gói Map qua `RemoteWorld` (bước 2) | có: `RemoteWorld` |
| Quái trên bản đồ, hình NPC, lời thoại | Offline: `MapEntityArt` + `System.Random(map.id)`; Online: gói Mobs, NpcSay (hình vẫn từ `MapEntityArt`) | có: `MapEntityLayer.SetServerMobs`, `TalkOverride` |
| Người chơi khác | `Dev/MockPlayers` qua `IPlayerFeed` | có |
| HUD (chỉ số, trang bị, túi, nhiệm vụ, thư, chợ, danh hiệu, phúc lợi, xếp hạng, bạn bè…) | Offline: `Dev/MockWorldSource`; Online: `RemoteWorldSource` (chỉ số, túi, đồ mặc từ server, phần còn lại từ nguồn giả) | có: `IWorldDataSource` |
| Trận đấu | `Dev/OfflineBattleSource` + `Dev/OfflineBattle` (tự tính sát thương, máu, nước của quái) | có: `IBattleSource` |
| Chat thế giới, xoá bạn, đeo danh hiệu | sửa thẳng `HudState` trong cửa sổ, không qua interface | chưa |
| Mạng | `Games.Core.Net` (bước 0): `GameConnection`, `NetClient`, `PacketRouter`, `NetRequests` | có |

Hai chỗ cần sửa trước:

- `Services.Local(...)` là chỗ duy nhất dựng dịch vụ và đang gắn cứng chế độ Local.
- Assembly `Games.Dev` (toàn bộ dữ liệu giả) chỉ build khi `UNITY_EDITOR || CLLT_MOCK`. Bản build CI hiện không đặt
  `CLLT_MOCK` nên **bản cài trên GitHub Releases không có dữ liệu giả**: HUD trống, trận không bắt đầu.

## Thiết kế

### Chế độ và nơi chọn

```text
enum NetMode { Offline, Online }
Endpoint: Local 127.0.0.1:7777 | Dev game-dev.anhhungloanthe.com:17777 | Production game.anhhungloanthe.com:7777
```

- `Services.Create(mode, endpoint)` thay cho `Services.Local`. Offline: `LocalAuthService` + nguồn giả của `Games.Dev`
  như hiện nay. Online: `RemoteAuthService`, `RemoteWorldSource`, `RemoteBattleSource`… dùng chung một `GameConnection`.
- Chọn ở màn Khởi động/Đăng nhập: một nút nhỏ "Chế độ: Offline / Local / Dev" chỉ hiện khi build có `CLLT_MOCK`
  (Editor luôn có). Nhớ lựa chọn trong PlayerPrefs. Bản production không có nút, luôn Online tới Production.
- Hai loại bản build trên CI (`.github/workflows/game.yml`): **dev** (đặt `CLLT_MOCK`, mặc định Offline, đổi được sang
  Dev server) và **production** (không `CLLT_MOCK`, chỉ Online). `CiBuild` nhận thêm tham số `-flavor dev|production`
  và đặt `scriptingDefineSymbols` tương ứng.
- Chế độ Online, tính năng chưa nối: dùng tạm nguồn giả nếu build có `CLLT_MOCK`, nếu không thì cửa sổ báo "Chưa có"
  như toast "Chưa nối máy chủ" hiện nay. Mỗi nguồn dữ liệu chọn riêng (ví dụ đã nối Auth + Map nhưng trận vẫn giả), nên
  nối dần được.

### Lớp mạng (trong `Core`, không phụ thuộc Unity, test được bằng `dotnet test`)

- `FrameCodec`: khung `[u32 BE N][u16 BE opcode][N−2 byte]`, kiểm tra `2 ≤ N ≤ 65 536`, dùng lại
  `PacketReader`/`PacketWriter`.
- `GameConnection`: `TcpClient` (sau này bọc `SslStream` hoặc đổi sang WebSocket, xem mục TLS), một luồng đọc riêng đẩy
  gói vào hàng đợi, ghi qua một hàng đợi gửi, gửi `Hello` (phiên bản 1) đầu tiên, `Ping` như game gốc: ngoài bản đồ mỗi 2 s, trên bản đồ mỗi 30 s, đo Ping theo captures/evidence-ping-0212/README.md (server đóng sau 60 s
  im lặng), báo `Disconnected(lý do)` (gói `Kicked` 56, `Error` 255, đứt mạng).
- `Messages/`: mỗi opcode một kiểu C# với `Read`/`Write`, tên giống bảng gói trong README server.
- `PacketRouter`: opcode → handler. Phía Unity, `GameApp.Update` gọi `NetSession.Pump()` rút hàng đợi để mọi handler chạy
  trên luồng chính; các `Remote*Source` đăng ký handler và bắn đúng event mà màn hình đang nghe từ nguồn giả.

### Giữ giao thức hai phía khớp nhau

- Thêm một test Rust trong `game-server` xuất **vector byte** của từng gói (giá trị mẫu → byte) ra
  `game-server/tests/vectors/protocol.txt`; test C# đọc cùng file, giải mã rồi mã hoá lại phải ra đúng byte. Đổi gói ở server
  mà quên client thì test C# đỏ.
- Test tích hợp trên CI: job Net của `game.yml` build game-server của chính commit (kho bộ nhớ) rồi `dotnet test` một
  bộ test dùng kết nối thật: đăng ký, đăng nhập, tạo nhân vật, vào game (đã có từ bước 1), rồi đi, qua cổng, đánh một
  trận ở các bước sau.
- Test EditMode của Unity vẫn chạy ở chế độ Offline, không cần server.

### Server là chuẩn, client chỉ hiển thị

Ở chế độ Online, server tính mọi thứ (sát thương, rơi đồ, quái đi, nước của quái); client gửi ý định và vẽ kết quả.
`BattleFlow` đã chỉ áp `MoveResult` nên giữ nguyên; `OfflineBattle` chỉ còn là "server giả" cho chế độ Offline. Vị trí
quái, lời thoại NPC, danh sách NPC lấy từ server thay cho `System.Random(map.id)`.

## Các bước (mỗi bước là một lần commit, Offline luôn chạy được)

| Bước | Gồm | Gói (opcode) | Xong khi |
|---|---|---|---|
| **0. Chuẩn bị** | `NetMode`, `Services.Create`, nút chọn chế độ, hai loại bản build (dev có `CLLT_MOCK`); `FrameCodec`, `GameConnection`, `PacketRouter`, `NetSession`/`NetClient`; vector byte Rust ↔ C#; sửa README `games/` (màn Chọn máy chủ không còn) và kiểm `dotnet test` (19 file test dùng Unity đang bị đưa vào project dotnet) | Hello 1/Welcome 1, Ping 4/Pong 4, Error 255, Kicked 56 | bản dev trên Releases chạy Offline đủ HUD và trận; test nối server bắt tay được |
| **1. Tài khoản** | `RemoteAuthService : IAuthService`; Online thì tắt `skipValidation`; lỗi server hiện trên form | Register 2, Login 3, CharacterOptions 6, CreateCharacter 7, EnterGame 5 → RegisterResult, LoginResult, CharacterOptions, CreateResult, EnterResult | đăng ký, đăng nhập, tạo nhân vật trên server Local và Dev |
| **2. Bản đồ** | nguồn bản đồ (file offline / gói Map); vị trí mình; đi; qua cổng; quái từ server; nói chuyện NPC; nhiệm vụ | Map 14, Position 15, Move 9, UsePortal 10, Mobs 16, TalkNpc 8/NpcSay 11, Quests 10, QuestDone 12, Notice 13 | đi khắp 13 bản đồ, nhận và nộp nhiệm vụ trên server |
| **3. Nhân vật, túi đồ** | `RemoteWorldSource` cho phần nhân vật của HUD; cộng điểm, mặc/cởi, dùng đồ, cửa hàng, học kỹ năng | CharacterInfo 8, Bag 9, Equipment 21, Skills 24, Effects 40, Durability 41, BagSlots 42; AddPoints 17, Equip 15, Unequip 16, UseItem 14, OpenShop 18/Shop 22, Buy 19, Sell 20, LearnSkill 21, Repair 40, DropItem 41, SortBag 42 | chỉ số, túi, trang bị khớp với admin |
| **4. Trận đấu** | `RemoteBattleSource : IBattleSource`; client chỉ hoạt cảnh | Challenge 11, BattleMove 12, BattleSkill 22, Flee 13 → BattleStart 17, BattleTurn 18, BattleSkip 19, BattleEnd 20, BattleItem 23, BattleCast 25 | đánh quái, thắng/thua, nhận EXP và đồ rơi; kết quả khớp lịch sử trận trong admin |
| **5. Nhiều người** | `RemotePlayerFeed : IPlayerFeed`; chat thế giới qua interface (bỏ sửa thẳng `HudState`); đồ trên đất; chia khu | Players 50, PlayerEnter 51, PlayerLeave 52, PlayerMove 53, PlayerUpdate 54, Chat 50/55, GroundList 100–102, PickUp 100, ZoneList 180/ZoneSwitch 181 | hai client thấy nhau đi, chat, nhặt đồ, đổi khu |
| **6. Các hệ thống** | mỗi hệ một commit: thư, chợ, bạn bè (xoá bạn qua interface), xếp hạng, phúc lợi, mã quà, hằng ngày, boss, thợ rèn, chế tạo, mở vật phẩm, xem chi tiết đồ | 60–61, 70–72, 80–87, 90–95, 110–115, 120–123, 130–131, 140–141, 150–152, 160–161, 170–173 | từng cửa sổ hết toast "Chưa nối máy chủ" |
| **7. Phát hành** | TLS cho cổng game; tự nối lại khi rớt mạng; bản production bỏ `LocalAuthService`; màn tải asset và kiểm phiên bản (Addressables, roadmap mục 13) | | người chơi ngoài Internet vào được an toàn |

Mỗi bước: thêm interface (nếu chưa có), thêm bản Remote, **giữ và cập nhật bản giả trong `Games.Dev`** cho khớp gói mới,
test (vector byte, tích hợp với server, EditMode Offline), rồi cập nhật bảng hiện trạng ở trên.

## Cần quyết trước khi làm

1. **Cổng game:** đã mở (02/12): `.github/scripts/deploy-vps.sh` đặt `GAME_BIND_IP=0.0.0.0` và `GAME_PORT` (production
   7777, dev 17777) trong `.env` của máy chủ, mở ufw/firewalld nếu đang bật. Chưa có TLS (mục 2): mật khẩu đi dạng chữ
   thường.
2. **TLS** (bước 7, nhưng ảnh hưởng `GameConnection`): giữ TCP và thêm TLS ở Caddy (`caddy-l4`), hay đổi sang WebSocket
   `wss://` qua Cloudflare (chống DDoS, giấu IP, chạy được WebGL). Lớp mạng viết sau một interface `ITransport` để đổi
   được mà không sửa phần gói.
3. **Chế độ Offline trong bản dev phát cho người thử:** mặc định Offline hay Dev server.

## Phối hợp

`games/` đang có phiên c1 làm gameplay (đối chiếu binary). Các bước trên đụng `Runtime/App`, `Core/Net`, `Dev/` và một
số cửa sổ HUD; làm trong worktree riêng, mỗi bước rebase lên `main` trước khi gộp, tránh sửa cùng file với c1 cùng lúc.
