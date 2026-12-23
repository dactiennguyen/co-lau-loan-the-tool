/**
 * Nội dung trang giới thiệu. Số liệu lấy từ game-server/data/world.toml (13 bản đồ, 13 boss bản đồ,
 * 82 loại quái, 44 nhiệm vụ chính, 27 kỹ năng, 326 vật phẩm) và luật trong game-server/docs/rules/.
 */

export const GAME = {
  name: "Anh Hùng Loạn Thế",
  tagline: "Quay lại tuổi thơ",
};

/** Link mời TestFlight của app iOS (bundle id .vn từ 10/12/2026). `NEXT_PUBLIC_IOS_URL` đặt thì thay link này. */
export const IOS_URL = "https://testflight.apple.com/join/CYZF2RXP";

const iosUrl = process.env.NEXT_PUBLIC_IOS_URL || IOS_URL;

/**
 * Nút tải theo nền tảng. Mỗi link đặt bằng biến môi trường lúc build; trống thì nút ghi "Sắp ra mắt" và không bấm được.
 * `NEXT_PUBLIC_DOWNLOAD_URL` (biến cũ) vẫn dùng làm link Android. Riêng iOS có link mặc định `IOS_URL`; đặt `none` thì iOS không có
 * link (web dev: chưa có bản iOS dev).
 */
export type PlatformKey = "ios" | "android" | "pc" | "mac";
export const PLATFORMS: { key: PlatformKey; top: string; name: string; url: string }[] = [
  { key: "ios", top: "Tải về iOS qua", name: "TestFlight", url: iosUrl === "none" ? "" : iosUrl },
  {
    key: "android",
    top: "Tải về trên",
    name: "Google Play",
    url: process.env.NEXT_PUBLIC_ANDROID_URL ?? process.env.NEXT_PUBLIC_DOWNLOAD_URL ?? "",
  },
  { key: "pc", top: "Tải xuống", name: "Windows PC", url: process.env.NEXT_PUBLIC_PC_URL ?? "" },
  { key: "mac", top: "Tải xuống cho", name: "macOS", url: process.env.NEXT_PUBLIC_MAC_URL ?? "" },
];

/** Nhóm Zalo của game: kênh cộng đồng chính (đăng tin, mã quà). `NEXT_PUBLIC_ZALO_URL` đặt thì thay link này. */
export const ZALO_URL = "https://zalo.me/g/5srpns85fsdwmrxpvw1m";

/** Trang Facebook của game. `NEXT_PUBLIC_FACEBOOK_URL` đặt thì thay link này. */
export const FACEBOOK_URL = "https://www.facebook.com/profile.php?id=61597261376428";

export type SocialKey = "zalo" | "facebook";
/** Zalo đứng đầu: kênh ưu tiên (nút nổi dưới cùng, hộp mời khi mới vào trang). */
export const SOCIALS: { key: SocialKey; name: string; url: string }[] = [
  // `||`, không `??`: CI truyền chuỗi rỗng khi biến của repo chưa đặt.
  { key: "zalo", name: "Nhóm Zalo", url: process.env.NEXT_PUBLIC_ZALO_URL || ZALO_URL },
  { key: "facebook", name: "Facebook", url: process.env.NEXT_PUBLIC_FACEBOOK_URL || FACEBOOK_URL },
];

/**
 * Email nhận yêu cầu về dữ liệu (xem, xoá tài khoản) trên trang Chính sách quyền riêng tư. Trống thì trang chỉ dẫn tới các kênh
 * cộng đồng có link.
 */
export const CONTACT_EMAIL = process.env.NEXT_PUBLIC_CONTACT_EMAIL ?? "";

/** Trang Chính sách quyền riêng tư (App Store Connect, Google Play cần link này). */
export const PRIVACY_PATH = "/chinh-sach-rieng-tu";

/** App Android Cẩm nang (android-games/) và trang chính sách của nó: Google Play và nút trong app trỏ tới trang này. */
export const GUIDE_APP = { name: "Cẩm nang Anh Hùng Loạn Thế", id: "com.anhhung.loanthe.vn.org" };
export const GUIDE_PRIVACY_PATH = `${PRIVACY_PATH}/cam-nang`;

/** Trang đăng ký tài khoản trên web (form gọi API công khai của game-server, game-server/docs/rules/public-api.md). */
export const REGISTER_PATH = "/dang-ky";

/** Nút "Nhận mã quà": mã đăng ở nhóm Zalo. */
export const GIFT_URL = SOCIALS[0].url;

/** Game miễn phí, phi thương mại: không có nạp tiền (server không có cổng nạp; Kim đến từ Thanh vàng và thư quà). */
export const FREE_TAGS = ["Miễn phí 100%", "Không nạp tiền", "Phi thương mại"];

