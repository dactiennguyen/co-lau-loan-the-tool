import { AGE_RATING, PLATFORMS, SOCIALS, type PlatformKey, type SocialKey } from "@/lib/game";

/* Biểu tượng tự vẽ (SVG 24×24), không dùng logo tải về. */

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

function SocialGlyph({ kind }: { kind: SocialKey }) {
  switch (kind) {
    case "facebook":
      return (
        <svg viewBox="0 0 24 24" fill="currentColor">
          <path d="M13.5 21v-7.6h2.6l.4-3h-3V8.6c0-.9.3-1.5 1.5-1.5h1.6V4.4c-.3 0-1.2-.1-2.3-.1-2.3 0-3.9 1.4-3.9 4v2.2H7.8v3h2.6V21h3.1Z" />
        </svg>
      );
    case "group":
      return (
        <svg viewBox="0 0 24 24" fill="currentColor">
          <circle cx="9" cy="8" r="3.4" />
          <circle cx="16.8" cy="9.2" r="2.6" />
          <path d="M2.8 19.5c.4-3.6 3-5.8 6.2-5.8s5.8 2.2 6.2 5.8H2.8Z" />
          <path d="M15.6 13.3c3 0 5.2 1.9 5.6 5h-4.4c-.2-1.9-.9-3.5-2.1-4.7.3-.2.6-.3.9-.3Z" />
        </svg>
      );
    case "zalo":
      return (
        <svg viewBox="0 0 24 24" fill="none">
          <path
            d="M12 3c5 0 9 3.3 9 7.6s-4 7.6-9 7.6c-1 0-2-.1-2.9-.4L5 20l.9-3.7C4.1 14.9 3 12.9 3 10.6 3 6.3 7 3 12 3Z"
            fill="currentColor"
          />
          <path d="M8.6 8h5.6l-5.6 5.6h5.8" stroke="var(--social-ink, #8a1f17)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      );
  }
}

/** Bốn nút tải; nền tảng chưa có link thì ghi "Sắp ra mắt" và không bấm được. */
export function StoreButtons({ className = "" }: { className?: string }) {
  return (
    <ul className={`store-row ${className}`} aria-label="Tải game theo nền tảng">
      {PLATFORMS.map((p) => {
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

/** Các ô kim cương mạng xã hội; chưa có link thì mờ đi, rê chuột thấy "sắp cập nhật". */
export function SocialLinks({ className = "" }: { className?: string }) {
  return (
    <ul className={`social-row ${className}`} aria-label="Cộng đồng">
      {SOCIALS.map((s) => (
        <li key={s.key}>
          {s.url ? (
            <a className={`social social-${s.key}`} href={s.url} target="_blank" rel="noopener noreferrer" aria-label={s.name} title={s.name}>
              <SocialGlyph kind={s.key} />
            </a>
          ) : (
            <span className={`social social-${s.key} is-soon`} role="img" aria-label={`${s.name} (sắp cập nhật)`} title={`${s.name}: sắp cập nhật`}>
              <SocialGlyph kind={s.key} />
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
