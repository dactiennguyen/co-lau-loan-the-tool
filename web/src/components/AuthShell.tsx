import Image from "next/image";
import { Footer } from "./Sections";
import { SiteNav } from "./SiteNav";

/**
 * Khung chung của các trang tài khoản (/dang-ky, /dang-nhap, /quen-mat-khau, /tai-khoan): điều hướng như trang chủ,
 * một dải tranh trại đêm mang tiêu đề, bên dưới là trang giấy chứa form hay các thẻ.
 */
export function AuthShell({
  kicker,
  title,
  lead,
  wide = false,
  children,
}: {
  kicker: string;
  title: string;
  lead: React.ReactNode;
  /** Nội dung rộng (trang Tài khoản); không đặt thì là một cột form hẹp ở giữa. */
  wide?: boolean;
  children: React.ReactNode;
}) {
  return (
    <>
      <a href="#main" className="skip-link">
        Bỏ qua tới nội dung
      </a>
      <SiteNav />
      <main id="main" className="sheet">
        <div className="sheet-banner">
          <Image src="/art/night.webp" alt="" fill sizes="100vw" className="section-bg" priority />
          <div className={`wrap sheet-head${wide ? " is-wide" : ""}`}>
            <p className="kicker">{kicker}</p>
            <h1>{title}</h1>
            <p className="lead">{lead}</p>
          </div>
        </div>
        <div className={`wrap sheet-body${wide ? " is-wide" : ""}`}>{children}</div>
      </main>
      <Footer slim />
    </>
  );
}