export type PledgeIcon = "no-pay" | "no-ads" | "gift" | "fair";
export const PLEDGES: { icon: PledgeIcon; title: string; text: string }[] = [
  { icon: "no-pay", title: "Không nạp tiền", text: "Không có cổng nạp." },
  { icon: "no-ads", title: "Không quảng cáo", text: "Không chen quảng cáo vào trận đấu hay trên trang. Bạn vào game chỉ để chơi." },
  {
    icon: "gift",
    title: "Kim có trong game",
    text: "Đánh quái nhặt thỏi vàng, đầy Thanh vàng được thưởng Kim. Kim còn được tặng qua thư: mã quà tặng và quà ban quản trị gửi trong các dịp sự kiện. Phúc lợi hằng ngày tặng thêm Xu khóa và vật phẩm.",
  },
  { icon: "fair", title: "Ai cũng như nhau", text: "Không VIP, không đặc quyền mua bằng tiền. Mạnh lên nhờ luyện cấp, cường hoá và bạn đồng hành." },
];

export const FAQ: { id: string; q: string; a: string }[] = [
  {
    id: "hoi-mien-phi",
    q: "Vì sao game miễn phí?",
    a: "Anh Hùng Loạn Thế là dự án phi thương mại, làm vì yêu thích một tựa game tuổi thơ.",
  },
  {
    id: "hoi-kim",
    q: "Không nạp thì lấy Kim ở đâu?",
    a: "Đánh quái nhặt thỏi vàng: đầy Thanh vàng được thưởng Kim. Kim còn đến qua hòm thư trong game: nhập mã quà tặng, hoặc nhận quà ban quản trị gửi trong các dịp sự kiện. Kim dùng ở cửa hàng Kim, nâng cấp trang bị và đổi ra Xu.",
  },
  {
    id: "hoi-ma-qua",
    q: "Mã quà tặng lấy ở đâu?",
    a: "Mã được đăng trong nhóm Zalo của game. Cần có tài khoản và nhân vật: đăng ký ngay trên trang này (nút Đăng ký ở đầu trang) hoặc trong game, rồi nhập mã ở NPC, quà gửi vào hòm thư; mỗi nhân vật nhận mỗi mã một lần. Mã quà luôn miễn phí: ai bán mã là lừa đảo.",
  },
  {
    id: "hoi-dang-ky",
    q: "Đăng ký tài khoản ở đâu?",
    a: "Ngay trên trang này (nút Đăng ký) hoặc ở màn đăng nhập trong game; cả hai tạo cùng một loại tài khoản, dùng chung cho Android, iOS, Windows và macOS. Cần tên đăng nhập, mật khẩu, họ và tên, ngày sinh và một địa chỉ Gmail.",
  },
  {
    id: "hoi-mua-ban",
    q: "Mua bán vật phẩm, tài khoản bằng tiền thật có được không?",
    a: "Không nên. Chợ trời trong game chỉ dùng tiền trong game. Giao dịch bằng tiền thật ở bên ngoài không được ban quản trị hỗ trợ, và là cách kẻ gian hay dùng để lừa người chơi.",
  },
  {
    id: "hoi-may-chu",
    q: "Ai trả tiền máy chủ?",
    a: "Nhóm phát triển tự lo chi phí máy chủ.",
  },
];

/** Phân loại độ tuổi hiển thị trên trang (game gốc ghi 18+); đổi theo kết quả phân loại khi phát hành. */
export const AGE_RATING = 18;

export const STATS = [
  { value: "13", label: "vùng đất" },
  { value: "82", label: "loại quái" },
  { value: "44", label: "nhiệm vụ chính" },
  { value: "326", label: "vật phẩm" },
];

export const MAPS = [
  "Làng Thanh Khê",
  "Trại Vân Sơn",
  "Rìa Hồng Giang",
  "Hồng Giang",
  "Cửu Phong",
  "Lạc Cốc",
  "Bạch Nham",
  "Phong Nguyên",
  "Tiên Cốc",
  "Tam Khê",
  "Huyền Hồ",
  "Tân Trạch",
  "Nguyệt Đàm",
];

export type ElementKey = "fire" | "thunder" | "water";

/**
 * Chỉ nêu điều có trong dữ liệu: chỉ số tính sức đánh (`attack_stat`, `attack_mul` của `[[element]]`) và công thức viên
 * (docs/rules/battle.md). Tiêu đề thẻ theo web/CONCEPT.md.
 */
