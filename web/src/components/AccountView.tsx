"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { callApi, LOGIN_PATH, LOGOUT_URL, markLoggedIn, ME_URL, type Character, type Me } from "@/lib/session";
import { ChangePasswordForm } from "./ChangePasswordForm";
import { GmailCard } from "./GmailCard";
import { DonateButton } from "./DonateButton";
import { ReferralCard } from "./ReferralCard";
import { StoreButtons } from "./InfoIcons";
import { useDonateOpen } from "./useDonateOpen";

type State = { kind: "loading" } | { kind: "ok"; me: Me } | { kind: "error"; message: string; locked?: boolean };

const nf = new Intl.NumberFormat("vi-VN");

/** `yyyy-MM-dd` thành `dd/MM/yyyy`. */
function vnDate(s: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(s);
  return m ? `${m[3]}/${m[2]}/${m[1]}` : s;
}

function Row({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="acc-row">
      <dt>{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}

function CharacterCard({ c }: { c: Character }) {
  return (
    <section className="acc-card" aria-labelledby="acc-char">
      <div className="acc-card-head">
        <h2 id="acc-char">Nhân vật</h2>
        <span className={`acc-online${c.online ? " is-on" : ""}`}>
          <span aria-hidden className="acc-dot" />
          {c.online ? "Đang trong game" : "Không trong game"}
        </span>
      </div>
      <p className="acc-char-name">{c.name}</p>
      <p className="acc-char-sub">
        Cấp {c.level}
        {c.element && <> · Hệ {c.element}</>} · {c.gender}
      </p>
      <dl className="acc-list">
        {c.map && <Row label="Đang ở">{c.map}</Row>}
        <Row label="Xu">{nf.format(c.xu)}</Row>
        <Row label="Xu khóa">{nf.format(c.xuKhoa)}</Row>
        <Row label="Kim">{nf.format(c.kim)}</Row>
      </dl>
    </section>
  );
}

/**
 * Dải Donate ở đầu trang Tài khoản (chủ game chọn 08/12): lời mời ngắn và nút Donate. Không có lịch sử donate. Donate đang
 * tắt hay không đọc được cấu hình thì không hiện (như nút đầu trang và nút nổi, useDonateOpen).
 */
function DonateStrip() {
  const open = useDonateOpen();
  if (!open) return null;
  return (
    <section className="acc-donate-top" aria-label="Donate">
      <p>Quý game thì donate một chút giúp nhóm duy trì máy chủ và làm thêm nội dung mới nhé!</p>
      <DonateButton />
    </section>
  );
}

/** Trang Tài khoản: đọc `/me`; chưa đăng nhập (401) thì sang trang Đăng nhập. */
export function AccountView() {
  const router = useRouter();
  const [state, setState] = useState<State>({ kind: "loading" });
  const [leaving, setLeaving] = useState(false);

  useEffect(() => {
    let live = true;
    callApi<Me>(ME_URL).then((r) => {
      if (!live) return;
      if (r.data) {
        markLoggedIn(true);
        setState({ kind: "ok", me: r.data });
      } else if (r.status === 401) {
        markLoggedIn(false);
        router.replace(LOGIN_PATH);
      } else {
        if (r.status === 403) markLoggedIn(false);
        setState({ kind: "error", message: r.error ?? "", locked: r.status === 403 });
      }
    });
    return () => {
      live = false;
    };
  }, [router]);

  async function logout() {
    setLeaving(true);
    await callApi(LOGOUT_URL, { method: "POST" });
    markLoggedIn(false);
    router.replace(LOGIN_PATH);
  }

  if (state.kind === "loading") {
    return (
      <div className="acc-loading" role="status">
        <span className="spinner spinner-gold" aria-hidden />
        Đang tải tài khoản…
      </div>
    );
  }
  if (state.kind === "error") {
    return (
      <div className="register-card acc-error">
        <div className="register-alert" role="alert">
          <p>{state.message}</p>
        </div>
        <Link href={state.locked ? "/" : LOGIN_PATH} className="btn-gold register-submit">
          {state.locked ? "Về trang chủ" : "Đăng nhập lại"}
        </Link>
      </div>
    );
  }
  const { me } = state;
  return (
    <div className="acc-grid">
      <DonateStrip />
      <section className="acc-card" aria-labelledby="acc-info">
        <div className="acc-card-head">
          <h2 id="acc-info">Thông tin tài khoản</h2>
        </div>
        <p className="acc-char-name">{me.username}</p>
        <dl className="acc-list">
          <Row label="Họ và tên">{me.fullName}</Row>
          <Row label="Ngày sinh">{vnDate(me.birthday)}</Row>
        </dl>
        <button type="button" className="btn-ghost acc-logout" onClick={logout} disabled={leaving}>
          {leaving ? "Đang đăng xuất…" : "Đăng xuất"}
        </button>
      </section>
      {me.character ? (
        <CharacterCard c={me.character} />
      ) : (
        <section className="acc-card" aria-labelledby="acc-char">
          <div className="acc-card-head">
            <h2 id="acc-char">Nhân vật</h2>
          </div>
          <p className="acc-empty">Bạn chưa tạo nhân vật. Tải game, đăng nhập bằng tài khoản này để chọn hệ và tạo nhân vật.</p>
          <StoreButtons className="register-stores" />
        </section>
      )}
      {me.character && <ReferralCard />}
      <GmailCard
        me={me}
        onChange={(next) => setState((s) => (s.kind === "ok" ? { kind: "ok", me: { ...s.me, ...next } } : s))}
      />
      <ChangePasswordForm username={me.username} />
    </div>
  );
}
