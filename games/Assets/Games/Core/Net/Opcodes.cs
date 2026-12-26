namespace Games.Core.Net
{
    /// <summary>
    /// Mã gói của giao thức phiên bản 1 (game-server/README.md, mục "Giao thức"). Sinh từ hai bảng gói trong README đó:
    /// đổi gói ở server thì cập nhật cả ở đây (test <c>NetOpcodeTests</c> kiểm tra trùng số).
    /// </summary>
    public static class Opcodes
    {
        /// <summary>
        /// 2: NpcSay có các nút của hộp thoại, thêm NpcChoose (game-server/docs/rules/npc-menu.md). 3: mọi bản ghi món có thêm
        /// chỉ số món ở cuối, mã theo bảng <c>it0</c> của game gốc (game-server/docs/rules/items.md#chỉ-số-trong-bản-ghi-món).
        /// 4: mỗi cổng trong gói Map có thêm <c>u8</c> hình (0 biển, 1 vòng xoáy). 5: Khiêu chiến ở Đấu Trường (DuelInvite,
        /// DuelAnswer, DuelInvited, DuelRefused, DuelStart; game-server/docs/rules/arena.md); Xem thông tin, Chặn chat, Báo cáo
        /// người chơi khác (230–232, game-server/docs/rules/social.md). 6: Xem trận (WatchList, WatchStart, WatchLeave, WatchMatch;
        /// game-server/docs/rules/arena.md#xem-trận); PlayerInfo có thêm độ bền đồ đang mặc ở cuối. 7: BattleTurn, BattleCast có
        /// thêm <c>u8</c> "đối thủ của bên đi vừa hồi sinh", BattleBlow thêm <c>u8</c> "người chơi vừa hồi sinh" ở cuối
        /// (game-server/docs/rules/battle.md#hồi-sinh). 8: Đấu Trường xếp hạng (ArenaStatus, ArenaLeaveQueue, ArenaSignup, ArenaMatchFound;
        /// game-server/docs/rules/arena.md#đấu-trường-xếp-hạng); mỗi trận của WatchList/WatchMatch thêm <c>u8 xếp hạng, u8 bậc</c> ở cuối.
        /// 9: Sứ quân (C2S Clan 250, S2C Clan 250, ClanTags 251; chat sứ quân là Chat kênh 3; game-server/docs/rules/clan.md).
        /// 10: Sứ quân đợt 2b: lệnh 2 và loại 2 Detail của Clan (chi tiết một sứ quân), S2C ClanChat 252 (lịch sử kênh sứ quân).
        /// 10 (cùng đợt): Doanh Trại và Hậu cần: Clan lệnh 26–29 (Binh pháp, nghiên cứu, Quân nhu, mua), loại 26–29 và 104 (mở bảng Hậu cần);
        /// Config thêm <c>u16 bản đồ doanh trại, u8 n, n × u16 bản đồ không đổi khu</c> (game-server/docs/rules/clan.md#doanh-trại).
        /// 10 (cùng đợt): Tiễu phỉ: Activity (loại 23) thêm <c>u8 × 4</c> lượt tuần và khối lượt đang diễn ra ở cuối, loại 103
        /// Raid, lệnh 25 vào ải (game-server/docs/rules/clan.md#tiễu-phỉ). Bản 10 chưa phát hành nên không tăng số.
        /// 11: Lịch sử Bạch Hổ (C2S BossHistory 73, BossSession 74; S2C BossHistory 73, BossSession 74; game-server/docs/rules/boss.md);
        /// mỗi bậc của BossBoard gửi tới 255 dòng (trước 64).
        /// 12: Uy danh trên thẻ sứ quân: mỗi dòng ClanTags (S2C 251) thêm <c>u8 danh</c> sau <c>u8 chức</c> (1 = Uy danh đang có tác dụng;
        /// game-server/docs/rules/clan.md); khối lượt Phỉ tướng dùng lại định dạng Raid (loại 103).
        /// 13 (danh hiệu, danh vọng; game-server/docs/rules/arena.md#danh-hiệu): đuôi đồ (PlayerLook, Players, PlayerInfo) thêm
        /// <c>u16 danh hiệu</c>; CharacterInfo thêm <c>u32 danh vọng, u16 danh hiệu, u64 hạn</c>; PlayerInfo thêm <c>u32 danh vọng</c> ở cuối.
        /// 13: 12 châu (khối riêng): Clan C2S lệnh 30 <c>u8 châu</c> (0 = huỷ khởi binh), 31 xin bảng; Clan S2C loại 31 bảng 12 châu;
        /// khu Công thành là khu 100 trở lên (game-server/docs/rules/clan.md#12-châu).
        /// 14 (Sổ danh hiệu; game-server/docs/rules/arena.md#danh-hiệu): C2S Titles 243 (xin sổ), TitleWear 244 (<c>u16 danh hiệu</c>,
        /// 0 = Tháo); S2C Titles 243 (<c>u64 giờ máy chủ, u16 đang đeo, u16 n, n × {u16 danh hiệu, u64 hạn}</c>), server tự gửi khi sổ
        /// đổi (dùng thẻ, Đeo, Tháo, hết hạn). Không gói cũ nào đổi byte.
        /// 15 (thanh vàng): CharacterInfo thêm <c>u64 thanh vàng, u64 mức đầy</c> ở cuối; BattleEnd thêm <c>u64 điểm thanh vàng</c> ở cuối,
        /// <c>u64 Xu</c> của nó chỉ còn Xu riêng của quái (viên vàng không còn trả Xu).
        /// 16 (thưởng mốc Lật hình may mắn; game-server/docs/rules/lucky.md#thưởng-mốc): C2S LuckyMilestones 201 (rỗng, gửi khi mở
        /// cửa sổ); S2C LuckyMilestones 201 (<c>u8 trạng thái, u64 bắt đầu, u64 kết thúc, u32 đã lật trong đợt, u8 n, n × mốc</c>),
        /// server gửi sau mỗi LuckyResult được và lúc vào game khi có đợt; chữ LuckyResult có thể thêm dòng "Đạt mốc N lượt…". Không gói
        /// cũ nào đổi byte.
        /// 16 (cùng đợt, máu người khác; game-server/docs/rules/multiplayer.md#máu-người-khác-thấy): khối người chơi (Players, PlayerEnter,
        /// người trong DuelStart, WatchStart, ArenaMatchFound) thêm <c>u32 máu, u32 máu tối đa</c> sau <c>u8 hướng</c>; S2C PlayerHp 58.
        /// 17 (Chợ trời bán bằng Xu hoặc Kim, khác game gốc, chủ game chọn 13/12; game-server/docs/rules/market.md#bán-bằng-kim):
        /// C2S MarketSell 92 thêm <c>u8 tiền</c> (0 Xu, 2 Kim) ở cuối; mỗi dòng S2C MarketPage 91 thêm <c>u8 tiền</c> sau <c>u64 giá</c>;
        /// S2C MarketInfo 90 thêm <c>u8 bật bán Kim, u64 giá Kim thấp nhất, u64 giá Kim cao nhất, u8 phí chợ Kim %</c> ở cuối. Gói cũ
        /// đổi byte: server và bản Game phải lên cùng lúc.
        /// 18 (Tranh Bá Sứ Quân, docs/remake/clan-war-plan.md mục 14): C2S ClanWar 310, S2C ClanWarState 310, ClanWarBoard 311; BXH thêm tab
        /// 12, 13 (dòng là sứ quân). Ở chiến trường M32 giai đoạn Tàn Sát, DuelInvite mở trận ngay: người bị đánh nhận DuelStart không qua
        /// DuelInvited. Không gói cũ nào đổi byte; server nhận cả client 17 (không vào được Tranh Bá).
        /// 19, hai việc, không gói cũ nào đổi byte.
        /// Từ chối có gói riêng (game-server/docs/rules/protocol.md#từ-chối-một-yêu-cầu): S2C Refused 254 (<c>u16 opcode c2s bị từ
        /// chối</c>) ngay sau Notice mang lời từ chối, chỉ gửi cho client 19; với server 18 client đoán lời từ chối theo Notice như trước
        /// (<see cref="PendingRequests"/>). Ghi nhớ máy (game-server/docs/rules/remember.md): C2S LoginToken 330, RememberDevice 331,
        /// ForgetDevice 332, S2C LoginToken 330; sau lần đăng nhập đúng mật khẩu, bản này xin một mã ghi nhớ riêng của máy rồi tự nối
        /// lại và "Ghi nhớ đăng nhập" bằng mã đó, không giữ và không gửi lại mật khẩu.
        /// 20 (chỉ còn Xu và Kim, bỏ loại tiền khoá của game gốc: mã tiền 1, món #41; game-server/docs/rules/protocol.md). Gói cũ đổi
        /// byte nên server và bản Game phải lên cùng lúc, server cũ hơn không chơi được (<see cref="MinServerProtocol"/>): CharacterInfo
        /// bỏ <c>u64</c> trước <c>u64 Kim</c>; MailContent bỏ <c>u64</c> giữa <c>u64 Xu</c> và <c>u64 Kim</c>; mỗi công thức CraftList bỏ
        /// <c>u8</c> sau <c>u64 Xu</c>; C2S SmithFuse bỏ <c>u8 cửa sổ</c> sau <c>u8 việc</c>. Giữ byte, đổi nghĩa: <c>u64</c> tiền của mỗi
        /// quà WelfareInfo là Xu; <c>u8 %</c> thứ nhất của mỗi châu (Clan loại 31) là % Xu nhặt được.
        /// 21 (Bảo thạch: đục lỗ, khảm, nâng sao; docs/remake/bao-thach-impl.md mục 4). Gói cũ đổi byte nên server và bản Game phải lên cùng
        /// lúc: mọi bản ghi món có dòng chỉ số (Bag, BagSlots, Equipment, PlayerInfo, Kho, thư, Chợ trời, đồ trên đất, SmithQuote, SmithResult)
        /// thêm đuôi đá <c>u8 số lỗ, u8 số sao, số lỗ × {u8 loại, u8 cấp}</c> ngay trước dòng chỉ số (<see cref="Items.ItemGemTail"/>);
        /// SmithQuote của việc bảo thạch (11–16) luôn có <c>u8 0</c> lựa chọn rồi <c>u16 lần hỏi, u8 n × {u32 mã, u8 cấp, u32 số} nguyên liệu</c>; SmithGem làm thì gửi kèm giá đã thấy. Gói mới: C2S SmithGem 125 (6 việc bảo
        /// thạch), S2C GemRules 113 (luật số, khi vào thế giới và khi admin lưu cấu hình Pháp sư).
        /// </summary>
        public const int ProtocolVersion = 21;

        /// <summary>
        /// Số giao thức cũ nhất của server mà bản game này còn chơi được. Bằng <see cref="ProtocolVersion"/>: giao thức 21 (như 20) đổi byte của
        /// gói cũ nên không chào lại bằng số cũ hơn. Các nhánh hỏi <see cref="RefusedProtocol"/>, <see cref="LoginTokenProtocol"/> theo số
        /// đã bắt tay (<see cref="NetClient.ServerVersion"/>) vì thế luôn đi nhánh mới.
        /// </summary>
        public const int MinServerProtocol = ProtocolVersion;

        /// <summary>Từ số này server báo từ chối bằng gói Refused; số cũ hơn chỉ có Notice (đoán theo hạn chờ như trước).</summary>
        public const int RefusedProtocol = 19;

        /// <summary>Giao thức đầu tiên có các gói ghi nhớ máy (LoginToken, RememberDevice, ForgetDevice): kết nối chào bằng số nhỏ hơn
        /// thì không gửi các gói đó (server coi là gói lạ, đóng kết nối).</summary>
        public const int LoginTokenProtocol = 19;

        /// <summary>Client gửi lên server.</summary>
        public static class C2S
        {
            public const int Hello = 1;
            public const int Register = 2;
            public const int Login = 3;
            public const int Ping = 4;
            public const int EnterGame = 5;
            public const int CharacterOptions = 6;
            public const int CreateCharacter = 7;
            public const int TalkNpc = 8;
            public const int Move = 9;
            public const int UsePortal = 10;
            public const int Challenge = 11;
            public const int BattleMove = 12;
            public const int Flee = 13;
            public const int UseItem = 14;
            public const int Equip = 15;
            public const int Unequip = 16;
            public const int AddPoints = 17;
            public const int OpenShop = 18;
            public const int Buy = 19;
            public const int Sell = 20;
            public const int LearnSkill = 21;
            public const int BattleSkill = 22;
            /// <summary>Bấm một nút của hộp thoại NPC (như c2s/57): <c>u32 mã NPC, u8 mã dòng</c>.</summary>
            public const int NpcChoose = 23;
            /// <summary>Đã mở một bảng, cho Nhiệm vụ tân thủ: <c>u8 bảng</c> (<see cref="Quest.Panels"/>). Game gốc gửi c2s/1194 rỗng mỗi bước.</summary>
            public const int OpenPanel = 24;
            /// <summary>Ẩn Nón (như c2s/7 <c>u8 0; u8 ẩn</c> của game gốc): <c>u8 ẩn</c>. Server trả CharacterInfo, cả khu nhận PlayerLook.</summary>
            public const int HideHat = 25;
            /// <summary>Xin Bản đồ thế giới (như c2s/11 "M99", docs/app/map-travel.md): rỗng. Server trả WorldMap.</summary>
            public const int WorldMap = 26;
            /// <summary>Vào thành trên Bản đồ thế giới (như c2s/13 ("M99", dòng)): <c>u8 dòng</c> (0 là bản đồ 1). Được thì Map như
            /// UsePortal, không thì Notice với lời của game gốc.</summary>
            public const int EnterRegion = 27;
            /// <summary>Chat trong trận khiêu chiến (game-server/docs/rules/arena.md#chat-trong-trận): <c>str chữ</c>. Chỉ gửi khi đang
            /// đánh khiêu chiến hay xếp hạng; server cũ không biết gói này (đóng kết nối), nên deploy server trước client.</summary>
            public const int BattleChat = 28;
            /// <summary>Gỡ sớm một hiệu ứng có hạn giờ (game-server/docs/rules/items.md#khoá-exp): <c>u8 loại</c> như S2C Effects, chỉ 2
            /// (khoá EXP). Chỉ gửi khi đang có hiệu ứng đó, nên server cũ không bao giờ nhận.</summary>
            public const int EndEffect = 30;
            /// <summary>Ẩn Cải Trang (như <c>c2s/7 u8 2; u8 ẩn</c> của game gốc 1.2.1): <c>u8 ẩn</c>. Chỉ gửi sau khi nhận S2C
            /// <see cref="S2C.Costume"/> trong phiên này: server cũ đóng kết nối khi gặp gói lạ.</summary>
            public const int HideCostume = 29;
            /// <summary>Ẩn Chỉ Số (như <c>c2s/7 u8 3; u8 ẩn</c> của game gốc 1.2.1): <c>u8 ẩn</c>. Chỉ gửi sau khi nhận S2C
            /// <see cref="S2C.StatsHidden"/> trong phiên này: server cũ đóng kết nối khi gặp gói lạ.</summary>
            public const int HideStats = 31;
            public const int Repair = 40;
            public const int DropItem = 41;
            public const int SortBag = 42;
            public const int Chat = 50;
            public const int DailyMenu = 60;
            public const int DailyAction = 61;
            public const int BossBoard = 70;
            /// <summary>Lịch sử Bạch Hổ, một trang 20 phiên: <c>u32 spawn, u16 trang</c>.</summary>
            public const int BossHistory = 73;
            /// <summary>Bảng đầy đủ của một phiên trong lịch sử: <c>u64 mã</c>.</summary>
            public const int BossSession = 74;
            public const int MailList = 80;
            public const int MailOpen = 81;
            public const int MailClaim = 82;
            public const int MailClaimAll = 83;
            public const int MailDelete = 84;
            public const int MailDeleteSpent = 85;
            public const int MailSend = 86;
            public const int MailSentList = 87;
            public const int MarketOpen = 90;
            public const int MarketPage = 91;
            public const int MarketSell = 92;
            public const int MarketBuy = 93;
            public const int MarketCancel = 94;
            public const int MarketExtend = 95;
            /// <summary>Tìm theo tên, xếp theo giá (game gốc không có, yêu cầu người dùng 03/12; trả MarketPage 91).</summary>
            public const int MarketSearch = 96;
            public const int PickUp = 100;
            public const int SmithUpgrade = 110;
            public const int SmithFuse = 111;
            public const int SmithSplit = 112;
            public const int SmithTransmute = 113;
            public const int KimMenu = 114;
            public const int KimExchange = 115;
            /// <summary>Chế tạo → Đổi hệ trang bị: <c>u8 việc, u8 n, n × u8 ô</c> (1 trang bị, 1 chồng Linh Châu).</summary>
            public const int SmithReelement = 116;
            /// <summary>Chế tạo → Ghép Nhẫn Luyện Ngục: <c>u8 việc, u8 n, n × u8 ô</c> (2 nhẫn).</summary>
            public const int SmithRingMerge = 117;
            /// <summary>Chế tạo → Linh thú: <c>u8 việc, u8 loại (0 Khai Linh, 1 Tẩy Linh, 2 Phóng sinh), u8 n, n × u8 ô</c>.</summary>
            public const int SmithSpirit = 118;
            /// <summary>Pháp sư → Ghép bùa: <c>u8 việc, u8 n, n × {u8 ô, u16 số bùa}</c>.</summary>
            public const int SmithCharm = 119;
            public const int WelfareOpen = 120;
            public const int WelfareCheckIn = 121;
            public const int WelfareClaim = 122;
            public const int GiftCode = 123;
            public const int SmithGearWash = 124;
            /// <summary>Bảo thạch: Đục lỗ, Nâng sao, Khảm, Tháo, Chế Tạo Bảo Thạch, Dung hợp (giao thức 21, <see cref="Smith.SmithMessages.Request(Smith.SmithRequest)"/>).</summary>
            public const int SmithGem = 125;
            public const int RankingOpen = 130;
            public const int RankingTab = 131;
            public const int OpenItem = 140;
            public const int OpenFees = 141;
            /// <summary>Mở hộp chọn loại đồ, nhận một món ngẫu nhiên của loại đã chọn (trả OpenResult như OpenItem).</summary>
            public const int OpenChoose = 142;
            public const int ItemDetail = 150;
            public const int CraftList = 160;
            public const int Craft = 161;
            public const int FriendList = 170;
            public const int FriendAdd = 171;
            public const int FriendRemove = 172;
            public const int Whisper = 173;
            public const int ZoneList = 180;
            public const int ZoneSwitch = 181;
            public const int LuckyFlip = 200;
            public const int LuckyMilestones = 201;
            public const int Auto = 210;
            public const int DuelInvite = 220;
            public const int DuelAnswer = 221;
            public const int WatchList = 222;
            public const int WatchStart = 223;
            public const int WatchLeave = 224;
            public const int PlayerInfo = 230;
            public const int ChatBlock = 231;
            public const int Report = 232;
            /// <summary>Xin trạng thái Đấu Trường xếp hạng (như <c>c2s/1269 07</c>): rỗng, server trả ArenaStatus.</summary>
            public const int ArenaStatus = 240;
            /// <summary>Rời hàng chờ (như dòng "Rời hàng chờ" của Lôi Đài Quan): rỗng, server trả ArenaStatus rồi Notice.</summary>
            public const int ArenaLeaveQueue = 241;
            /// <summary>Báo danh từ tab "Đấu" (như <c>c2s/57 (0, "M29", 168)</c> của game gốc, không cần đứng cạnh NPC): rỗng; server trả
            /// ArenaStatus rồi Notice như dòng Báo danh của Lôi Đài Quan.</summary>
            public const int ArenaSignup = 242;
            /// <summary>Xin Sổ danh hiệu (như lúc mở sổ <c>com.g.r.sqa</c> của game gốc, mã gói gốc chưa rõ): rỗng, server trả Titles.</summary>
            public const int Titles = 243;
            /// <summary>Đeo một danh hiệu trong sổ hay Tháo: <c>u16 danh hiệu</c> (0 = Tháo); server trả Notice, CharacterInfo, Titles.</summary>
            public const int TitleWear = 244;
            /// <summary>Lệnh Sứ quân (như <c>c2s/1265</c>): <c>u8 lệnh</c> + trường (<c>Games.Core.Clan.ClanMessages</c>).</summary>
            public const int Clan = 250;
            /// <summary>Báo cáo thiết bị (game-server/docs/rules/device.md): chỉ gửi sau S2C DeviceCheck bật; bố cục ở
            /// <c>Games.Core.Device.DeviceMessages</c>. Server không trả lời.</summary>
            public const int DeviceReport = 260;
            /// <summary>Mở cửa sổ Donate: rỗng, trả DonateInfo. Chỉ gửi sau khi nhận S2C DonateButton (server cũ ngắt kết nối khi gặp gói lạ).</summary>
            public const int DonateInfo = 261;
            /// <summary>Gửi mã xác minh tới Gmail lúc đăng ký: rỗng. Chỉ gửi sau khi nhận S2C EmailVerify trên kết nối này.</summary>
            public const int EmailVerifySend = 263;
            /// <summary>Nhập mã xác minh: <c>str mã</c>.</summary>
            public const int EmailVerifyCode = 264;
            /// <summary>Bảo mật tài khoản: đổi mật khẩu, xác minh Gmail (<c>Games.Core.Security.SecurityMessages</c>); luôn trả S2C Security. Chỉ gửi
            /// sau khi nhận S2C Security lúc vào game.</summary>
            public const int Security = 265;
            /// <summary>Nhận quà Mốc tiêu Kim: <c>u32 mã mốc</c> (0: mọi mốc nhận được), trả Notice và SpendInfo. Chỉ gửi khi đang có đợt
            /// (đã nhận S2C SpendInfo).</summary>
            public const int SpendClaim = 270;
            /// <summary>Nhận quà Mốc nạp: <c>u32 mã mốc</c> (0: mọi mốc nhận được), trả Notice và TopupInfo. Chỉ gửi khi đang có đợt
            /// (đã nhận S2C TopupInfo).</summary>
            public const int TopupClaim = 271;
            /// <summary>Kho đồ: cất vào, lấy ra, sắp xếp (<c>Games.Core.Stash.StashMessages</c>); luôn trả Stash. Chỉ gửi sau khi đã nhận S2C
            /// Stash trong phiên này.</summary>
            public const int Stash = 280;
            /// <summary>Khoá đồ bằng mã 4 số (<c>Games.Core.PinLock.PinLockMessages</c>); luôn trả PinLock. Chỉ gửi sau khi đã nhận S2C
            /// PinLock trong phiên này (server cũ ngắt kết nối khi gặp gói lạ).</summary>
            public const int PinLock = 281;
            /// <summary>Sự kiện Noel: chế hộp, Hoa Tuyết, đắp Người Tuyết, nhận quà mốc (<c>Games.Core.Snow.SnowMessages</c>); trả
            /// SnowInfo, riêng việc 6 (bảng xếp hạng) trả SnowRanking. Chỉ gửi khi SnowInfo gần nhất nói đang có sự kiện.</summary>
            public const int Snow = 290;
            /// <summary>Mã giới thiệu: hỏi, nhập mã (<c>Games.Core.Referral.ReferralMessages</c>); luôn trả ReferralInfo. Chỉ gửi khi S2C
            /// ReferralState nói đang mở.</summary>
            public const int Referral = 300;
            /// <summary>Tranh Bá Sứ Quân (<c>Games.Core.ClanWar.ClanWarMessages</c>): <c>u8 việc</c>, 0 hỏi trạng thái (trả ClanWarState),
            /// 1 hỏi bảng xếp hạng (trả ClanWarBoard). Giao thức 18; gửi được trong trận.</summary>
            public const int ClanWar = 310;
            /// <summary>Xin ảnh mã xác nhận (<c>Games.Core.Auth.CaptchaMessages</c>): rỗng là ảnh cho đăng ký, <c>u8 1</c> là ảnh cho đăng
            /// nhập; trả S2C Captcha. Dùng được trước khi đăng nhập. Chỉ gửi khi kết nối này đã nhận S2C RegisterGuard bật cho việc đó (server
            /// cũ ngắt kết nối khi gặp gói lạ).</summary>
            public const int Captcha = 320;
            /// <summary>Đăng nhập bằng mã ghi nhớ máy thay Login (<c>Games.Core.Auth.LoginTokenMessages</c>): <c>str tên, str mã</c>. Trả
            /// LoginResult; mã không còn dùng được thì S2C LoginToken rỗng tới ngay trước LoginResult lỗi. Chỉ gửi khi kết nối chào bằng
            /// <see cref="LoginTokenProtocol"/> trở lên.</summary>
            public const int LoginToken = 330;
            /// <summary>Xin mã ghi nhớ cho máy này, ngay sau LoginResult thành công: <c>str mã máy đã băm</c> (như DeviceReport, rỗng khi
            /// không đọc được). Luôn trả S2C LoginToken. Chỉ gửi khi kết nối chào bằng <see cref="LoginTokenProtocol"/> trở lên.</summary>
            public const int RememberDevice = 331;
            /// <summary>Bỏ ghi nhớ máy này: <c>str tên, str mã</c>. Server xoá đúng mã đó, không trả lời; gửi được trước khi đăng nhập. Chỉ
            /// gửi khi kết nối chào bằng <see cref="LoginTokenProtocol"/> trở lên.</summary>
            public const int ForgetDevice = 332;
            /// <summary>Đổi tên, đổi ngoại hình trả tiền (<c>Games.Core.Profile.ProfileMessages</c>): <c>u8 việc</c>, 0 hỏi giá (trả
            /// ProfileInfo), 1 đổi tên <c>str tên mới</c>, 2 đổi ngoại hình <c>u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc</c>. Được thì
            /// trả ProfileDone, bị từ chối thì chỉ một Notice.</summary>
            public const int Profile = 340;
        }

        /// <summary>Server gửi xuống client.</summary>
        public static class S2C
        {
            public const int Welcome = 1;
            public const int RegisterResult = 2;
            public const int LoginResult = 3;
            public const int Pong = 4;
            public const int EnterResult = 5;
            public const int CharacterOptions = 6;
            public const int CreateResult = 7;
            public const int CharacterInfo = 8;
            public const int Bag = 9;
            public const int Quests = 10;
            public const int NpcSay = 11;
            public const int QuestDone = 12;
            public const int Notice = 13;
            public const int Map = 14;
            public const int Position = 15;
            public const int Mobs = 16;
            public const int BattleStart = 17;
            public const int BattleTurn = 18;
            public const int BattleSkip = 19;
            public const int BattleEnd = 20;
            public const int Equipment = 21;
            public const int Shop = 22;
            public const int BattleItem = 23;
            public const int Skills = 24;
            public const int BattleCast = 25;
            /// <summary>Trả lời NpcChoose không mở menu con, không báo gì (nút OK, nút cũ): rỗng. Tắt hộp chờ.</summary>
            public const int NpcClose = 26;
            /// <summary>Chỗ/loại đích/đích các bước nhiệm vụ, server gửi ngay sau Quests (client cũ bỏ qua).</summary>
            public const int QuestGoals = 27;
            /// <summary>Bản đồ thế giới của nhân vật (như s2c/11 "M99"): <c>u8 mở, u8 dòng đang đứng (255 không có), u8 n,
            /// n × {u16 cấp, u8 khoá}</c>. Mở = 1 sau UsePortal ở biển "Bản đồ" (client mở bảng).</summary>
            public const int WorldMap = 28;
            /// <summary>Trận tính giờ (BattleStart kiểu 1): quái đánh một đòn theo đồng hồ: <c>u32 sát thương, u8 hụt (1 hụt, 2 cản đòn),
            /// u8 chí mạng, khối người chơi, khối quái, u8 lượt sau (0, 255 hết trận), u16 giây tới đòn kế</c>. Không có seq.</summary>
            public const int BattleBlow = 29;
            /// <summary>Đồ thị cổng cho tìm đường qua bản đồ (như <c>s2c/1274</c> của game gốc, <c>sqg.a</c> 0x1a75264), gửi lúc vào
            /// game: <c>u16 n, n × {u16 từ bản đồ, u32 mã cổng, u16 tới bản đồ}, u16 m, m × {u16 bản đồ, u16 cấp}</c>. Client cũ bỏ qua.</summary>
            public const int MapGraph = 30;
            /// <summary>Bản đồ có đích của từng bước nhiệm vụ (<c>sqpo.h</c>), gửi ngay sau mỗi QuestGoals: <c>u16 n</c>; mỗi nhiệm vụ
            /// <c>u32 mã, u8 số bước</c>; mỗi bước <c>u8 m, m × u16 bản đồ</c>. Client cũ bỏ qua.</summary>
            public const int QuestMaps = 31;
            /// <summary>Mã các loại quái boss của khu, gửi ngay trước Mobs khi vào bản đồ, đổi khu (và khi quản trị viên sửa quái):
            /// <c>u16 n, n × u32 mã quái</c>. Server cũ không gửi thì đoán boss theo <c>MapEntities.json</c>.</summary>
            public const int MobBosses = 32;
            /// <summary>Câu chat của người khác trong trận khiêu chiến: <c>u64 mã người nói, u8 bên (theo phía mình: 0 dưới, 1 trên),
            /// str chữ</c>. Người xem nhận bên nhìn từ phía người mời. Mã người nói 0: câu của mình bị từ chối, chữ là lời từ chối.</summary>
            public const int BattleChat = 33;
            /// <summary>ID nhân vật của chính mình (<c>u64</c>, = 100000000 + mã nhân vật, game-server/docs/rules/characters.md#id-nhân-vật),
            /// gửi ngay sau CharacterInfo khi vào game. Server cũ không gửi: ID để 0, Bản thân và Cài đặt không hiện số.</summary>
            public const int SelfId = 34;
            /// <summary>Cải trang của mình (game-server/docs/rules/items.md#hạn-cải-trang): <c>u8 đang ẩn, u8 n, n × {u8 nơi (0 mặc, 1 túi), u8 ô, u8 trạng thái (0 hết hạn, 1 chưa đếm, 2 đang
            /// đếm), u64 (số ngày, hay ms Unix lúc hết)}</c>. Chỉ gửi khi có cải trang, trước Bag và Equipment; món không có dòng là
            /// vĩnh viễn.</summary>
            public const int Costume = 35;
            /// <summary>Cờ Ẩn Chỉ Số (game-server/docs/rules/social.md#ẩn-chỉ-số): <c>u64 mã nhân vật, u8 đang ẩn</c>. Của chính mình: ngay
            /// sau SelfId khi vào game và sau mỗi HideStats. Của người khác: chỉ khi đang ẩn, ngay trước PlayerInfo của họ (các số
            /// trong gói đó là 0).</summary>
            public const int StatsHidden = 36;
            public const int Effects = 40;
            public const int Durability = 41;
            public const int BagSlots = 42;
            public const int Players = 50;
            public const int PlayerEnter = 51;
            public const int PlayerLeave = 52;
            public const int PlayerMove = 53;
            public const int PlayerUpdate = 54;
            public const int Chat = 55;
            public const int Kicked = 56;
            /// <summary>Người cùng khu đổi đồ hay thú cưng (như <c>s2c/1166</c> của game gốc).</summary>
            public const int PlayerLook = 57;
            /// <summary>Máu người cùng khu đổi: <c>u64 mã, u32 máu, u32 máu tối đa</c> (giao thức 16).</summary>
            public const int PlayerHp = 58;
            public const int DailyMenu = 60;
            public const int DailyQuest = 61;
            public const int BossHp = 70;
            public const int BossBoard = 71;
            public const int BossReward = 72;
            public const int BossHistory = 73;
            public const int BossSession = 74;
            public const int MailList = 80;
            public const int MailContent = 81;
            public const int MailClaimed = 82;
            public const int MailNew = 83;
            public const int MailDeleted = 84;
            public const int MailUnread = 85;
            public const int MailSendResult = 86;
            public const int MailSentList = 87;
            public const int MarketInfo = 90;
            public const int MarketPage = 91;
            public const int MarketListed = 92;
            public const int MarketBought = 93;
            public const int MarketCancelled = 94;
            public const int GroundList = 100;
            public const int GroundAdd = 101;
            public const int GroundRemove = 102;
            public const int SmithQuote = 110;
            public const int SmithResult = 111;
            /// <summary>Số bùa nhiều nhất mỗi lần Ghép bùa, theo từng loại bùa; server cũ không gửi.</summary>
            public const int SmithCharmLimits = 112;
            /// <summary>Luật số bảo thạch (giao thức 21, <see cref="Smith.SmithMessages.GemRules(byte[])"/>): khi vào thế giới, khi admin lưu cấu hình.</summary>
            public const int GemRules = 113;
            public const int KimMenu = 114;
            public const int WelfareInfo = 120;
            public const int WelfareResult = 121;
            public const int WelfareDots = 122;
            public const int GiftCodeResult = 123;
            /// <summary>Mở cửa sổ Phúc lợi ở tab Giftcode (như <c>s2c/1224</c> rỗng của game gốc, sau dòng "Mã quà tặng" của Hương Lão): rỗng.</summary>
            public const int GiftCodeOpen = 124;
            public const int RankingTabs = 130;
            public const int RankingList = 131;
            public const int OpenFees = 140;
            public const int OpenResult = 141;
            /// <summary>Kết quả mở nhiều (trả OpenItem có số món): quà đã gộp.</summary>
            public const int OpenBatch = 142;
            /// <summary>Các hộp người chơi chọn loại đồ và loại có trong hộp (đi kèm OpenFees).</summary>
            public const int OpenChoosers = 143;
            public const int ItemDetail = 150;
            public const int UpgradePreview = 151;
            public const int GearBonus = 152;
            public const int CraftList = 160;
            public const int CraftResult = 161;
            public const int Friends = 170;
            public const int Whisper = 171;
            public const int Zones = 180;
            public const int Zone = 181;
            public const int LuckyResult = 200;
            public const int LuckyMilestones = 201;
            public const int AutoStatus = 210;
            public const int DuelInvited = 220;
            public const int DuelRefused = 221;
            public const int DuelStart = 222;
            public const int WatchList = 223;
            public const int WatchMatch = 224;
            public const int WatchStart = 225;
            /// <summary>Luật phần thưởng khiêu chiến; chưa nhận hay 0 loại tiền là ẩn mục Phần thưởng.</summary>
            public const int DuelPrizeRules = 226;
            /// <summary>Lời mời khiêu chiến có phần thưởng (DuelInvited cộng phần thưởng).</summary>
            public const int DuelPrizeInvited = 227;
            public const int PlayerInfo = 230;
            public const int ChatBlocks = 231;
            public const int ReportResult = 232;
            /// <summary>Trạng thái Đấu Trường xếp hạng (như <c>s2c/1269 0x69</c>), server tự gửi khi trạng thái đổi.</summary>
            public const int ArenaStatus = 240;
            /// <summary>Ghép được trận xếp hạng (thẻ VS), ngay trước DuelStart.</summary>
            public const int ArenaMatchFound = 241;
            /// <summary>Sổ danh hiệu: các danh hiệu đã có còn hạn, danh hiệu đang đeo, giờ máy chủ; trả lời Titles và tự gửi khi sổ đổi.</summary>
            public const int Titles = 243;
            /// <summary>Trả lời Sứ quân (như <c>s2c/1265</c>): <c>u8 loại</c> + thân.</summary>
            public const int Clan = 250;
            /// <summary>Thẻ sứ quân trên đầu người chơi (như <c>s2c/1267</c>).</summary>
            public const int ClanTags = 251;
            /// <summary>Lịch sử kênh sứ quân (như <c>s2c/1266</c>): lúc vào game, khi vào hay rời sứ quân.</summary>
            public const int ClanChat = 252;
            /// <summary>Yêu cầu vừa gửi bị từ chối và không có gói kết quả nào của nó (giao thức 19): <c>u16 opcode c2s</c>, ngay sau
            /// Notice mang lời từ chối (<see cref="PendingRequests"/>).</summary>
            public const int Refused = 254;
            public const int Error = 255;
            /// <summary>Mời kiểm thiết bị lúc vào game, ngay sau Durability: <c>u8 bật, u16 giây kiểm lại</c> (bật = 0 là công tắc từ xa tắt).
            /// Client cũ bỏ qua (không đăng ký), không đổi số giao thức.</summary>
            public const int DeviceCheck = 260;
            /// <summary>Các nền tảng hiện nút Donate trên HUD: <c>u8</c> (bit 0 Android, 1 iOS, 2 máy tính); lúc vào game khi khác 0, và mỗi
            /// lần quản trị đổi.</summary>
            public const int DonateButton = 261;
            /// <summary>Trả DonateInfo: <c>u8 đang mở</c> (0: hết gói), <c>str ngân hàng, str BIN, str số tài khoản, str chủ tài khoản, str nội
            /// dung, u64 tối thiểu, u64 bước, u64 tối đa, u8 n, n × u64 mức gợi ý</c>.</summary>
            public const int DonateInfo = 262;
            /// <summary>Tài khoản chưa xác minh Gmail, ngay trước LoginResult (<c>Games.Core.Auth.EmailVerifyAsk</c>). Bắt buộc thì LoginResult
            /// là lỗi.</summary>
            public const int EmailVerify = 263;
            /// <summary>Trả EmailVerifySend, EmailVerifyCode (<c>Games.Core.Auth.EmailVerifyAnswer</c>).</summary>
            public const int EmailVerifyResult = 264;
            /// <summary>Bảo mật tài khoản (<c>Games.Core.Security.SecurityMessages</c>): lúc vào game, và trả lời mỗi lệnh.</summary>
            public const int Security = 265;
            /// <summary>Mốc tiêu Kim (<c>Games.Core.Spend.SpendMessages</c>): lúc vào game khi có đợt, và mỗi khi đổi.</summary>
            public const int SpendInfo = 270;
            /// <summary>Mốc nạp (<c>Games.Core.Spend.SpendMessages</c>, bố cục như SpendInfo, số tiền tính bằng đồng): lúc vào game khi có đợt,
            /// mỗi khi đổi, và sau mỗi TopupClaim.</summary>
            public const int TopupInfo = 271;
            /// <summary>Toàn bộ Kho đồ (<c>Games.Core.Stash.StashMessages</c>): NPC bảo mở cửa sổ, hay trả lời C2S Stash.</summary>
            public const int Stash = 280;
            /// <summary>Trạng thái Khoá đồ (<c>Games.Core.PinLock.PinLockMessages</c>): lúc vào game, trả lời C2S PinLock, và khi server chặn một
            /// việc làm mất đồ hay tiền vì đồ đang khoá.</summary>
            public const int PinLock = 281;
            /// <summary>Sự kiện Noel (<c>Games.Core.Snow.SnowMessages</c>): lúc vào game khi có sự kiện, mỗi khi đổi, NPC bảo mở cửa sổ, và trả
            /// lời mọi C2S Snow.</summary>
            public const int SnowInfo = 290;
            /// <summary>Bảng xếp hạng Người Tuyết (<c>Games.Core.Snow.SnowMessages.Ranking</c>), trả lời C2S Snow việc 6.</summary>
            public const int SnowRanking = 291;
            /// <summary>Giới hạn chế hộp của cả đợt (<c>Games.Core.Snow.SnowMessages.Limits</c>): tới trước SnowInfo khi đổi; server cũ không
            /// gửi.</summary>
            public const int SnowLimits = 292;
            /// <summary>Mã giới thiệu đang mở (<c>Games.Core.Referral.ReferralMessages.State</c>): lúc vào game khi mở, và mỗi lần quản trị lưu.</summary>
            public const int ReferralState = 300;
            /// <summary>Trả C2S Referral (<c>Games.Core.Referral.ReferralMessages.Info</c>).</summary>
            public const int ReferralInfo = 301;
            /// <summary>Trạng thái Tranh Bá của mình (<c>Games.Core.ClanWar.ClanWarMessages.State</c>): lúc vào game khi bật, vào hay rời
            /// chiến trường, sau mỗi trận Tàn Sát, mỗi 5 giây ở chiến trường, và trả C2S ClanWar việc 0.</summary>
            public const int ClanWarState = 310;
            /// <summary>Hai bảng xếp hạng Tranh Bá (<c>Games.Core.ClanWar.ClanWarMessages.Board</c>), trả C2S ClanWar việc 1.</summary>
            public const int ClanWarBoard = 311;
            /// <summary>Giờ server của ClanWarState đi ngay sau (<c>u64</c> ms Unix; <c>Games.Core.ClanWar.ClanWarMessages.Clock</c>). Gói
            /// riêng để ClanWarState giữ 93 byte: bản game giao thức 18 đầu tiên coi thừa byte là lỗi, còn gói lạ thì bỏ qua.</summary>
            public const int ClanWarClock = 312;
            /// <summary>Captcha có bật không (<c>u8 khi đăng ký, u8 khi đăng nhập</c>, 0/1, thiếu byte hai là 0;
            /// <c>Games.Core.Auth.CaptchaMessages.ReadGuard</c>): server chỉ gửi khi có cái đang bật: ngay sau Welcome; trước RegisterResult khi
            /// kết nối chưa xin ảnh mà đăng ký bị đòi mã; trước LoginResult mỗi lần Login bị chặn vì mã trên kết nối chưa xin ảnh đăng nhập
            /// và chưa gửi Login kèm mã hay vé. Không nhận: coi như tắt.</summary>
            public const int RegisterGuard = 320;
            /// <summary>Ảnh mã xác nhận (<c>Games.Core.Auth.CaptchaMessages.Read</c>; có <c>u8 1</c> ở cuối là ảnh cho đăng nhập): trả C2S
            /// Captcha; ngay trước RegisterResult lỗi khi kết nối đó phải nhập mã; ngay trước mọi LoginResult lỗi khi kết nối đã xin ảnh đăng
            /// nhập hay đã gửi Login kèm mã hay vé. Mã 0: ẩn ô mã.</summary>
            public const int Captcha = 321;
            /// <summary>Vé đăng nhập (<c>str</c>; <c>Games.Core.Auth.CaptchaMessages.Ticket</c>): ngay trước LoginResult khi mật khẩu đúng và
            /// trước RegisterResult khi đăng ký được, chỉ khi mã đăng nhập đang bật. Login sau của tài khoản đó kèm vé thì không bị hỏi mã
            /// (tự nối lại). Chỉ giữ trong bộ nhớ.</summary>
            public const int LoginTicket = 322;
            /// <summary>Mã ghi nhớ của máy này (<c>str</c>, 64 chữ số hex; <c>Games.Core.Auth.LoginTokenMessages.Token</c>): trả C2S
            /// RememberDevice. Rỗng: máy này không còn mã (không cấp, hay mã trong C2S LoginToken không còn dùng được, tới ngay trước
            /// LoginResult lỗi): xoá mã đang giữ, hỏi lại mật khẩu.</summary>
            public const int LoginToken = 330;
            /// <summary>Giá và bật/tắt của Đổi tên, Ngoại hình (<c>Games.Core.Profile.ProfileMessages.Info</c>), trả C2S Profile việc 0.</summary>
            public const int ProfileInfo = 340;
            /// <summary>Đổi tên hay ngoại hình xong (<c>Games.Core.Profile.ProfileMessages.Done</c>): việc, tên, ngoại hình mới của mình.</summary>
            public const int ProfileDone = 341;
        }
    }
}
