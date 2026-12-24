"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useId, useRef, useState } from "react";
import { checkCaptcha, LOGIN_CAPTCHA_URL, toLoginCaptcha, type Captcha, type CaptchaInfo } from "@/lib/account";
import { ACCOUNT_PATH, callApi, FORGOT_PATH, LOGIN_URL, markLoggedIn, safeNext } from "@/lib/session";
import { REGISTER_PATH } from "@/lib/game";
import { CaptchaField } from "./CaptchaField";
import { useSite } from "./SiteContext";

/** Câu của game khi thiếu tên hay mật khẩu (`accounts::EMPTY_LOGIN`). */
const EMPTY_LOGIN = "Chưa nhập tài khoản và mật khẩu!";

/**
 * Ô mã cần hiện cho lần đăng nhập sắp tới của `username` (chủ game bật ở admin › Chống lập nick; mặc định tắt, hay chỉ hỏi
 * tài khoản vừa bị sai mật khẩu nhiều lần từ IP này). Server cũ, lỗi mạng: coi như không bắt nhập.
 */
async function fetchLoginCaptcha(username: string): Promise<Captcha | null> {
  const name = username.trim();
  const url = name ? `${LOGIN_CAPTCHA_URL}&username=${encodeURIComponent(name)}` : LOGIN_CAPTCHA_URL;
  const r = await callApi<CaptchaInfo>(url);
  return r.data ? toLoginCaptcha(r.data) : null;
}

/** Form đăng nhập: cùng tên, mật khẩu như trong game; xong thì sang trang Tài khoản. */
export function LoginForm() {
  const id = useId();
  const { register } = useSite();
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const userRef = useRef<HTMLInputElement>(null);
  const pwRef = useRef<HTMLInputElement>(null);
  // Mã xác nhận: `null` là không bắt nhập.
  const [captcha, setCaptcha] = useState<Captcha | null>(null);
  const [answer, setAnswer] = useState("");
  const [captchaErr, setCaptchaErr] = useState("");
  const [captchaLoading, setCaptchaLoading] = useState(false);
  const captchaInput = useRef<HTMLInputElement>(null);
  const captchaSeq = useRef(0);

  /** Xin ảnh mới (mỗi mã dùng một lần); lời xin cũ về muộn thì bỏ. */
  async function loadCaptcha(): Promise<Captcha | null> {
    const seq = ++captchaSeq.current;
    setCaptchaLoading(true);
    const c = await fetchLoginCaptcha(username);
    if (seq !== captchaSeq.current) return null;
    setCaptcha(c);
    setAnswer("");
    setCaptchaLoading(false);
    return c;
  }

  // Chỉ hỏi server khi người dùng bấm vào form (như form đăng ký): mở trang rồi bỏ đi không tốn ảnh.
  const captchaAsked = useRef(false);
  const askCaptchaOnce = () => {
    if (captchaAsked.current) return;
    captchaAsked.current = true;
    void loadCaptcha();
  };

  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    if (!username.trim() || !password) {
      setError(EMPTY_LOGIN);
      (username.trim() ? pwRef : userRef).current?.focus();
      return;
    }
    const capErr = captcha ? checkCaptcha(answer) : null;
    setCaptchaErr(capErr ?? "");
    if (capErr) {
      setError("");
      captchaInput.current?.focus();
      return;
    }
    setError("");
    setSending(true);
    // Hai ô mã chỉ gửi khi đang hiện ô mã: server cũ không nhận ô lạ.
    const body = captcha ? { username, password, captchaId: captcha.id, captcha: answer } : { username, password };
    const r = await callApi<{ username: string }>(LOGIN_URL, { method: "POST", body: JSON.stringify(body) });
    if (r.data) {
      markLoggedIn(true);
      // `?next=`: chỉ về đường cùng trang; đọc lúc gửi để trang vẫn tĩnh (không cần useSearchParams).
      router.push(safeNext(new URLSearchParams(window.location.search).get("next")) ?? ACCOUNT_PATH);
      return;
    }
    // Mã vừa gửi đã bỏ, và lần sai mật khẩu này có thể làm server bắt đầu hỏi mã: xin lại ảnh.
    const isCaptchaErr = r.field === "captcha" && !!r.error;
    const next = captcha || isCaptchaErr || r.status === 401 ? await loadCaptcha() : null;
    setSending(false);
    if (isCaptchaErr && next) {
      setError("");
      setCaptchaErr(r.error ?? "");
      captchaInput.current?.focus();
      return;
    }
    setError(r.error ?? "");
    if (r.status === 401) {
      setPassword("");
      pwRef.current?.focus();
    }
  }

  const errId = `${id}-err`;
  return (
    <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submit} onFocus={askCaptchaOnce}>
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
      {captcha && (
        <CaptchaField
          id={id}
          captcha={captcha}
          answer={answer}
          onAnswer={(v) => {
            setAnswer(v);
            if (captchaErr && v) setCaptchaErr("");
          }}
          error={captchaErr}
          loading={captchaLoading}
          sending={sending}
          onRefresh={() => {
            setCaptchaErr("");
            void loadCaptcha().then(() => captchaInput.current?.focus());
          }}
          inputRef={captchaInput}
        />
      )}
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
      {register && (
        <p className="auth-switch">
          Chưa có tài khoản? <Link href={REGISTER_PATH}>Đăng ký</Link>
        </p>
      )}
    </form>
  );
}
