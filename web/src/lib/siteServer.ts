import { cacheLife } from "next/cache";
import { DEFAULT_SITE, siteFrom, type Site } from "./site";

/**
 * API công khai của game-server nhìn từ máy chạy Next (không qua Caddy): `PUBLIC_API_UPSTREAM` lúc chạy (docker-compose đặt
 * `http://game-server:7781` cho cả dev và production), `next dev` trên máy thì mặc định cổng 7781. Lúc `next build` không có
 * biến này: không gọi API, trang dựng sẵn với `DEFAULT_SITE` rồi tự làm mới khi chạy.
 */
function upstream(): string {
  const base = process.env.PUBLIC_API_UPSTREAM || (process.env.NODE_ENV === "development" ? "http://127.0.0.1:7781" : "");
  return base.replace(/\/+$/, "");
}

/** Chờ API tối đa chừng này ms; quá thì dùng bản tốt gần nhất (hoặc `DEFAULT_SITE`) cho lần này. */
const TIMEOUT_MS = 3000;

/**
 * Bản đọc được gần nhất trong tiến trình này. Lúc game-server khởi động lại (deploy) API tắt vài chục giây: trả bản này
 * thay cho `DEFAULT_SITE`, để nút tải không chuyển sang "Sắp ra mắt" và kênh đã ẩn không hiện lại trong lúc đó.
 */
let lastGood: Site | null = null;

/**
 * Cài đặt trang web đang chạy (`GET /api/v1/site`), có cache: mọi trang dùng chung một bản, sau 30 giây lần xem kế tiếp làm
 * mới ở nền (người xem không phải chờ), nên bản sửa ở trang quản trị lên web sau khoảng nửa phút và game-server chỉ nhận
 * vài lần hỏi mỗi phút dù trang có bao nhiêu lượt xem. `stale` 5 phút để bản này nằm trong khung dựng sẵn của trang
 * (ngắn hơn thì Next đẩy cả trang sang dựng lúc có request). API tắt hay trả lỗi: dùng bản tốt gần nhất (chưa có thì
 * `DEFAULT_SITE`), 30 giây sau thử lại.
 */
export async function getSite(): Promise<Site> {
  "use cache";
  cacheLife({ stale: 300, revalidate: 30, expire: 3600 });
  const base = upstream();
  if (!base) return DEFAULT_SITE;
  try {
    const res = await fetch(`${base}/api/v1/site`, {
      headers: { accept: "application/json" },
      signal: AbortSignal.timeout(TIMEOUT_MS),
    });
    if (!res.ok) return lastGood ?? DEFAULT_SITE;
    const body: unknown = await res.json();
    const site = siteFrom(typeof body === "object" && body !== null ? (body as { data?: unknown }).data : null);
    lastGood = site;
    return site;
  } catch {
    return lastGood ?? DEFAULT_SITE;
  }
}
