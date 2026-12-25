"use client";

import { AGE_RATING, type PlatformKey, type SocialKey } from "@/lib/game";
import { useSite } from "./SiteContext";

/* Biểu tượng tự vẽ (SVG), không dùng logo tải về; logo Zalo, Facebook, Telegram, TikTok vẽ lại theo màu và hình của bốn hãng. */

function PlatformGlyph({ kind }: { kind: PlatformKey }) {
  switch (kind) {
    case "ios":
      return (
        <svg viewBox="0 0 24 24" fill="currentColor">
          <path d="M16.4 12.7c0-2.3 1.9-3.4 2-3.5-1.1-1.6-2.8-1.8-3.4-1.8-1.4-.1-2.8.9-3.5.9-.7 0-1.8-.9-3-.8-1.5 0-3 .9-3.8 2.3-1.6 2.8-.4 7 1.2 9.3.8 1.1 1.7 2.4 2.9 2.3 1.2 0 1.6-.7 3-.7s1.8.7 3 .7c1.3 0 2.1-1.1 2.8-2.3.9-1.3 1.3-2.6 1.3-2.6s-2.5-1-2.5-3.8ZM14.1 5.8c.6-.8 1.1-1.8 1-2.8-.9 0-2 .6-2.6 1.4-.6.7-1.1 1.7-1 2.7 1 .1 2-.5 2.6-1.3Z" />
        </svg>
      );
    case "android":
      return (
        <svg viewBox="0 0 24 24">
          <path d="M4.5 2.6 13.6 12 4.5 21.4c-.3-.2-.5-.6-.5-1V3.6c0-.4.2-.8.5-1Z" fill="#4fc3e8" />
          <path d="M4.5 2.6c.4-.2.9-.2 1.3 0l10.9 6.3-3.1 3.1-9.1-9.4Z" fill="#5fdc8a" />
          <path d="M4.5 21.4 13.6 12l3.1 3.1-10.9 6.3c-.4.2-.9.2-1.3 0Z" fill="#ff6b5b" />
          <path d="m16.7 8.9 3 1.7c1 .6 1 2.2 0 2.8l-3 1.7-3.1-3.1 3.1-3.1Z" fill="#ffd34d" />
        </svg>
      );
    case "pc":
      return (
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round">
          <rect x="2.5" y="3.5" width="19" height="13" rx="2" />
          <path d="M9 20.5h6M12 16.5v4" strokeLinecap="round" />
        </svg>
      );
    case "mac":
      return (
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round">
          <rect x="4" y="4" width="16" height="11" rx="1.5" />
          <path d="M2 18.5h20l-1.2 1.6H3.2L2 18.5Z" fill="currentColor" />
        </svg>
      );
  }
}

/** Nốt nhạc của logo TikTok: vòng tròn dưới trái nối thân dọc, cờ cong sang phải ở đầu thân. */
function TikTokNote({ dx, dy, color }: { dx: number; dy: number; color: string }) {
  return (
    <g transform={`translate(${dx} ${dy})`}>
      <circle cx="20" cy="31" r="5.6" fill="none" stroke={color} strokeWidth="4.6" />
      <path d="M24.7 31V10h4.6c.4 4.4 3.2 7.1 7.5 7.4v4.8c-2.9 0-5.5-.9-7.5-2.4V31Z" fill={color} />
    </g>
  );
}

/**
 * Logo Zalo: ô vuông bo góc xanh Zalo, bong bóng chat trắng, chữ "Zalo". Facebook: ô xanh Facebook, chữ "f" trắng. Telegram: ô
 * xanh Telegram, máy bay giấy trắng. TikTok: ô đen, nốt nhạc trắng có bóng lệch xanh ngọc và hồng đỏ.
 */
