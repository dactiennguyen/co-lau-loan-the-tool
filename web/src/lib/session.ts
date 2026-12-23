/**
 * Đăng nhập trên web (game-server/docs/rules/public-api.md#đăng-nhập): phiên nằm trong cookie HttpOnly `tnsq_session`
 * (Path=/api) do server đặt, trang không đọc được. Trang chỉ giữ một cờ không bí mật trong localStorage để biết có nên hỏi
 * `/me` không (thanh trên cùng của trang chủ không gọi API khi chưa từng đăng nhập).
 */

export const LOGIN_URL = "/api/v1/account/login";
export const ME_URL = "/api/v1/account/me";
export const LOGOUT_URL = "/api/v1/account/logout";
export const PASSWORD_URL = "/api/v1/account/password";
/** Quên mật khẩu: `GET` hỏi bật/tắt, `POST` gửi mã 6 số tới Gmail của tài khoản. */
export const FORGOT_URL = "/api/v1/account/forgot";
/** Đặt mật khẩu mới bằng mã 6 số. */
export const RESET_URL = "/api/v1/account/reset";
/** Xác minh Gmail đang dùng: gửi mã, rồi nhập mã (game-server/docs/rules/verify.md#trên-web). */
export const VERIFY_SEND_URL = "/api/v1/account/verify/send";
export const VERIFY_URL = "/api/v1/account/verify";
/** Đổi Gmail: mật khẩu + Gmail mới (gửi mã tới Gmail mới), rồi Gmail mới + mã. */
export const EMAIL_SEND_URL = "/api/v1/account/email/send";
export const EMAIL_URL = "/api/v1/account/email";

/** Mã giới thiệu: `GET` xem, `POST` nhập mã (game-server/docs/rules/referral.md#trên-web). */
export const REFERRAL_URL = "/api/v1/referral";

export const LOGIN_PATH = "/dang-nhap";
export const ACCOUNT_PATH = "/tai-khoan";
export const FORGOT_PATH = "/quen-mat-khau";

const FLAG = "tnsq_logged_in";

/**
 * Trang về sau khi đăng nhập (`/dang-nhap?next=/tai-khoan`): chỉ nhận đường tương đối cùng trang (bắt đầu bằng một `/`),
 * không nhận `//host`, `/\host`, `http:`…, kể cả sau khi gộp `.`/`..` (`/.//host`), không nhận ký tự điều khiển; sai thì
 * `null` (đi Tài khoản như cũ).
 */
export function safeNext(raw: string | null | undefined): string | null {
  if (!raw || raw.length > 512) return null;
  if (!raw.startsWith("/") || raw.startsWith("//") || raw.startsWith("/\\")) return null;
  if (/[\u0000-\u001f\u007f\\]/.test(raw)) return null;
  try {
    const base = "https://same.invalid";
    const u = new URL(raw, base);
    if (u.origin !== base) return null;
    const path = u.pathname;
    if (path.startsWith("/api/") || path === LOGIN_PATH || path === `${LOGIN_PATH}/`) return null;
    const out = `${path}${u.search}${u.hash}`;
    // Kiểm lại kết quả: URL gộp `.`/`..` nên `/.//evil.com` thành `//evil.com` (đi trang khác) dù chuỗi gốc qua được kiểm ở trên.
    if (out.startsWith("//") || out.startsWith("/\\") || new URL(out, base).origin !== base) return null;
    return out;
  } catch {
    return null;
  }
}

export type Character = {
  name: string;
  level: number;
  element: string;
  gender: string;
  xu: number;
  xuKhoa: number;
  kim: number;
  map: string;
  online: boolean;
};

export type Me = {
  username: string;
  fullName: string;
  email: string;
  /** Gmail đã xác minh. */
  emailVerified: boolean;
  /** Xác minh đang bật trên máy chủ: hiện nút gửi mã khi chưa xác minh. */
  verifyOn: boolean;
  /** Đổi Gmail được (máy chủ gửi được thư). */
  emailChangeOn: boolean;
  /** Giờ còn phải chờ mới đổi Gmail được (vừa xác minh hay vừa đổi); 0: đổi được. */
  emailChangeWait: number;
  birthday: string;
  character: Character | null;
};

/**
 * Kết quả gọi API: `status` 0 là không tới được máy chủ; `error` là câu báo tiếng Việt của server; `retryAfter` là số giây
 * của header `Retry-After` (có khi 429).
 */
export type ApiResult<T> = { status: number; data?: T; error?: string; field?: string; retryAfter?: number };

export const NETWORK_ERROR = "Không gửi được tới máy chủ. Kiểm tra kết nối mạng rồi thử lại.";
export const SERVER_DOWN = "Máy chủ đang bảo trì hoặc quá tải, hãy thử lại sau ít phút.";

type Envelope<T> = { success?: boolean; data?: T; error?: string; details?: { field?: string } };

export async function callApi<T>(url: string, init: RequestInit = {}): Promise<ApiResult<T>> {
  let res: Response;
  try {
    res = await fetch(url, {
      credentials: "same-origin",
      cache: "no-store",
      ...init,
      headers: { Accept: "application/json", ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers },
    });
  } catch {
    return { status: 0, error: NETWORK_ERROR };
  }
  let body: Envelope<T> | null = null;
  try {
    body = (await res.json()) as Envelope<T>;
  } catch {
    body = null;
  }
  if (res.ok && body?.success) return { status: res.status, data: body.data };
  return {
    status: res.status,
    error: body?.error || SERVER_DOWN,
    field: body?.details?.field,
    retryAfter: parseRetryAfter(res.headers.get("Retry-After")),
  };
}

let meLoad: Promise<ApiResult<Me>> | null = null;

