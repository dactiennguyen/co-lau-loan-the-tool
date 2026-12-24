"use client";

import Image from "next/image";
import { useCallback, useEffect, useRef, useState } from "react";
import { SocialGlyph } from "./InfoIcons";
import { useSite } from "./SiteContext";

/** Thông báo đã hiện trong lần mở trang này (tab): giữ dấu của nội dung, nên quản trị đổi thông báo thì hộp hiện lại. */
const SEEN_KEY = "tnsq.notice.seen";
/** Chờ trang hiện xong rồi mới mở hộp. */
const DELAY_MS = 900;

/** Chỉ đụng `sessionStorage` trong try: trình duyệt chặn lưu trữ ném lỗi ngay khi đọc thuộc tính. */
function seen(mark: string): boolean {
  try {
    return window.sessionStorage.getItem(SEEN_KEY) === mark;
  } catch {
    return false;
  }
}

function remember(mark: string) {
  try {
    window.sessionStorage.setItem(SEEN_KEY, mark);
  } catch {
    // Bị chặn lưu trữ: chỉ mất phần nhớ, hộp vẫn đóng được.
  }
}

/**
 * Hộp thông báo của quản trị (trang quản trị › Hệ thống › Trang web) khi mới vào trang chủ: mỗi lần mở trang (tab) hiện một
 * lần cho mỗi thông báo. Đóng bằng nút Đóng, nút X, Esc hay bấm ra ngoài. Nút chính mở link quản trị đặt; không đặt thì
 * dẫn vào nhóm Zalo (khi nhóm đang hiện và có link).
 */
export function NoticeModal() {
  const { notice, socials } = useSite();
  const zalo = socials.find((s) => s.key === "zalo" && s.url);
  const mark = notice ? `${notice.title}\n${notice.text}\n${notice.url}` : "";
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!mark || seen(mark)) return;
    const t = window.setTimeout(() => {
      remember(mark);
      setOpen(true);
    }, DELAY_MS);
    return () => window.clearTimeout(t);
  }, [mark]);

  const close = useCallback(() => setOpen(false), []);

  useEffect(() => {
    if (!open) return;
    // Đưa con trỏ bàn phím vào hộp (không vào nút, để nút không có viền focus ngay khi mở); đóng thì trả về chỗ cũ.
    const before = document.activeElement as HTMLElement | null;
    box.current?.focus();
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        close();
        return;
      }
      if (e.key !== "Tab" || !box.current) return;
      // Tab chỉ đi vòng trong hộp.
      const stops = box.current.querySelectorAll<HTMLElement>("a[href], button");
      if (stops.length === 0) return;
      const first = stops[0];
      const last = stops[stops.length - 1];
      const at = document.activeElement;
      if (e.shiftKey && (at === first || at === box.current)) {
        e.preventDefault();
        last.focus();
      } else if (!e.shiftKey && at === last) {
        e.preventDefault();
        first.focus();
      }
    };
    window.addEventListener("keydown", onKey);
    // Khoá cuộn trang phía sau khi hộp đang mở.
    const overflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      window.removeEventListener("keydown", onKey);
      document.body.style.overflow = overflow;
      before?.focus?.();
    };
  }, [open, close]);

  if (!notice || !open) return null;
  const action = notice.url ? { href: notice.url, label: "Xem chi tiết", zalo: false } : zalo ? { href: zalo.url, label: "Vào nhóm Zalo", zalo: true } : null;
  return (
    <div className="notice-backdrop" onClick={close}>
      <div
        ref={box}
        tabIndex={-1}
        className="notice-box"
        role="dialog"
        aria-modal="true"
        aria-labelledby="notice-title"
        aria-describedby={notice.text ? "notice-text" : undefined}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="notice-art" aria-hidden>
          <Image src="/art/night.webp" alt="" fill sizes="460px" />
          <Image src="/art/crest.webp" alt="" width={84} height={84} className="notice-crest" />
        </div>
        <button type="button" className="notice-x" aria-label="Đóng thông báo" onClick={close}>
          <svg viewBox="0 0 24 24" aria-hidden>
            <path d="M6 6l12 12M18 6 6 18" />
          </svg>
        </button>
        <div className="notice-body">
          <p className="kicker">Thông báo</p>
          <h2 id="notice-title" className="notice-title">
            {notice.title}
          </h2>
          {notice.text && (
            <p id="notice-text" className="notice-text">
              {notice.text}
            </p>
          )}
          <div className="notice-actions">
            {action && (
              <a href={action.href} className="btn-gold" target="_blank" rel="noopener noreferrer" onClick={close}>
                {action.zalo && (
                  <span className="notice-zalo" aria-hidden>
                    <SocialGlyph kind="zalo" />
                  </span>
                )}
                {action.label}
              </a>
            )}
            <button type="button" className="btn-ghost" onClick={close}>
              Đóng
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
