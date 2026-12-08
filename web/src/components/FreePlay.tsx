import { FAQ, FREE_TAGS, PLEDGES, type PledgeIcon } from "@/lib/game";

/* Phần "miễn phí, không nạp": nhãn ở hero, thẻ cam kết, cảnh báo lừa đảo, hỏi đáp. Biểu tượng SVG tự vẽ. */

function Check() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden>
      <circle cx="12" cy="12" r="10" fill="currentColor" />
      <path d="m7.5 12.3 3 3 6-6.3" fill="none" stroke="var(--ink)" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

/** Ba nhãn dưới khẩu hiệu ở hero. */
export function FreeTags({ className = "" }: { className?: string }) {
  return (
    <ul className={`free-tags ${className}`} aria-label="Cam kết">
      {FREE_TAGS.map((t) => (
        <li key={t}>
          <Check />
          {t}
        </li>
      ))}
    </ul>
  );
}

/** Hộp quà: thẻ "Lượng có trong game" và nút "Nhận mã quà" ở hero. */
export function GiftIcon({ size }: { size?: number }) {
  return (
    <svg viewBox="0 0 24 24" width={size} height={size} aria-hidden fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round">
      <rect x="3.5" y="9" width="17" height="4" rx="1" />
      <path d="M5 13v7h14v-7M12 9v11M12 9c-1.5-3.5-5.5-4-5.5-1.5S10 9 12 9Zm0 0c1.5-3.5 5.5-4 5.5-1.5S14 9 12 9Z" />
    </svg>
  );
}

function PledgeGlyph({ kind }: { kind: PledgeIcon }) {
  const stroke = { fill: "none", stroke: "currentColor", strokeWidth: 2, strokeLinecap: "round", strokeLinejoin: "round" } as const;
  switch (kind) {
    case "no-pay":
      return (
        <svg viewBox="0 0 24 24" aria-hidden>
          <ellipse cx="12" cy="7" rx="7" ry="3" {...stroke} />
          <path d="M5 7v5c0 1.7 3.1 3 7 3s7-1.3 7-3V7M5 12v5c0 1.7 3.1 3 7 3s7-1.3 7-3v-5" {...stroke} />
          <path d="M3 3l18 18" {...stroke} stroke="var(--vermilion)" strokeWidth={2.6} />
        </svg>
      );
    case "no-ads":
      return (
        <svg viewBox="0 0 24 24" aria-hidden>
          <path d="M4 10v4h3l7 4V6L7 10H4Z" {...stroke} />
          <path d="M17.5 9.5a4 4 0 0 1 0 5" {...stroke} />
          <path d="M3 3l18 18" {...stroke} stroke="var(--vermilion)" strokeWidth={2.6} />
        </svg>
      );
    case "gift":
      return <GiftIcon />;
    case "fair":
      return (
        <svg viewBox="0 0 24 24" aria-hidden>
          <path d="M12 4v16M8 20h8M5 7h14" {...stroke} />
          <path d="M5 7l-2.5 6a2.5 2.5 0 0 0 5 0L5 7Zm14 0-2.5 6a2.5 2.5 0 0 0 5 0L19 7Z" {...stroke} />
        </svg>
      );
  }
}

/** Phần Cam kết: bốn thẻ và cảnh báo lừa đảo. */
export function Pledge() {
  return (
    <section id="cam-ket" className="section pledge" aria-labelledby="pledge-title">
      <div className="wrap">
        <div className="heading reveal">
          <p className="kicker">Miễn phí trọn đời</p>
          <h2 id="pledge-title">Chơi vì vui, không vì ví</h2>
          <p className="lead">Anh Hùng Loạn Thế là dự án phi thương mại. Không có nạp tiền, nên ai cũng bắt đầu như nhau.</p>
        </div>
        <ul className="pledge-grid">
          {PLEDGES.map((p) => (
            <li key={p.title} className="pledge-card reveal">
              <span className={`pledge-icon pledge-${p.icon}`}>
                <PledgeGlyph kind={p.icon} />
              </span>
              <h3>{p.title}</h3>
              <p>{p.text}</p>
            </li>
          ))}
        </ul>
        <ScamNotice className="reveal" />
      </div>
    </section>
  );
}

/** Cảnh báo lừa đảo: game không bán gì; chỉ chuyển khoản qua trang Donate trên web này là thật, ai đòi tiền cách khác đều là giả mạo. */
export function ScamNotice({ className = "", compact = false }: { className?: string; compact?: boolean }) {
  return (
    <div className={`scam ${compact ? "scam-compact" : ""} ${className}`} role="note" aria-label="Cảnh báo lừa đảo">
      <svg viewBox="0 0 24 24" aria-hidden className="scam-icon">
        <path d="M12 2.5 20 6v6c0 4.6-3.3 8.3-8 9.5-4.7-1.2-8-4.9-8-9.5V6l8-3.5Z" fill="currentColor" />
        <path d="M12 7.5v6" stroke="var(--ink)" strokeWidth="2.4" strokeLinecap="round" />
        <circle cx="12" cy="16.6" r="1.4" fill="var(--ink)" />
      </svg>
      <p>
        <strong>Cẩn thận lừa đảo.</strong> Ban quản trị không bao giờ bán Lượng, tài khoản hay mã quà, và không bao giờ hỏi mật khẩu
        của bạn. Ngoài trang Donate trên web này, ai đòi chuyển tiền nhân danh game đều là giả mạo.
      </p>
    </div>
  );
}

/** Hỏi đáp: <details> mở đóng không cần JS; câu về mã quà mở sẵn vì nút "Nhận mã quà" dẫn tới đây. */
export function Faq() {
  return (
    <section id="hoi-dap" className="section faq" aria-labelledby="faq-title">
      <div className="wrap faq-wrap">
        <div className="heading reveal">
          <p className="kicker">Hỏi đáp</p>
          <h2 id="faq-title">Những điều hay được hỏi</h2>
        </div>
        <div className="faq-list">
          {FAQ.map((f) => (
            <details key={f.id} id={f.id} className="faq-item reveal" open={f.id === "hoi-ma-qua"}>
              <summary>
                <span>{f.q}</span>
                <span className="faq-chev" aria-hidden />
              </summary>
              <p>{f.a}</p>
            </details>
          ))}
        </div>
      </div>
    </section>
  );
}