/**
 * Đọc `/me`. Điều hướng và trang Tài khoản cùng hỏi lúc trang vừa mở: hai nơi dùng chung một lần gọi đang chạy; gọi xong thì
 * lần sau hỏi lại từ đầu (số liệu luôn mới).
 */
export function loadMe(): Promise<ApiResult<Me>> {
  meLoad ??= callApi<Me>(ME_URL).finally(() => {
    meLoad = null;
  });
  return meLoad;
}

/** `Retry-After`: số giây, hay ngày giờ HTTP; không có hay sai thì `undefined`. */
export function parseRetryAfter(v: string | null, now = Date.now()): number | undefined {
  if (!v) return undefined;
  const t = v.trim();
  if (/^\d+$/.test(t)) return Number(t);
  const at = Date.parse(t);
  return Number.isNaN(at) ? undefined : Math.max(0, Math.ceil((at - now) / 1000));
}

/** Câu của server khi tắt quên mật khẩu (503); trang cũng dùng khi không hỏi được máy chủ. */
export const FORGOT_OFF = "Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên";

/**
 * `POST /account/forgot` xong: server trả lời như nhau dù tên có tài khoản hay không (không lộ tài khoản, Gmail), nên
 * không biết thư có thật được gửi không. `resendAfter` là số giây tới lúc được xin mã lại.
 */
export type ForgotSent = { username: string; resendAfter: number };

/** Thân `POST /account/reset`: `code` là mã 6 số trong thư. */
export type ResetBody = { username: string; code: string; password: string; confirm: string };

/** Quên mật khẩu có đang bật không (`GET /account/forgot` → `{ enabled }`). */
export function getForgotStatus(): Promise<ApiResult<{ enabled: boolean }>> {
  return callApi<{ enabled: boolean }>(FORGOT_URL);
}

/** Xin mã 6 số gửi tới Gmail của tài khoản. Lỗi: 400 (chưa nhập tên), 429 (IP xin quá nhiều lần, `retryAfter`), 503. */
export function requestResetCode(username: string): Promise<ApiResult<ForgotSent>> {
  return callApi<ForgotSent>(FORGOT_URL, { method: "POST", body: JSON.stringify({ username }) });
}

/** Đặt mật khẩu mới; lỗi 400 có `field` = `code` | `password` | `confirm`, 429 khi sai mã quá nhiều lần (của mã này hay của cả ngày). */
export function resetPassword(body: ResetBody): Promise<ApiResult<{ username: string }>> {
  return callApi<{ username: string }>(RESET_URL, { method: "POST", body: JSON.stringify(body) });
}

/**
 * Đã gửi mã xác minh hay mã đổi Gmail: `email` là Gmail nhận mã đã che, `resendAfter` số giây tới lúc xin lại được. Đổi Gmail
 * khi Gmail cũ đã xác minh: `oldEmail` là Gmail cũ đã che, cũng nhận một mã (phải nhập cả hai).
 */
export type CodeSent = { email: string; oldEmail?: string; resendAfter: number };

/** Gmail của tài khoản sau khi xác minh hay đổi. */
export type EmailState = { email: string; emailVerified: boolean };

/** Gửi mã xác minh tới Gmail đang dùng. Lỗi: 409 đã xác minh, 429 (`retryAfter`), 502, 503 đang tắt. */
export function sendVerifyCode(): Promise<ApiResult<CodeSent>> {
  return callApi<CodeSent>(VERIFY_SEND_URL, { method: "POST" });
}

/** Nhập mã xác minh; lỗi 400 có `field` = `code`. */
export function verifyEmail(code: string): Promise<ApiResult<EmailState>> {
  return callApi<EmailState>(VERIFY_URL, { method: "POST", body: JSON.stringify({ code }) });
}

/** Xin đổi Gmail: lỗi 400 có `field` = `email` | `password`, 429 (`retryAfter`), 503 không gửi được thư. */
export function sendEmailChangeCode(password: string, email: string): Promise<ApiResult<CodeSent>> {
  return callApi<CodeSent>(EMAIL_SEND_URL, { method: "POST", body: JSON.stringify({ password, email }) });
}

/**
 * Đổi sang Gmail mới bằng mã gửi tới Gmail đó, và `oldCode` (mã gửi tới Gmail cũ) khi lần xin mã trả `oldEmail`; lỗi có
 * `field` = `code` | `oldCode` | `email`.
 */
export function changeEmail(email: string, code: string, oldCode?: string): Promise<ApiResult<EmailState>> {
  const body = oldCode === undefined ? { email, code } : { email, code, oldCode };
  return callApi<EmailState>(EMAIL_URL, { method: "POST", body: JSON.stringify(body) });
}

/** Mã giới thiệu của mình. `code` là `null` khi chưa có nhân vật; `refused`: vì sao không nhập được mã. */
export type Referral = {
  enabled: boolean;
  code: string | null;
  inviter: string | null;
  canEnter: boolean;
  refused: string | null;
  invited: number;
};

export function getReferral(): Promise<ApiResult<Referral>> {
  return callApi<Referral>(REFERRAL_URL);
}

/** Nhập mã của người mời mình; lỗi 400 có `field` = `code`. */
export function enterReferral(code: string): Promise<ApiResult<Referral>> {
  return callApi<Referral>(REFERRAL_URL, { method: "POST", body: JSON.stringify({ code }) });
}

export function markLoggedIn(on: boolean) {
  try {
    if (on) localStorage.setItem(FLAG, "1");
    else localStorage.removeItem(FLAG);
  } catch {
    // Trình duyệt chặn localStorage: thanh trên cùng chỉ không biết đã đăng nhập.
  }
}

export function seemsLoggedIn(): boolean {
  try {
    return localStorage.getItem(FLAG) === "1";
  } catch {
    return false;
  }
}
