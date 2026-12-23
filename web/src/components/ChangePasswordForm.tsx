"use client";

import { useRouter } from "next/navigation";
import { useId, useRef, useState } from "react";
import { checkConfirm, checkPassword, PASSWORD_MAX, PASSWORD_MIN } from "@/lib/account";
import { callApi, LOGIN_PATH, markLoggedIn, PASSWORD_URL } from "@/lib/session";

type Key = "current" | "password" | "confirm";
const KEYS: Key[] = ["current", "password", "confirm"];

const META: Record<Key, { label: string; autoComplete: string }> = {
  current: { label: "Mật khẩu hiện tại", autoComplete: "current-password" },
  password: { label: "Mật khẩu mới", autoComplete: "new-password" },
  confirm: { label: "Nhập lại mật khẩu mới", autoComplete: "new-password" },
};

const EMPTY: Record<Key, string> = { current: "", password: "", confirm: "" };

/** Lỗi đầu tiên theo thứ tự ô, cùng câu và cùng thứ tự với server (docs/rules/public-api.md#đổi-mật-khẩu). */
function firstError(f: Record<Key, string>): [Key, string] | null {
  if (!f.current) return ["current", "Vui lòng nhập mật khẩu hiện tại!"];
  const pw = checkPassword(f.password);
  if (pw) return ["password", pw];
  const c = checkConfirm(f.password, f.confirm);
  if (c) return ["confirm", c];
  if (f.password === f.current) return ["password", "Mật khẩu mới phải khác mật khẩu hiện tại!"];
  return null;
}

function isKey(k: string | undefined): k is Key {
  return k === "current" || k === "password" || k === "confirm";
}

/**
 * Khung Đổi mật khẩu trong trang Tài khoản (`POST /api/v1/account/password`). Xong thì server cấp cookie mới cho trình duyệt
 * này; các trình duyệt khác và nhân vật đang trong game phải đăng nhập lại bằng mật khẩu mới.
 */
export function ChangePasswordForm({ username }: { username: string }) {
  const id = useId();
  const router = useRouter();
  const [form, setForm] = useState(EMPTY);
  const [errors, setErrors] = useState<Partial<Record<Key, string>>>({});
  const [alert, setAlert] = useState("");
  const [done, setDone] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [sending, setSending] = useState(false);
  const inputs = useRef<Partial<Record<Key, HTMLInputElement | null>>>({});

  function change(k: Key, v: string) {
    setForm((f) => ({ ...f, [k]: v }));
    if (errors[k]) setErrors((e) => ({ ...e, [k]: undefined }));
    setDone("");
  }

  function fail(k: Key, msg: string) {
    setErrors({ [k]: msg });
    inputs.current[k]?.focus();
  }

  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    setAlert("");
    setDone("");
    const bad = firstError(form);
    if (bad) {
      fail(bad[0], bad[1]);
      return;
    }
    setErrors({});
    setSending(true);
    const r = await callApi<{ username: string; kicked: boolean }>(PASSWORD_URL, {
      method: "POST",
      body: JSON.stringify(form),
    });
    setSending(false);
    if (r.data) {
      setForm(EMPTY);
      setShowPw(false);
      setDone(
        r.data.kicked
          ? "Đã đổi mật khẩu. Nhân vật đang trong game đã được đưa ra, hãy đăng nhập lại trong game bằng mật khẩu mới."
          : "Đã đổi mật khẩu. Lần sau đăng nhập trong game và trên web hãy dùng mật khẩu mới.",
      );
      return;
    }
    if (r.status === 401) {
      markLoggedIn(false);
      router.replace(LOGIN_PATH);
      return;
    }
    if (isKey(r.field) && r.error) {
      if (r.field === "current") setForm((f) => ({ ...f, current: "" }));
      fail(r.field, r.error);
      return;
    }
    if (r.status === 403) markLoggedIn(false);
    setAlert(r.error ?? "");
  }

  return (
    <section className="acc-card acc-password" aria-labelledby={`${id}-h`}>
      <div className="acc-card-head">
        <h2 id={`${id}-h`}>Đổi mật khẩu</h2>
      </div>
      <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submit}>
        <p className="register-note">
          Mật khẩu mới dùng cho cả game và web. Đổi xong, các máy khác đang đăng nhập tài khoản này sẽ phải đăng nhập lại.
        </p>
        {/* Cho trình quản lý mật khẩu của trình duyệt biết mật khẩu này thuộc tài khoản nào. */}
        <input type="text" name="username" autoComplete="username" value={username} readOnly hidden />
        {KEYS.map((k) => {
          const err = errors[k];
          const errId = err ? `${id}-${k}-err` : undefined;
          const hintId = k === "password" && !err ? `${id}-${k}-hint` : undefined;
          return (
            <div key={k} className={`field${err ? " has-error" : ""}`}>
              <label htmlFor={`${id}-${k}`}>{META[k].label}</label>
              <input
                id={`${id}-${k}`}
                ref={(el) => {
                  inputs.current[k] = el;
                }}
                name={k}
                type={showPw ? "text" : "password"}
                autoComplete={META[k].autoComplete}
                maxLength={60}
                value={form[k]}
                onChange={(e) => change(k, e.target.value)}
                readOnly={sending}
                aria-required="true"
                aria-invalid={err ? true : undefined}
                aria-describedby={errId ?? hintId}
              />
              {err ? (
                <p id={errId} className="field-error">
                  <svg viewBox="0 0 20 20" aria-hidden>
                    <circle cx="10" cy="10" r="9" fill="currentColor" />
                    <path d="M10 5.5v5.5M10 14h.01" stroke="#1b1530" strokeWidth="2.2" strokeLinecap="round" />
                  </svg>
                  {err}
                </p>
              ) : (
                hintId && (
                  <p id={hintId} className="field-hint">
                    Từ {PASSWORD_MIN} đến {PASSWORD_MAX} ký tự.
                  </p>
                )
              )}
              {k === "confirm" && (
                <label className="show-pw">
                  <input type="checkbox" checked={showPw} onChange={(e) => setShowPw(e.target.checked)} />
                  Hiện mật khẩu
                </label>
              )}
            </div>
          );
        })}
        <div className="register-alert" role="alert" aria-live="assertive">
          {alert && <p>{alert}</p>}
        </div>
        <div role="status" aria-live="polite">
          {done && <p className="acc-pw-done">{done}</p>}
        </div>
        <button type="submit" className="btn-gold register-submit" disabled={sending} aria-busy={sending}>
          {sending && <span className="spinner" aria-hidden />}
          {sending ? "Đang đổi…" : "Đổi mật khẩu"}
        </button>
      </form>
    </section>
  );
}