export const ELEMENTS: {
  key: ElementKey;
  name: string;
  title: string;
  stat: string;
  text: string;
  art: string;
}[] = [
  {
    key: "fire",
    name: "Hỏa",
    title: "Rực lửa giữa giang hồ",
    stat: "Cường Lực",
    text: "Sức đánh tính từ Cường Lực. Cường Lực còn làm mỗi viên đào thêm nhiều nộ hơn, mà nộ đầy thì đòn kiếm mạnh gấp đôi.",
    art: "/art/realm-fire.png",
  },
  {
    key: "thunder",
    name: "Lôi",
    title: "Sấm động tầng mây",
    stat: "Thân Pháp",
    text: "Sức đánh tính chủ yếu từ Thân Pháp, cộng thêm một phần Cường Lực: cộng điểm linh hoạt giữa hai chỉ số.",
    art: "/art/realm-thunder.png",
  },
  {
    key: "water",
    name: "Thủy",
    title: "Sắc xanh giữa băng hồ",
    stat: "Nội Lực",
    text: "Sức đánh tính từ Nội Lực với hệ số cao nhất trong ba hệ. Nội Lực còn làm mỗi viên âm dương thêm nhiều nội lực hơn.",
    art: "/art/realm-water.png",
  },
];

/** Tấm viên `chess_piece_i.png`: 7 khung 42×42 xếp ngang, khung 0 đứng yên, 1–6 là lúc nổ. */
export const PIECES = [
  { id: 0, name: "Kiếm", effect: "gây sát thương", color: "#e8edf5" },
  { id: 1, name: "Tim", effect: "hồi máu", color: "#ff6b7d" },
  { id: 2, name: "Âm dương", effect: "thêm nội lực", color: "#5fd4d9" },
  { id: 3, name: "Đào", effect: "thêm nộ", color: "#ffb36b" },
  { id: 4, name: "Giọt nước", effect: "thêm kinh nghiệm", color: "#b48cff" },
  { id: 5, name: "Sao", effect: "thêm kinh nghiệm", color: "#7be36b" },
] as const;

/**
 * Dải khung quái do scripts/sprite-strips.mjs cắt từ game-assets/mobs: `frames` ô `cellW × cellH` xếp ngang, chân
 * đứng cùng một chỗ.
 */
export type MobSheet = {
  src: string;
  /** Vai trò, tả theo hình (chưa nối được hình với tên quái trong world.toml). */
  role: string;
  note: string;
  frames: number;
  cellW: number;
  cellH: number;
};

export const MOBS: MobSheet[] = [
  { src: "/game/mobs/101018.png", role: "Thú vương", note: "Thân to, đòn nặng: cần cả đội vây đánh", frames: 6, cellW: 204, cellH: 220 },
  { src: "/game/mobs/100228.png", role: "Pháp sư", note: "Cầm trượng ngọc, tung chiêu từ xa", frames: 9, cellW: 179, cellH: 220 },
  { src: "/game/mobs/100298.png", role: "Đao khách", note: "Gấu đeo đao băng, hay rình ở bìa rừng", frames: 8, cellW: 221, cellH: 220 },
  { src: "/game/mobs/101028.png", role: "Linh điểu", note: "Hạc lông băng, chạy nhanh khó bắt", frames: 4, cellW: 193, cellH: 220 },
];

/** Chỉ tính năng server đã có (game-server/docs/rules/), không hứa quà hay lịch cụ thể. */
export const FEATURES = [
  { icon: "/game/icons/icon_menu_map.png", title: "Boss bản đồ", text: "13 thủ lĩnh trấn giữ 13 vùng đất. Máu chung cho mọi người trong khu: cùng vây đánh, hạ xong lại hồi sinh." },
  { icon: "/game/icons/sq_act_boss.png", title: "Boss thế giới", text: "Tới giờ, boss xuất hiện cho cả server cùng thử sức." },
  { icon: "/game/icons/icon_menu_friend.png", title: "Bằng hữu", text: "Kết bạn để hành trình giang hồ có thêm những gương mặt thân quen." },
  { icon: "/game/icons/icon_menu_mail.png", title: "Hòm thư", text: "Gửi thư kèm vật phẩm cho người chơi khác; quà từ mã quà tặng cũng về hòm thư." },
  { icon: "/game/icons/ic_action_trade.png", title: "Chợ trời", text: "Bày bán món mình dư, tìm mua món mình cần từ người chơi khác." },
  { icon: "/game/icons/icon_menu_rank.png", title: "Bảng xếp hạng", text: "Cao thủ, Cường hoá và ba bảng theo hệ, mỗi bảng 100 người: đặt mục tiêu cho chặng tiếp theo." },
  { icon: "/game/icons/gift_ic_ma_qua_big.png", title: "Mã quà tặng", text: "Nhập mã hợp lệ ở NPC để nhận quà theo điều kiện của mã; mỗi nhân vật nhận một lần." },
  { icon: "/game/icons/gift_ic_diem_danh.png", title: "Phúc lợi", text: "Điểm danh mỗi ngày, quà theo cấp và quà thời gian online." },
];

export const NAV = [
  { href: "#the-gioi", label: "Thế giới" },
  { href: "#he-phai", label: "Hệ phái" },
  { href: "#loi-choi", label: "Lối chơi" },
  { href: "#boss", label: "Boss" },
  { href: "#tinh-nang", label: "Tính năng" },
  { href: "#cam-ket", label: "Miễn phí" },
  { href: "#hoi-dap", label: "Hỏi đáp" },
];
