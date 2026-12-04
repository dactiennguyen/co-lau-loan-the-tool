import Image, { getImageProps } from "next/image";
import Link from "next/link";
import { ELEMENTS, FEATURES, GAME, GIFT_URL, MAPS, MOBS, PRIVACY_PATH, REGISTER_PATH, STATS } from "@/lib/game";
import { CountUp } from "./CountUp";
import { ElementIcon } from "./ElementIcon";
import { GameIcon } from "./GameIcon";
import { FreeTags, GiftIcon, ScamNotice } from "./FreePlay";
import { GemBoard } from "./GemBoard";
import { HeroFx } from "./HeroFx";
import { AgeBadge, SocialLinks, StoreButtons } from "./InfoIcons";
import { MobSprite } from "./MobSprite";

function Heading({ id, kicker, title, children }: { id: string; kicker: string; title: string; children?: React.ReactNode }) {
  return (
    <div className="heading reveal">
      <p className="kicker">{kicker}</p>
      <h2 id={id}>{title}</h2>
      {children && <p className="lead">{children}</p>}
    </div>
  );
}

/** Hero: key art Codex vẽ (bình minh nơi sơn môn, bảy nhân vật ghép từ sprite trong game-assets/characters), bản ngang trên màn rộng và bản dọc trên điện thoại. */
const [HERO_W, HERO_H, HERO_PW, HERO_PH] = [1664, 936, 936, 1664];

function HeroArt() {
  const common = { alt: "", sizes: "100vw", fetchPriority: "high" as const };
  const {
    props: { srcSet: wide },
  } = getImageProps({ ...common, src: "/art/hero-game.png", width: HERO_W, height: HERO_H });
  const {
    props: { srcSet: tall, ...rest },
  } = getImageProps({ ...common, src: "/art/hero-game-portrait.png", width: HERO_PW, height: HERO_PH });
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
        <GameIcon size={112} className="hero-icon rise" preload />
        <h1 id="hero-title" className="title-gold hero-title rise" style={{ "--i": 1 } as React.CSSProperties}>
          {GAME.name}
        </h1>
        <p className="hero-tagline rise" style={{ "--i": 2 } as React.CSSProperties}>
          <span aria-hidden className="tag-line" />
          {GAME.tagline}
          <span aria-hidden className="tag-line" />
        </p>
        <div className="rise" style={{ "--i": 2.5 } as React.CSSProperties}>
          <FreeTags />
        </div>
        <p className="hero-sub rise" style={{ "--i": 3 } as React.CSSProperties}>
          Bước vào giang hồ chibi, nơi những trận chiến diễn ra trên bàn xếp kim cương. Chọn một trong ba hệ Hỏa, Lôi, Thủy và thử
          sức trước những boss đầy thách thức.
        </p>
        <div className="rise" style={{ "--i": 4 } as React.CSSProperties}>
          <StoreButtons className="hero-stores" />
        </div>
        <div className="hero-cta rise" style={{ "--i": 5 } as React.CSSProperties}>
          <a href={GIFT_URL} className="btn-gold gift-btn" {...(GIFT_URL.startsWith("#") ? {} : { target: "_blank", rel: "noopener noreferrer" })}>
            <GiftIcon size={20} />
            Nhận mã quà
          </a>
          <a href="#loi-choi" className="btn-ghost">
            Chơi thử bàn cờ ngay trên web
          </a>
        </div>
      </div>
      <AgeBadge className="hero-age rise" />
      <a href="#the-gioi" className="scroll-cue" aria-label="Cuộn xuống phần Thế giới">
        <span aria-hidden />
      </a>
    </section>
  );
}

export function World() {
  return (
    <section id="the-gioi" className="section world" aria-labelledby="world-title">
      <Image src="/art/world-day.png" alt="" fill sizes="100vw" className="section-bg" />
      <div className="world-veil" aria-hidden />
      <div className="wrap world-inner">
        <div className="world-card reveal">
          <p className="kicker">Thế giới</p>
          <h2 id="world-title">Qua cầu đỏ, mở lối giang hồ</h2>
          <p className="lead">
            Từ Làng Thanh Khê tới Nguyệt Đàm, mười ba vùng đất nối nhau bằng cổng và đường mòn. Sơn tặc, yêu thú và tướng lĩnh các phe
            chờ bạn trên đường. Nhận nhiệm vụ từ dân làng, luyện cấp, học kỹ năng, đi xa hơn để thành danh giữa thời loạn.
          </p>
          <dl className="stats">
            {STATS.map((s) => (
              <div key={s.label}>
                <dt>{s.label}</dt>
                <dd>
                  <CountUp value={Number(s.value)} />
                </dd>
              </div>
            ))}
          </dl>
        </div>
      </div>
      <div className="marquee" aria-label="Các vùng đất">
        <div className="marquee-track">
          {[...MAPS, ...MAPS].map((m, i) => (
            <span key={i} aria-hidden={i >= MAPS.length}>
              {m}
            </span>
          ))}
        </div>
      </div>
    </section>
  );
}

