import Image, { getImageProps } from "next/image";
import Link from "next/link";
import { CHAU, CLAN, ELEMENTS, FEATURES, GAME, PRIVACY_PATH, REGISTER_PATH } from "@/lib/game";
import { getSite } from "@/lib/siteServer";
import { ElementIcon } from "./ElementIcon";
import { GameIcon } from "./GameIcon";
import { ScamNotice } from "./Notes";
import { HeroFx } from "./HeroFx";
import { AgeBadge, SocialLinks, StoreButtons } from "./InfoIcons";

function Heading({ id, kicker, title, children }: { id: string; kicker: string; title: string; children?: React.ReactNode }) {
  return (
    <div className="heading reveal">
      <p className="kicker">{kicker}</p>
      <h2 id={id}>{title}</h2>
      {children && <p className="lead">{children}</p>}
    </div>
  );
}

/** Huy hiệu mặt trống đồng với hai ngọn giáo bắt chéo (Codex vẽ), dùng làm dấu trang trí. */
export function Crest({ size, className = "" }: { size: number; className?: string }) {
  return <Image src="/art/crest.webp" alt="" width={size} height={size} className={`crest ${className}`} />;
}

/**
 * Hero: chỉ có tên game và một dòng khẩu hiệu trên tranh Codex vẽ (bảy nhân vật của game trên mỏm đá nhìn xuống thung lũng
 * có các trại sứ quân); bản ngang trên màn rộng (nhân vật bên phải, tên bên trái), bản dọc trên điện thoại (tên ở trên).
 */
const [HERO_W, HERO_H, HERO_PW, HERO_PH] = [1664, 936, 936, 1872];

function HeroArt() {
  const common = { alt: "", sizes: "100vw", fetchPriority: "high" as const };
  const {
    props: { srcSet: wide },
  } = getImageProps({ ...common, src: "/art/hero.webp", width: HERO_W, height: HERO_H });
  const {
    props: { srcSet: tall, ...rest },
  } = getImageProps({ ...common, src: "/art/hero-tall.webp", width: HERO_PW, height: HERO_PH });
  return (
    <picture>
      <source media="(min-width: 760px)" srcSet={wide} />
      <source media="(max-width: 759px)" srcSet={tall} />
      <img {...rest} className="hero-bg" alt="" />
    </picture>
  );
}

export function Hero() {
  return (
    <section id="top" className="hero" aria-labelledby="hero-title">
      <HeroArt />
      <div className="hero-veil" aria-hidden />
      <HeroFx />
      <div className="wrap hero-inner">
        <div className="hero-copy">
          <h1 id="hero-title" className="logo rise" aria-label={GAME.name}>
            {GAME.nameLines.map((line) => (
              <span key={line} data-text={line} aria-hidden>
                {line}
              </span>
            ))}
          </h1>
          <p className="hero-tagline rise" style={{ "--i": 1.5 } as React.CSSProperties}>
            {GAME.tagline}
          </p>
        </div>
      </div>
    </section>
  );
}

/** Dải tải game nằm vắt giữa hero và phần kế: bốn nền tảng trên một hàng, kèm nhãn tuổi. Quản trị tắt mục tải game thì không có dải này. */
export async function GetBar() {
  const { downloads } = await getSite();
  if (!downloads) return null;
  return (
    <section className="getbar" aria-label="Tải game">
      <div className="wrap getbar-card rise" style={{ "--i": 5 } as React.CSSProperties}>
        <p className="getbar-title">Tải game</p>
        <StoreButtons className="getbar-stores" />
        <AgeBadge className="getbar-age" />
      </div>
    </section>
  );
}

/** Giới thiệu: vài câu nói game là gì, không số liệu. */
export function Intro() {
  return (
    <section id="gioi-thieu" className="section intro paper" aria-labelledby="intro-title">
      <div className="wrap intro-grid">
        <div className="reveal">
          <p className="kicker">Giới thiệu</p>
          <h2 id="intro-title">Thời loạn, ai cũng có thể dựng cờ</h2>
        </div>
        <div className="intro-text reveal">
          <p className="lead">
            {GAME.name} là game nhập vai lấy bối cảnh thời mười hai sứ quân. Bạn khởi đầu ở một ngôi làng nhỏ, tự chọn hệ cho
            nhân vật, rồi lớn dần qua từng nhiệm vụ và từng món trang bị.
          </p>
          <p>
            Đi một mình cũng được, nhưng thời loạn là thời của những lá cờ. Kết bằng hữu, lập sứ quân, dựng doanh trại, rồi
            cùng nhau giành lấy một châu và giữ cho bằng được.
          </p>
        </div>
      </div>
    </section>
  );
}

