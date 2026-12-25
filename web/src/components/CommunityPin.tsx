"use client";

import { useEffect, useState } from "react";
import { SocialGlyph } from "./InfoIcons";
import { useSite } from "./SiteContext";

/** Dòng "… sắp ra mắt" tự tắt sau chừng này mili giây. */
const TIP_MS = 2600;

/**
 * Thanh Cộng đồng ghim ở góc trên phải của mọi trang, cuộn trang vẫn ở đó: Zalo, Facebook, Telegram, TikTok theo cài đặt của quản
 * trị (trang quản trị › Hệ thống › Trang web). Kênh chưa có link thì mờ đi và ghi "Sắp ra mắt"; màn hẹp chỉ còn biểu tượng,
 * nên bấm vào kênh đó hiện một dòng "… sắp ra mắt" ngay dưới thanh. Quản trị ẩn cả bốn kênh thì không vẽ gì.
 */
export function CommunityPin() {
  const { socials } = useSite();
  const [tip, setTip] = useState("");
  useEffect(() => {
    if (!tip) return;
    const t = window.setTimeout(() => setTip(""), TIP_MS);
    return () => window.clearTimeout(t);
  }, [tip]);

  if (socials.length === 0) return null;
  return (
    <aside className="pin" aria-label="Cộng đồng">
      <span className="pin-label" aria-hidden>
        Cộng đồng
      </span>
      <ul>
        {socials.map((s) => (
          <li key={s.key}>
            {s.url ? (
              <a className="pin-item" href={s.url} target="_blank" rel="noopener noreferrer" aria-label={s.name} title={s.name}>
                <SocialGlyph kind={s.key} />
                <span className="pin-name">{s.short}</span>
              </a>
            ) : (
              <button
                type="button"
                className="pin-item is-soon"
                aria-label={`${s.name}: sắp ra mắt`}
                title={`${s.name}: sắp ra mắt`}
                onClick={() => setTip(`${s.name} sắp ra mắt`)}
              >
                <SocialGlyph kind={s.key} />
                <span className="pin-name">Sắp ra mắt</span>
              </button>
            )}
          </li>
        ))}
      </ul>
      {/* Luôn có trong trang để trình đọc màn hình đọc dòng mới; trống thì ẩn bằng CSS. */}
      <p className="pin-tip" role="status">
        {tip}
      </p>
    </aside>
  );
}
