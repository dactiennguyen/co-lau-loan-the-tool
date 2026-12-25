/**
 * Cài đặt trang web do quản trị đặt (trang quản trị › Hệ thống › Trang web; game-server/docs/rules/site.md): bật tắt đăng nhập,
 * đăng ký và mục tải game, link tải từng nền tảng, link Zalo, Facebook, Telegram và TikTok, hộp thông báo khi vào trang chủ. File này chỉ có kiểu và
 * hàm thuần, dùng được ở cả server và trình duyệt; việc gọi API nằm ở `siteServer.ts`.
 */
import { PLATFORMS, SOCIALS, type PlatformKey, type SocialKey } from "./game";

export type Site = {
  /** Trang web có Đăng nhập. */
  login: boolean;
  /** Trang web có Đăng ký. */
  register: boolean;
  /** Trang web có các nút tải game. */
  downloads: boolean;
  /** Bốn nền tảng theo thứ tự hiện; `url` trống: nút ghi "Sắp ra mắt". */
  platforms: { key: PlatformKey; top: string; name: string; url: string }[];
  /** Các kênh cộng đồng đang hiện (đã bỏ kênh quản trị tắt); `url` trống: kênh ghi "Sắp ra mắt", không bấm được. */
  socials: { key: SocialKey; name: string; short: string; url: string }[];
  /** Hộp thông báo hiện khi vào trang chủ (`NoticeModal`): tiêu đề, lời (trống được), link của nút chính (trống được); `null` khi không có. */
  notice: { title: string; text: string; url: string } | null;
  /** Mốc đếm ngược ở đầu trang chủ (`Countdown`), theo giờ mở tăng dần; `at` là mốc giờ (ms). Mốc đã qua vẫn có ở đây, trang tự ẩn. */
  countdowns: { title: string; at: number }[];
};

/**
 * Không đọc được API (game-server tắt, lúc build): mọi thứ mở, nút tải nào cũng ghi "Sắp ra mắt" (chưa biết link), cộng đồng
 * dùng link dự phòng của `game.ts` (Telegram ghi "Sắp ra mắt", TikTok ẩn), không có thông báo, không đếm ngược.
 */
export const DEFAULT_SITE: Site = {
  login: true,
  register: true,
  downloads: true,
  platforms: PLATFORMS.map((p) => ({ ...p, url: "" })),
  socials: SOCIALS.flatMap(({ off, ...s }) => (off ? [] : [s])),
  notice: null,
  countdowns: [],
};

const URL_MAX = 300;
const NOTICE_TITLE_MAX = 60;
const NOTICE_MAX = 300;
const COUNTDOWN_TITLE_MAX = 30;

/**
 * Link đặt được vào `href`: chỉ `https://`, không khoảng trắng, không dấu nháy; còn lại coi như trống. Server đã kiểm
 * (`site::url_problem`), trang kiểm lại vì link đi thẳng vào thuộc tính của thẻ `a`.
 */
export function safeUrl(v: unknown): string {
  if (typeof v !== "string" || v.length > URL_MAX || !v.startsWith("https://")) return "";
  if (/[\s"'<>\\\u0000-\u001f\u007f]/.test(v)) return "";
  try {
    const u = new URL(v);
    return u.protocol === "https:" && u.hostname !== "" && u.username === "" ? v : "";
  } catch {
    return "";
  }
}

const flag = (v: unknown, fallback: boolean) => (typeof v === "boolean" ? v : fallback);
const obj = (v: unknown): Record<string, unknown> => (typeof v === "object" && v !== null ? (v as Record<string, unknown>) : {});

/**
 * Đọc `data` của `GET /api/v1/site`. Công tắc thiếu hay sai kiểu thì coi như bật. Link là đúng link quản trị đặt: link tải
 * hay link cộng đồng trống (hay không hợp lệ) thì chỗ đó ghi "Sắp ra mắt"; kênh quản trị tắt thì không có trong `socials`.
 * Kênh `off` (TikTok) mà API không có công tắc thì coi như tắt.
 */
export function siteFrom(data: unknown): Site {
  const d = obj(data);
  const urls: Record<PlatformKey, unknown> = { android: d.androidUrl, ios: d.iosUrl, pc: d.pcUrl, mac: d.macUrl };
  const noticeIn = obj(d.notice);
  const line = (v: unknown, max: number) => (typeof v === "string" ? v.replace(/[\u0000-\u001f\u007f]/g, " ").trim().slice(0, max) : "");
  const title = line(noticeIn.title, NOTICE_TITLE_MAX);
  return {
    login: flag(d.login, DEFAULT_SITE.login),
    register: flag(d.register, DEFAULT_SITE.register),
    downloads: flag(d.downloads, DEFAULT_SITE.downloads),
    platforms: PLATFORMS.map((p) => ({ ...p, url: safeUrl(urls[p.key]) })),
    socials: SOCIALS.flatMap(({ off, ...s }) => {
      const c = obj(d[s.key]);
      return flag(c.show, !off) ? [{ ...s, url: safeUrl(c.url) }] : [];
    }),
    notice: title ? { title, text: line(noticeIn.text, NOTICE_MAX), url: safeUrl(noticeIn.url) } : null,
    countdowns: (Array.isArray(d.countdowns) ? d.countdowns : [])
      .map((c) => {
        const o = obj(c);
        return { title: line(o.title, COUNTDOWN_TITLE_MAX), at: typeof o.at === "number" && Number.isFinite(o.at) ? o.at * 1000 : 0 };
      })
      .filter((c) => c.title && c.at > 0)
      .sort((a, b) => a.at - b.at),
  };
}
