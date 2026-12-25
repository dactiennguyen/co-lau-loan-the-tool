"use client";

import { useEffect, useState } from "react";
import { useSite } from "./SiteContext";

const DAY = 86_400_000;
const HOUR = 3_600_000;
const MINUTE = 60_000;

const two = (n: number) => String(n).padStart(2, "0");

/** Giờ mở theo giờ Việt Nam (máy người xem ở múi khác vẫn thấy đúng giờ ở Việt Nam): "12:00 · 27/12/2026". */
function opensAt(at: number): string {
  const d = new Date(at + 7 * HOUR);
  return `${two(d.getUTCHours())}:${two(d.getUTCMinutes())} · ${two(d.getUTCDate())}/${two(d.getUTCMonth() + 1)}/${d.getUTCFullYear()}`;
}

/** Bốn ô ngày, giờ, phút, giây còn lại; `null` (lúc dựng ở server, chưa biết giờ máy người xem) thì ghi "--". */
function parts(left: number | null): string[] {
  if (left === null) return ["--", "--", "--", "--"];
  const s = Math.max(0, left);
  return [Math.floor(s / DAY), Math.floor((s % DAY) / HOUR), Math.floor((s % HOUR) / MINUTE), Math.floor((s % MINUTE) / 1000)].map(two);
}

const UNITS = ["Ngày", "Giờ", "Phút", "Giây"];

/**
 * Đếm ngược tới các mốc mở game (Open Test, Open Alpha…) ở đầu trang chủ, mốc đặt ở trang quản trị › Hệ thống › Trang web.
 * Mốc tới giờ thì ẩn; hết mốc thì không còn khối này. Mốc gần nhất to, mốc sau nhỏ hơn.
 */
export function Countdown() {
  const { countdowns } = useSite();
  const [now, setNow] = useState<number | null>(null);

  const any = countdowns.length > 0;
  useEffect(() => {
    if (!any) return;
    // Giờ lấy ở máy người xem sau khi trang hiện, để chữ dựng ở server và ở trình duyệt khớp nhau.
    const tick = () => setNow(Date.now());
    tick();
    const t = window.setInterval(tick, 1000);
    return () => window.clearInterval(t);
  }, [any]);

  const left = countdowns.filter((c) => now === null || c.at > now);
  if (left.length === 0) return null;
  return (
    <div className="countdowns rise" style={{ "--i": 2.5 } as React.CSSProperties}>
      {left.map((c, i) => (
        <section key={`${c.title}-${c.at}`} className={i === 0 ? "countdown" : "countdown is-next"} aria-label={`Đếm ngược ${c.title}`}>
          <div className="countdown-head">
            <p className="countdown-title">{c.title}</p>
            <p className="countdown-at">{opensAt(c.at)}</p>
          </div>
          <div className="countdown-cells" role="timer" aria-live="off">
            {parts(now === null ? null : c.at - now).map((v, k) => (
              <div key={UNITS[k]} className="countdown-cell">
                <span className="countdown-num">{v}</span>
                <span className="countdown-unit">{UNITS[k]}</span>
              </div>
            ))}
          </div>
        </section>
      ))}
    </div>
  );
}
