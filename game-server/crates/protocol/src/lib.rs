//! Khung gói, `Reader`/`Writer`, opcode; bố cục: README.md (mục "Giao thức") và `docs/rules/protocol.md`.

mod codec;
mod frame;
mod opcodes;

pub use codec::{Reader, Writer};
#[cfg(feature = "io")]
pub use frame::{read_frame, write_frame};
pub use frame::{Frame, FrameError};
pub use opcodes::{c2s, s2c};

/// 2: NpcSay có các nút của hộp thoại, thêm NpcChoose (`docs/rules/npc-menu.md`).
/// 3: mọi bản ghi món (Bag, BagSlots, Equipment, thư, Chợ trời, đồ trên đất, Pháp sư) có thêm chỉ số món ở cuối, mã
/// chỉ số theo bảng `it0` của game gốc (`docs/rules/items.md#chỉ-số-trong-bản-ghi-món`).
/// 4: mỗi cổng trong gói Map có thêm `u8` hình (0 biển, 1 vòng xoáy) để client vẽ cổng Luyện Ngục, Hang Bạch Hổ.
/// 5: Khiêu chiến tự do ở Đấu Trường: DuelInvite, DuelAnswer (c2s 220, 221), DuelInvited, DuelRefused, DuelStart (s2c 220–222)
/// (`docs/rules/arena.md`); Xem thông tin, Chặn chat, Báo cáo người chơi khác (230–232, `docs/rules/social.md`).
/// 6: Xem trận ở Đấu Trường: WatchList, WatchStart, WatchLeave (c2s 222–224), WatchList, WatchMatch, WatchStart (s2c 223–225)
/// (`docs/rules/arena.md#xem-trận`); PlayerInfo (c2s) có thêm byte nguồn (menu hay Bảng xếp hạng), PlayerInfo (s2c) có thêm
/// độ bền và thưởng đúng hệ, bộ cùng hệ của đồ đang mặc ở cuối (`docs/rules/social.md#xem-thông-tin`).
/// 7: BattleTurn, BattleCast có thêm `u8` "đối thủ của bên đi vừa hồi sinh" trước khối hai bên; BattleBlow thêm `u8` "người
/// chơi vừa hồi sinh" ở cuối: client hiện chữ "Hồi sinh" (`docs/rules/battle.md#hồi-sinh`).
/// 8: Đấu Trường xếp hạng: ArenaStatus, ArenaLeaveQueue, ArenaSignup (c2s 240–242), ArenaStatus, ArenaMatchFound (s2c 240–241); mỗi trận
/// của WatchList và WatchMatch có thêm `u8 xếp hạng, u8 bậc` ở cuối; BXH Đấu Trường là tab 7–10 của RankingTabs,
/// RankingList (`docs/rules/arena.md#đấu-trường-xếp-hạng`).
/// 9: Sứ quân: Clan (c2s 250), Clan, ClanTags (s2c 250–251); Chat có kênh 3 (sứ quân) (`docs/rules/clan.md`).
/// 10: Sứ quân đợt 2b: lệnh 2 và loại 2 Detail của Clan (chi tiết một sứ quân); ClanChat (s2c 252, lịch sử kênh sứ quân)
/// (`docs/rules/clan.md#giao-thức`).
/// 10 (cùng đợt): Doanh Trại và Hậu cần: Clan lệnh 26–29 (Binh pháp, Nghiên cứu, Quân nhu, Mua) và loại 26–29, 104 (mở Hậu cần);
/// Config (loại 100) có thêm bản đồ Doanh Trại và các bản đồ không đổi khu ở cuối (`docs/rules/clan.md#doanh-trại`).
/// 10 (cùng đợt): Tiễu phỉ: Activity (loại 23) thêm `u8 × 4` lượt tuần (Tiễu phỉ còn / mỗi tuần, Phỉ tướng còn / mỗi
/// tuần) và khối lượt đang diễn ra ở cuối; loại 103 Raid (khối lượt); lệnh 25 (vào ải: chỉ trả lời "Hãy vào ải qua doanh
/// trại.") (`docs/rules/clan.md#tiễu-phỉ`).
/// 10 (cùng đợt): Cửa hàng Lôi Đài: Shop thêm `u32 vật phẩm làm tiền` sau tên mỗi cửa hàng, loại tiền 3 (vật phẩm) và đuôi
/// `u16 k` + k × `(u16 còn mua, u16 giới hạn tuần)` sau các dòng (`docs/rules/shops.md#giới-hạn-tuần`). Bản 10 chưa phát
/// hành: phát hành cùng lúc, không tăng số.
/// 11: Lịch sử phiên boss thế giới: BossHistory 73, BossSession 74 (c2s và s2c; `docs/rules/boss.md#lịch-sử-phiên`,
/// khác game gốc, chủ game chọn 08/12).
/// 12: ClanTags (s2c 251) mỗi dòng thêm `u8 danh` sau `u8 chức` (Uy danh của sứ quân đang có tác dụng); Phỉ tướng dùng
/// khối lượt cũ với loại 1 (`docs/rules/clan.md#phỉ-tướng`, `#uy-danh`).
// ---- 13: danh hiệu + danh vọng Đấu Trường (khối riêng; bản 13 của 12 châu thêm khối của mình bên dưới) ----
/// 13: Danh hiệu và danh vọng Đấu Trường: dáng nhân vật (Players, PlayerEnter, PlayerLook, đuôi dáng của PlayerInfo) thêm
/// `u16 danh hiệu` ở cuối (0 là không đeo); CharacterInfo thêm `u32 danh vọng, u16 danh hiệu, u64 hạn (ms Unix)` ở cuối;
/// PlayerInfo (s2c) thêm `u32 danh vọng` ở cuối (`docs/rules/arena.md#danh-hiệu`, `#danh-vọng`).
// ---- 13: danh hiệu + danh vọng: hết ----
// ---- 12 châu (giao thức 13) ----
/// 13: 12 châu: c2s Clan lệnh 30 (`u8 châu`, 0 = huỷ khởi binh) và 31 (xin bảng); s2c Clan loại 31 (bảng 12 châu); khu
/// Công thành là khu 100 trở lên (`docs/rules/clan.md#12-châu`).
// ---- 14: Sổ danh hiệu ----
/// 14: Sổ danh hiệu: Titles, TitleWear (c2s 243, 244), Titles (s2c 243): nhân vật giữ nhiều danh hiệu, Đeo / Tháo, server báo
/// ngay khi một danh hiệu hết hạn. Không gói cũ nào đổi byte (`docs/rules/arena.md#danh-hiệu`).
// ---- 14: Sổ danh hiệu: hết ----
/// 15: Thanh vàng: CharacterInfo thêm `u64 điểm thanh vàng, u64 mức đầy` ở cuối; BattleEnd thêm `u64 điểm thanh vàng`
/// sau danh sách đồ rơi, và `u64 Xu` của nó chỉ còn Xu gốc của quái (thỏi vàng không trả Xu nữa;
/// `docs/rules/gold-bar.md#gói-tin`).
/// 16: Thưởng mốc lượt Lật hình may mắn: LuckyMilestones (c2s và s2c 201: đợt, số lượt đã lật trong đợt, các mốc và quà,
/// cờ đã gửi); chữ của LuckyResult có thêm dòng "Đạt mốc N lượt: …" sau `\n` khi lần lật vượt mốc; quà mốc đi qua Hòm
/// thư. Không gói cũ nào đổi byte (`docs/rules/lucky.md#thưởng-mốc`).
/// 16 (cùng đợt, chưa phát hành nên không tăng số): khối người chơi (Players, PlayerEnter, người trong DuelStart, WatchStart,
/// ArenaMatchFound) thêm `u32 máu, u32 máu tối đa` sau `u8 hướng`; s2c PlayerHp 58 (`u64 mã, u32 máu, u32 máu tối đa`) khi
/// số đổi (`docs/rules/multiplayer.md#máu-người-khác-thấy`).
/// 16 (gói thêm, không tăng số): s2c MobBosses 32 (`u16 n, n × u32 mã quái`), mã quái boss của khu, gửi trước Mobs.
/// Client cũ bỏ qua gói lạ, server cũ không gửi thì client mới đoán boss theo dữ liệu sẵn có như trước
/// (`docs/rules/boss.md#cờ-boss-gửi-client`).
/// 16 (gói thêm, không tăng số): s2c SelfId 34 (`u64 ID nhân vật`) ngay sau CharacterInfo khi vào game; client cũ bỏ qua
/// (`docs/rules/characters.md#id-nhân-vật`).
/// 17: Chợ trời bán bằng Xu hoặc Kim (khác game gốc, chủ game chọn 13/12; `docs/rules/market.md#bán-bằng-kim`): MarketSell
/// (c2s 92) thêm `u8 tiền` (0 Xu, 2 Kim) ở cuối; mỗi dòng MarketPage (s2c 91) thêm `u8 tiền` sau `u64 giá`; MarketInfo (s2c 90)
/// thêm `u8 bật bán Kim, u64 giá Kim thấp nhất, u64 giá Kim cao nhất, u8 phí chợ Kim %` ở cuối. Gói cũ đổi byte: server và
/// bản Game phải lên cùng lúc.
/// 17 (gói thêm, không tăng số): c2s HideCostume 29 (`u8 ẩn`), s2c Costume 35 (Ẩn Cải Trang, hạn từng cải trang); client cũ
/// bỏ qua gói lạ (`docs/rules/items.md#hạn-cải-trang`).
/// 17 (gói thêm, không tăng số): c2s HideStats 31 (`u8 ẩn`), s2c StatsHidden 36 (`u64 mã nhân vật, u8 ẩn`); PlayerInfo của người
/// đang ẩn giữ nguyên bố cục, các số chỉ số và máu là 0 (`docs/rules/social.md#ẩn-chỉ-số`).
/// 18: Tranh Bá Sứ Quân (`docs/rules/clan.md#tranh-bá-sứ-quân`): c2s ClanWar 310, s2c ClanWarState 310, ClanWarBoard 311; BXH
/// thêm tab 12 (Tranh Bá: Sát Thương Boss), 13 (Tranh Bá: Chiến PK) cho client 18. Ở chiến trường giai đoạn Tàn Sát, DuelInvite
/// (c2s 220) mở trận ngay, không hộp mời: người bấm là bên 0 và đi trước; người bị đánh nhận DuelStart không qua DuelInvited.
/// Gói cũ giữ nguyên byte: server nhận cả client 17 (`MIN_PROTOCOL_VERSION`), Welcome trả lại đúng số client gửi; client 17
/// không vào chiến trường được ("Cập nhật game để tham gia Tranh Bá").
/// 19: hai việc, không gói cũ nào đổi byte (client 17, 18 nhận và gửi đúng các gói như trước):
/// - Từ chối có gói riêng (`docs/rules/protocol.md#từ-chối-một-yêu-cầu`): s2c Refused 254 (`u16 opcode c2s bị từ chối`)
///   ngay sau Notice từ chối, chỉ gửi cho client 19 (`REFUSED_PROTOCOL`).
/// - Ghi nhớ máy (`docs/rules/remember.md`): c2s LoginToken 330, RememberDevice 331, ForgetDevice 332, s2c LoginToken 330.
///   Sau lần đăng nhập đúng mật khẩu, bản game xin một mã ghi nhớ riêng của máy rồi tự nối lại và "Ghi nhớ đăng nhập" bằng
///   mã đó, không giữ và không gửi lại mật khẩu (`LOGIN_TOKEN_PROTOCOL`).
///
/// 20: bỏ loại tiền khoá của game gốc (mã tiền 1, món `#41`), chỉ còn Xu (0) và Kim (2). Gói cũ đổi byte nên client
/// dưới 20 bị từ chối (`MIN_PROTOCOL_VERSION`):
/// - CharacterInfo (s2c 8) bỏ `u64` trước `u64 Kim`; MailContent (s2c 81) bỏ `u64` giữa `u64 Xu` và `u64 Kim`.
/// - CraftList (s2c 160) bỏ `u8 trả bằng tiền khoá` sau `u64 Xu` của mỗi công thức.
/// - SmithFuse (c2s 111) bỏ `u8 cửa sổ` sau `u8 việc`: Luyện đá chỉ còn một kiểu, phí Xu, đá ra khoá khi có viên khoá.
/// - Giữ byte, đổi nghĩa: `u64` tiền của mỗi quà WelfareInfo (s2c 120) là Xu; `u8 %` thứ nhất của mỗi châu trong bảng 12
///   châu (Clan s2c 250, loại 31) là % Xu nhặt được. Mã tiền 1 không còn ở gói nào (Shop, OpenFees, OpenResult, ProfileInfo, SmithQuote, KimMenu…).
///
/// 21: Bảo thạch, đục lỗ, sao (`docs/rules/smith.md#bảo-thạch`, docs/remake/bao-thach-impl.md mục 4). Gói cũ đổi byte nên
/// client dưới 21 bị từ chối:
/// - Mọi bản ghi món (Bag 9, BagSlots 42, Equipment 21, Stash, MailContent, MailSentList, MarketPage, GroundList, GroundAdd,
///   xem trước của SmithQuote, SmithResult, đồ mặc của PlayerInfo 230) thêm **đuôi đá** ngay trước các dòng chỉ số: `u8 số
///   lỗ, u8 số sao, số lỗ × {u8 loại (0 lỗ trống), u8 cấp}`. Dòng chỉ số đã cộng đá và % sao.
/// - c2s SmithGem 125 (Đục lỗ 11, Nâng sao 12, Khảm 13, Tháo 14, Chế Tạo Bảo Thạch 15, Dung hợp 16); SmithQuote của các
///   việc này thêm `u8 0` (không lựa chọn), `u16 lần hỏi`, `u8 n × {u32 mã, u8 cấp, u32 số} nguyên liệu` ở cuối; làm thì SmithGem gửi kèm giá đã thấy;
///   s2c GemRules 113.
pub const PROTOCOL_VERSION: u16 = 21;
/// Client từ số này hiểu gói Refused (s2c 254); client cũ hơn chỉ nhận Notice như trước.
pub const REFUSED_PROTOCOL: u16 = 19;
/// Giao thức đầu tiên có các gói ghi nhớ máy (c2s LoginToken, RememberDevice, ForgetDevice; s2c LoginToken): phiên chào
/// bằng số nhỏ hơn không nhận và không gửi được các gói đó (`docs/rules/remember.md`).
pub const LOGIN_TOKEN_PROTOCOL: u16 = 19;
/// Số giao thức cũ nhất server còn nhận trong Hello (bố cục gói của các số từ đây tới `PROTOCOL_VERSION` không đổi byte; tính
/// năng mới hỏi `Conn::protocol` trước khi gửi gói lạ).
pub const MIN_PROTOCOL_VERSION: u16 = 21;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu), byte.
pub const MAX_FRAME: u32 = 64 * 1024;

#[cfg(test)]
mod tests;
