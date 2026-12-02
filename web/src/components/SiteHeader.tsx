"use client";

import { useEffect, useState } from "react";
import { GAME, NAV } from "@/lib/game";
import { GameIcon } from "./GameIcon";
import { SocialLinks } from "./InfoIcons";

/** Thanh trên cùng: trong suốt trên hero, đặc lại khi cuộn; menu gập trên điện thoại. */
export function SiteHeader() {
  const [solid, setSolid] = useState(false);
  const [open, setOpen] = useState(false);
  useEffect(() => {
    const on = () => setSolid(window.scrollY > 24);
    on();
    window.addEventListener("scroll", on, { passive: true });
    return () => window.removeEventListener("scroll", on);
  }, []);
  return (
    <header className={`site-header${solid || open ? " is-solid" : ""}`}>
      <div className="wrap header-row">
        <a href="#top" className="brand" aria-label={`${GAME.name}, về đầu trang`}>
          <GameIcon size={44} className="brand-icon" />
          <span className="brand-name">{GAME.name}</span>
        </a>
        <nav aria-label="Mục lục" className={`nav${open ? " is-open" : ""}`}>
          {NAV.map((n) => (
            <a key={n.href} href={n.href} onClick={() => setOpen(false)}>
              {n.label}
            </a>
          ))}
          <a href="#tai-game" className="btn-gold nav-cta" onClick={() => setOpen(false)}>
            Tải game
          </a>
        </nav>
        <SocialLinks className="header-social" />
        <button
          type="button"
          className="menu-btn"
          aria-expanded={open}
          aria-label={open ? "Đóng mục lục" : "Mở mục lục"}
          onClick={() => setOpen((v) => !v)}
        >
          <span aria-hidden className={`burger${open ? " is-x" : ""}`} />
        </button>
      </div>
    </header>
  );
}
