/**
 * Nội dung trang giới thiệu. Số liệu lấy từ game-server/data/world.toml (13 bản đồ, 13 boss bản đồ,
 * 82 loại quái, 44 nhiệm vụ chính, 27 kỹ năng, 326 vật phẩm) và luật trong game-server/docs/rules/.
 */

export const GAME = {
  name: "Anh Hùng Loạn Thế",
  tagline: "Quay lại tuổi thơ",
};

/**
 * Nút tải theo nền tảng. Mỗi link đặt bằng biến môi trường lúc build; trống thì nút ghi "Sắp ra mắt" và không bấm được.
 * `NEXT_PUBLIC_DOWNLOAD_URL` (biến cũ) vẫn dùng làm link Android.
 */
export type PlatformKey = "ios" | "android" | "pc" | "mac";
export const PLATFORMS: { key: PlatformKey; top: string; name: string; url: string }[] = [
  { key: "ios", top: "Tải về trên", name: "App Store", url: process.env.NEXT_PUBLIC_IOS_URL ?? "" },
  {
    key: "android",
    top: "Tải về trên",
    name: "Google Play",
    url: process.env.NEXT_PUBLIC_ANDROID_URL ?? process.env.NEXT_PUBLIC_DOWNLOAD_URL ?? "",
  },
  { key: "pc", top: "Tải xuống", name: "Windows PC", url: process.env.NEXT_PUBLIC_PC_URL ?? "" },
  { key: "mac", top: "Tải xuống cho", name: "macOS", url: process.env.NEXT_PUBLIC_MAC_URL ?? "" },
];

export type SocialKey = "facebook" | "group" | "zalo";
export const SOCIALS: { key: SocialKey; name: string; url: string }[] = [
  { key: "facebook", name: "Fanpage Facebook", url: process.env.NEXT_PUBLIC_FACEBOOK_URL ?? "" },
  { key: "group", name: "Cộng đồng người chơi", url: process.env.NEXT_PUBLIC_GROUP_URL ?? "" },
  { key: "zalo", name: "Nhóm Zalo", url: process.env.NEXT_PUBLIC_ZALO_URL ?? "" },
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
];
