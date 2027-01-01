pub mod c2s {
    pub const HELLO: u16 = 1;
    pub const REGISTER: u16 = 2;
    pub const LOGIN: u16 = 3;
    pub const PING: u16 = 4;
    /// Từ đây trở xuống cần đăng nhập trước.
    pub const ENTER_GAME: u16 = 5;
    pub const CHARACTER_OPTIONS: u16 = 6;
    pub const CREATE_CHARACTER: u16 = 7;
    /// Cần đã vào game (EnterGame có nhân vật).
    pub const TALK_NPC: u16 = 8;
    pub const MOVE: u16 = 9;
    pub const USE_PORTAL: u16 = 10;
    pub const CHALLENGE: u16 = 11;
    pub const BATTLE_MOVE: u16 = 12;
    pub const FLEE: u16 = 13;
    pub const USE_ITEM: u16 = 14;
    pub const EQUIP: u16 = 15;
    pub const UNEQUIP: u16 = 16;
    pub const ADD_POINTS: u16 = 17;
    pub const OPEN_SHOP: u16 = 18;
    pub const BUY: u16 = 19;
    pub const SELL: u16 = 20;
    pub const LEARN_SKILL: u16 = 21;
    pub const BATTLE_SKILL: u16 = 22;
    /// Bấm một nút của hộp thoại NPC (như `c2s/57`, `docs/rules/npc-menu.md`): `u32 mã NPC, u8 mã dòng`. Không trong trận.
    pub const NPC_CHOOSE: u16 = 23;
    /// Đã mở một bảng của client, cho bước `open` của nhiệm vụ (Nhiệm vụ tân thủ, `docs/rules/quests.md#nhiệm-vụ-tân-thủ`):
    /// `u8 bảng` (0 Cẩm nang, 1 Bản thân, 2 tab Chỉ số, 3 tab Kỹ năng). Game gốc gửi `c2s/1194` rỗng một lần mỗi bước;
    /// bản làm lại ghi rõ bảng để server kiểm. Trong trận server bỏ qua, không trả lời.
    pub const OPEN_PANEL: u16 = 24;
    /// Ẩn Nón (ô đánh dấu ở cửa sổ Bản thân, như `c2s/7 u8 0; u8 ẩn` của game gốc, `docs/rules/items.md#ẩn-nón`):
    /// `u8 ẩn (0, 1)`. Server lưu, trả CharacterInfo, cả khu nhận PlayerLook. Dùng được trong trận.
    pub const HIDE_HAT: u16 = 25;
    /// Ẩn Cải Trang (ô đánh dấu ở cửa sổ Bản thân, như `c2s/7 u8 2; u8 ẩn` của game gốc 1.2.1,
    /// `docs/rules/items.md#ẩn-cải-trang`): `u8 ẩn (0, 1)`. Server lưu, trả Costume, cả khu nhận PlayerLook. Dùng được trong trận.
    pub const HIDE_COSTUME: u16 = 29;
    /// Ẩn Chỉ Số (ô đánh dấu ở tab Chỉ số của Bản thân, như `c2s/7 u8 3; u8 ẩn` của game gốc 1.2.1,
    /// `docs/rules/social.md#ẩn-chỉ-số`): `u8 ẩn (0, 1)`. Server lưu, trả StatsHidden. Dùng được trong trận.
    pub const HIDE_STATS: u16 = 31;
    /// Dùng nhiều món một lần (bản làm lại, `docs/rules/items.md#dùng-nhiều`): `u8 ô túi, u16 số món`. Chỉ món cộng dồn được
    /// (EXP, x2 EXP, khoá EXP, giờ tự động); ngoài trận. Trả như UseItem: một thông báo ghi "N Tên món", túi, hiệu ứng.
    pub const USE_MANY: u16 = 32;
    /// Xin Bản đồ thế giới (như `c2s/11 "M99"`, `docs/rules/movement.md#bản-đồ-thế-giới`): rỗng. Trả WorldMap. Dùng được
    /// trong trận.
    pub const WORLD_MAP: u16 = 26;
    /// Vào thành trên Bản đồ thế giới (như `c2s/13 ("M99", dòng)`): `u8 dòng` (0 là bản đồ 1). Không trong trận. Được thì như
    /// UsePortal (Map, Zone, Mobs…), không thì Notice với lời của game gốc.
    pub const ENTER_REGION: u16 = 27;
    /// Chat trong trận khiêu chiến (`docs/rules/arena.md#chat-trong-trận`) [project đặt; game gốc có bong bóng chat của đối
    /// thủ nhưng gói chưa giải mã]: `str chữ`. Chỉ khi đang đánh khiêu chiến (cả xếp hạng); không thì Notice "không trong
    /// trận". Server gửi BattleChat cho đối thủ và người xem, không gửi lại người nói; câu bị từ chối thì người nói nhận
    /// BattleChat mã 0. Gói thêm, không tăng giao thức.
    pub const BATTLE_CHAT: u16 = 28;
    /// Bỏ sớm một hiệu ứng có hạn giờ (bấm ngôi sao dưới khung nhân vật, `docs/rules/items.md#khoá-exp`): `u8 loại` như gói
    /// Effects, hiện chỉ 2 (khoá EXP của Ẩn Binh Phù). Trả Effects và Notice. Client chỉ gửi khi đang thấy hiệu ứng đó, mà
    /// server cũ không có, nên không tăng giao thức.
    pub const END_EFFECT: u16 = 30;
    pub const REPAIR: u16 = 40;
    pub const DROP_ITEM: u16 = 41;
    pub const SORT_BAG: u16 = 42;
    pub const CHAT: u16 = 50;
    pub const DAILY_MENU: u16 = 60;
    pub const DAILY_ACTION: u16 = 61;
    pub const BOSS_BOARD: u16 = 70;
    /// Lịch sử phiên boss thế giới (`docs/rules/boss.md#lịch-sử-phiên`; khác game gốc, chủ game chọn 08/12): danh sách
    /// `u32 mã spawn (0: boss thế giới đầu tiên), u16 trang (từ 1)`; một phiên `u64 mã phiên`. Dùng được trong trận.
    pub const BOSS_HISTORY: u16 = 73;
    pub const BOSS_SESSION: u16 = 74;
    pub const MAIL_LIST: u16 = 80;
    pub const MAIL_OPEN: u16 = 81;
    pub const MAIL_CLAIM: u16 = 82;
    pub const MAIL_CLAIM_ALL: u16 = 83;
    pub const MAIL_DELETE: u16 = 84;
    pub const MAIL_DELETE_SPENT: u16 = 85;
    /// Gửi thư cho người chơi khác (`docs/rules/mail.md#gửi-thư`, như `c2s/1280`): `str người nhận, str chủ đề,
    /// str nội dung, u8 n, n × {u8 ô túi, u16 số lượng}`. Không trong trận. Thư đã gửi (như `c2s/1281`): rỗng.
    pub const MAIL_SEND: u16 = 86;
    pub const MAIL_SENT_LIST: u16 = 87;
    pub const MARKET_OPEN: u16 = 90;
    pub const MARKET_PAGE: u16 = 91;
    pub const MARKET_SELL: u16 = 92;
    pub const MARKET_BUY: u16 = 93;
    pub const MARKET_CANCEL: u16 = 94;
    pub const MARKET_EXTEND: u16 = 95;
    /// Tìm theo tên, xếp theo giá (`docs/rules/market.md#tìm-và-xếp`; game gốc không có, yêu cầu người dùng 03/12):
    /// `u8 mục (0–8; 255 Đang bán), u16 trang (từ 1), u8 xếp (0 mới đăng trước, 1 giá mỗi cái tăng, 2 giảm), str tên`.
    /// Trả MarketPage như MarketPage 91.
    pub const MARKET_SEARCH: u16 = 96;
    pub const PICK_UP: u16 = 100;
    pub const SMITH_UPGRADE: u16 = 110;
    pub const SMITH_FUSE: u16 = 111;
    pub const SMITH_SPLIT: u16 = 112;
    pub const SMITH_TRANSMUTE: u16 = 113;
    pub const KIM_MENU: u16 = 114;
    pub const KIM_EXCHANGE: u16 = 115;
    /// Trang bị → Đổi hệ trang bị (`docs/rules/smith.md#đổi-hệ-trang-bị`): `u8 việc, u8 n, n × u8 ô` (1 trang bị, 1 chồng
    /// Linh Châu).
    pub const SMITH_REELEMENT: u16 = 116;
    /// Chế tạo → Ghép Nhẫn Luyện Ngục (`docs/rules/smith.md#ghép-nhẫn-luyện-ngục`): `u8 việc, u8 n, n × u8 ô` (2 nhẫn).
    pub const SMITH_RING_MERGE: u16 = 117;
    /// Linh thú & cánh (`docs/rules/smith.md#linh-thú`): `u8 việc, u8 loại (0 Khai Linh, 1 Tẩy Linh, 2 Phóng sinh), u8 n,
    /// n × u8 ô` (thú cưng và chồng Khai Linh Đan hoặc Tẩy Linh Phù).
    pub const SMITH_SPIRIT: u16 = 118;
    /// Ghép bùa (`docs/rules/smith.md#ghép-bùa`): `u8 việc, u8 n, n × {u8 ô, u16 số bùa}`.
    pub const SMITH_CHARM: u16 = 119;
    /// Phúc lợi: điểm danh tháng, quà thăng cấp, quà online (docs/rules/welfare.md).
    pub const WELFARE_OPEN: u16 = 120;
    pub const WELFARE_CHECK_IN: u16 = 121;
    pub const WELFARE_CLAIM: u16 = 122;
    /// Mã quà tặng (`docs/rules/giftcode.md`; tab Giftcode của Phúc lợi): `str mã`. Dùng được trong trận.
    pub const GIFT_CODE: u16 = 123;
    /// Linh thú & cánh → Tẩy cánh, cải trang (`docs/rules/smith.md#tẩy-cánh-cải-trang`): `u8 việc, u8 n, n × u8 ô` (cánh hay cải
    /// trang, chồng phù tẩy).
    pub const SMITH_GEAR_WASH: u16 = 124;
    /// Bảo thạch (giao thức 21, `docs/rules/smith.md#bảo-thạch`): một mã cho Đục lỗ, Nâng sao, Khảm, Tháo, Chế Tạo Bảo Thạch,
    /// Dung hợp. `u8 việc (0 hỏi giá, 1 làm), u8 mã việc (11–16), u16 lần hỏi, u8 ô món, u8 ô viên đá (khảm), u8 lỗ (tháo,
    /// từ 0), u8 cấp (chế), u8 dùng nguyên liệu khoá (chế), u8 n, n × {u8 ô, u16 số lượng}`; không có là 255. Làm (việc 1)
    /// thêm giá người chơi đã thấy `u64 phí, u64 Kim, u8 tỉ lệ, u8 n × {u32 mã, u8 cấp, u32 số} nguyên liệu`; khác giá hiện tại là từ chối.
    pub const SMITH_GEM: u16 = 125;
    /// Tự chọn đá cho Nâng cấp (`docs/rules/smith.md#tự-chọn-đá`, chủ game 29/12): `u8 ô món, u8 cẩn thận`. Trả SmithAutoStones;
    /// không làm được thì Notice + Refused như mọi việc Pháp sư. App chỉ gửi khi đã nhận SmithFeatures có cờ này (server cũ không
    /// biết mã này sẽ cắt kết nối).
    pub const SMITH_AUTO_STONES: u16 = 126;
    /// Bảng xếp hạng (`docs/rules/ranking.md`): mở (danh sách tab rồi tab 0), xem một tab. Dùng được trong trận.
    pub const RANKING_OPEN: u16 = 130;
    pub const RANKING_TAB: u16 = 131;
    /// Đập trứng, mở rương (`docs/rules/open.md`): đập món ở một ô (`u8 ô`, thêm `u16 số món` là mở nhiều), hỏi bảng phí.
    pub const OPEN_ITEM: u16 = 140;
    pub const OPEN_FEES: u16 = 141;
    /// Hộp chọn loại đồ (`docs/rules/open.md#hộp-chọn-loại-đồ`): mở, nhận một món ngẫu nhiên của loại đã chọn
    /// (`u8 ô, u32 mã hộp, u8 loại`).
    pub const OPEN_CHOOSE: u16 = 142;
    /// Hộp chọn món (`docs/rules/open.md#hộp-chọn-món`): mở, nhận đúng món đã chọn (`u8 ô, u32 mã hộp, u32 mã món`).
    pub const OPEN_PICK: u16 = 143;
    /// Chỉ số một món (`docs/rules/items.md#chỉ-số-riêng-từng-món`): `u8 nơi (0 đang mặc, 1 túi, 2 kho đồ), u8 ô`. Dùng được trong trận.
    pub const ITEM_DETAIL: u16 = 150;
    /// Chế tạo ở Pháp sư (`docs/rules/craft.md`): hỏi bảng công thức (rỗng); chế `u16 mã, u16 số lần (0 là hết)`.
    pub const CRAFT_LIST: u16 = 160;
    pub const CRAFT: u16 = 161;
    /// Bạn bè và chat riêng (`docs/rules/friends.md`): danh sách (rỗng); thêm, xoá `u64 mã nhân vật`;
    /// chat riêng `u64 mã người nhận, str chữ`. Dùng được trong trận.
    pub const FRIEND_LIST: u16 = 170;
    pub const FRIEND_ADD: u16 = 171;
    pub const FRIEND_REMOVE: u16 = 172;
    pub const WHISPER: u16 = 173;
    /// Khu của bản đồ (`docs/rules/zones.md`): danh sách khu (rỗng); đổi khu `u8 khu`. Không trong trận.
    pub const ZONE_LIST: u16 = 180;
    pub const ZONE_SWITCH: u16 = 181;
    /// Lật hình may mắn (`docs/rules/lucky.md`, như `c2s/1189`): `u8 chế độ (0 Chọn, 1 Lật x10), u8 ô (0–8)`.
    /// Không trong trận.
    pub const LUCKY_FLIP: u16 = 200;
    /// Thưởng mốc lượt lật (giao thức 16, `docs/rules/lucky.md#thưởng-mốc`) [project đặt]: rỗng, client gửi khi mở cửa sổ
    /// Lật hình. Trả LuckyMilestones. Dùng được trong trận.
    pub const LUCKY_MILESTONES: u16 = 201;
    /// Tự động đánh quái (`docs/rules/auto.md`, như `c2s/1276`): `u8 loại`; 0 mở cửa sổ (hết gói); 1 bắt đầu
    /// `u16 n, n × u32 mã loại quái, u8 cờ` (bit 0 có kỹ năng tự dùng, bit 1 dùng bình máu); 2 dừng `u8 lý do`
    /// (0 bấm Dừng hay tạm dừng, 1 dừng có lời báo, 2 bấm "Tự chơi" trong trận). Dùng được trong trận (bắt đầu thì bị
    /// từ chối).
    pub const AUTO: u16 = 210;
    /// Khiêu chiến tự do ở Đấu Trường (`docs/rules/arena.md`, như `c2s/16` của game gốc): `str tên người được mời,
    /// u8 cho xem, u8 không dùng kỹ năng`. Không trong trận.
    /// Có phần thưởng (`docs/rules/arena.md#phần-thưởng-khiêu-chiến`) thì thêm `u8 loại tiền (0 Xu, 2 Kim), u64 số mỗi bên góp`;
    /// không có thì không thêm byte nào (như client cũ).
    pub const DUEL_INVITE: u16 = 220;
    /// Trả lời lời mời (như `c2s/17`): `u64 mã lời mời, u8 đồng ý (0 từ chối)`. Không trong trận.
    pub const DUEL_ANSWER: u16 = 221;
    /// Danh sách trận đang diễn ra (cửa sổ "Trận đang diễn ra", như `c2s/1269 08` / `09`): `u8 lệnh` (0 làm mới, 1 đóng).
    /// Mở cửa sổ là dòng "Danh sách trận đấu" của Lôi Đài Quan. Dùng được trong trận.
    pub const WATCH_LIST: u16 = 222;
    /// Xem một trận (như `c2s/49 (tên, 1)`): `u64 mã trận`. Không trong trận.
    pub const WATCH_START: u16 = 223;
    /// Thôi xem (như `c2s/49 (tên mình, 0)`): hết gói. Dùng được khi đang xem.
    pub const WATCH_LEAVE: u16 = 224;
    /// Người chơi khác (`docs/rules/social.md`): Xem thông tin `u64 mã` (như `c2s/9` byte 0x6b); Chặn chat `u8 lệnh`
    /// (0 danh sách, 1 chặn, 2 bỏ chặn), lệnh 1, 2 thêm `u64 mã` (như `c2s/1284`); Báo cáo `u64 mã, u8 lý do` (0 Khác,
    /// 1 Spam, 2 Xúc phạm, 3 Lừa đảo; như `c2s/1285`). Dùng được trong trận.
    pub const PLAYER_INFO: u16 = 230;
    pub const CHAT_BLOCK: u16 = 231;
    pub const REPORT: u16 = 232;
    /// Đấu Trường xếp hạng (`docs/rules/arena.md#đấu-trường-xếp-hạng`): hỏi trạng thái (như `c2s/1269 07`, client gửi mỗi
    /// khi vào Đấu Trường hay mở tab "Đấu"): rỗng, trả ArenaStatus. Rời hàng chờ từ tab "Đấu" (như `c2s/57 (1, "M29", 168)`):
    /// rỗng, trả ArenaStatus rồi Notice "Đã rời hàng chờ Đấu trường", kể cả khi không đứng trong hàng. Dùng được trong trận.
    pub const ARENA_STATUS: u16 = 240;
    pub const ARENA_LEAVE_QUEUE: u16 = 241;
    /// Báo danh từ tab "Đấu" (game gốc gửi `c2s/57 (0, "M29", 168)` thẳng từ tab, không cần đứng cạnh NPC): rỗng; điều kiện
    /// như dòng Báo danh của Lôi Đài Quan (đứng ở Đấu Trường, cấp ≥ 30, phiên đang mở, không trong trận) trừ khoảng cách tới
    /// NPC. Trả ArenaStatus rồi Notice như dòng đó; ngoài Đấu Trường chỉ Notice "Chỉ báo danh được trong Đấu Trường".
    pub const ARENA_SIGNUP: u16 = 242;
    /// Sổ danh hiệu (giao thức 14, docs/rules/arena.md#danh-hiệu) [project đặt]: xin sổ (rỗng), trả Titles.
    pub const TITLES: u16 = 243;
    /// Đeo một danh hiệu trong sổ, hay tháo danh hiệu đang đeo: `u16 danh hiệu` (0 = Tháo). Trả Notice, CharacterInfo, Titles;
    /// người cùng khu nhận PlayerLook.
    pub const TITLE_WEAR: u16 = 244;
    /// Sứ quân (`docs/rules/clan.md#giao-thức`; như `c2s/1265` của game gốc, giữ số lệnh): `u8 lệnh` + trường của lệnh.
    /// Trả Clan và Notice. Dùng được trong trận.
    pub const CLAN: u16 = 250;
    /// Kết quả kiểm thiết bị (`docs/rules/device.md`) [project đặt]: `u8 nền tảng, u32 cờ, u32 cờ đã kiểm, str phiên bản app,
    /// str máy, str hệ điều hành, str mã máy đã băm (32 hex hay rỗng), u8 n, n × str bằng chứng`. Client chỉ gửi sau khi nhận DeviceCheck (server cũ không gửi gói đó, nên client
    /// mới không bao giờ gửi gói lạ tới server cũ). Không trả lời; có công cụ can thiệp thì một Notice mỗi phiên. Dùng được
    /// trong trận. Không đổi giao thức (client cũ không gửi).
    pub const DEVICE_REPORT: u16 = 260;
    /// Mở cửa sổ Nạp Kim (`docs/rules/donate.md#nút-nạp-kim-trong-game`) [project đặt]: rỗng, trả DonateInfo. Client chỉ gửi khi
    /// đang hiện nút (đã nhận DonateButton), nên không gửi gói lạ tới server cũ. Dùng được trong trận.
    pub const DONATE_INFO: u16 = 261;
    /// Xác minh Gmail (`docs/rules/verify.md#giao-thức`) [project đặt]: rỗng, gửi mã 6 số tới Gmail lúc đăng ký. Chỉ sau khi nhận
    /// EmailVerify trên kết nối này (server cũ không gửi gói đó). Trả EmailVerifyResult.
    pub const EMAIL_VERIFY_SEND: u16 = 263;
    /// `str mã`. Trả EmailVerifyResult; đúng thì đăng nhập lại là vào được.
    pub const EMAIL_VERIFY_CODE: u16 = 264;
    /// Cửa sổ Bảo mật (`docs/rules/security.md#gói`) [project đặt]: `u8 việc`; 0 hỏi lại; 1 đổi mật khẩu `str mật khẩu hiện tại, str
    /// mật khẩu mới, str nhập lại`; 2 gửi mã xác minh Gmail; 3 nhập mã đó `str mã`. Luôn trả Security. Client chỉ gửi sau khi đã
    /// nhận Security, nên không gửi gói lạ tới server cũ. Dùng được trong trận.
    pub const SECURITY: u16 = 265;
    /// Nhận quà Mốc tiêu Kim (`docs/rules/spend.md#gói`) [project đặt]: `u32 mã mốc` (0: mọi mốc nhận được). Trả SpendInfo. Client
    /// chỉ gửi khi đang hiện tab (đã nhận SpendInfo), nên không gửi gói lạ tới server cũ. Không dùng được trong trận.
    pub const SPEND_CLAIM: u16 = 270;
    /// Nhận quà Mốc nạp (`docs/rules/topup.md#gói`) [project đặt]: `u32 mã mốc` (0: mọi mốc nhận được). Trả TopupInfo. Client
    /// chỉ gửi khi đang hiện tab (đã nhận TopupInfo), nên không gửi gói lạ tới server cũ. Không dùng được trong trận.
    pub const TOPUP_CLAIM: u16 = 271;
    /// Kho đồ (`docs/rules/stash.md#gói`, như `c2s/1294` của game gốc 1.2.1): `u8 việc`; 1 cất vào `u8 ô túi, u32 mã món,
    /// u16 số lượng`; 2 lấy ra `u8 ô kho, u32 mã món, u16 số lượng`; 3 sắp xếp. Trả Stash (kể cả khi từ chối, sau Notice).
    /// Client chỉ gửi khi cửa sổ đang mở (đã nhận Stash), nên không gửi gói lạ tới server cũ. Không dùng được trong trận.
    pub const STASH: u16 = 280;
    /// Khoá đồ (`docs/rules/pin-lock.md`) [project đặt]: `u8 việc`; 1 mở khoá `str mã`; 2 khoá ngay; 3 đặt mã `str mã`;
    /// 4 đổi mã `str mã cũ, str mã mới`; 5 bỏ mã `str mã`; 6 quên mã, gửi mã tới Gmail; 7 đặt lại `str mã trong thư, str mã
    /// mới`; 8 chọn giờ tự khoá `str mã, u16 phút (0: tắt)`. Luôn trả PinLock. Client chỉ gửi sau khi đã nhận PinLock, nên không gửi gói lạ tới server cũ. Dùng được
    /// trong trận.
    pub const PIN_LOCK: u16 = 281;
    /// Sự kiện Noel (`docs/rules/snow.md#gói`) [project đặt]: `u8 việc`; 0 hỏi lại; 1 chế hộp `u32 mã hộp, u16 số`; 2 nhận Hoa
    /// Tuyết của ngày; 3 mua Hoa Tuyết `u16 số`; 4 đắp Người Tuyết `u16 số khối`; 5 nhận quà mốc `u8 bảng (0 hộp đã mở, 1 khối
    /// đã đắp), u32 mã mốc` (0: mọi mốc nhận được); 6 bảng xếp hạng Người Tuyết (trả SnowRanking, không có sự kiện thì
    /// SnowInfo tắt). Việc 0–5 luôn trả SnowInfo. Client chỉ gửi khi cửa sổ đang mở (đã nhận SnowInfo), nên không gửi gói lạ
    /// tới server cũ. Không dùng được trong trận.
    pub const SNOW: u16 = 290;
    /// Mã giới thiệu (`docs/rules/referral.md#gói`) [project đặt]: `u8 việc`; 0 hỏi lại, 1 nhập mã `str mã`. Luôn trả
    /// ReferralInfo; mã bị từ chối thì thêm Notice trước đó. Client chỉ gửi sau khi nhận ReferralState bật, nên không gửi gói lạ
    /// tới server cũ. Dùng được trong trận.
    pub const REFERRAL: u16 = 300;
    /// Tranh Bá Sứ Quân (`docs/rules/clan.md#gói-tranh-bá`) [project đặt]: `u8 việc`; 0 hỏi trạng thái (trả ClanWarState), 1 hỏi
    /// bảng xếp hạng (trả ClanWarBoard). Giao thức 18. Dùng được trong trận.
    pub const CLAN_WAR: u16 = 310;
    /// Xin ảnh mã xác nhận (`docs/rules/register-guard.md#giao-thức`) [project đặt]: rỗng là ảnh để đăng ký, `u8 1` là ảnh
    /// để đăng nhập (23/12). Trả Captcha. Dùng được trước khi đăng nhập (sau Hello). Client chỉ gửi sau khi nhận
    /// RegisterGuard bật cho việc đó, nên không gửi gói lạ tới server cũ.
    pub const CAPTCHA: u16 = 320;
    /// Đăng nhập bằng mã ghi nhớ máy (`docs/rules/remember.md`) [project đặt]: `str tên, str mã` (mã: 64 chữ số hex server
    /// cấp trong LoginToken). Thay gói Login: không gửi mật khẩu, không hỏi mã xác nhận. Trả LoginResult như Login; mã sai,
    /// hết hạn hay đã thu hồi thì LoginToken rỗng tới ngay trước LoginResult lỗi. Giao thức 19: phiên chào bằng số nhỏ hơn
    /// gửi gói này là gói lạ.
    pub const LOGIN_TOKEN: u16 = 330;
    /// Xin mã ghi nhớ cho máy này (`docs/rules/remember.md`) [project đặt]: `str mã máy đã băm` (như DeviceReport, rỗng khi
    /// không đọc được). Chỉ sau khi mật khẩu vừa được chứng minh trên kết nối này (Login đúng, đăng ký xong, đổi mật khẩu
    /// trong game), mỗi lần chứng minh một mã. Luôn trả LoginToken (rỗng: không cấp). Giao thức 19.
    pub const REMEMBER_DEVICE: u16 = 331;
    /// Bỏ ghi nhớ máy này (`docs/rules/remember.md`) [project đặt]: `str tên, str mã`. Xoá đúng mã đó trên server; dùng được
    /// trước khi đăng nhập (màn Đăng nhập). Không trả lời. Giao thức 19.
    pub const FORGET_DEVICE: u16 = 332;
    /// Các gói có trong máy (`docs/rules/package-guard.md#gói`) [project đặt 27/12]: `u8 n (≤ 64), n × str gói` (chỉ gói của
    /// PackageCheck mà máy có; n = 0: không có gói nào). Chỉ gửi sau PackageCheck, mỗi lần quét (lúc nhận và mỗi lần quay lại
    /// game ở màn Đăng nhập). Dùng được trước khi đăng nhập. Server không trả lời.
    pub const PACKAGE_REPORT: u16 = 360;
    /// Đổi tên, Ngoại hình ở nhóm "Nhân vật" của menu ba gạch (`docs/rules/profile.md#gói`) [project đặt giá]: `u8 việc`; 0 hỏi
    /// giá (trả ProfileInfo); 1 đổi tên `str tên mới`; 2 đổi ngoại hình `u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc`. Được
    /// thì Notice, CharacterInfo rồi ProfileDone; từ chối chỉ Notice. Việc 1, 2 không làm được trong trận. Client chỉ gửi khi
    /// bấm menu, server cũ không có gói này thì trả opcode lạ: không tăng giao thức.
    pub const PROFILE: u16 = 340;
    /// Thập Nhị Ải (`docs/rules/trials.md`) [project đặt 30/12]: `u8 việc, u8 a, u8 b`: 1 hỏi trạng thái; 2 xuất trận;
    /// 3 vào ải kế; 4 chọn thẻ (a: thứ tự trong 3 thẻ, 255 không lấy; b: thứ tự thẻ phải bỏ, 255 không bỏ); 5 Nghỉ quân (a 0)
    /// hay Liều (a 1); 6 dừng leo và nhận luôn quà (túi đầy thì từ chối, lượt còn nguyên); 7 trả Kim đánh tiếp ải vừa thua, thêm `u32 giá đã đồng ý`
    /// (giá vừa đổi thì Notice, Refused rồi TrialInfo mới); 8 nhận hết quà khi hết lượt. Trả TrialInfo; vào ải (3, 7) thì trả TrialCharge rồi BattleStart. Trong trận chỉ nhận việc 1.
    pub const TRIALS: u16 = 370;
}

