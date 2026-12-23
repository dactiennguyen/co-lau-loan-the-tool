/**
 * Luật form đăng ký, chép từ game-server/crates/core/src/rules/mod.rs (cùng độ dài, cùng câu báo; luật và bảng câu báo:
 * game-server/docs/rules/accounts.md). Kiểm ở trình duyệt chỉ để báo sớm: server kiểm lại và là chuẩn. Đổi luật thì đổi
 * cả ba nơi (Rust, Unity AccountRules.cs, file này).
 */

export type FieldKey = "username" | "password" | "confirm" | "fullName" | "birthday" | "email";

/** Thân `POST /api/v1/account/register` (game-server/docs/rules/public-api.md). */
export type RegisterBody = Record<FieldKey, string>;

/** Thứ tự các ô trên form; server trả lỗi của ô đầu tiên sai theo thứ tự này. */
export const FIELDS: FieldKey[] = ["username", "password", "confirm", "fullName", "birthday", "email"];

export const USERNAME_MIN = 6;
export const USERNAME_MAX = 50;
export const PASSWORD_MIN = 6;
export const PASSWORD_MAX = 50;
export const FULL_NAME_MIN = 3;
export const FULL_NAME_MAX = 100;
export const GMAIL_DOMAIN = "@gmail.com";
export const GMAIL_LOCAL_MIN = 6;
export const GMAIL_LOCAL_MAX = 30;
export const BIRTH_YEARS = 100;

export function normalizeUsername(u: string): string {
  return u.trim().toLowerCase();
}

export function normalizeEmail(s: string): string {
  return s.trim().toLowerCase();
}

/** NFC, gộp khoảng trắng, bỏ hai đầu. */
export function normalizeFullName(s: string): string {
  return s.normalize("NFC").split(/\s+/).filter(Boolean).join(" ");
}

export function checkUsername(u: string): string | null {
  const n = normalizeUsername(u);
  const len = [...n].length;
  if (len < USERNAME_MIN || len > USERNAME_MAX) return `Tên tài khoản từ ${USERNAME_MIN} đến ${USERNAME_MAX} ký tự!`;
  if (!/^[a-z0-9_]+$/.test(n)) return "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!";
  return null;
}

/** Độ dài đếm theo UTF-16 như server (`.length` của JS cũng vậy). */
export function checkPassword(p: string): string | null {
  if (p.length < PASSWORD_MIN || p.length > PASSWORD_MAX) return `Mật khẩu từ ${PASSWORD_MIN} đến ${PASSWORD_MAX} ký tự!`;
  return null;
}

export function checkConfirm(p: string, c: string): string | null {
  return p !== c ? "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!" : null;
}

export function checkFullName(s: string): string | null {
  const len = normalizeFullName(s).length;
  if (len === 0) return "Vui lòng nhập họ và tên!";
  if (len < FULL_NAME_MIN || len > FULL_NAME_MAX) return `Họ và tên từ ${FULL_NAME_MIN} đến ${FULL_NAME_MAX} ký tự!`;
  return null;
}

/** Ngày dạng `yyyy-MM-dd`, so sánh được như chuỗi. */
export type Ymd = { year: number; month: number; day: number };

function daysIn(year: number, month: number): number {
  if (month === 2) return (year % 4 === 0 && year % 100 !== 0) || year % 400 === 0 ? 29 : 28;
  return [4, 6, 9, 11].includes(month) ? 30 : 31;
}

export function parseYmd(s: string): Ymd | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(s);
  if (!m) return null;
  const [year, month, day] = [Number(m[1]), Number(m[2]), Number(m[3])];
  if (month < 1 || month > 12 || day < 1 || day > daysIn(year, month)) return null;
  return { year, month, day };
}

export function formatYmd(d: Ymd): string {
  const p = (n: number, w: number) => String(n).padStart(w, "0");
  return `${p(d.year, 4)}-${p(d.month, 2)}-${p(d.day, 2)}`;
}

/** Hôm nay theo giờ Việt Nam (UTC+7), như `Date::today_vn` của server. Chỉ gọi trong trình duyệt, không lúc render. */
export function todayVn(now = Date.now()): Ymd {
  const d = new Date(now + 7 * 3_600_000);
  return { year: d.getUTCFullYear(), month: d.getUTCMonth() + 1, day: d.getUTCDate() };
}

export function checkBirthday(s: string, today: Ymd): string | null {
  const t = s.trim();
  if (!t) return "Vui lòng chọn ngày sinh!";
  const d = parseYmd(t);
  if (!d) return "Ngày sinh không hợp lệ!";
  if (formatYmd(d) > formatYmd(today)) return "Ngày sinh không được sau hôm nay!";
  if (d.year <= today.year - BIRTH_YEARS) return "Ngày sinh không hợp lệ!";
  return null;
}

