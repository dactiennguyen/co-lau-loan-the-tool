/**
 * Nội dung trang giới thiệu: chỉ nói game là gì, không ghi số liệu. Tên 12 châu lấy từ game-server/data/world.toml, phần
 * Sứ quân và các tính năng viết theo luật trong game-server/docs/rules/.
 */

export const GAME = {
  name: "Thập Nhị Sứ Quân",
  /** Tên chia hai dòng cho tiêu đề lớn ở hero. */
  nameLines: ["Thập Nhị", "Sứ Quân"],
  /** Khẩu hiệu: dòng duy nhất dưới tên game ở hero. */
  tagline: "Mười hai sứ quân, một cõi giang sơn",
};

/**
 * Link mời TestFlight của app iOS. Trống: chưa có app của bundle id mới (com.thapnhi.suquan.vn.org) trên App Store Connect, nút iOS
 * ghi "Sắp ra mắt". `NEXT_PUBLIC_IOS_URL` đặt thì thay link này.
 */
export const IOS_URL = "";

const iosUrl = process.env.NEXT_PUBLIC_IOS_URL || IOS_URL;

/**
 * Nút tải theo nền tảng. Mỗi link đặt bằng biến môi trường lúc build; trống thì nút ghi "Sắp ra mắt" và không bấm được.
 * `NEXT_PUBLIC_DOWNLOAD_URL` (biến cũ) vẫn dùng làm link Android. Riêng iOS có link mặc định `IOS_URL`; trống hay đặt `none` thì iOS không có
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
/** Zalo đứng đầu: kênh ưu tiên. */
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
export const GUIDE_APP = { name: "Cẩm nang Thập Nhị Sứ Quân", id: "com.thapnhi.suquan.vn.org" };
export const GUIDE_PRIVACY_PATH = `${PRIVACY_PATH}/cam-nang`;

/** Trang đăng ký tài khoản trên web (form gọi API công khai của game-server, game-server/docs/rules/public-api.md). */
export const REGISTER_PATH = "/dang-ky";

export const FAQ: { id: string; q: string; a: string }[] = [
  {
    id: "hoi-kim",
    q: "Kim kiếm bằng cách nào?",
    a: "Nhặt thỏi vàng khi đánh quái: Thanh vàng đầy thì được thưởng Kim. Kim còn tới qua hòm thư, từ mã quà tặng hay quà ban quản trị gửi dịp sự kiện. Kim tiêu ở cửa hàng Kim, khi nâng cấp trang bị, hoặc đổi sang Xu.",
  },
  {
    id: "hoi-ma-qua",
    q: "Tôi lấy mã quà tặng ở đâu?",
    a: "Mã được phát trong nhóm Zalo của game. Bạn cần có tài khoản và một nhân vật, sau đó tới NPC nhập mã; quà sẽ nằm trong hòm thư. Mỗi nhân vật chỉ dùng mỗi mã một lần. Không ai bán mã quà cả: gặp người rao bán thì đó là lừa đảo.",
  },
  {
    id: "hoi-dang-ky",
    q: "Lập tài khoản ở đâu?",
    a: "Bấm Đăng ký trên trang này, hoặc lập ngay ở màn đăng nhập của game. Hai cách cho cùng một loại tài khoản, chơi được trên Android, iOS, Windows và macOS. Bạn cần chuẩn bị tên đăng nhập, mật khẩu, họ tên, ngày sinh và một địa chỉ Gmail.",
  },
  {
    id: "hoi-mua-ban",
    q: "Có nên mua bán đồ hay tài khoản bằng tiền thật?",
    a: "Không. Chợ trời trong game chỉ nhận tiền trong game. Mọi giao dịch tiền thật bên ngoài đều không được ban quản trị bảo vệ, và kẻ gian thường lợi dụng đúng chỗ này.",
  },
];

/** Trả lời của câu "Lập tài khoản ở đâu?" khi quản trị đóng Đăng ký trên web (lib/site.ts). */
export const FAQ_REGISTER_IN_GAME =
  "Lập ngay ở màn đăng nhập của game. Một tài khoản chơi được trên Android, iOS, Windows và macOS. Bạn cần chuẩn bị tên đăng nhập, mật khẩu, họ tên, ngày sinh và một địa chỉ Gmail.";

/** Phân loại độ tuổi hiển thị trên trang (game gốc ghi 18+); đổi theo kết quả phân loại khi phát hành. */
export const AGE_RATING = 18;

/**
 * 12 châu của Công thành (`[[clan_siege.chau]]` của world.toml, đúng thứ tự mã châu). Lá cờ thứ i là ô i của
 * `public/art/flags.webp` (12 ô xếp ngang); màu cờ chỉ để trang trí, trong game châu không có màu riêng.
 */
