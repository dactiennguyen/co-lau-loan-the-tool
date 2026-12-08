import { SOCIALS } from "@/lib/game";
import { FloatingDonate } from "./FloatingDonate";
import { SocialGlyph } from "./InfoIcons";

/**
 * Nút nổi cố định ở góc phải dưới, trên mọi trang: Donate trên cùng (tim đập), rồi Facebook, Zalo nằm dưới cùng (gần ngón cái nhất)
 * và có vòng sóng để nổi bật; link mạng xã hội chưa có thì không hiện nút đó. Donate (FloatingDonate) dẫn tới /ung-ho
 * (chưa đăng nhập thì trang đó chuyển sang Đăng nhập rồi quay lại), chỉ hiện khi donate đang mở.
 */
export function FloatingSocial() {
  const links = SOCIALS.filter((s) => s.url);
  return (
    <ul className="float-social" aria-label="Cộng đồng và donate">
      <FloatingDonate />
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