export function Clans() {
  return (
    <section id="su-quan" className="section clans" aria-labelledby="clans-title">
      <Image src="/art/camp.webp" alt="" fill sizes="100vw" className="section-bg" />
      <div className="clans-veil" aria-hidden />
      <div className="wrap">
        <Heading id="clans-title" kicker="Sứ quân" title="Tụ nghĩa dưới cờ, tranh mười hai châu">
          Một mình luyện cấp thì nhanh, có sứ quân thì đi xa. Lập sứ quân hay xin vào một sứ quân đã có, rồi cùng nhau làm những
          việc một người không làm nổi.
        </Heading>
        <ol className="clan-grid">
          {CLAN.map((c) => (
            <li key={c.no} className="clan-card reveal">
              <span className="clan-no" aria-hidden>
                {c.no}
              </span>
              <h3>{c.title}</h3>
              <p>{c.text}</p>
            </li>
          ))}
        </ol>
        <ul className="chau-row reveal" aria-label="Mười hai châu">
          {CHAU.map((name, i) => (
            <li key={name} style={{ "--i": i } as React.CSSProperties}>
              <span className="flag" style={{ "--flag": i } as React.CSSProperties} aria-hidden />
              {name}
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

/** Ba hệ: ba tấm tranh đứng cạnh nhau, tấm đang chọn mở rộng và hiện lời tả. Chọn bằng radio, không cần JS. */
export function Realms() {
  return (
    <section id="he-phai" className="section realms paper" aria-labelledby="realms-title">
      <div className="wrap">
        <Heading id="realms-title" kicker="Ba hệ phái" title="Hỏa, Lôi, Thủy: chọn một lối đánh">
          Hệ được chọn lúc lập nhân vật. Ba hệ dựa vào ba chỉ số khác nhau, và mỗi hệ có bộ kỹ năng của riêng mình.
        </Heading>
        <div className="realm-row reveal" role="radiogroup" aria-labelledby="realms-title">
          {ELEMENTS.map((e, i) => (
            <label key={e.key} className={`realm realm-${e.key}`}>
              <input type="radio" name="realm" className="sr-only" defaultChecked={i === 0} aria-label={`Hệ ${e.name}`} />
              <Image src={e.art} alt="" fill sizes="(min-width: 900px) 60vw, 100vw" className="realm-art" />
              <span className="realm-tab">
                <ElementIcon kind={e.key} />
                <span className="realm-name">{e.name}</span>
              </span>
              <span className="realm-body">
                <strong className="realm-title">{e.title}</strong>
                <span className="realm-stat">
                  Chỉ số chính: <b>{e.stat}</b>
                </span>
                <span className="realm-text">{e.text}</span>
              </span>
            </label>
          ))}
        </div>
      </div>
    </section>
  );
}

/** Tính năng: một trang sổ hai cột, mỗi dòng một việc; không đóng thẻ. */
export function Features() {
  return (
    <section id="tinh-nang" className="section features paper" aria-labelledby="features-title">
      <div className="wrap features-grid">
        <Heading id="features-title" kicker="Tính năng" title="Ngoài trận mạc còn có phố chợ">
          Đánh xong một trận, vẫn còn thư để đọc, hàng để bán và bảng vàng để leo.
        </Heading>
        <ul className="ledger">
          {FEATURES.map((f, i) => (
            <li key={f.title} className="reveal">
              <span className="ledger-no" aria-hidden>
                {String(i + 1).padStart(2, "0")}
              </span>
              <Image src={f.icon} alt="" width={56} height={56} className="ledger-icon" />
              <div>
                <h3>{f.title}</h3>
                <p>{f.text}</p>
              </div>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

/** Phần cuối trang chủ: nút tải, lối sang Đăng ký, cộng đồng. Tắt mục tải game thì phần này chỉ còn lời mời vào cộng đồng. */
export async function Download() {
  const { downloads, register } = await getSite();
  return (
    <section id="tai-game" className="section download" aria-labelledby="download-title">
      <Image src="/art/night.webp" alt="" fill sizes="100vw" className="section-bg" />
      <div className="download-veil" aria-hidden />
      <div className="wrap download-inner reveal">
        <Crest size={96} className="download-crest" />
        <p className="kicker">{downloads ? "Tải game" : "Cộng đồng"}</p>
        <h2 id="download-title">Đêm nay dựng trại, mai lên đường</h2>
        <p className="lead">
          {downloads
            ? "Chọn bản hợp với máy của bạn, lập nhân vật và tìm một lá cờ để đứng cùng."
            : "Bản tải game đang tạm đóng. Vào nhóm cộng đồng để nhận tin mới nhất."}
        </p>
        <StoreButtons className="download-stores" />
        {register && (
          <p className="download-register">
            Chưa có tài khoản thì
            <Link href={REGISTER_PATH} className="btn-ghost">
              lập ngay trên web
            </Link>
          </p>
        )}
        <div className="download-social">
          <span>Cộng đồng</span>
          <SocialLinks />
        </div>
      </div>
    </section>
  );
}

export function Footer({ slim = false }: { slim?: boolean }) {
  if (slim) {
    return (
      <footer className="footer footer-slim">
        <p className="wrap footer-legal">
          © {GAME.name} · <Link href={PRIVACY_PATH}>Chính sách quyền riêng tư</Link>
        </p>
      </footer>
    );
  }
  return (
    <footer className="footer">
      <div className="wrap footer-row">
        <div className="footer-brand">
          <GameIcon size={52} />
          <div>
            <p className="brand-name">{GAME.name}</p>
            <p>{GAME.tagline}. Hẹn gặp bạn dưới cờ.</p>
          </div>
        </div>
        <SocialLinks />
      </div>
      <div className="wrap footer-notes">
        <AgeBadge />
        <ScamNotice compact />
      </div>
      <p className="wrap footer-legal">
        Tranh, hình và tài nguyên trên trang này thuộc về chủ dự án {GAME.name}. <Link href={PRIVACY_PATH}>Chính sách quyền riêng tư</Link>
      </p>
    </footer>
  );
}
