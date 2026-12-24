import { FAQ, FAQ_REGISTER_IN_GAME } from "@/lib/game";
import { getSite } from "@/lib/siteServer";

/* Cảnh báo lừa đảo và hỏi đáp. Biểu tượng SVG tự vẽ. */

/** Cảnh báo lừa đảo: game không bán gì và web này không nhận chuyển khoản; ai đòi tiền đều là giả mạo. */
export function ScamNotice({ className = "", compact = false }: { className?: string; compact?: boolean }) {
  return (
    <div className={`scam ${compact ? "scam-compact" : ""} ${className}`} role="note" aria-label="Cảnh báo lừa đảo">
      <svg viewBox="0 0 24 24" aria-hidden className="scam-icon">
        <path d="M12 2.5 20 6v6c0 4.6-3.3 8.3-8 9.5-4.7-1.2-8-4.9-8-9.5V6l8-3.5Z" fill="currentColor" />
        <path d="M12 7.5v6" stroke="var(--ink)" strokeWidth="2.4" strokeLinecap="round" />
        <circle cx="12" cy="16.6" r="1.4" fill="var(--ink)" />
      </svg>
      <p>
        <strong>Đề phòng kẻ mạo danh.</strong> Ban quản trị không bán Kim, không bán tài khoản hay mã quà, và không hỏi mật khẩu
        của ai. Web này không nhận chuyển khoản; ai nhắn đòi tiền dưới tên game đều là giả.
      </p>
    </div>
  );
}

/** Hỏi đáp: <details> mở đóng không cần JS; câu về mã quà mở sẵn. Cuối phần là cảnh báo lừa đảo. */
export async function Faq() {
  const { register } = await getSite();
  // Đăng ký trên web đang đóng: câu "Lập tài khoản ở đâu?" chỉ còn cách lập trong game.
  const faq = register ? FAQ : FAQ.map((f) => (f.id === "hoi-dang-ky" ? { ...f, a: FAQ_REGISTER_IN_GAME } : f));
  return (
    <section id="hoi-dap" className="section faq paper" aria-labelledby="faq-title">
      <div className="wrap faq-wrap">
        <div className="heading reveal">
          <p className="kicker">Hỏi đáp</p>
          <h2 id="faq-title">Hỏi nhanh, đáp gọn</h2>
        </div>
        <div className="faq-list">
          {faq.map((f) => (
            <details key={f.id} id={f.id} className="faq-item reveal" open={f.id === "hoi-ma-qua"}>
              <summary>
                <span>{f.q}</span>
                <span className="faq-chev" aria-hidden />
              </summary>
              <p>{f.a}</p>
            </details>
          ))}
          <ScamNotice className="reveal" />
        </div>
      </div>
    </section>
  );
}