export function SocialGlyph({ kind }: { kind: SocialKey }) {
  switch (kind) {
    case "facebook":
      return (
        <svg viewBox="0 0 48 48">
          <rect width="48" height="48" rx="12" fill="#1877f2" />
          <path
            d="M32.6 48V30.4h5.9l.9-6.9h-6.8v-4.4c0-2 .6-3.3 3.4-3.3h3.6V9.6c-.6-.1-2.8-.3-5.3-.3-5.3 0-8.9 3.2-8.9 9.1v5.1h-5.9v6.9h5.9V48h7.2Z"
            fill="#fff"
          />
        </svg>
      );
    case "telegram":
      return (
        <svg viewBox="0 0 48 48">
          <rect width="48" height="48" rx="12" fill="#229ed9" />
          <path
            d="M37.6 11.9 8 23.4c-1.1.4-1 1.6.1 1.9l7.4 2.3 2.9 9c.3.9 1.4 1.1 2 .4l4.2-4.4 7.4 5.4c.8.6 1.9.2 2.1-.8l5.4-23.6c.3-1.2-.8-2.1-1.9-1.7Z"
            fill="#fff"
          />
          <path d="m18.4 28.2 13.9-10.9c.4-.3.8.2.5.6L21.5 30.3l-.8 5.3-2.3-7.4Z" fill="#229ed9" />
        </svg>
      );
    case "tiktok":
      return (
        <svg viewBox="0 0 48 48">
          <rect width="48" height="48" rx="12" fill="#111" />
          <TikTokNote dx={-1.3} dy={-1.3} color="#25f4ee" />
          <TikTokNote dx={1.3} dy={1.3} color="#fe2c55" />
          <TikTokNote dx={0} dy={0} color="#fff" />
        </svg>
      );
    case "zalo":
      return (
        <svg viewBox="0 0 48 48">
          <rect width="48" height="48" rx="12" fill="#0068ff" />
          <path
            d="M24 9.5c9.4 0 16.5 6 16.5 13.3S33.4 36.1 24 36.1c-1.9 0-3.7-.2-5.4-.7L11 39.2l1.9-6.4c-2.8-2.4-4.4-5.9-4.4-10C8.5 15.5 14.6 9.5 24 9.5Z"
            fill="#fff"
          />
          <text
            x="24.5"
            y="27"
            textAnchor="middle"
            fill="#0068ff"
            fontFamily="Arial, Helvetica, sans-serif"
            fontWeight="800"
            fontSize="11.5"
            letterSpacing="-0.3"
          >
            Zalo
          </text>
        </svg>
      );
  }
}

/** Bốn nút tải; nền tảng chưa có link thì ghi "Sắp ra mắt" và không bấm được. Quản trị tắt mục tải game thì không vẽ gì. */
export function StoreButtons({ className = "" }: { className?: string }) {
  const { downloads, platforms } = useSite();
  if (!downloads) return null;
  return (
    <ul className={`store-row ${className}`} aria-label="Tải game theo nền tảng">
      {platforms.map((p) => {
        const inner = (
          <>
            <span className={`store-glyph store-${p.key}`} aria-hidden>
              <PlatformGlyph kind={p.key} />
            </span>
            <span className="store-text">
              <small>{p.url ? p.top : "Sắp ra mắt"}</small>
              <strong>{p.name}</strong>
            </span>
          </>
        );
        return (
          <li key={p.key}>
            {p.url ? (
              <a className="store-btn" href={p.url} target="_blank" rel="noopener noreferrer">
                {inner}
              </a>
            ) : (
              <span className="store-btn is-soon" aria-disabled="true">
                {inner}
              </span>
            )}
          </li>
        );
      })}
    </ul>
  );
}

/**
 * Các ô mạng xã hội đang hiện (quản trị tắt kênh nào thì không có kênh đó); kênh chưa có link thì mờ đi, ghi "Sắp ra mắt" và
 * không bấm được. Không còn kênh nào thì không vẽ gì.
 */
export function SocialLinks({ className = "" }: { className?: string }) {
  const { socials } = useSite();
  if (socials.length === 0) return null;
  return (
    <ul className={`social-row ${className}`} aria-label="Cộng đồng">
      {socials.map((s) => (
        <li key={s.key}>
          {s.url ? (
            <a className={`social social-${s.key}`} href={s.url} target="_blank" rel="noopener noreferrer" aria-label={s.name} title={s.name}>
              <SocialGlyph kind={s.key} />
            </a>
          ) : (
            <span className={`social social-${s.key} is-soon`} role="img" aria-label={`${s.name}: sắp ra mắt`} title={`${s.name}: sắp ra mắt`}>
              <SocialGlyph kind={s.key} />
              <small aria-hidden>Sắp ra mắt</small>
            </span>
          )}
        </li>
      ))}
    </ul>
  );
}

/** Nhãn độ tuổi và lời khuyến cáo thời gian chơi. */
export function AgeBadge({ className = "" }: { className?: string }) {
  return (
    <div className={`age-badge ${className}`}>
      <span className="age-mark" aria-hidden>
        {AGE_RATING}+
      </span>
      <p>
        <strong>Dành cho người từ {AGE_RATING} tuổi trở lên.</strong> Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khỏe.
      </p>
    </div>
  );
}
