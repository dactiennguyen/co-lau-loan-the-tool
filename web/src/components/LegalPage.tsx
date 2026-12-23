import Link from "next/link";
import type { ReactNode } from "react";
import { GameIcon } from "@/components/GameIcon";
import { CONTACT_EMAIL, GAME, SOCIALS } from "@/lib/game";

/** Khung chung của các trang pháp lý: đầu trang, tiêu đề, ngày cập nhật, chân trang. */
export function LegalPage({ title, updated, children }: { title: string; updated: string; children: ReactNode }) {
  return (
    <>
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

      <main id="main" className="wrap legal">
        <p className="kicker">Pháp lý</p>
        <h1 className="title-gold">{title}</h1>
        <p className="legal-updated">Cập nhật lần cuối: {updated}</p>
        {children}
      </main>

      <footer className="footer">
        <p className="wrap footer-legal">
          © {GAME.name}. Dự án phi thương mại.
        </p>
      </footer>
    </>
  );
}

/** Email (khi đã đặt) và các kênh cộng đồng để hỏi về dữ liệu. */
export function LegalContact() {
  const socials = SOCIALS.filter((s) => s.url);
  if (!CONTACT_EMAIL && socials.length === 0) {
    return <p>Kênh liên hệ đang được cập nhật trên trang chủ.</p>;
  }
  return (
    <ul>
      {CONTACT_EMAIL && (
        <li>
          Email: <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>
        </li>
      )}
      {socials.map((s) => (
        <li key={s.key}>
          {s.name}:{" "}
          <a href={s.url} target="_blank" rel="noopener noreferrer">
            {s.url}
          </a>
        </li>
      ))}
    </ul>
  );
}
