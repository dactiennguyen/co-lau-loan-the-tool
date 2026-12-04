import Image from "next/image";
import Link from "next/link";
import { GAME } from "@/lib/game";
import { GameIcon } from "./GameIcon";

/** Khung chung của các trang tài khoản (/dang-ky, /dang-nhap, /tai-khoan): thanh trên như trang pháp lý, nền đêm. */
export function AuthShell({
  kicker,
  title,
  lead,
  art = false,
  wide = false,
  children,
}: {
  kicker: string;
  title: string;
  lead: React.ReactNode;
  /** Hình nữ hiệp bên trái (màn rộng). */
  art?: boolean;
  /** Nội dung rộng hết khung (trang Tài khoản), không chia hai cột. */
  wide?: boolean;
  children: React.ReactNode;
}) {
  return (
    <>
      <a href="#main" className="skip-link">
        Bỏ qua tới nội dung
      </a>
      <header className="legal-header">
        <div className="wrap legal-header-row">
          <Link href="/" className="brand" aria-label={`${GAME.name}, về trang chủ`}>
            <GameIcon size={40} className="brand-icon" />
            <span className="brand-name">{GAME.name}</span>
          </Link>
          <Link href="/" className="btn-ghost legal-home">
            Về trang chủ
          </Link>
        </div>
      </header>

      <main id="main" className="register">
        <Image src="/art/hero-night.png" alt="" fill sizes="100vw" className="section-bg" priority />
        <div className="register-veil" aria-hidden />
        <div className={`wrap register-inner${wide ? " is-wide" : ""}`}>
          <div className="register-intro">
            <p className="kicker">{kicker}</p>
            <h1 className="title-gold">{title}</h1>
            <p className="lead">{lead}</p>
            {art && (
              <Image
                src="/game/bg/avatardownloadscreen.png"
                alt="Nữ hiệp hệ Thủy cầm trượng trăng khuyết"
                width={700}
                height={400}
                className="register-art"
              />
            )}
          </div>
          {children}
        </div>
      </main>

      <footer className="footer">
        <p className="wrap footer-legal">
          © {GAME.name}. Dự án phi thương mại, không thu phí người chơi dưới bất kỳ hình thức nào.
        </p>
      </footer>
    </>
  );
}
