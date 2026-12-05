import { SOCIALS } from "@/lib/game";
import { SocialGlyph } from "./InfoIcons";

/**
 * Nút Zalo, Facebook nổi cố định ở góc phải dưới, trên mọi trang. Zalo nằm dưới cùng (gần ngón cái nhất) và có vòng sóng để
 * nổi bật; link chưa có thì không hiện nút đó.
 */
export function FloatingSocial() {
  const links = SOCIALS.filter((s) => s.url);
  if (links.length === 0) return null;
  return (
    <ul className="float-social" aria-label="Cộng đồng">
      {[...links].reverse().map((s) => (
        <li key={s.key}>
          <a
            className={`float-social-btn float-${s.key}`}
            href={s.url}
            target="_blank"
            rel="noopener noreferrer"
            aria-label={s.name}
          >
            <SocialGlyph kind={s.key} />
            <span className="float-social-tip" aria-hidden>
              {s.name}
            </span>
          </a>
        </li>
      ))}
    </ul>
  );
}