export const CHAU = [
  "Hồng Giang",
  "Cửu Phong",
  "Lạc Cốc",
  "Bạch Nham",
  "Phong Nguyên",
  "Tiên Cốc",
  "Tam Khê",
  "Huyền Hồ",
  "Nguyệt Đàm",
  "Tân Trạch",
  "Lam Lĩnh",
  "Cổ Phong",
];

/** Việc của sứ quân (game-server/docs/rules/clan.md). Không ghi giờ, số lượt hay quà: quản trị chỉnh được. */
export const CLAN: { no: string; title: string; text: string }[] = [
  {
    no: "01",
    title: "Lập sứ quân, dựng Doanh Trại",
    text: "Tụ họp bằng hữu dưới một lá cờ. Mỗi sứ quân có Doanh Trại riêng, kênh chat riêng, các chức Chủ soái, Quân sư, Thống lĩnh, cùng Binh pháp và Quân nhu để cả quân mạnh lên.",
  },
  {
    no: "02",
    title: "Tiễu phỉ, hạ Phỉ tướng",
    text: "Thống lĩnh khởi binh, cả sứ quân kéo vào Sơn Trại phá từng ải của bọn phỉ. Sứ quân đủ cấp còn được gọi quân đánh Phỉ tướng.",
  },
  {
    no: "03",
    title: "Công thành, giữ châu",
    text: "Mỗi tuần Chủ soái chọn một trong mười hai châu để khởi binh. Tới giờ Công thành, sứ quân ghi nhiều điểm nhất giữ châu một tuần, thu thuế châu và hưởng quyền lợi riêng của châu đó.",
  },
  {
    no: "04",
    title: "Tranh Bá Sứ Quân",
    text: "Mỗi tuần một buổi ở chiến trường riêng: các sứ quân đua sát thương lên Đại Thú Vương, rồi bước vào giờ Tàn Sát, thắng liên tiếp càng nhiều điểm càng cao.",
  },
];

export type ElementKey = "fire" | "thunder" | "water";

/**
 * Chỉ nêu điều có trong dữ liệu: chỉ số tính sức đánh (`attack_stat`, `attack_mul` của `[[element]]`) và việc Cường Lực,
 * Nội Lực làm viên đào, viên âm dương cho thêm nộ, nội lực (docs/rules/battle.md).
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
    title: "Lửa cháy đầu trận",
    stat: "Cường Lực",
    text: "Càng nhiều Cường Lực, đòn càng nặng và nộ càng mau đầy. Nộ đầy thì đòn đánh mạnh gấp đôi.",
    art: "/art/realm-fire.webp",
  },
  {
    key: "thunder",
    name: "Lôi",
    title: "Sấm rền trên đỉnh núi",
    stat: "Thân Pháp",
    text: "Lấy Thân Pháp làm gốc, mượn thêm một phần Cường Lực. Hợp với người thích chia điểm cho cả hai.",
    art: "/art/realm-thunder.webp",
  },
  {
    key: "water",
    name: "Thủy",
    title: "Nước lặng mà sâu",
    stat: "Nội Lực",
    text: "Dồn điểm vào Nội Lực: hệ số sức đánh cao nhất trong ba hệ, nội lực lại hồi nhanh hơn.",
    art: "/art/realm-water.webp",
  },
];

/** Chỉ tính năng server đã có (game-server/docs/rules/), không hứa quà hay lịch cụ thể. */
export const FEATURES = [
  { icon: "/game/icons/icon_menu_friend.png", title: "Bằng hữu", text: "Kết bạn để giữ liên lạc với những người mình gặp trên đường." },
  { icon: "/game/icons/icon_menu_mail.png", title: "Hòm thư", text: "Gửi thư cho người chơi khác, kèm được cả vật phẩm. Quà từ mã quà tặng cũng về đây." },
  { icon: "/game/icons/ic_action_trade.png", title: "Chợ trời", text: "Đem món mình không dùng ra bày bán, lùng món mình đang thiếu từ người khác." },
  { icon: "/game/icons/icon_menu_rank.png", title: "Bảng xếp hạng", text: "Bảng Cao thủ, bảng Cường hoá và bảng riêng của từng hệ, mỗi bảng ghi tên một trăm người." },
  { icon: "/game/icons/gift_ic_ma_qua_big.png", title: "Mã quà tặng", text: "Có mã thì đem tới NPC để đổi quà. Mỗi nhân vật dùng mỗi mã một lần." },
  { icon: "/game/icons/gift_ic_diem_danh.png", title: "Phúc lợi", text: "Quà điểm danh hằng ngày, quà khi lên cấp và quà theo thời gian online." },
];

export const NAV = [
  { href: "#gioi-thieu", label: "Giới thiệu" },
  { href: "#su-quan", label: "Sứ quân" },
  { href: "#he-phai", label: "Hệ phái" },
  { href: "#tinh-nang", label: "Tính năng" },
  { href: "#hoi-dap", label: "Hỏi đáp" },
];
