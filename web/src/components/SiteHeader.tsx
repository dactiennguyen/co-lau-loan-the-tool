"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { GAME, NAV, REGISTER_PATH } from "@/lib/game";
import { DonateButton } from "./DonateButton";
import { ACCOUNT_PATH, callApi, LOGIN_PATH, markLoggedIn, ME_URL, seemsLoggedIn, type Me } from "@/lib/session";
import { GameIcon } from "./GameIcon";
import { useDonateOpen } from "./useDonateOpen";

/** Thanh trên cùng: trong suốt trên hero, đặc lại khi cuộn; menu gập trên điện thoại. Zalo, Facebook ở nút nổi góc phải (FloatingSocial). */
export function SiteHeader() {
  const [solid, setSolid] = useState(false);
  const [open, setOpen] = useState(false);
  // Tên đăng nhập khi đã đăng nhập trên web. Trang tĩnh luôn vẽ trạng thái chưa đăng nhập; chỉ hỏi `/me` khi trình duyệt
  // từng đăng nhập (cờ trong localStorage), nên khách lạ không gọi API.
  const [user, setUser] = useState<string | null>(null);
  // Nút Donate chỉ hiện khi đã đăng nhập và donate đang mở.
  const donate = useDonateOpen();
  useEffect(() => {
    if (!seemsLoggedIn()) return;
    let live = true;
    callApi<Me>(ME_URL).then((r) => {
      if (!live) return;
      if (r.data) setUser(r.data.username);
      else if (r.status === 401 || r.status === 403) markLoggedIn(false);
    });
    return () => {
      live = false;
    };
  }, []);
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
          {user ? (
            <>
              {donate && <DonateButton size="sm" className="nav-donate" onClick={() => setOpen(false)} />}
              <Link href={ACCOUNT_PATH} className="btn-ghost nav-cta nav-register" title={user} onClick={() => setOpen(false)}>
                Tài khoản
              </Link>
            </>
          ) : (
            <>
              <Link href={LOGIN_PATH} className="nav-login" onClick={() => setOpen(false)}>
                Đăng nhập
              </Link>
              <Link href={REGISTER_PATH} className="btn-ghost nav-cta nav-register" onClick={() => setOpen(false)}>
                Đăng ký
              </Link>
            </>
          )}
          <a href="#tai-game" className="btn-gold nav-cta" onClick={() => setOpen(false)}>
            Tải game
          </a>
        </nav>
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
