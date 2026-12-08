/**
 * Donate trên web (`/ung-ho`, game-server/docs/rules/public-api.md#ủng-hộ): trang chỉ gọi là "donate", không nói tới
 * tiền trong game và không hiện lịch sử donate. Người chơi chuyển khoản theo mã VietQR với nội dung có tên tài khoản; server nhận tin ngân hàng báo về
 * rồi ghi nhận cho tài khoản đó.
 */

import { callApi } from "./session";

export const DONATE_PATH = "/ung-ho";
export const DONATE_CONFIG_URL = "/api/v1/donate/config";
export const DONATE_MINE_URL = "/api/v1/donate/mine";

export type DonateBank = { name: string; bin: string; accountNumber: string; accountName: string };

export type DonateConfig = {
  enabled: boolean;
  /** `null` khi tắt hay chưa có ngân hàng. */
  bank: DonateBank | null;
  memoTemplate: string;
  minAmount: number;
  stepAmount: number;
  presets: number[];
};

export type DonationStatus = "done" | "processing" | "review" | "closed";

export type Donation = { id: number; amount: number; status: DonationStatus; at: number };

export type DonateMine = {
  username: string;
  /** Nội dung chuyển khoản đúng của tài khoản này (ví dụ "AHLT tieuho_99"). */
  memo: string;
  /** Mới nhất trước, tối đa 20; web chỉ dùng để biết lần mới đã nhận (hiện lời cảm ơn), không hiện ra. */
  donations: Donation[];
};

/** Số tiền lớn nhất server nhận một lần (trên mức này server không ghi nhận, game-server/docs/rules/donate.md). */
export const DONATE_MAX_AMOUNT = 1_000_000_000;

let configLoad: Promise<DonateConfig | null> | null = null;

/** `/donate/config`, gọi một lần cho cả trang (nút đầu trang, nút nổi, dải ở Tài khoản dùng chung); lỗi thì lần sau gọi lại. */
export function loadDonateConfig(): Promise<DonateConfig | null> {
  if (!configLoad) {
    configLoad = callApi<DonateConfig>(DONATE_CONFIG_URL).then((r) => {
      if (!r.data) configLoad = null;
      return r.data ?? null;
    });
  }
  return configLoad;
}

/** Donate đang mở: bật và có ngân hàng. */
export function donateOpen(c: DonateConfig | null): boolean {
  return !!c && c.enabled && !!c.bank;
}

const nf = new Intl.NumberFormat("vi-VN");

/** `50000` thành `50.000 đ`. */
export function formatVnd(amount: number): string {
  return `${nf.format(amount)} đ`;
}

/** Chỉ phần số: `50000` thành `50.000`. */
export function formatNumber(amount: number): string {
  return nf.format(amount);
}

/**
 * Số tiền hợp lệ: từ `min` tới `DONATE_MAX_AMOUNT` và là bội của `step` (step 0 thì bỏ qua; mức gợi ý không cần bội, chỉ
 * số tự gõ mới cần).
 */
export function isValidAmount(amount: number, min: number, step: number): boolean {
  return (
    Number.isSafeInteger(amount) &&
    amount > 0 &&
    amount >= min &&
    amount <= DONATE_MAX_AMOUNT &&
    (step <= 0 || amount % step === 0)
  );
}

/** Bỏ dấu và ký tự lạ như ngân hàng làm, dài tối đa 50 (dùng khi phải tự điền mẫu). */
export function normalizeTransferMemo(raw: string): string {
  return raw
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .replace(/[^A-Za-z0-9 @._-]/g, "")
    .trim()
    .slice(0, 50);
}

/** Điền tên tài khoản vào mẫu (`{username}`). Trang dùng `memo` server trả ở `/donate/mine`, hàm này chỉ là dự phòng. */
export function fillMemoTemplate(template: string, username: string): string {
  return normalizeTransferMemo(template.replace(/\{username\}/g, username));
}

/**
 * Ảnh VietQR (img.vietqr.io, mẫu `compact2`: mã QR kèm số tiền, nội dung, chủ tài khoản). Dùng thẳng `.svg`: đường `.png`
 * chuyển hướng 301 sang `.svg` mà bước chuyển hướng không có header CORS, nên vẽ lên canvas để lưu ảnh sẽ hỏng.
 */
export function buildVietQrImageUrl({
  bin,
  accountNumber,
  amount,
  memo,
  accountName,
}: {
  bin: string;
  accountNumber: string;
  amount: number;
  memo: string;
  accountName: string;
}): string {
  const query: string[] = [];
  if (amount > 0) query.push(`amount=${Math.round(amount)}`);
  if (memo) query.push(`addInfo=${encodeURIComponent(memo)}`);
  if (accountName) query.push(`accountName=${encodeURIComponent(accountName)}`);
  const base = `https://img.vietqr.io/image/${encodeURIComponent(bin)}-${encodeURIComponent(accountNumber)}-compact2.svg`;
  return query.length > 0 ? `${base}?${query.join("&")}` : base;
}

/** Kích thước ảnh `compact2` của VietQR (540 × 640). */
export const QR_WIDTH = 540;
export const QR_HEIGHT = 640;

function loadCorsImage(src: string): Promise<HTMLImageElement> {
  return new Promise((resolve, reject) => {
    const image = new Image();
    image.crossOrigin = "anonymous";
    image.referrerPolicy = "no-referrer";
    image.onload = () => resolve(image);
    image.onerror = () => reject(new Error("qr image failed to load"));
    image.src = src;
  });
}

/** Vẽ ảnh QR lên canvas (gấp đôi cho nét) rồi tải về thành PNG. img.vietqr.io trả `Access-Control-Allow-Origin: *`. */
export async function downloadQrAsPng(url: string, fileName: string): Promise<void> {
  const image = await loadCorsImage(url);
  const scale = 2;
  const canvas = document.createElement("canvas");
  canvas.width = QR_WIDTH * scale;
  canvas.height = QR_HEIGHT * scale;
  const ctx = canvas.getContext("2d");
  if (!ctx) throw new Error("no canvas");
  ctx.fillStyle = "#fff";
  ctx.fillRect(0, 0, canvas.width, canvas.height);
  ctx.drawImage(image, 0, 0, canvas.width, canvas.height);
  const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, "image/png"));
  if (!blob) throw new Error("qr png encode failed");
  const objectUrl = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = objectUrl;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
}

/** Chép chữ vào bộ nhớ tạm; trang không chạy https (navigator.clipboard không có) thì dùng cách cũ. */
export async function copyText(value: string): Promise<boolean> {
  try {
    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(value);
      return true;
    }
  } catch {
    // thử cách cũ bên dưới
  }
  try {
    const ta = document.createElement("textarea");
    ta.value = value;
    ta.setAttribute("readonly", "");
    ta.style.position = "fixed";
    ta.style.opacity = "0";
    document.body.appendChild(ta);
    ta.select();
    const ok = document.execCommand("copy");
    ta.remove();
    return ok;
  } catch {
    return false;
  }
}
