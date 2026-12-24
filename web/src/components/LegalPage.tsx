import Image from "next/image";
import type { ReactNode } from "react";
import { CONTACT_EMAIL } from "@/lib/game";
import { getSite } from "@/lib/siteServer";
import { Footer } from "./Sections";
import { SiteNav } from "./SiteNav";

/** Khung chung của các trang pháp lý: điều hướng như trang chủ, dải tranh mang tiêu đề và ngày cập nhật, nội dung trên trang giấy. */
export function LegalPage({ title, updated, children }: { title: string; updated: string; children: ReactNode }) {
  return (
    <>
      <a href="#main" className="skip-link">
        Bỏ qua tới nội dung
      </a>
      <SiteNav />
      <main id="main" className="sheet">
        <div className="sheet-banner">
          <Image src="/art/night.webp" alt="" fill sizes="100vw" className="section-bg" priority />
          <div className="wrap sheet-head is-text">
            <p className="kicker">Pháp lý</p>
            <h1>{title}</h1>
            <p className="lead">Cập nhật lần cuối: {updated}</p>
          </div>
        </div>
        <div className="wrap sheet-body is-text legal">{children}</div>
      </main>
      <Footer slim />
    </>
  );
}

/** Email (khi đã đặt) và các kênh cộng đồng đã có link để hỏi về dữ liệu. */
export async function LegalContact() {
  const socials = (await getSite()).socials.filter((s) => s.url);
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
