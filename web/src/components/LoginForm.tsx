"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useId, useRef, useState } from "react";
import { ACCOUNT_PATH, callApi, FORGOT_PATH, LOGIN_URL, markLoggedIn, safeNext } from "@/lib/session";
import { REGISTER_PATH } from "@/lib/game";

/** Câu của game khi thiếu tên hay mật khẩu (`accounts::EMPTY_LOGIN`). */
const EMPTY_LOGIN = "Chưa nhập tài khoản và mật khẩu!";

/** Form đăng nhập: cùng tên, mật khẩu như trong game; xong thì sang trang Tài khoản. */
export function LoginForm() {
  const id = useId();
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const userRef = useRef<HTMLInputElement>(null);
  const pwRef = useRef<HTMLInputElement>(null);

  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    if (!username.trim() || !password) {
      setError(EMPTY_LOGIN);
      (username.trim() ? pwRef : userRef).current?.focus();
      return;
    }
    setError("");
    setSending(true);
    const r = await callApi<{ username: string }>(LOGIN_URL, {
      method: "POST",
      body: JSON.stringify({ username, password }),
    });
    if (r.data) {
      markLoggedIn(true);
      // `?next=` (ví dụ từ /donate): chỉ về đường cùng trang; đọc lúc gửi để trang vẫn tĩnh (không cần useSearchParams).
      router.push(safeNext(new URLSearchParams(window.location.search).get("next")) ?? ACCOUNT_PATH);
      return;
    }
    setSending(false);
    setError(r.error ?? "");
    if (r.status === 401) {
      setPassword("");
      pwRef.current?.focus();
    }
  }

  const errId = `${id}-err`;
  return (
    <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submit}>
      <p className="register-note">Dùng tên đăng nhập và mật khẩu như trong game.</p>
      <div className="field">
        <label htmlFor={`${id}-u`}>Tên đăng nhập</label>
        <input
          id={`${id}-u`}
          ref={userRef}
          name="username"
          type="text"
          autoComplete="username"
          autoCapitalize="none"
          spellCheck={false}
          maxLength={60}
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          readOnly={sending}
          aria-required="true"
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errId : undefined}
        />
      </div>
      <div className="field">
        <label htmlFor={`${id}-p`}>Mật khẩu</label>
        <input
          id={`${id}-p`}
          ref={pwRef}
          name="password"
          type={showPw ? "text" : "password"}
          autoComplete="current-password"
          maxLength={60}
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          readOnly={sending}
          aria-required="true"
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errId : undefined}
        />
        <label className="show-pw">
          <input type="checkbox" checked={showPw} onChange={(e) => setShowPw(e.target.checked)} />
          Hiện mật khẩu
        </label>
      </div>
      <p className="auth-forgot">
        <Link href={FORGOT_PATH}>Quên mật khẩu?</Link>
      </p>
      <div className="register-alert" role="alert" aria-live="assertive">
        {error && <p id={errId}>{error}</p>}
      </div>
      <button type="submit" className="btn-gold btn-lg register-submit" disabled={sending} aria-busy={sending}>
        {sending && <span className="spinner" aria-hidden />}
        {sending ? "Đang đăng nhập…" : "Đăng nhập"}
      </button>
      <p className="auth-switch">
        Chưa có tài khoản? <Link href={REGISTER_PATH}>Đăng ký</Link>
      </p>
    </form>
  );
}
