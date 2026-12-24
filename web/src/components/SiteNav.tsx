"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { GAME, NAV, REGISTER_PATH } from "@/lib/game";
import { ACCOUNT_PATH, loadMe, LOGIN_PATH, markLoggedIn, seemsLoggedIn } from "@/lib/session";
import { GameIcon } from "./GameIcon";
import { useSite } from "./SiteContext";

type DockIcon = "home" | "list" | "down" | "ask" | "user" | "talk" | "flag";

/** Biểu tượng nét của thanh dưới (điện thoại), tự vẽ. */
function Glyph({ kind }: { kind: DockIcon }) {
  const d: Record<DockIcon, string> = {
    home: "M4 11.5 12 4l8 7.5M6.5 10v9.5h11V10M10 19.5v-5h4v5",
    list: "M5 7h14M5 12h14M5 17h9",
    down: "M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 19.5h14",
    ask: "M9.2 9.2a2.9 2.9 0 1 1 4.6 2.4c-1 .7-1.8 1.2-1.8 2.6M12 17.6v.2M12 3.5a8.5 8.5 0 1 1 0 17 8.5 8.5 0 0 1 0-17Z",
    user: "M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM4.5 20c.8-3.6 3.8-5.5 7.5-5.5s6.7 1.9 7.5 5.5",
    talk: "M5 5.5h14a1.5 1.5 0 0 1 1.5 1.5v8a1.5 1.5 0 0 1-1.5 1.5h-6.5L8 20v-3.5H5A1.5 1.5 0 0 1 3.5 15V7A1.5 1.5 0 0 1 5 5.5ZM8 10h8M8 13h5",
    flag: "M6 20.5V4M6 5h11.5l-2.5 3.5 2.5 3.5H6",
  };
  return (
    <svg viewBox="0 0 24 24" width="24" height="24" aria-hidden fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d={d[kind]} />
    </svg>
  );
}

/** Liên kết tới một phần của trang chủ: ở trang chủ thì cuộn trong trang, ở trang khác thì về trang chủ mà không tải lại cả trang. */
function Jump({
  home,
  hash,
  children,
  ...rest
}: { home: boolean; hash: string; children: React.ReactNode } & Omit<React.ComponentProps<"a">, "href">) {
  return home ? (
    <a href={hash} {...rest}>
      {children}
    </a>
  ) : (
    <Link href={`/${hash}`} {...rest}>
      {children}
    </Link>
  );
}

/**
 * Điều hướng của mọi trang. Màn rộng: một cột dọc cố định ở mép trái (tên game, mục lục, tài khoản, Tải game). Màn hẹp: một
 * thanh cố định ở đáy màn hình với nút Tải game nổi ở giữa; "Mục lục" mở bảng các phần. `home` = đang ở trang chủ: các mục
 * cuộn trong trang; ở trang khác thì dẫn về trang chủ. Quản trị tắt Đăng nhập, Đăng ký hay mục tải game (lib/site.ts) thì
 * các nút đó không hiện; thanh đáy luôn đủ năm ô (ô trống thay bằng Cộng đồng, Sứ quân).
 */
