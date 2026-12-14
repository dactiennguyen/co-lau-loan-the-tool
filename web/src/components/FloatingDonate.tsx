"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { DONATE_PATH } from "@/lib/donate";
import { loginPathFor, seemsLoggedIn } from "@/lib/session";
import { useDonateOpen } from "./useDonateOpen";

/**
 * Nút Donate nổi (tim đập) dưới cùng cụm nút mép phải: chỉ hiện khi donate đang mở, không hiện ở chính trang Donate. Chưa đăng nhập
 * thì dẫn thẳng sang Đăng nhập rồi quay lại /donate (cờ đăng nhập cũ mà phiên đã hết thì /donate tự chuyển sang Đăng nhập).
 */
export function FloatingDonate() {
  const open = useDonateOpen();
  const path = usePathname();
  if (!open || path === DONATE_PATH || path === `${DONATE_PATH}/`) return null;
  // Chỉ tới đây sau khi useDonateOpen tải xong ở trình duyệt, nên đọc localStorage không lệch với bản vẽ ở server.
  const href = seemsLoggedIn() ? DONATE_PATH : loginPathFor(DONATE_PATH);
  return (
    <li>
      <Link className="float-social-btn float-donate" href={href} aria-label="Donate cho game">
        <svg viewBox="0 0 48 48" aria-hidden>
          <defs>
            <linearGradient id="float-donate-bg" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0" stopColor="#ff7a5c" />
              <stop offset="1" stopColor="#c8332a" />
            </linearGradient>
          </defs>
          <rect width="48" height="48" rx="12" fill="url(#float-donate-bg)" />
          <path
            className="float-donate-heart"
            d="M24 37.5 12.3 26a7.4 7.4 0 0 1 0-10.6 7.6 7.6 0 0 1 10.6 0l1.1 1.1 1.1-1.1a7.6 7.6 0 0 1 10.6 0 7.4 7.4 0 0 1 0 10.6L24 37.5Z"
            fill="#fff6dc"
          />
        </svg>
        <span className="float-social-tip" aria-hidden>
          Donate
        </span>
      </Link>
    </li>
  );
}