export function Realms() {
  return (
    <section id="he-phai" className="section realms" aria-labelledby="realms-title">
      <div className="wrap">
        <Heading id="realms-title" kicker="Ba hệ phái" title="Ba hệ tỏa sắc, giang hồ bừng sáng">
          Chọn hệ khi tạo nhân vật. Mỗi hệ tính sức đánh từ một chỉ số khác nhau và có bộ kỹ năng riêng.
        </Heading>
        <div className="realm-grid">
          {ELEMENTS.map((e) => (
            <article key={e.key} className={`realm realm-${e.key} reveal`}>
              <div className="realm-frame">
                <Image src={e.art} alt="" fill sizes="(min-width: 900px) 33vw, 100vw" className="realm-art" />
                <ElementIcon kind={e.key} />
              </div>
              <div className="realm-body">
                <p className="realm-name">{e.name}</p>
                <h3>{e.title}</h3>
                <p className="realm-stat">
                  Sức đánh theo <strong>{e.stat}</strong>
                </p>
                <p>{e.text}</p>
              </div>
            </article>
          ))}
        </div>
      </div>
    </section>
  );
}

export function Gameplay() {
  return (
    <section id="loi-choi" className="section gameplay" aria-labelledby="play-title">
      <div className="wrap">
        <Heading id="play-title" kicker="Lối chơi" title="Đánh trận bằng bàn xếp kim cương">
          Mỗi lượt, đổi chỗ hai viên cạnh nhau để có ba viên thẳng hàng. Kiếm gây sát thương, tim hồi máu, âm dương thêm nội lực, đào
          tích nộ: nộ đầy thì đòn kiếm mạnh gấp đôi. Viên rơi xuống thành hàng cũng được tính, nên một nước có thể ăn liên hoàn.
        </Heading>
        <div className="reveal">
          <GemBoard />
        </div>
        <p className="note">Minh họa trên web: bàn thật trong game rộng 8 × 8 và có thêm kiếm lửa, vàng, cùng lượt của đối thủ.</p>
      </div>
    </section>
  );
}

export function Bosses() {
  return (
    <section id="boss" className="section bosses" aria-labelledby="boss-title">
      <Image src="/game/bg/ice-cave.png" alt="" fill sizes="100vw" className="section-bg bosses-bg" />
      <div className="wrap">
        <Heading id="boss-title" kicker="Quái và boss" title="Yêu thú khắp mười ba vùng đất">
          Mỗi vùng đất có quái riêng và một thủ lĩnh trấn giữ. Boss bản đồ máu chung cho cả khu: mọi người cùng vây đánh, hạ xong
          lại hồi sinh.
        </Heading>
        <ul className="mob-grid">
          {MOBS.map((m) => (
            <li key={m.src} className="mob-card reveal">
              <div className="mob-stage">
                <MobSprite sheet={m} height={190} label={`${m.role}: ${m.note}`} />
              </div>
              <h3>{m.role}</h3>
              <p>{m.note}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

export function Features() {
  return (
    <section id="tinh-nang" className="section features" aria-labelledby="features-title">
      <div className="wrap">
        <Heading id="features-title" kicker="Tính năng" title="Giang hồ không bao giờ một mình" />
        <ul className="feature-grid">
          {FEATURES.map((f) => (
            <li key={f.title} className="feature reveal">
              <Image src={f.icon} alt="" width={64} height={64} className="feature-icon" />
              <h3>{f.title}</h3>
              <p>{f.text}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

export function Download() {
  return (
    <section id="tai-game" className="section download" aria-labelledby="download-title">
      <Image src="/art/hero-night.png" alt="" fill sizes="100vw" className="section-bg" />
      <div className="download-veil" aria-hidden />
      <div className="wrap download-inner">
        <Image
          src="/game/bg/avatardownloadscreen.png"
          alt="Nữ hiệp hệ Thủy cầm trượng trăng khuyết"
          width={700}
          height={400}
          className="download-art reveal"
        />
        <div className="reveal">
          <p className="kicker">Tải game</p>
          <h2 id="download-title" className="title-gold">
            Bước vào giang hồ
          </h2>
          <p className="lead">Giang hồ đang đợi nước đi của bạn. Bắt đầu hành trình và khám phá những trận chiến trên bàn kim cương.</p>
          <StoreButtons className="download-stores" />
          <p className="download-register">
            Chưa có tài khoản?
            <Link href={REGISTER_PATH} className="btn-ghost">
              Đăng ký ngay trên web
            </Link>
          </p>
          <div className="download-social">
            <span>Theo dõi tin mới</span>
            <SocialLinks />
          </div>
        </div>
      </div>
    </section>
  );
}

export function Footer() {
  return (
    <footer className="footer">
      <div className="wrap footer-row">
        <div>
          <p className="brand-name">{GAME.name}</p>
          <p>Giang hồ chibi, đấu trí từng nước. Hẹn gặp bạn trong {GAME.name}.</p>
        </div>
        <SocialLinks />
      </div>
      <div className="wrap footer-notes">
        <AgeBadge />
        <ScamNotice compact />
      </div>
      <p className="wrap footer-legal">
        {GAME.name} là dự án phi thương mại, không thu phí người chơi dưới bất kỳ hình thức nào. Hình ảnh và tài nguyên game thuộc
        quyền sở hữu của chủ dự án. <Link href={PRIVACY_PATH}>Chính sách quyền riêng tư</Link>
      </p>
    </footer>
  );
}
