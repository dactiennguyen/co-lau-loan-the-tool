/**
 * Đăng nhập trên web (game-server/docs/rules/public-api.md#đăng-nhập): phiên nằm trong cookie HttpOnly `ahlt_session`
 * (Path=/api) do server đặt, trang không đọc được. Trang chỉ giữ một cờ không bí mật trong localStorage để biết có nên hỏi
 * `/me` không (thanh trên cùng của trang chủ không gọi API khi chưa từng đăng nhập).
 */

export const LOGIN_URL = "/api/v1/account/login";
export const ME_URL = "/api/v1/account/me";
export const LOGOUT_URL = "/api/v1/account/logout";

export const LOGIN_PATH = "/dang-nhap";
export const ACCOUNT_PATH = "/tai-khoan";

const FLAG = "ahlt_logged_in";

export type Character = {
  name: string;
  level: number;
  element: string;
  gender: string;
  xu: number;
  xuKhoa: number;
  luong: number;
  map: string;
  online: boolean;
};

export type Me = {
  username: string;
  fullName: string;
  email: string;
  birthday: string;
  character: Character | null;
};

/** Kết quả gọi API: `status` 0 là không tới được máy chủ; `error` là câu báo tiếng Việt của server. */
export type ApiResult<T> = { status: number; data?: T; error?: string; field?: string };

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
  return { status: res.status, error: body?.error || SERVER_DOWN, field: body?.details?.field };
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
