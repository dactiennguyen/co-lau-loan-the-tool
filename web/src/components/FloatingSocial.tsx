import { SOCIALS } from "@/lib/game";
import { FloatingDonate } from "./FloatingDonate";
import { SocialGlyph } from "./InfoIcons";

/**
 * Nút nổi cố định giữa mép phải (theo chiều cao màn hình), trên mọi trang: Zalo trên cùng (to hơn, có vòng sóng để nổi bật),
 * Facebook, rồi Donate dưới cùng (tim đập); link mạng xã hội chưa có thì không hiện nút đó. Donate (FloatingDonate) chỉ hiện khi
 * donate đang mở; chưa đăng nhập thì dẫn sang Đăng nhập rồi quay lại /donate.
 */
export function FloatingSocial() {
  const links = SOCIALS.filter((s) => s.url);
  return (
    <ul className="float-social" aria-label="Cộng đồng và donate">
      {links.map((s) => (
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
      <FloatingDonate />
    </ul>
  );
}