pub mod s2c {
    pub const WELCOME: u16 = 1;
    pub const REGISTER_RESULT: u16 = 2;
    pub const LOGIN_RESULT: u16 = 3;
    pub const PONG: u16 = 4;
    pub const ENTER_RESULT: u16 = 5;
    pub const CHARACTER_OPTIONS: u16 = 6;
    pub const CREATE_RESULT: u16 = 7;
    pub const CHARACTER_INFO: u16 = 8;
    pub const BAG: u16 = 9;
    pub const QUESTS: u16 = 10;
    /// Hộp thoại NPC (như `s2c/57`): `u32 mã NPC, str tên, str lời, u8 n, n × {u8 mã dòng, str chữ trên nút}`.
    pub const NPC_SAY: u16 = 11;
    pub const QUEST_DONE: u16 = 12;
    pub const NOTICE: u16 = 13;
    pub const MAP: u16 = 14;
    pub const POSITION: u16 = 15;
    pub const MOBS: u16 = 16;
    pub const BATTLE_START: u16 = 17;
    pub const BATTLE_TURN: u16 = 18;
    pub const BATTLE_SKIP: u16 = 19;
    pub const BATTLE_END: u16 = 20;
    pub const EQUIPMENT: u16 = 21;
    pub const SHOP: u16 = 22;
    pub const BATTLE_ITEM: u16 = 23;
    pub const SKILLS: u16 = 24;
    pub const BATTLE_CAST: u16 = 25;
    /// Trả lời NpcChoose không mở menu con và không báo gì (nút OK, nút không còn trong menu đang mở): rỗng. Client tắt
    /// hộp "Vui lòng chờ..." (`docs/rules/npc-menu.md#client`).
    pub const NPC_CLOSE: u16 = 26;
    /// Đích của các bước nhiệm vụ, gửi ngay sau mỗi Quests (dấu hỏi trên NPC, tìm đường): `u16 n`, mỗi nhiệm vụ
    /// `u32 mã, u8 số bước`, mỗi bước `u32 chỗ (ffffffff = không có), u8 loại đích, u32 đích`. Client cũ không đăng ký
    /// nên bỏ qua; Quests giữ nguyên bố cục.
    pub const QUEST_GOALS: u16 = 27;
    /// Bản đồ thế giới của nhân vật (như `s2c/11 "M99"`): trả lời WorldMap (mở 0), hay sau UsePortal ở biển "Bản đồ" (mở 1).
    pub const WORLD_MAP: u16 = 28;
    /// Trận tính giờ (BattleStart kiểu 1: Bạch Hổ, Luyện Ngục): quái đánh một đòn theo đồng hồ (như `s2c/21` của game gốc):
    /// `u32 sát thương, u8 hụt (1 hụt, 2 cản đòn), u8 chí mạng, chỉ số người chơi, chỉ số quái, u8 lượt sau (0 người
    /// chơi, 255 hết trận), u16 giây tới đòn kế (0 khi hết trận)`. Không có số thứ tự gói: nước đang gửi vẫn hợp lệ.
    pub const BATTLE_BLOW: u16 = 29;
    /// Đồ thị cổng và cấp của từng bản đồ cho "Ấn để tìm đường" qua nhiều bản đồ (như `s2c/1274` của game gốc,
    /// docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác), gửi lúc vào game: `u16 n, n × {u16 bản đồ đi, u32 mã cổng,
    /// u16 bản đồ đến}` (cổng `kind = "map"`, đúng thứ tự trong world.toml), `u16 m, m × {u16 bản đồ, u16 cấp}`. Client cũ
    /// không đăng ký nên bỏ qua.
    pub const MAP_GRAPH: u16 = 30;
    /// Bản đồ có đích của từng bước nhiệm vụ (như `sqpo.h` của game gốc), gửi ngay sau mỗi QuestGoals, cùng thứ tự: `u16 n`,
    /// mỗi nhiệm vụ `u32 mã, u8 số bước`, mỗi bước `u8 m, m × u16 bản đồ`. Client cũ không đăng ký nên bỏ qua.
    pub const QUEST_MAPS: u16 = 31;
    /// Mã các loại quái là boss (`boss = true`) trong các con của gói Mobs cùng khu, gửi ngay trước Mobs khi vào bản đồ, đổi
    /// khu, và gửi lại khi quản trị viên sửa quái: `u16 n, n × u32 mã quái`. Client tô tên đỏ và bỏ khỏi danh sách Tự động
    /// theo gói này. Client cũ không đăng ký nên bỏ qua; Mobs giữ nguyên bố cục.
    pub const MOB_BOSSES: u16 = 32;
    /// Câu chat trong trận khiêu chiến (trả lời c2s BattleChat của người khác): `u64 mã người nói, u8 bên (0 bên dưới,
    /// 1 bên trên, theo phía người nhận: đối thủ luôn 1, người xem nhìn từ phía người mời), str chữ`. Client hiện bong bóng
    /// ở phía đó, ẩn nếu đã chặn chat người nói. Mã người nói 0: câu của chính người nhận bị từ chối (trống, quá dài, quá
    /// nhanh), chữ là lời từ chối; không dùng Notice vì Notice giữa trận là lời từ chối nước đi. Client cũ không đăng ký nên bỏ qua.
    pub const BATTLE_CHAT: u16 = 33;
    /// ID nhân vật của chính người chơi (`u64`, = 100000000 + mã nhân vật, docs/rules/characters.md#id-nhân-vật), gửi ngay
    /// sau CharacterInfo khi vào game. Client hiện ở Bản thân và Cài đặt, bấm để sao chép. Client cũ không đăng ký nên bỏ qua.
    pub const SELF_ID: u16 = 34;
    /// Cải trang của chính người chơi (docs/rules/items.md#hạn-cải-trang): `u8 Ẩn Cải Trang, u8 n, n × {u8 nơi (0 đang mặc, 1 túi), u8 ô, u8 trạng thái, u64 số}`; trạng
    /// thái 0 đã hết hạn (số 0), 1 chưa bắt đầu (số ngày), 2 đang đếm (ms Unix lúc hết). Cải trang vĩnh viễn không có dòng.
    /// Gửi trước CharacterInfo, Bag, Equipment mỗi lần túi hay đồ mặc đổi. Client cũ không đăng ký nên bỏ qua.
    pub const COSTUME: u16 = 35;
    /// Ẩn Chỉ Số của một nhân vật (`docs/rules/social.md#ẩn-chỉ-số`): `u64 mã nhân vật, u8 ẩn`. Của chính mình: lúc vào game và
    /// sau HideStats (client hiện ô đánh dấu khi đã nhận). Của người khác: ngay trước PlayerInfo của người đang ẩn. Gói
    /// riêng vì client cũ đọc PlayerInfo tới đúng byte cuối; client cũ không đăng ký gói này nên bỏ qua.
    pub const STATS_HIDDEN: u16 = 36;
    pub const EFFECTS: u16 = 40;
    pub const DURABILITY: u16 = 41;
    pub const BAG_SLOTS: u16 = 42;
    pub const PLAYERS: u16 = 50;
    pub const PLAYER_ENTER: u16 = 51;
    pub const PLAYER_LEAVE: u16 = 52;
    pub const PLAYER_MOVE: u16 = 53;
    pub const PLAYER_UPDATE: u16 = 54;
    pub const CHAT: u16 = 55;
    pub const KICKED: u16 = 56;
    /// Người cùng khu đổi đồ hay thú cưng (như `s2c/1166` của game gốc): `u64 mã` rồi đuôi đồ của PlayerInfo.
    pub const PLAYER_LOOK: u16 = 57;
    /// Máu người cùng khu đổi (hết trận, uống bình, hồi sinh, lên cấp, đổi đồ, cộng điểm…): `u64 mã, u32 máu, u32 máu tối
    /// đa` như đoạn máu của khối người chơi (giao thức 16). Chỉ gửi khi khác lần báo trước.
    pub const PLAYER_HP: u16 = 58;
    pub const DAILY_MENU: u16 = 60;
    pub const DAILY_QUEST: u16 = 61;
    pub const BOSS_HP: u16 = 70;
    pub const BOSS_BOARD: u16 = 71;
    pub const BOSS_REWARD: u16 = 72;
    /// Lịch sử phiên, mới trước: `u32 mã spawn, u16 trang, u16 số trang, u32 số phiên, u8 n, n × {u64 mã phiên, u64 lúc mở,
    /// u64 lúc hết (ms), u8 kết quả (1 bị tiêu diệt, 2 tẩu thoát), str người kết liễu ("" không có), u8 bậc của người kết
    /// liễu, u32 người tham gia, u8 m, m × {u8 bậc, u16 cấp từ, u16 cấp đến (0 không giới hạn), u64 mã nhân vật, str tên,
    /// u16 cấp, u64 sát thương}}` (người đứng đầu mỗi bậc có người đánh).
    pub const BOSS_HISTORY: u16 = 73;
    /// Một phiên đã hết, chỉ đọc: `u64 mã phiên, u64 lúc hết (ms)` rồi đúng bố cục BossBoard (trạng thái 1 hay 2, giờ mở
    /// tới 0, mỗi bậc tối đa 255 dòng, dòng của người xem tính trên cả bảng).
    pub const BOSS_SESSION: u16 = 74;
    pub const MAIL_LIST: u16 = 80;
    pub const MAIL_CONTENT: u16 = 81;
    pub const MAIL_CLAIMED: u16 = 82;
    pub const MAIL_NEW: u16 = 83;
    pub const MAIL_DELETED: u16 = 84;
    pub const MAIL_UNREAD: u16 = 85;
    /// Kết quả gửi thư `u8 (0 đã gửi), str lời` (như `s2c/1280`); Thư đã gửi (như `s2c/1281`).
    pub const MAIL_SEND_RESULT: u16 = 86;
    pub const MAIL_SENT_LIST: u16 = 87;
    pub const MARKET_INFO: u16 = 90;
    pub const MARKET_PAGE: u16 = 91;
    pub const MARKET_LISTED: u16 = 92;
    pub const MARKET_BOUGHT: u16 = 93;
    pub const MARKET_CANCELLED: u16 = 94;
    pub const GROUND_LIST: u16 = 100;
    pub const GROUND_ADD: u16 = 101;
    pub const GROUND_REMOVE: u16 = 102;
    pub const SMITH_QUOTE: u16 = 110;
    pub const SMITH_RESULT: u16 = 111;
    /// Số bùa nhiều nhất mỗi lần Ghép bùa (`docs/rules/smith.md#ghép-bùa`) [project đặt]: `u8 n, n × {u32 mã bùa, u8 số bùa}`. Gửi trước
    /// SmithQuote khi hỏi giá Ghép bùa lúc cửa sổ trống. Client cũ không đăng ký nên bỏ qua (giữ 4 bùa): không tăng giao thức.
    pub const SMITH_CHARM_LIMITS: u16 = 112;
    /// Luật Bảo thạch app cần để chặn trước và hiện giá tháo, chỉ số đá (giao thức 21, `docs/rules/smith.md#bảo-thạch`):
    /// `u8 cấp tối đa, u8 cho khảm trùng loại, u8 số lỗ tối đa, u8 số sao tối đa, u32 bảo thạch loại 1, u32 Búa Đục Lỗ, u32
    /// Búa Đặc Biệt, u32 Đá Tăng Sao, u8 n × u32 Kim tháo theo cấp, u8 k × {u8 mã chỉ số, u8 n × u32 chỉ số theo cấp}`. Gửi khi
    /// vào thế giới và khi admin lưu khoá `smith`.
    pub const GEM_RULES: u16 = 113;
    pub const KIM_MENU: u16 = 114;
    /// % chỉ số mỗi sao của Nâng sao (`docs/rules/smith.md#bảo-thạch`) [project đặt 27/12]: `u8 n, n × u16 % của sao 1..n`. Gửi
    /// ngay sau mỗi GemRules để bảng chi tiết món tách phần đá + sao khỏi tổng. Gói mới, client cũ bỏ qua: không tăng giao thức.
    pub const GEM_STARS: u16 = 115;
    /// Các viên server chọn cho Tự chọn đá (`docs/rules/smith.md#tự-chọn-đá`): `u8 ô món, u8 tỉ lệ, u8 đạt tỉ lệ cao nhất, u8 n,
    /// n × {u8 ô, u16 số viên}`. Gói mới, chỉ trả cho app đã gửi SmithAutoStones.
    pub const SMITH_AUTO_STONES: u16 = 116;
    /// Việc Pháp sư server này làm thêm: `u8 cờ` (bit 0: Tự chọn đá; bit 1: nhận c2s UseMany). Gửi khi vào thế giới; client cũ bỏ qua, không tăng giao thức.
    pub const SMITH_FEATURES: u16 = 117;
    /// Phúc lợi (docs/rules/welfare.md).
    pub const WELFARE_INFO: u16 = 120;
    pub const WELFARE_RESULT: u16 = 121;
    pub const WELFARE_DOTS: u16 = 122;
    /// Kết quả nhập mã quà tặng: `u8 được, str lời` (như `s2c/1223`).
    pub const GIFT_CODE_RESULT: u16 = 123;
    /// Mở cửa sổ Phúc lợi ở tab Giftcode (như `s2c/1224` rỗng của game gốc, sau dòng "Mã quà tặng" của Hương Lão): rỗng.
    /// Server gửi NpcClose ngay sau, nên client chưa biết gói này vẫn tắt hộp "Vui lòng chờ..." (`docs/rules/npc-menu.md`).
    pub const GIFT_CODE_OPEN: u16 = 124;
    /// Bảng xếp hạng: danh sách tab, một tab (top 100 và dòng của mình).
    pub const RANKING_TABS: u16 = 130;
    pub const RANKING_LIST: u16 = 131;
    /// Đập trứng, mở rương: bảng phí, kết quả một lần đập, kết quả mở nhiều (trả OpenItem có số món).
    pub const OPEN_FEES: u16 = 140;
    pub const OPEN_RESULT: u16 = 141;
    pub const OPEN_BATCH: u16 = 142;
    /// Các hộp chọn loại đồ và loại có trong từng hộp (gửi ngay sau OpenFees).
    pub const OPEN_CHOOSERS: u16 = 143;
    /// Các hộp chọn món và món chọn được trong từng hộp (gửi ngay sau OpenChoosers).
    pub const OPEN_PICKERS: u16 = 144;
    /// Chỉ số một món: các dòng gốc và phần cường hoá; chỉ số món sau lần nâng kế tiếp (gửi sau SmithQuote của
    /// nâng cấp, như `s2c/1258`).
    pub const ITEM_DETAIL: u16 = 150;
    pub const UPGRADE_PREVIEW: u16 = 151;
    pub const GEAR_BONUS: u16 = 152;
    /// Chế tạo: bảng công thức, kết quả một lần chế.
    pub const CRAFT_LIST: u16 = 160;
    pub const CRAFT_RESULT: u16 = 161;
    /// Bạn bè: danh sách; một tin chat riêng (người nhận và người gửi cùng nhận).
    pub const FRIENDS: u16 = 170;
    pub const WHISPER: u16 = 171;
    /// Khu: danh sách khu của bản đồ đang đứng; khu đang đứng (sau Map, sau khi đổi khu).
    pub const ZONES: u16 = 180;
    pub const ZONE: u16 = 181;
    /// Kết quả Lật hình may mắn (như `s2c/1189`): `u8 được, u8 chế độ, u8 ô, u8 n, n × thẻ, u8 m, m × thẻ, str chữ`.
    pub const LUCKY_RESULT: u16 = 200;
    /// Thưởng mốc lượt lật (giao thức 16) [project đặt]: `u8 trạng thái, u64 bắt đầu, u64 kết thúc, u32 đã lật trong đợt,
    /// u8 n, n × {u32 mã, u32 số lượt cần, u8 đã gửi, u8 m, m × thẻ}`. Trả LuckyMilestones (c2s); server tự gửi sau mỗi
    /// LuckyResult được, và lúc vào game khi có đợt.
    pub const LUCKY_MILESTONES: u16 = 201;
    /// Giờ tự động (như `s2c/1276`): `u8 loại (0 mở, 1 bắt đầu, 2 dừng, 100 server tự gửi), u8 mã (0 được), str lời,
    /// u8 đang chạy, u64 còn lại ms, u64 đã dùng miễn phí hôm nay ms, u64 hạn miễn phí mỗi ngày ms, u16 cấp mở`.
    pub const AUTO_STATUS: u16 = 210;
    /// Lời mời khiêu chiến tới người được mời (như `s2c/17`): `u64 mã lời mời, u64 mã người mời, str tên, u16 cấp,
    /// u32 thắng, u32 thua, u8 cho xem, u8 không dùng kỹ năng, u16 giây còn lại`.
    pub const DUEL_INVITED: u16 = 220;
    /// Người được mời từ chối (bấm Từ chối hay hết giờ; như `s2c/16`): `str tên người từ chối`.
    pub const DUEL_REFUSED: u16 = 221;
    /// Trận khiêu chiến mở, gửi cho cả hai (thay `s2c/1112` + `s2c/22` của game gốc): `u64 mã trận`, đối thủ như một người
    /// của Players, `u8 không dùng kỹ năng, u8 cho xem`, rồi đúng bố cục BattleStart (mã spawn 0, mã quái 0, tên, cấp, hệ
    /// của đối thủ, hình 0) nhìn từ phía người nhận: mình là bên 0. Các gói sau là gói trận thường (BattleTurn, BattleCast,
    /// BattleSkip, BattleEnd), cũng nhìn từ phía người nhận.
    pub const DUEL_START: u16 = 222;
    /// Danh sách trận cho xem (như `s2c/1269` loại `0x67`): `u8 mở cửa sổ (1 từ NPC, 0 khi làm mới), u16 n, n × trận`;
    /// trận = `u64 mã, u64 mã người mời, str tên, u16 cấp, u64 mã người được mời, str tên, u16 cấp, u32 giây đã đánh,
    /// u16 người xem, u8 không dùng kỹ năng`.
    pub const WATCH_LIST: u16 = 223;
    /// Một trận trong danh sách đổi (như `0x68`, `0x6b`), gửi cho người đang mở cửa sổ: `u8 loại`; 0 thêm hay đổi + trận,
    /// 1 bỏ + `u64 mã trận`.
    pub const WATCH_MATCH: u16 = 224;
    /// Bắt đầu xem (thay `s2c/22` kiểu 9): `u64 mã trận`, người mời và người được mời như hai người của Players,
    /// `u8 không dùng kỹ năng, u32 giây đã đánh, u8 giây còn lại của lượt`, rồi đúng bố cục BattleStart nhìn từ phía người mời
    /// (spawn 0, mã quái 0, tên, cấp, hệ người được mời, hình 0; kiểu trận 9). Sau đó các gói trận của người mời (BattleTurn,
    /// BattleCast, BattleSkip, BattleEnd).
    pub const WATCH_START: u16 = 225;
    /// Luật phần thưởng của Khiêu chiến tự do (`docs/rules/arena.md#phần-thưởng-khiêu-chiến`) [project đặt]: `u8 loại tiền được
    /// chọn` (bit 0 Xu, bit 1 Kim; 0 là ẩn), `u8 phí %, u64 Xu ít nhất, u64 Xu nhiều nhất, u64 Kim ít nhất, u64 Kim nhiều nhất,
    /// u16 số trận mỗi ngày (0 không giới hạn)`. Gửi lúc vào game khi đang bật (không nhận là ẩn) và cho mọi người online khi
    /// quản trị lưu khoá `arena`. Client cũ không đăng ký nên bỏ qua.
    pub const DUEL_PRIZE_RULES: u16 = 226;
    /// Lời mời có phần thưởng, thay cho DuelInvited: đúng các trường của DuelInvited rồi `u8 loại tiền (0 Xu, 2 Kim), u64 số mỗi
    /// bên góp, u64 người thắng nhận, u8 phí %`. Gói riêng để client cũ (không hiện được phần thưởng) bỏ qua, không đồng ý nhầm.
    pub const DUEL_PRIZE_INVITED: u16 = 227;
    /// Thông tin người chơi khác (bảng "Thông tin", như `s2c/9` byte 0x6b): `u64 mã, u8 có` (0: không có trong game, hết
    /// gói); có thì nhân vật, máu, kinh nghiệm, tiềm năng gốc và phần đồ cộng, chỉ số, đuôi đồ, đồ đang mặc.
    pub const PLAYER_INFO: u16 = 230;
    /// Danh sách chặn chat (như `s2c/1284`): `u8 lệnh, u8 kết quả (0 được), str lời, u16 n, n × {u64 mã, str tên}`.
    pub const CHAT_BLOCKS: u16 = 231;
    /// Kết quả Báo cáo (như `s2c/1285`): `u8 kết quả (0 được), str lời`.
    pub const REPORT_RESULT: u16 = 232;
    /// Trạng thái Đấu Trường xếp hạng (như `s2c/1269 0x69` / `0x07`): `u8 trong hàng, u32 giây đã chờ (0 khi không trong
    /// hàng), u8 bậc (0 dưới cấp 30), u32 điểm,
    /// u32 hạng (0 chưa có), u16 trận hôm nay, u16 trận cần mỗi ngày, u16 trận tuần, u16 trận cần mỗi tuần, u64 giờ mở,
    /// u64 giờ đóng (ms; phiên đang mở, không thì phiên kế; 0 khi không có lịch), u8 đang mở`. Trả ArenaStatus (c2s), và
    /// server tự gửi khi báo danh, rời hàng, ghép được trận, hết trận, tự vào lại hàng, mở và đóng phiên.
    pub const ARENA_STATUS: u16 = 240;
    /// Ghép được trận xếp hạng (như `s2c/1112`; dữ liệu cho thẻ VS client hiện lúc vào trận), gửi từng bên ngay trước DuelStart:
    /// `u8 bậc`, đối thủ như một người của Players, `u32 điểm của đối thủ, u32 điểm của mình`.
    pub const ARENA_MATCH_FOUND: u16 = 241;
    /// Sổ danh hiệu (giao thức 14) [project đặt]: `u64 giờ máy chủ (ms Unix), u16 đang đeo (0 = không đeo), u16 n, n × {u16
    /// danh hiệu, u64 hạn (ms Unix)}`, chỉ danh hiệu còn hạn, theo mã. Trả Titles (c2s), và server tự gửi khi sổ đổi: dùng thẻ
    /// danh hiệu, Đeo, Tháo, một danh hiệu hết hạn.
    pub const TITLES: u16 = 243;
    /// Sứ quân (như `s2c/1265`): `u8 loại` (0 Mine, 1 List, 6 Applications, 11 Members, 22 Logs, 23 Activity, 100 Config,
    /// 102 Invite) + thân (`docs/rules/clan.md#s2c-250-clan-u8-loại--thân`). Config gửi lúc vào game; Invite tới người được mời.
    pub const CLAN: u16 = 250;
    /// Thẻ sứ quân trên đầu (như `s2c/1267`): `u16 n, n × {u64 mã nhân vật, u32 mã sứ quân (0 = bỏ thẻ), str tên, u8 cờ,
    /// u8 chức}`; gửi sau Players và khi thẻ của ai đó trong khu đổi.
    pub const CLAN_TAGS: u16 = 251;
    /// Lịch sử kênh sứ quân (như `s2c/1266`): `u8 thay (1 = xoá kênh sứ quân rồi thêm), u8 n, n × {u64 lúc (ms), u64 mã người
    /// nói (0 hệ thống), str tên, u8 chức, str chữ}`, cũ trước. Gửi lúc vào game và khi vào hay rời sứ quân
    /// (`docs/rules/clan.md#lịch-sử-chat`).
    pub const CLAN_CHAT: u16 = 252;
    /// Yêu cầu vừa nhận bị từ chối và không có gói kết quả nào của nó (giao thức 19, `docs/rules/protocol.md#từ-chối-một-yêu-cầu`)
    /// [project đặt]: `u16 opcode c2s của gói bị từ chối`. Gửi ngay sau Notice mang lời từ chối, nhiều nhất một lần cho
    /// mỗi gói của client; chỉ cho client đã chào bằng số từ `REFUSED_PROTOCOL`.
    pub const REFUSED: u16 = 254;
    pub const ERROR: u16 = 255;
    /// Mời client kiểm thiết bị (`docs/rules/device.md`) [project đặt], gửi lúc vào game ngay sau Durability: `u8 bật,
    /// u16 giây kiểm lại` (0: chỉ kiểm một lần). Bật thì client quét rồi trả DeviceReport; tắt thì client chỉ gửi một
    /// DeviceReport có thông tin máy (cờ đã kiểm = 0). Client cũ không đăng ký nên bỏ qua.
    pub const DEVICE_CHECK: u16 = 260;
    /// Nút Nạp Kim trên HUD (`docs/rules/donate.md#nút-nạp-kim-trong-game`) [project đặt]: `u8 nền tảng đang hiện nút` (bit 0
    /// Android, 1 iOS, 2 máy tính). Gửi lúc vào game khi khác 0 (không nhận là ẩn) và cho mọi người online khi quản trị lưu
    /// khoá `donate`. Client cũ không đăng ký nên bỏ qua.
    pub const DONATE_BUTTON: u16 = 261;
    /// Trả DonateInfo (c2s): `u8 đang mở` (0: hết gói), `str ngân hàng, str mã BIN, str số tài khoản, str chủ tài khoản, str nội
    /// dung chuyển khoản của tài khoản này, u64 tối thiểu, u64 bước, u64 tối đa, u8 n, n × u64 mức gợi ý` (đồng), rồi đuôi Kim
    /// `u32 Kim mỗi 1.000 đồng, u8 m, m × {u64 từ số tiền, u16 %}, u16 % đợt khuyến mại, str tên đợt` (client cũ bỏ qua đuôi).
    pub const DONATE_INFO: u16 = 262;
    /// Tài khoản chưa xác minh Gmail (`docs/rules/verify.md#giao-thức`) [project đặt], ngay trước LoginResult hay
    /// RegisterResult: `u8 bắt buộc, str Gmail lúc đăng ký đã che (trống: tài khoản không có Gmail), u8 số chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại`. Bắt
    /// buộc thì LoginResult là lỗi; client cũ bỏ qua gói này và hiện câu lỗi đó.
    pub const EMAIL_VERIFY: u16 = 263;
    /// Trả EmailVerifySend, EmailVerifyCode: `u8 việc (1 gửi mã, 2 nhập mã), u8 được, str câu báo, u16 giây chờ gửi lại`.
    pub const EMAIL_VERIFY_RESULT: u16 = 264;
    /// Bảo mật tài khoản (`docs/rules/security.md#gói`) [project đặt]: `u8 việc vừa làm (như C2S; 0: chỉ báo trạng thái), u8 được, str
    /// lời (rỗng khi việc 0), str Gmail đã che (rỗng: tài khoản không có Gmail), u8 Gmail đã xác minh, u8 đang nhận xác minh, u8 số
    /// chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại`. Gửi lúc vào game và trả lời C2S Security. Client chưa nhận gói này
    /// thì ẩn ô Bảo mật; client cũ bỏ qua.
    pub const SECURITY: u16 = 265;
    /// Mốc tiêu Kim (`docs/rules/spend.md#gói`) [project đặt]: `u8 trạng thái (0 không có đợt: hết gói, 1 sắp mở, 2 đang diễn ra),
    /// u64 bắt đầu, u64 kết thúc, u64 Kim đã tiêu trong đợt, str ghi chú, u8 n, n × {u32 mã, u32 số Kim cần, u8 trạng thái (0
    /// chưa đủ, 1 nhận được, 2 đã nhận), u8 m, m × thẻ}` (thẻ như LuckyResult). Gửi lúc vào game khi có đợt (không nhận là ẩn
    /// tab) và mỗi khi đổi. Client cũ không đăng ký nên bỏ qua.
    pub const SPEND_INFO: u16 = 270;
    /// Mốc nạp (`docs/rules/topup.md#gói`) [project đặt]: như SpendInfo, `u64` tổng là số tiền (đồng) tài khoản đã nạp trong
    /// đợt, `u32` của mốc là số tiền cần. Gửi lúc vào game khi có đợt (không nhận là ẩn tab) và mỗi khi đổi. Client cũ không
    /// đăng ký nên bỏ qua.
    pub const TOPUP_INFO: u16 = 271;
    /// Kho đồ (như `s2c/1294` của game gốc 1.2.1): `u8 mở (1 mở cửa sổ, sau dòng "Kho đồ" của NPC), u8 sức chứa, u8 n,
    /// n × {u8 ô, bản ghi món như Bag, u32 độ bền, u32 độ bền tối đa, u8 trạng thái hạn (như Costume; 3 vĩnh viễn), u64 số}`.
    /// Gói thêm, client cũ bỏ qua: không tăng giao thức.
    pub const STASH: u16 = 280;
    /// Khoá đồ (`docs/rules/pin-lock.md`) [project đặt]: `u8 việc vừa làm (như C2S; 0: chỉ báo trạng thái), u8 được,
    /// str lời (rỗng khi việc 0), u8 trạng thái (0 chưa đặt mã, 1 đang khoá, 2 đang mở), u32 giây còn mở, u8 lần còn được nhập
    /// sai, u32 giây còn bị chặn nhập, str Gmail nhận mã đã che (rỗng: không xin mã được), u16 giây chờ gửi lại, u16 phút tự
    /// khoá (0: tắt)`. Đang mở mà giây còn mở là 0: không tự khoá. Gửi lúc vào game, lúc biết máy của phiên, trả lời C2S PinLock, và với việc 0, được 0
    /// khi một việc bị từ chối vì đồ đang khoá (client hiện ô nhập mã). Gói thêm, client cũ bỏ qua.
    pub const PIN_LOCK: u16 = 281;
    /// Sự kiện Noel (`docs/rules/snow.md#gói`) [project đặt]: `u8 trạng thái (0 tắt: hết gói, 1 đang diễn ra, 2 ngày thu dọn), u8
    /// thẻ cần mở (0 chỉ cập nhật)`, tên, giờ, NPC của sự kiện, Hoa Tuyết, công thức, Khối Tuyết, hai bảng mốc
    /// (`server/src/packets/snow.rs`). Gửi lúc vào game khi sự kiện đang mở và mỗi khi đổi; client tự thêm, bỏ NPC theo gói này.
    /// Client cũ không đăng ký nên bỏ qua (không thấy NPC).
    pub const SNOW_INFO: u16 = 290;
    /// Bảng xếp hạng Người Tuyết (`docs/rules/snow.md#bảng-xếp-hạng`) [project đặt], trả việc 6 của Snow: `u8 n, n × {u32 hạng,
    /// u64 mã nhân vật, str tên, u32 khối đã đắp, u64 lúc đắp lần cuối}, u32 hạng của mình (0 chưa có tên), u32 khối, u64 lúc`.
    /// Gói thêm, client cũ không hỏi nên không nhận: không tăng giao thức.
    pub const SNOW_RANKING: u16 = 291;
    /// Giới hạn chế hộp của cả đợt Sự kiện Noel (`docs/rules/snow.md#gói`) [project đặt]: `u8 n, n × {u32 mã hộp, u32 đã chế, u32 tối
    /// đa}`, chỉ loại hộp có giới hạn. Gửi trước SnowInfo khi đổi. Gói riêng vì bản game 0.1.150 báo lỗi khi SnowInfo thừa byte; client cũ
    /// bỏ qua: không tăng giao thức.
    pub const SNOW_LIMITS: u16 = 292;
    /// Mã giới thiệu đang bật hay tắt (`docs/rules/referral.md#gói`) [project đặt]: `u8 bật`. Gửi lúc vào game khi bật, và cho mọi
    /// người online khi quản trị viên lưu khoá `referral`. Client chưa nhận gói thì ẩn tab. Gói thêm, client cũ bỏ qua.
    pub const REFERRAL_STATE: u16 = 300;
    /// Mã giới thiệu của mình (`docs/rules/referral.md#gói`) [project đặt], trả Referral: `u8 bật` (0: hết gói), `u16 % cho người
    /// giới thiệu, u16 % cho người nhập mã, u32 số ngày được thưởng` (0: mãi mãi), `u32 số ngày còn lại của mình` (đã nhập mã;
    /// 0: đã hết), `str mã của mình` (6 chữ in hoa), `str tên người giới thiệu mình` (rỗng: chưa nhập), `str lý do không nhập
    /// được` (rỗng: nhập được), `u32 số người đã nhập mã của mình, u64 Kim đã nhận, u8 n, n × {str tên, u16 cấp, u64 Kim nhận từ
    /// người đó}`.
    pub const REFERRAL_INFO: u16 = 301;
    /// Trạng thái Tranh Bá của mình (`docs/rules/clan.md#gói-tranh-bá`) [project đặt]: `u8 giai đoạn` (0 đóng, 1 mở cửa, 2 săn
    /// boss, 3 Tàn Sát, 4 đã hết), `u64 giờ hết giai đoạn, u64 giờ mở cửa, u64 giờ bắt đầu, u64 giờ Tàn Sát, u64 giờ hết` (ms
    /// Unix, của tuần này), `u8 đang ở chiến trường, u8 khu` (255: không), `u32 điểm PK, u16 chuỗi thắng, u64 sát thương boss,
    /// u32 thắng, u32 thua, u64 miễn PK tới` (ms Unix, 0: không), `u32 mã sứ quân` (0: không), `u32 điểm PK sứ quân, u64 sát
    /// thương sứ quân, u16 hạng boss, u16 hạng PK` (0: chưa có hạng). 93 byte, không thêm ô (bản game giao thức 18 đầu tiên
    /// coi thừa byte là lỗi). Chỉ gửi cho client 18: khi hỏi, khi vào hay rời chiến trường, sau mỗi trận Tàn Sát, và mỗi
    /// nhịp việc nền cho người đang ở chiến trường. Ngay trước mỗi gói này là ClanWarClock.
    pub const CLAN_WAR_STATE: u16 = 310;
    /// Bảng xếp hạng Tranh Bá [project đặt]: `u8 đang diễn ra` (1: buổi đang chạy; 0: kết quả đã chốt của tuần gần nhất), `u64
    /// lúc chốt` (0: chưa chốt), rồi hai bảng (Sát Thương Boss, Chiến PK), mỗi bảng `u16 n, n × {u16 hạng, u32 mã sứ quân, str
    /// tên, u8 cờ, u64 số}, u16 hạng của sứ quân mình, u64 số của sứ quân mình` (hạng 0: chưa có). Tối đa 50 dòng mỗi bảng.
    pub const CLAN_WAR_BOARD: u16 = 311;
    /// Giờ server của ClanWarState đi ngay sau [project đặt 23/12]: `u64 giờ server lúc gửi` (ms Unix). Client đếm ngược và
    /// đổi giai đoạn theo giờ này, không theo giờ máy. Gói riêng để không đổi bố cục ClanWarState: client chưa biết gói này
    /// bỏ qua và tự ước giờ.
    pub const CLAN_WAR_CLOCK: u16 = 312;
    /// Captcha trong game đang bật (`docs/rules/register-guard.md#giao-thức`) [project đặt]: `u8 mã khi đăng ký, u8 mã khi
    /// đăng nhập` (0/1; byte hai có từ 23/12, bản game 22/12 chỉ đọc byte đầu). Gửi ngay sau Welcome, chỉ khi có ít nhất một
    /// cái bật (tắt hết thì không gửi, như server cũ). Gói thêm, client cũ bỏ qua: không tăng giao thức.
    pub const REGISTER_GUARD: u16 = 320;
    /// Ảnh mã xác nhận [project đặt]: `u32 mã` (0: lúc này không cần nhập), `u8 số ký tự, u32 n, n byte ảnh PNG`; ảnh cho đăng
    /// nhập thêm `u8 1` ở cuối. Trả Captcha (c2s), và gửi ảnh mới ngay trước RegisterResult / LoginResult lỗi với client đã
    /// xin ảnh cho việc đó (mỗi mã dùng một lần).
    pub const CAPTCHA: u16 = 321;
    /// Vé đăng nhập (`docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game`) [project đặt 23/12]: `str vé`. Ngay trước
    /// LoginResult khi mật khẩu đúng và trước RegisterResult khi đăng ký được, chỉ khi captcha đăng nhập trong game bật.
    /// Login sau kèm vé (`u32 0, str vé` ở cuối) thì không bị hỏi mã. Client cũ bỏ qua.
    pub const LOGIN_TICKET: u16 = 322;
    /// Mã ghi nhớ của máy này (`docs/rules/remember.md`) [project đặt]: `str mã` (64 chữ số hex; rỗng: máy này không còn mã,
    /// xoá mã đang giữ). Trả RememberDevice, và tới ngay trước LoginResult lỗi khi mã trong LoginToken (c2s) không còn dùng
    /// được. Mã chỉ gửi một lần này; server chỉ giữ SHA-256 của nó. Chỉ gửi cho phiên chào bằng giao thức 19.
    pub const LOGIN_TOKEN: u16 = 330;
    /// Giá Đổi tên, Ngoại hình (`docs/rules/profile.md#gói`) [project đặt], trả việc 0 của Profile: `u8 đổi tên bật, u8 tiền, u32
    /// giá đổi tên, u8 ngoại hình bật, u8 tiền, u32 giá ngoại hình` (tiền: 0 Xu, 2 Kim). Chỉ gửi khi client hỏi.
    pub const PROFILE_INFO: u16 = 340;
    /// Đổi tên hay ngoại hình xong (`docs/rules/profile.md#gói`) [project đặt]: `u8 việc (1 tên, 2 ngoại hình), str tên, u8×6
    /// lựa chọn` (tên và khối lựa chọn mới của nhân vật, như khối nhân vật). Chỉ gửi sau Profile việc 1, 2 làm được.
    pub const PROFILE_DONE: u16 = 341;
    /// Thông báo ở màn Đăng nhập (`docs/rules/login-notice.md#gói`) [project đặt 26/12]: `str tiêu đề, str lời` (tiêu đề rỗng:
    /// game ghi "Thông báo"; lời có thể nhiều dòng, `\n`). Gửi ngay sau Welcome (và RegisterGuard nếu có), chỉ khi trang quản
    /// trị bật thông báo và có lời. Gói thêm, client cũ bỏ qua: không tăng giao thức.
    pub const LOGIN_NOTICE: u16 = 350;
    /// App nguy hiểm (`docs/rules/package-guard.md#gói`) [project đặt 27/12]: `u8 n (≤ 20), n × (str lời nhắn, u8 cho vào
    /// game, u8 m (≤ 50), m × str gói)`. Gửi ngay sau Welcome (và RegisterGuard), trước LoginNotice, chỉ khi trang quản trị bật
    /// và nền tảng máy (Hello) có nhóm có gói. Gói thêm, client cũ bỏ qua: không tăng giao thức.
    pub const PACKAGE_CHECK: u16 = 360;
    /// Lượt leo Thập Nhị Ải (`docs/rules/trials.md`) [project đặt 30/12]: `u8 mở cửa sổ, u8 bước` (0 hôm nay chưa leo, 1 chờ vào
    /// ải, 2 chọn thẻ, 3 chọn Nghỉ quân hay Liều, 4 hết lượt hôm nay, 5 phá đủ, 6 vừa thua, chờ trả Kim
    /// đánh tiếp), `u16 máu phần nghìn, u8 số ải đã qua, u8 cờ (1 đang Liều, 2 trận ải kế rớt giữa chừng chưa đánh lại), u16 máu sứ quân ải kế phần nghìn, u8 còn được đánh tiếp mấy lần`,
    /// `u8 n, n × (u8 thẻ, u8 bậc)` đang mang, `u8 n, n × (u8 thẻ, u8 bậc)` chờ chọn, `u8 thẻ vừa quay (0:
    /// không quay), u8 bậc của nó sau khi quay, u8 trúng, u8 cứ mấy ải thì ra thẻ, u8 % quay trúng, u8 mang tối đa, u8 % Nghỉ quân, u8 % Liều,
    /// u8 % gấp thêm lúc choáng`, `u8 n, n × u8` ải có Nghỉ quân, `u8 n, n × (str tên, u32
    /// hình, u8 hệ, u32 Kim mỗi lần đánh tiếp, u8 dưới mấy % máu thì nổi giận, u8 số lượt tụ chiêu, u8 m, m × chiêu dùng lần lượt (str tên, u8 % chiêu, u8 viên Đỡ, u8 viên Phản,
    /// u8 đổi khi còn mấy lượt (0: không đổi), u8 viên Đỡ sau, u8 viên Phản sau, u8 phần riêng (`trials::Trick`), u8 số của nó, u8 thanh Đỡ, u8 thanh Phản cần mấy viên))`, `u8 n, n × (u8 thẻ, u16 số bậc 1, u16 số bậc 2, u16 số bậc 3, u16 số phụ)`, `u8 còn được đánh lại
    /// mấy ải khi rớt mạng, u8 n, n × {u8 ải, u8 m, m × (u32 mã món, str tên, u32 ít nhất, u32 nhiều nhất, u8 khoá, u16 tỉ
    /// lệ phần vạn)}` quà có thể ra ở từng ải, `u8 đã nhận quà, u8 n, n × (u8 ải, u32 mã món, str tên, u32 số, u8 khoá)` quà lượt
    /// này đang giữ, `u32 giây còn tới 0:00`. Loại viên: 0 kiếm, 1 tim, 2 âm dương,
    /// 3 đào, 4 giọt, 5 sao, 6 vàng; viên Đỡ 255: mọi viên trong vùng ngắm, 252: mọi viên trong nửa bàn của vùng; viên Phản 254: mọi viên ở nửa kia, 253: ô có gạch. Trả Trials, và sau BattleEnd của trận ải.
    pub const TRIAL_INFO: u16 = 370;
    /// Tuyệt chiêu trong trận ải [project đặt 30/12]: `u8 tầng, u8 cờ (1 đang tụ, 2 mất lượt kế, 4 sứ quân đang choáng, 8 sứ quân đã nổi giận), u8 chuyện vừa xảy ra` (0 không,
    /// 1 Đỡ đủ, 2 Đỡ một phần, 3 Phản, 4 trúng trọn, 5 trúng tên, 6 sứ quân nổi giận, 7 để sót vuốt hổ nên bị cướp sức đánh, 8 phá trúng vuốt hổ, 9 khiên vỡ và Phản Kích đánh trả, 10 sứ quân vừa hồi máu, 11 vừa bị hút nội lực), `str chiêu, u8 % chiêu (đang tụ thì kể cả phần mạnh thêm), u8 phần riêng, u8 số của nó, u8 còn mấy lượt thì đổi viên (0: không đổi), u8 lượt còn, u8 lượt tụ, u8 lượt nghỉ còn, u8 % gây thêm lúc
    /// choáng, u8 % sức đánh đang bị cướp, u32 u32 ô bàn của vùng pháo ngắm, vùng ngập, nửa bàn để Đỡ, gạch thành hay vuốt hổ (bit thấp là ô đầu, 32 ô trên trước), u8 viên Đỡ, u8 đã ăn, u8 cần, u8 viên Phản, u8 đã ăn, u8 cần, u8 % nội lực kỹ năng được bớt, u32 khiên
    /// của người chơi, u8 n, n × (u8 thẻ, u8 bậc)`. Gửi ngay TRƯỚC gói
    /// BattleStart, BattleTurn, BattleCast, BattleSkip nó đi kèm: là trạng thái sau gói đó. Chỉ có ở trận ải.
    pub const TRIAL_CHARGE: u16 = 371;
}
