"use client";

import Image from "next/image";
import { useCallback, useEffect, useRef, useState } from "react";
import { SOCIALS } from "@/lib/game";
import { SocialGlyph } from "./InfoIcons";

/** Đã bấm "Vào nhóm Zalo" ở trình duyệt này thì thôi mời hẳn. */
const JOINED_KEY = "ahlt.zalo.joined";
/** Đã thấy hộp trong lần mở trang này (tab) thì không hiện lại khi chuyển trang. */
const SEEN_KEY = "ahlt.zalo.seen";
/** Ba điều được khi vào nhóm, hình lấy từ icon trong game. */
const PERKS = [
  { icon: "/game/icons/gift_ic_ma_qua_big.png", title: "Mã quà miễn phí", text: "Đăng trong nhóm trước tiên" },
  { icon: "/game/icons/icon_menu_mail.png", title: "Tin mới sớm nhất", text: "Cập nhật, sự kiện, bảo trì" },
  { icon: "/game/icons/icon_menu_friend.png", title: "Bằng hữu giang hồ", text: "Hỏi đáp, tìm bạn cùng chơi" },
];
/** Chờ trang hiện xong rồi mới mời. */
const DELAY_MS = 1200;

type Store = "local" | "session";

/** Chỉ đụng `window.localStorage` trong try: trình duyệt chặn lưu trữ (Safari chặn cookie) ném lỗi ngay khi đọc thuộc tính. */
function read(store: Store, key: string) {
  try {
    return (store === "local" ? window.localStorage : window.sessionStorage).getItem(key) === "1";
  } catch {
    return false;
  }
}

function mark(store: Store, key: string) {
  try {
    (store === "local" ? window.localStorage : window.sessionStorage).setItem(key, "1");
  } catch {
    // Bị chặn lưu trữ: chỉ mất phần nhớ, hộp vẫn đóng được.
  }
}

/**
 * Hộp mời vào nhóm Zalo khi mới vào trang chủ: mỗi lần mở trang (tab) hiện một lần; đã bấm vào nhóm thì không hiện nữa.
 * Đóng bằng Để sau, nút X, Esc hay bấm ra ngoài.
 */
export function ZaloInvite() {
  const zalo = SOCIALS.find((s) => s.key === "zalo" && s.url);
  const [open, setOpen] = useState(false);
  const boxRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!zalo || read("local", JOINED_KEY) || read("session", SEEN_KEY)) return;
    const t = window.setTimeout(() => {
      mark("session", SEEN_KEY);
      setOpen(true);
    }, DELAY_MS);
    return () => window.clearTimeout(t);
  }, [zalo]);

  const close = useCallback(() => setOpen(false), []);

  useEffect(() => {
    if (!open) return;
    // Đưa tiêu điểm vào hộp (không vào nút, để nút không có viền focus ngay khi mở); Tab đi tiếp tới các nút.
    boxRef.current?.focus();
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") close();
    };
    window.addEventListener("keydown", onKey);
    // Khoá cuộn trang phía sau khi hộp đang mở.
    const overflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      window.removeEventListener("keydown", onKey);
      document.body.style.overflow = overflow;
    };
  }, [open, close]);

  if (!zalo || !open) return null;
  return (
    <div className="invite-backdrop" onClick={close}>
      <div
        ref={boxRef}
        tabIndex={-1}
        className="invite"
        role="dialog"
        aria-modal="true"
        aria-labelledby="invite-title"
        aria-describedby="invite-text"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="invite-banner" aria-hidden>
          <Image src="/art/hero-game.png" alt="" fill sizes="440px" className="invite-banner-art" />
          <span className="invite-badge">
            <SocialGlyph kind="zalo" />
          </span>
        </div>
        <button type="button" className="invite-x" aria-label="Đóng" onClick={close}>
          <svg viewBox="0 0 24 24" aria-hidden>
            <path d="M6 6l12 12M18 6 6 18" />
          </svg>
        </button>
        <div className="invite-body">
          <p className="invite-kicker">Cộng đồng Anh Hùng</p>
          <h2 id="invite-title" className="title-gold">
            Tham gia nhóm Zalo
          </h2>
          <p id="invite-text" className="invite-lead">
            Gia nhập để không bỏ lỡ quà và tin mới của giang hồ.
          </p>
          <ul className="invite-perks">
            {PERKS.map((p) => (
              <li key={p.title}>
                <Image src={p.icon} alt="" width={44} height={44} className="invite-perk-icon" />
                <span>
                  <strong>{p.title}</strong>
                  {p.text}
                </span>
              </li>
            ))}
          </ul>
          <a
            href={zalo.url}
            className="invite-join"
            target="_blank"
            rel="noopener noreferrer"
            onClick={() => {
              mark("local", JOINED_KEY);
              close();
            }}
          >
            <span className="invite-join-logo" aria-hidden>
              <SocialGlyph kind="zalo" />
            </span>
            Vào nhóm Zalo ngay
          </a>
          <button type="button" className="invite-later" onClick={close}>
            Để sau
          </button>
        </div>
      </div>
    </div>
  );
}