/** Chỉ nhận Gmail: phần trước `@gmail.com` dài 6–30, chữ thường không dấu, số, dấu chấm (không ở đầu, cuối, không liền nhau). */
export function checkEmail(s: string): string | null {
  const e = normalizeEmail(s);
  if (!e) return "Vui lòng nhập email!";
  if (!e.endsWith(GMAIL_DOMAIN)) return "Chỉ nhận email Gmail (đuôi @gmail.com)!";
  const local = e.slice(0, -GMAIL_DOMAIN.length);
  const ok =
    local.length >= GMAIL_LOCAL_MIN &&
    local.length <= GMAIL_LOCAL_MAX &&
    /^[a-z0-9.]+$/.test(local) &&
    !local.startsWith(".") &&
    !local.endsWith(".") &&
    !local.includes("..");
  return ok ? null : "Địa chỉ Gmail không hợp lệ!";
}

export function checkField(key: FieldKey, f: RegisterBody, today: Ymd): string | null {
  switch (key) {
    case "username":
      return checkUsername(f.username);
    case "password":
      return checkPassword(f.password);
    case "confirm":
      return checkConfirm(f.password, f.confirm);
    case "fullName":
      return checkFullName(f.fullName);
    case "birthday":
      return checkBirthday(f.birthday, today);
    case "email":
      return checkEmail(f.email);
  }
}

/** Lỗi của mọi ô (ô đúng không có trong kết quả). */
export function checkAll(f: RegisterBody, today: Ymd): Partial<Record<FieldKey, string>> {
  const out: Partial<Record<FieldKey, string>> = {};
  for (const k of FIELDS) {
    const e = checkField(k, f, today);
    if (e) out[k] = e;
  }
  return out;
}

export const REGISTER_URL = "/api/v1/account/register";

/**
 * Captcha của form đăng ký (`GET /api/v1/account/captcha`, chủ game bật/tắt ở admin › Chống lập nick). `required` false: không
 * hiện ô mã. `image` là ảnh PNG dạng data URL, 168×60 với 5 ký tự (rộng 28 + 28 × số ký tự). Mã dùng một lần: đăng ký lỗi thì phải xin ảnh mới.
 */
export const CAPTCHA_URL = "/api/v1/account/captcha";

/** Ảnh cho lần đăng nhập sắp tới (admin › Chống lập nick › Captcha khi đăng nhập). */
export const LOGIN_CAPTCHA_URL = `${CAPTCHA_URL}?for=login`;

/** `for`: ảnh cho việc gì (`register` | `login`); server cũ không trả ô này và bỏ qua `?for=login`. */
export type CaptchaInfo = { required: boolean; id: number | null; length: number; image: string | null; for?: string };

/** Ô mã đang hiện: mã, số ký tự, ảnh. */
export type Captcha = { id: number; length: number; image: string };

/** Kết quả `GET captcha` thành ô cần hiện; `null` khi không bắt nhập (kể cả trả thiếu mã hay ảnh). */
export function toCaptcha(c: CaptchaInfo | undefined): Captcha | null {
  if (!c?.required || typeof c.id !== "number" || !c.image) return null;
  const length = Number.isInteger(c.length) && c.length > 0 && c.length <= 12 ? c.length : 8;
  return { id: c.id, length, image: c.image };
}

/**
 * Như `toCaptcha` cho form đăng nhập: chỉ nhận ảnh server ghi rõ là cho đăng nhập. Server cũ trả ảnh đăng ký cho mọi lời xin
 * và không nhận `captchaId` trong thân đăng nhập, nên coi như không bắt nhập.
 */
export function toLoginCaptcha(c: CaptchaInfo | undefined): Captcha | null {
  return c?.for === "login" ? toCaptcha(c) : null;
}

/** Đáp án gửi đi: bỏ khoảng trắng, in hoa (server không phân biệt hoa thường). */
export function normalizeCaptcha(s: string): string {
  return s.replace(/\s+/g, "").toUpperCase();
}

export function checkCaptcha(s: string): string | null {
  return normalizeCaptcha(s) ? null : "Nhập mã xác nhận trong ảnh.";
}

/** Mã đặt lại mật khẩu gửi qua Gmail (`POST /api/v1/account/forgot`): 6 chữ số, có hạn 15 phút. */
export const RESET_CODE_LEN = 6;
export const RESET_CODE_MINUTES = 15;

export function checkResetCode(c: string): string | null {
  const t = c.trim();
  if (!t) return "Vui lòng nhập mã 6 số trong thư!";
  return /^\d{6}$/.test(t) ? null : "Mã gồm đúng 6 chữ số!";
}
