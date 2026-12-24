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
  đang chọn khi cửa sổ vẽ lại; vector `c2s LearnSkill`, `s2c Skills`. Cửa hàng NPC nối 02/12 (chưa thử bằng tay): cửa sổ
  `com.g.e.sqhr` theo REA (captures/evidence-shop-0212/README.md, `HudShopSpec`, `ShopWindow`); bấm dòng cửa hàng của Lái
  Buôn, Bà Tư Hạnh (server trả "chưa mở" cho NpcChoose) thì client gửi OpenShop 18, gói Shop 22 mở đúng cửa hàng vừa bấm
  với tên bảng của game gốc; Mua: trang bị mua 1 cái luôn, món chồng được hỏi số lượng (`sqhz`, tối đa
  `max(1, min(chồng, tiền ÷ giá))`), gửi Buy 19, hộp chờ 10 giây tới Notice; tiền vẽ theo HUD; Offline bán hàng giả chép
  từ world.toml. Vector `c2s OpenShop`, `c2s Buy`, `c2s Sell`, `s2c Shop`. **Còn:** Sell 20 chỉ có gói (game gốc không có
  cửa sổ bán cho NPC, giao diện chờ quyết); Đổi lượng (KimMenu 114/115) chưa nối. Effects (x2 EXP): ngôi sao "x2" và giờ còn lại dưới khung nhân vật từ 03/12 (`HudEffects`, [hud-windows](../app/hud-windows.md#ngôi-sao-x2-exp)). Chỉ số riêng của từng món: xong 03/12 (mọi bản ghi món mang dòng chỉ số, giao thức 3). Mở vật phẩm,
  thư, chợ, Pháp sư nối ở bước 6 (dưới). Nhân vật mới vào tay trắng (`start_items = []` từ 02/12), đánh quái và boss cấp thấp để ra đồ.
  Đồ mẫu mã 1–4 của server (Bình máu nhỏ, Bình nội lực nhỏ, Kiếm gỗ, Áo vải) không có trong bảng vật phẩm của game:
  client tự dựng định nghĩa (dùng được, mặc được) và hiện tên server gửi, hình lấy món gần nghĩa (`ItemSpec.SampleIcon`, 16/12).
- **Bước 4 phần lớn xong 02/12** (test với server thật: đánh hết một trận với Gà Điên, 107 lượt kết quả, 51 lần CRC bàn
  khớp; bị từ chối kỹ năng chưa học; Đầu hàng; chưa thử bằng tay trong Play mode): `RemoteBattleSession` + `RemoteBattleSource`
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
  **Xong (03/12): bong bóng chat trên đầu ở chế độ Online.** Chỉ tin kênh Map (Lân cận) ra bóng; Thế giới, tin riêng, tin
  hệ thống không (người dùng chốt 03/12; REA kênh Thế giới chưa xong). `WorldScreen.OnChat` → `MapView.SayFromServer`:
  mã người gửi có trong `RemotePlayers.Players` thì bóng trên đầu người đó, không có mà tên trùng tên mình thì
  `MapView.HeroSpeaker` (server gửi lại cho cả người gửi, gói Players không có chính mình, tên không trùng). Online không
  còn bóng hiện ngay từ chữ đã gõ (`WorldHud.ChatSent` chỉ bắn ở Offline Lân cận) và không còn người giả nói (`PollChat`
  tắt khi có `RemotePlayers`). Không đổi giao thức. Chi tiết, địa chỉ REA:
  [map-players](../app/map-players.md#bóng-chat-trên-bản-đồ). Danh sách chặn chat có từ 05/12 (dưới): người bị chặn không
  có dòng chat lẫn bóng như game gốc. Còn: bản 1.1.2 có đưa tin Lân cận vào cửa sổ chat không: `sqa.d(int,String)`
  0x24e00d4 dựng dòng `sqh` kênh 1 trước khi vẽ bóng, remake đã đưa vào tab Lân cận.

- **Bước 6, mã quà tặng xong 02/12** (test với server thật: mã không có bị từ chối): `RemoteWelfare` gửi GiftCode 123,
  nhận GiftCodeResult 123; tab Giftcode theo `com.g.g.sqn` của game gốc (REA 02/12,
  [hud-windows.md](../app/hud-windows.md#giftcode-nhập-mã)). **Còn:** gói 1277 game gốc gửi sau khi nhập được (chưa rõ);
  danh sách mã bên phải (game gốc có trang `< n / N >`, server chưa có gói).
- **Bước 6, Phúc lợi (Điểm danh tháng, Quà thăng cấp, Quà online, chấm đỏ) nối 03/12** (EditMode + router giả; chưa thử với server
  thật bằng tay): `RemoteWelfare` gửi WelfareOpen 120 khi cửa sổ mở và khi hiện tab Online / Điểm danh, WelfareCheckIn 121, WelfareClaim
  122; giữ WelfareInfo 120 và WelfareDots 122 mới nhất, `WelfareView` đổ vào `HudState` (thay dữ liệu mẫu), nút theo
  `com.g.g.sql` / `sqy.f()` của game gốc (`WelfareBox`), kết quả từ WelfareResult 121 (điểm danh được: toast) và Notice
  ([hud-windows.md](../app/hud-windows.md#phúc-lợi-nối-máy-chủ)). Mốc tháng: server tự nhận lúc điểm danh đủ ngày như game gốc (03/12,
  [welfare.md](../../game-server/docs/rules/welfare.md)). **Còn:** hộp "Mốc N ngày" (`com.g.e.sqaa`), chạm thẻ mốc để nhận một mốc, hiệu ứng xoay
  ô quà khi điểm danh; tab Tri ân, Mua chung, Nạp đầu vẫn dữ liệu giả.
- **Bước 6, Hòm thư và Chợ trời xong 02/12** (test với server thật hai nhân vật, `NetMailMarketTests`; chưa thử bằng tay trong
  Play mode): `RemoteMail` (gói 80–87), `RemoteMarket` (90–95), `RemoteMailMarket` thay `OfflineMailMarket` của cửa sổ ở chế độ
  Online. Hòm thư: danh sách, mở thư (nội dung, quà tiền vẽ như vật phẩm #40–#42), Nhận, Nhận hết, Xóa, **Xóa hết = MailDeleteSpent**
  (không bao giờ xoá thư còn quà), chấm Thư theo MailUnread, toast thư mới, tab Thư đã gửi và Gửi thư (người nhận, chủ đề, nội dung,
  6 món, phí 1.000 Xu). Chợ trời: mục, trang, Làm mới, Mua (hỏi lại), Rao bán, Đang bán, Gia hạn, Thu hồi. Vector byte đủ 29 gói
  hai phía. **Còn:** bố cục tab Thư đã gửi, Gửi thư của game gốc chưa đo (vị trí trong `HudMailSendSpec` là của project); câu hỏi
  trước Gia hạn và phần sau "Bạn có thư mới:" chưa đo; bảng chi tiết món ở Chợ trời chưa hiện giá, người bán, thời gian còn (game gốc
  có). **Tìm theo tên, xếp theo giá: xong 03/12** (khác game gốc, yêu cầu người dùng 03/12): C2S MarketSearch 96, server lọc
  không dấu và xếp theo giá mỗi cái trên cả Postgres lẫn bộ nhớ, trả MarketPage 91 cũ; tab Mua có ô tìm, nút "Tìm", nút xếp xoay
  vòng Mới nhất / Giá tăng / Giá giảm ([market.md](../../game-server/docs/rules/market.md#tìm-và-xếp),
  [hud-windows.md](../app/hud-windows.md#tìm-và-xếp-khác-game-gốc)); test live `NetMailMarketTests`, chưa thử bằng tay trong Play mode.
- **Bước 6, mở vật phẩm (đập trứng, mở rương) xong 02/12** (test với server thật: bỏ 2 Trứng Gà và 1.200 Xu khóa bằng
  cổng quản trị, hỏi phí, đập, nhận OpenResult, Xu khóa và ô túi đổi đúng, Notice "Đập Trứng Gà thành công, trừ 500 Xu
  khóa"): `RemoteOpen` hỏi OpenFees 141 một lần mỗi phiên (game gốc nhận `s2c/1272` lúc vào game), bảng phí vào
  `HudState.Items.OpenFees` theo mã và loại tiền của client (server 0 Xu → 1, 1 Xu khóa → 0); nút Mở giữ luồng hỏi phí của game
  gốc (`com.mh.i.sqa`) rồi gửi OpenItem 140. Sau khi gửi, hộp chờ `UiTimedWait` như `com.g.e.sqjk(sqjp)` của
  `com.g.l.sqa.b` (chữ "Vui lòng chờ..." kiểu `lb-while-bd-18`, quá 10 s thì toast "Máy chủ chưa phản hồi. Vui lòng thử
  lại!"); quà hiện bằng Notice của server như `s2c/1256` (game gốc không có hộp quà riêng). REA:
  `captures/evidence-open-0212/README.md`; mock `open-wait`. **Còn (OPEN):** gói nào của game gốc tắt hộp chờ khi đập
  được hay bị từ chối (remake tắt khi có OpenResult hay Notice, hai câu trả lời duy nhất của server này); phí Lượng
  (server có, game gốc không) gửi luôn không hỏi; bảng phí chưa tới mà bấm Mở thì gửi không hỏi (server vẫn trừ phí).
  **Mở nhiều (06/12, luật bản làm lại, chưa thử trong Play mode):** có từ 2 món cùng mã và đủ phí cho từ 2 món thì nút Mở
  hiện hộp chọn số món `OpenQuantityWindow` (− số +, Mở hết = min(số món, số món đủ phí, 100), dòng phí theo số đã chọn) thay
  cho câu hỏi "Đập 1 …"; gửi OpenItem `u8 ô, u16 số món`, server trả OpenBatch 142 và Notice quà gộp "Nhận: …", túi đầy giữa
  chừng thì dừng và báo số đã mở ([open.md](../../game-server/docs/rules/open.md#mở-nhiều)). Một món vẫn gửi gói cũ `u8 ô`.
- **Bước 6, bạn bè và chat riêng xong 02/12** (test với server thật hai nhân vật: danh sách, kết bạn, thêm lại, một
  chiều, chat riêng hai phía, xoá, người nhận đã thoát; chưa thử bằng tay trong Play mode): `RemoteFriends` gửi FriendList
  170 (mở cửa sổ Bạn bè), FriendAdd 171, FriendRemove 172, Whisper 173, nhận Friends 170, Whisper 171. Cửa sổ Bạn bè và tab
  Riêng đi qua `IFriendHandler` (`WorldHud.FriendHandler`), không sửa thẳng `HudState`; Offline vẫn sửa trên máy. "Chat
  với X" mở hộp "Chat với X" (ô chữ, OK, Đóng, theo PL1); tin riêng vào tab Riêng, chạm tin để trả lời. Menu ô mục tiêu
  của người chơi có từ 05/12 (dưới). **Còn (OPEN):** kích thước, chỗ của hộp "Chat với X" và cách game gốc ghi tin riêng
  của mình ("Tin nhắn riêng @") chưa REA; game gốc mở cửa sổ Bạn bè trước hay chờ `s2c/1196`: chưa đo (bản làm lại mở
  ngay rồi vẽ lại).

- **Menu người chơi, Xem thông tin, Chặn chat, Báo cáo xong 05/12 (giao thức 5, chưa chạy với người thật).** Chạm nhân vật
  chọn mục tiêu, chạm khung mục tiêu mở menu 5 nút (Khiêu chiến, Kết bạn, Xem thông tin, Báo cáo, Chặn / Bỏ chặn chat) theo
  [player-menu-ui](../app/player-menu-ui.md). Gói mới: c2s PlayerInfo 230, ChatBlock 231, Report 232; s2c PlayerInfo 230,
  ChatBlocks 231, ReportResult 232 ([social.md](../../game-server/docs/rules/social.md)); bảng `chat_blocks`, `reports`
  (migration 0043), quản trị `GET /reports`. Khiêu chiến gọi `WorldHud.DuelInvite(tên, cấp)`. Server
  và client phải lên cùng lúc (giao thức 5). **Còn (OPEN):** lề ScrollPane của bảng Thông tin, chân hình nhân vật, cao chữ
  của hộp Báo cáo; hộp Danh sách chặn; sứ quân, giao dịch, chặn khiêu chiến trong menu.

- **Bước 6, Lật hình may mắn xong 02/12** (test với server thật: tặng 11 Vé may mắn qua API quản trị, Chọn ô 4, Lật x10, hết
  vé bị từ chối): `RemoteLuckyFlip` gửi LuckyFlip 200 (như `c2s/1189`), nhận LuckyResult 200 (như `s2c/1189`); cửa sổ Sự kiện
  theo `com.g.e.sqcp` (REA tĩnh 02/12, `captures/evidence-luckyflip-0212/README.md`, luật
  [lucky.md](../../game-server/docs/rules/lucky.md)); Offline lật bằng `Games.Dev.MockLuckyFlip`. **Còn:** bảng quà, Lật x10,
  câu báo và giới hạn ngày của server là số đặt tạm (cần đo trên game gốc); hình thẻ úp và khung chi tiết `sqcn` chưa đọc.
- **Bước 6, Pháp sư xong 03/12** (chưa thử bằng tay trong Play mode; test với server thật: Nâng cấp [Cẩn thận] +0 → +1 và
  Luyện đá 4 Đá cấp 1 qua `RemoteSmith`): cửa sổ Nâng cấp [Thường] / [Cẩn thận], Chuyển hoá, Tách đá (`com.g.e.sqjf`) và
  Luyện đá (`com.g.e.sqad`) theo REA ở captures/evidence-smith-0212/README.md; client giữ cửa sổ, mỗi lần đặt / bỏ món gửi
  lại đủ ô (c2s 110–113, bắt đầu = 1), nhận SmithQuote 110, SmithResult 111, UpgradePreview 151. Nút lá của menu NPC 161
  mở cửa sổ ở client (server vẫn trả "chưa mở" nếu gửi). Offline: `Games.Dev.MockSmith`. **Còn:** cỡ chữ dòng tiền,
  hộp "Chọn nhiều", ảnh tab, chữ nút tắt (OPEN trong README đó).
- **Chỉ số trong bản ghi món 03/12 (giao thức 3)**: như game gốc, mọi bản ghi món server gửi (Bag, BagSlots, Equipment, thư,
  Chợ trời, đồ trên đất, SmithQuote, SmithResult) mang sẵn `u8 n, n × {u8 mã it0, u32 tổng}`; cửa sổ chi tiết, Chợ trời, ô trái
  Nâng cấp hiện chỉ số không cần hỏi ItemDetail 150 (vẫn giữ cho admin). Client giao thức 2 bị từ chối lúc bắt tay
  ([items.md](../../game-server/docs/rules/items.md#chỉ-số-trong-bản-ghi-món)).
- **Bước 6, Chế tạo ở Pháp sư xong 03/12** (chưa thử bằng tay trong Play mode; test với server thật `NetCraftTests`: cấp 31,
  chế Nhẫn Bậc I từ 30 Quặng + 24 Linh Thạch Bậc 1, Bậc II bị từ chối "Cần đạt cấp 51…", Đổi hết 8 Băng Tâm lấy 1 Bình Huyết
  Linh (Rỗng)): `RemoteCraft` gửi CraftList 160 (một lần mỗi phiên) và Craft 161, nhận CraftList 160, CraftResult 161. Cửa sổ là
  `com.g.e.sqad` (cửa sổ Luyện đá) với n = 2 ô (trang bị) hay 3 ô (cánh, Băng Kiếm), REA ở captures/evidence-craft-0312/README.md;
  client dựng chữ công thức ("Nhẫn Bậc I\nQuặng Bậc 1: 86/24…", đúng lời đo O1) và cờ sẵn sàng vì server không giữ cửa sổ. Nút lá
  Chế tạo của menu NPC 161 do client bắt (menu bậc, menu đổi Băng Tâm như `s2c/57` game gốc). Offline: `Games.Dev.MockCraft`.
  Notice tới lúc chờ Craft chỉ là lời từ chối khi CraftResult không về trong 0,75 s. **Còn:** số "có" trong chữ công thức là
  tổng cả túi (game gốc có thể đếm một ô), server chưa có thưởng hệ / thưởng bộ của đồ chế, cánh chưa mặc được trên server.
- **Bước 6, Đổi lượng và Điểm năng động của Hương Lão xong 03/12** (test với server thật: đổi 50 Lượng lấy 50.000 Xu, đọc lời
  Điểm năng động, Đổi Xu khi chưa đủ điểm, `NetElderTests`; chưa thử bằng tay trong Play mode): cả hai là menu con trong hộp
  thoại NPC như `s2c/57` của game gốc, **server định tuyến** (`npc_menu::action`, `handlers/elder.rs`,
  [activity.md](../../game-server/docs/rules/activity.md), [npc-menu.md › Dòng server tự làm](../../game-server/docs/rules/npc-menu.md#dòng-server-tự-làm)),
  nên client Online không thêm gói nào, chỉ vẽ NpcSay và Notice như mọi menu NPC. Offline: `Games.Dev.MockElder` qua
  `WorldScreen.AttachElder` (đổi trên ví giả, lời điểm tĩnh 0/100). Server có điểm năng động theo tuần (nhiệm vụ ngày 5 điểm,
  mốc 10/20/30 trận thắng 2 điểm, Bạch Hổ 3 điểm), Đổi Xu một lần mỗi tuần, 500 suất cả server, migration 0031. **Còn:**
  Đổi Xu khi đủ điểm, câu báo đã đổi / hết suất, luật "quái không quá thấp", hạn mức các cấp khác chưa đo (số project đặt
  ghi trong activity.md); Cách tính điểm hiện trong hộp thoại NPC (game gốc: hộp `s2c/0`); Bảo Điển chưa có.
- **Bước 6, Đấu Trường và Khiêu chiến xong 05/12** (chưa thử bằng tay trong Play mode; test server `tests/arena_tcp.rs` hai kết nối:
  mời, đồng ý, đánh tới đầu hàng, thắng thua; EditMode `NetDuelVectorTests`, `DuelInviteTests`): NPC 111 / 168–170 và M29 đi
  qua menu NPC server định tuyến ([arena.md](../../game-server/docs/rules/arena.md)), client không thêm gói cho phần bản đồ.
  `RemoteDuel` gửi DuelInvite 220, DuelAnswer 221, nhận DuelInvited 220, DuelRefused 221; DuelStart 222 tới
  `RemoteBattleSession` như trận server mở (sự kiện `DuelOffered`, đồng ý bằng `Challenge(0)`), đối thủ là người chơi
  (`BattleTarget.Rival`). Hộp gửi / nhận lời mời ở `HudWindows.DuelInvite` theo ảnh DT2 (`kc-gui`, `kc-nhan`); lối vào
  công khai `WorldHud.DuelInvite(tên, cấp)` cho menu ô mục tiêu (việc khác). Mock `hud-duel-invite`, `hud-duel-incoming`.
  **Còn:** cỡ chữ hộp lời mời chưa REA (khớp theo ảnh), hộp VS với hình người chơi chưa đo, lời mời tới lúc màn thế giới
  đang ẩn thì bỏ.
- **Bước 6, Bảng xếp hạng xong 05/12** (chưa thử bằng tay trong Play mode): `RemoteRanking` gửi RankingOpen 130 khi mở cửa sổ, RankingTab 131
  khi bấm tab; RankingTabs 130, RankingList 131 đổ vào `HudState` (`HudRanking.Apply`), cửa sổ vẽ lại tab đang xem, tab chưa về hiện
  "Đang tải...". Server không đổi (gói có từ 30/11), không đổi giao thức. Test: vector `ranking_vectors` (`NetRankingVectorTests`),
  `Ranking/HudRankingTests`. **Còn:** Sứ quân, 12 châu rỗng tới khi có bang hội, châu.
- **Thanh vàng xong 09/12** (giao thức 15; chưa thử bằng tay trong Play mode, chưa chạy với server thật): CharacterInfo thêm
  `u64 thanh vàng, u64 mức đầy` ở cuối, BattleEnd thêm `u64 điểm thanh vàng` ở cuối (`u64 Xu` chỉ còn Xu riêng của quái). Thanh
  thứ ba của cửa sổ Bản thân (trước là số giả "thể lực" 10000/10000) và của hộp Thưởng nay là thanh vàng của server; dòng hạt
  đậu của hộp Thưởng là điểm thanh vàng của trận. Server tự đổi thưởng khi thanh đầy và báo bằng Notice; client không có nút
  hay cửa sổ lịch sử. Hộp Thưởng chỉ quấn thanh đúng số lần server đã đổi và dừng ở số server báo. Chi tiết:
  [games/README.md › Thanh vàng](../../games/README.md#thanh-vàng). **Deploy server và Game publish phải cùng lúc** (kiểm phiên bản
  ở Hello: lệch số là không vào được game).
- **Bước 6 còn lại** (vẫn dữ liệu giả hoặc "Chưa nối máy chủ"): nhiệm vụ ngày, tab Tri ân / Mua chung / Nạp đầu của Phúc lợi,
  bảng boss / Bạch Hổ, chỉ số riêng của từng món (ItemDetail). Menu NPC: server
  vẫn trả "chưa mở" cho dòng cửa hàng / Pháp sư, client chặn lại và tự mở cửa sổ; nên chuyển sang server định tuyến các
  dòng này (chưa làm). Pháp sư và Mở vật phẩm coi Notice tới lúc đang chờ là lời từ chối (server không có gói từ chối
  riêng); Notice không liên quan (thư quà boss) tới đúng lúc đó thì hộp chờ tắt sớm.

Chi tiết: [games/README.md › Kết nối server](../../games/README.md#kết-nối-server).

## Còn lại (soát code 03/12)

Danh sách gộp, kiểm lại trong code ngày 03/12 (chi tiết từng phần ở các bước trên).

**Online còn thiếu ở client:**
- Đồ rơi trên đất: client chỉ vẽ đồ rơi Offline (`WorldScreen.Attack`: `AfterFight` chỉ chạy khi không có mạng). Gói đồ trên đất
  (`RemotePlayers.Ground`) và `PickUp` đã có nhưng chưa vẽ, chưa nhặt được.
- Bong bóng chat trên đầu: `MapView.Say` chỉ nhận từ `Games.Dev.MockMapEvents`; chat của server chưa lên bong bóng.
- Đồ mặc, cánh, thú cưng của người khác (server chưa gửi). Effects (x2 EXP) đã hiện từ 03/12; từ 03/12 server gửi lại Effects rỗng
  lúc x2 hết giữa phiên nên ngôi sao tắt ([Hết giờ giữa phiên](../../game-server/docs/rules/items.md#hết-giờ-giữa-phiên)); server gốc làm gì
  lúc đó thì còn mở ([hud-windows](../app/hud-windows.md#ngôi-sao-x2-exp)).
- Menu ô mục tiêu của người chơi khác: **xong 05/12** (trên); còn hộp Danh sách chặn, sứ quân, giao dịch. Khiêu chiến gọi `WorldHud.DuelInvite(tên, cấp)`.
- Mã quà: danh sách mã bên phải, gói 1277. Phúc lợi: hộp "Mốc N ngày", tab Tri ân / Mua chung / Nạp đầu vẫn giả.
- Chợ trời: tìm theo tên, xếp theo giá (server chưa có). Bán cho NPC: chỉ có gói, giao diện chờ quyết.
- Nhiệm vụ phụ / nhiều nhiệm vụ trên HUD.

**Bước 7 (phát hành):** TLS cho cổng game (mật khẩu vẫn đi dạng chữ), bản production bỏ `LocalAuthService`. **Tự nối lại
khi rớt mạng: xong 05/12, chưa thử trên máy thật** ([games/README.md#kết-nối-lại](../../games/README.md#kết-nối-lại)): chỉ khi
đứt mạng lúc đang trong game (không khi Kicked/Error, đăng xuất, Offline), 3 lần cách 3 s, nối → đăng nhập bằng tài khoản của
phiên → EnterGame, tự động chạy lại; app quay lại thì gửi gói thử; server `IDLE` 60 → 120 s; không đổi giao thức. Kiểm phiên bản giao thức đã có (Hello, giao thức 5 từ 05/12 vì Khiêu chiến, Xem thông tin, Chặn chat, Báo cáo: bản cũ được báo "Phiên bản game đã cũ").

**Bot chơi thử (NetJourneyTests, 03/12: tới nhiệm vụ 19 trong 56 phút, 527 trận) báo lỗi thật, chưa sửa:**
- **Server kéo nhân vật về khi nhảy cạnh cột thang** (ô 0x23 không có bit 0x08): bản đồ 2 cột 33, 52, 57, 69; bản đồ 4 cột 22.
  Server đo đầu ở chân − 26 (`movement/mod.rs` "nhảy xuyên trần"), client ở chân − 34 (`PlatformBody.HeadRow`), và tick "đụng
  trần" của client (`PlatformBody.Walk` JumpTick) có đầu nằm trong ô trần. NetJourney assert 0 lần kéo về nên đỏ tới khi sửa.
- ~~**Server không gửi Mobs khi quái hồi sinh** (cũng không khi người khác đánh/thả quái)~~ Sửa 04/12: quái nhỏ mỗi người đánh
  bản riêng (không chết, không giữ chỗ); quái to gửi Mobs cho cả khu khi vào trận, hết trận và hồi sinh
  ([battle.md](../../game-server/docs/rules/battle.md#quái-trên-bản-đồ)).
- Cần xem (chưa chắc là lỗi): tỷ thí NPC vào trận với HP đang có; thua tỷ thí vẫn mất EXP; ngoài trận HP không tự hồi.
- Phòng thủ 5–25 là do bot để đồ hỏng không sửa (bot đã sửa), không phải lỗi chỉ số. Thua nhiều ở nhiệm vụ 17–20 vì quái cấp 40
  và bot không dùng kỹ năng; nhiệm vụ 17 đòi Huyết Lang cấp 40 là đúng dữ liệu gốc.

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
| Chat thế giới, xoá bạn, đeo danh hiệu | chat: `WorldHud.ChatHandler` (bước 5); bạn bè, chat riêng: `IFriendHandler` (bước 6); danh hiệu vẫn sửa thẳng `HudState` | một phần |
| Mạng | `Games.Core.Net` (bước 0): `GameConnection`, `NetClient`, `PacketRouter`, `NetRequests` | có |

Hai chỗ cần sửa trước:

- `Services.Local(...)` là chỗ duy nhất dựng dịch vụ và đang gắn cứng chế độ Local.
- Assembly `Games.Dev` (toàn bộ dữ liệu giả) chỉ build khi `UNITY_EDITOR || CLLT_MOCK`. Bản build CI hiện không đặt
  `CLLT_MOCK` nên **bản cài trên GitHub Releases không có dữ liệu giả**: HUD trống, trận không bắt đầu.

## Thiết kế

### Chế độ và nơi chọn

```text
enum NetMode { Offline, Online }
Endpoint: Local 127.0.0.1:7777 | Dev server-dev.thapnhisuquan.com:39218 | Production server.thapnhisuquan.com:39217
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
| **6. Các hệ thống** | mỗi hệ một commit: thư, chợ, bạn bè (xoá bạn qua interface), xếp hạng, phúc lợi, mã quà, hằng ngày, boss, thợ rèn, chế tạo, mở vật phẩm, xem chi tiết đồ, lật hình may mắn | 60–61, 70–72, 80–87, 90–95, 110–115, 120–123, 130–131, 140–141, 150–152, 160–161, 170–173, 200 | từng cửa sổ hết toast "Chưa nối máy chủ" |
| **7. Phát hành** | TLS cho cổng game; tự nối lại khi rớt mạng (xong 05/12, `Reconnector`); bản production bỏ `LocalAuthService`; màn tải asset và kiểm phiên bản (Addressables, roadmap mục 13) | | người chơi ngoài Internet vào được an toàn |

Mỗi bước: thêm interface (nếu chưa có), thêm bản Remote, **giữ và cập nhật bản giả trong `Games.Dev`** cho khớp gói mới,
test (vector byte, tích hợp với server, EditMode Offline), rồi cập nhật bảng hiện trạng ở trên.

## Cần quyết trước khi làm

1. **Cổng game:** đã mở (02/12): `.github/scripts/deploy-vps.sh` đặt `GAME_BIND_IP=0.0.0.0` và `GAME_PORT` (production
   39217, dev 39218) trong `.env` của máy chủ, mở ufw/firewalld nếu đang bật. Chưa có TLS (mục 2): mật khẩu đi dạng chữ
   thường.
2. **TLS** (bước 7, nhưng ảnh hưởng `GameConnection`): giữ TCP và thêm TLS ở Caddy (`caddy-l4`), hay đổi sang WebSocket
   `wss://` qua Cloudflare (chống DDoS, giấu IP, chạy được WebGL). Lớp mạng viết sau một interface `ITransport` để đổi
   được mà không sửa phần gói.
3. **Chế độ Offline trong bản dev phát cho người thử:** mặc định Offline hay Dev server.

## Phối hợp

`games/` đang có phiên c1 làm gameplay (đối chiếu binary). Các bước trên đụng `Runtime/App`, `Core/Net`, `Dev/` và một
số cửa sổ HUD; làm trong worktree riêng, mỗi bước rebase lên `main` trước khi gộp, tránh sửa cùng file với c1 cùng lúc.