export function SiteNav({ home = false }: { home?: boolean }) {
  const site = useSite();
  const [open, setOpen] = useState(false);
  // Tên đăng nhập khi đã đăng nhập trên web. Trang tĩnh luôn vẽ trạng thái chưa đăng nhập; chỉ hỏi `/me` khi trình duyệt
  // từng đăng nhập (cờ trong localStorage), nên khách lạ không gọi API.
  const [user, setUser] = useState<string | null>(null);
  useEffect(() => {
    if (!seemsLoggedIn()) return;
    let live = true;
    loadMe().then((r) => {
      if (!live) return;
      if (r.data) setUser(r.data.username);
      else if (r.status === 401 || r.status === 403) markLoggedIn(false);
    });
    return () => {
      live = false;
    };
  }, []);
  const menuButton = useRef<HTMLButtonElement>(null);
  const menu = useRef<HTMLDivElement>(null);
  // Bảng Mục lục đang mở: đưa con trỏ bàn phím vào mục đầu; Esc đóng và trả con trỏ về nút; chạm ra ngoài thì đóng.
  useEffect(() => {
    if (!open) return;
    menu.current?.querySelector<HTMLElement>("a")?.focus();
    const onKey = (e: KeyboardEvent) => {
      if (e.key !== "Escape") return;
      setOpen(false);
      menuButton.current?.focus();
    };
    const onDown = (e: PointerEvent) => {
      const t = e.target as Node;
      if (!menu.current?.contains(t) && !menuButton.current?.contains(t)) setOpen(false);
    };
    window.addEventListener("keydown", onKey);
    window.addEventListener("pointerdown", onDown);
    return () => {
      window.removeEventListener("keydown", onKey);
      window.removeEventListener("pointerdown", onDown);
    };
  }, [open]);

  const close = () => setOpen(false);
  const sections = NAV.map((n) => (
    <Jump key={n.href} home={home} hash={n.href} onClick={close}>
      {n.label}
    </Jump>
  ));
  const account = user ? (
    <Link href={ACCOUNT_PATH} className="btn-ghost" title={user} onClick={close}>
      Tài khoản
    </Link>
  ) : (
    <>
      {site.login && (
        <Link href={LOGIN_PATH} className="btn-ghost" onClick={close}>
          Đăng nhập
        </Link>
      )}
      {site.register && (
        <Link href={REGISTER_PATH} className="btn-ghost" onClick={close}>
          Đăng ký
        </Link>
      )}
    </>
  );
  // Phần cuối trang chủ (#tai-game): có nút tải thì là "Tải game", quản trị tắt mục tải thì chỉ còn cộng đồng.
  const getLabel = site.downloads ? "Tải game" : "Cộng đồng";
  // Ô cuối của thanh đáy: tài khoản khi đã đăng nhập, không thì Đăng nhập, Đăng ký; cả hai đều đóng thì dẫn tới phần Sứ quân.
  const lastSlot = user ? (
    <Link href={ACCOUNT_PATH} onClick={close}>
      <Glyph kind="user" />
      Tài khoản
    </Link>
  ) : site.login ? (
    <Link href={LOGIN_PATH} onClick={close}>
      <Glyph kind="user" />
      Đăng nhập
    </Link>
  ) : site.register ? (
    <Link href={REGISTER_PATH} onClick={close}>
      <Glyph kind="user" />
      Đăng ký
    </Link>
  ) : (
    <Jump home={home} hash="#su-quan" onClick={close}>
      <Glyph kind="flag" />
      Sứ quân
    </Jump>
  );

  return (
    <>
      <header className="rail">
        <Jump home={home} hash="#top" className="rail-brand" aria-label={`${GAME.name}, về đầu trang chủ`}>
          <GameIcon size={64} />
          <span className="rail-name" aria-hidden>
            {GAME.nameLines.map((l) => (
              <span key={l}>{l}</span>
            ))}
          </span>
        </Jump>
        <nav aria-label="Mục lục" className="rail-nav">
          {sections}
        </nav>
        <div className="rail-foot">
          {account}
          <Jump home={home} hash="#tai-game" className="btn-gold">
            {getLabel}
          </Jump>
        </div>
      </header>

      <nav className="dock" aria-label="Thanh điều hướng">
        <Jump home={home} hash="#top" onClick={close}>
          <Glyph kind="home" />
          Trang chủ
        </Jump>
        <button type="button" ref={menuButton} aria-expanded={open} aria-controls="dock-menu" onClick={() => setOpen((v) => !v)}>
          <Glyph kind="list" />
          Mục lục
        </button>
        <Jump home={home} hash="#tai-game" className="dock-main" onClick={close}>
          <span>
            <Glyph kind={site.downloads ? "down" : "talk"} />
          </span>
          {getLabel}
        </Jump>
        <Jump home={home} hash="#hoi-dap" onClick={close}>
          <Glyph kind="ask" />
          Hỏi đáp
        </Jump>
        {lastSlot}
      </nav>
      <div id="dock-menu" ref={menu} className="dock-menu" hidden={!open}>
        <p className="dock-menu-name">{GAME.name}</p>
        <nav aria-label="Các phần của trang">{sections}</nav>
        <div className="dock-menu-foot">{account}</div>
      </div>
    </>
  );
}
