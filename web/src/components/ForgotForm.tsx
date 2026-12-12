"use client";

import Link from "next/link";
import { useEffect, useId, useRef, useState } from "react";
import { checkConfirm, checkPassword, checkResetCode, RESET_CODE_LEN, RESET_CODE_MINUTES } from "@/lib/account";
import { SOCIALS } from "@/lib/game";
import {
  FORGOT_OFF,
  getForgotStatus,
  LOGIN_PATH,
  requestResetCode,
  resetPassword,
  SERVER_DOWN,
  type ApiResult,
  type ForgotSent,
} from "@/lib/session";

type Phase =
  | { kind: "loading" }
  /** Server tắt quên mật khẩu, hay không hỏi được (`failed` là câu báo lỗi khi hỏi hỏng). */
  | { kind: "off"; failed?: string }
  | { kind: "ask" }
  | { kind: "reset"; sent: ForgotSent }
  | { kind: "done"; username: string };

type ResetKey = "code" | "password" | "confirm";
type Errors = Partial<Record<ResetKey | "username", string>>;

const RESET_KEYS: ResetKey[] = ["code", "password", "confirm"];

function isResetKey(k: unknown): k is ResetKey {
  return typeof k === "string" && (RESET_KEYS as string[]).includes(k);
}

/** Giây còn lại tới lúc được xin mã lại; đếm theo mốc giờ nên không trôi khi thẻ ở nền. */
function useCountdown() {
  const [until, setUntil] = useState(0);
  const [left, setLeft] = useState(0);
  useEffect(() => {
    if (!until) return;
    const tick = () => {
      const l = Math.max(0, Math.ceil((until - Date.now()) / 1000));
      setLeft(l);
      if (l === 0) clearInterval(t);
    };
    const t = setInterval(tick, 250);
    return () => clearInterval(t);
  }, [until]);
  const start = (sec: number) => {
    const s = Math.max(0, Math.ceil(sec));
    setLeft(s);
    setUntil(s > 0 ? Date.now() + s * 1000 : 0);
  };
  return [left, start] as const;
}

function FieldError({ id, text }: { id: string; text: string }) {
  return (
    <p id={id} className="field-error">
      <svg viewBox="0 0 20 20" aria-hidden>
        <circle cx="10" cy="10" r="9" fill="currentColor" />
        <path d="M10 5.5v5.5M10 14h.01" stroke="#1b1530" strokeWidth="2.2" strokeLinecap="round" />
      </svg>
      {text}
    </p>
  );
}

/**
 * Quên mật khẩu (game-server/docs/rules/public-api.md): bước 1 nhập tên đăng nhập, server gửi mã 6 số tới Gmail của
 * tài khoản; bước 2 nhập mã + mật khẩu mới (cùng luật với form đăng ký). Server tắt chức năng thì chỉ hiện lời báo.
 */
export function ForgotForm() {
  const id = useId();
  const [phase, setPhase] = useState<Phase>({ kind: "loading" });
  const [username, setUsername] = useState("");
  const [code, setCode] = useState("");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [sending, setSending] = useState(false);
  const [errors, setErrors] = useState<Errors>({});
  const [formError, setFormError] = useState("");
  /** Lời báo đã gửi (lại) mã. */
  const [info, setInfo] = useState("");
  const [wait, startWait] = useCountdown();
  const [retry, setRetry] = useState(0);
  const userRef = useRef<HTMLInputElement>(null);
  const inputs = useRef<Partial<Record<ResetKey, HTMLInputElement | null>>>({});
  const doneRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    let live = true;
    getForgotStatus().then((r) => {
      if (!live) return;
      if (r.data?.enabled) setPhase({ kind: "ask" });
      else if (r.data || r.status === 503) setPhase({ kind: "off" });
      else setPhase({ kind: "off", failed: r.error ?? SERVER_DOWN });
    });
    return () => {
      live = false;
    };
  }, [retry]);

  const phaseKind = phase.kind;
  useEffect(() => {
    if (phaseKind === "reset") inputs.current.code?.focus();
    else if (phaseKind === "done") doneRef.current?.focus();
  }, [phaseKind]);

  /** Lỗi chung khi xin mã hay đặt lại: 503 là đã tắt, 429 thì đếm ngược theo `Retry-After`. */
  function failCommon(r: ApiResult<unknown>): boolean {
    if (r.status === 503) {
      setPhase({ kind: "off" });
      return true;
    }
    if (r.status === 429 && r.retryAfter) startWait(r.retryAfter);
    return false;
  }

  async function sendCode(name: string, again: boolean) {
    setSending(true);
    setFormError("");
    setInfo("");
    const r = await requestResetCode(name);
    setSending(false);
    if (r.data) {
      const sent = r.data;
      startWait(sent.resendAfter);
      setInfo(`Đã gửi mã ${RESET_CODE_LEN} số tới ${sent.email}. Mã có hạn ${RESET_CODE_MINUTES} phút.`);
      if (again) {
        setCode("");
        setErrors({});
        inputs.current.code?.focus();
      }
      setPhase({ kind: "reset", sent });
      return;
    }
    if (failCommon(r)) return;
    if (!again && r.field === "username" && r.error) {
      setErrors({ username: r.error ?? SERVER_DOWN });
      userRef.current?.focus();
    } else {
      setFormError(r.error ?? SERVER_DOWN);
    }
  }

  async function submitAsk(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending || wait > 0) return;
    const name = username.trim();
    if (!name) {
      setErrors({ username: "Chưa nhập tên tài khoản!" });
      userRef.current?.focus();
      return;
    }
    setErrors({});
    await sendCode(name, false);
  }

  function checkReset(): Errors {
    const out: Errors = {};
    const c = checkResetCode(code);
    if (c) out.code = c;
    const p = checkPassword(password);
    if (p) out.password = p;
    const m = checkConfirm(password, confirm);
    if (m) out.confirm = m;
    return out;
  }

  function focusFirst(errs: Errors) {
    const first = RESET_KEYS.find((k) => errs[k]);
    if (first) inputs.current[first]?.focus();
  }

  async function submitReset(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending || phase.kind !== "reset") return;
    setFormError("");
    const errs = checkReset();
    setErrors(errs);
    if (Object.keys(errs).length > 0) {
      focusFirst(errs);
      return;
    }
    setSending(true);
    const r = await resetPassword({ username: phase.sent.username, code: code.trim(), password, confirm });
    setSending(false);
    if (r.data) {
      setPhase({ kind: "done", username: r.data.username || phase.sent.username });
      return;
    }
    if (failCommon(r)) return;
    if (isResetKey(r.field) && r.error) {
      const errs = { [r.field]: r.error };
      setErrors(errs);
      focusFirst(errs);
    } else {
      setFormError(r.error ?? SERVER_DOWN);
    }
  }

  /** Sửa một ô ở bước 2: ô đang báo lỗi thì kiểm lại ngay (đổi mật khẩu thì kiểm cả ô nhập lại). */
  function changeReset(k: ResetKey, v: string) {
    const next = { code, password, confirm, [k]: v };
    if (k === "code") setCode(v);
    else if (k === "password") setPassword(v);
    else setConfirm(v);
    setErrors((prev) => {
      const out = { ...prev };
      const recheck = (key: ResetKey, msg: string | null) => {
        if (!prev[key]) return;
        if (msg) out[key] = msg;
        else delete out[key];
      };
      if (k === "code") recheck("code", checkResetCode(next.code));
      if (k === "password") recheck("password", checkPassword(next.password));
      if (k === "password" || k === "confirm") recheck("confirm", checkConfirm(next.password, next.confirm));
      return out;
    });
  }

  function restart() {
    setPhase({ kind: "ask" });
    setCode("");
    setPassword("");
    setConfirm("");
    setErrors({});
    setFormError("");
    setInfo("");
    // Giới hạn gửi lại là theo tài khoản: tài khoản khác không phải chờ (cùng tài khoản thì server trả 429 + Retry-After).
    startWait(0);
    requestAnimationFrame(() => userRef.current?.focus());
  }

  const alert = (
    <div className="register-alert" role="alert" aria-live="assertive">
      {formError && <p>{formError}</p>}
    </div>
  );

  if (phase.kind === "loading") {
    return (
      <div className="acc-loading" role="status">
        <span className="spinner spinner-gold" aria-hidden />
        Đang tải…
      </div>
    );
  }

  if (phase.kind === "off") {
    const zalo = SOCIALS.find((s) => s.key === "zalo" && s.url);
    return (
      <div>
        <div className="auth-info is-warn" role="status">
          <p>{FORGOT_OFF}.</p>
        </div>
        {phase.failed && <p className="field-hint forgot-failed">{phase.failed}</p>}
        <div className="register-done-actions forgot-actions">
          {phase.failed && (
            <button
              type="button"
              className="btn-ghost"
              onClick={() => {
                setPhase({ kind: "loading" });
                setRetry((n) => n + 1);
              }}
            >
              Thử lại
            </button>
          )}
          {zalo && (
            <a href={zalo.url} className="btn-ghost" target="_blank" rel="noopener noreferrer">
              Liên hệ qua nhóm Zalo
            </a>
          )}
          <Link href={LOGIN_PATH} className="btn-gold">
            Về Đăng nhập
          </Link>
        </div>
      </div>
    );
  }

  if (phase.kind === "done") {
    return (
      <div className="register-done" role="status">
        <span className="register-done-mark" aria-hidden>
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round">
            <path d="m5 12.5 4.5 4.5L19 7.5" />
          </svg>
        </span>
        <h2 ref={doneRef} tabIndex={-1} className="title-gold">
          Đã đổi mật khẩu
        </h2>
        <p>
          Mật khẩu của <strong className="register-name">{phase.username}</strong> đã được đổi. Mật khẩu cũ không dùng được nữa, hãy
          đăng nhập lại bằng mật khẩu mới trên web và trong game.
        </p>
        <div className="register-done-actions forgot-actions">
          <Link href={LOGIN_PATH} className="btn-gold">
            Đăng nhập
          </Link>
        </div>
      </div>
    );
  }

  const resendLabel = wait > 0 ? `Gửi lại mã (${wait} giây)` : "Gửi lại mã";

  if (phase.kind === "ask") {
    const err = errors.username;
    const errId = `${id}-u-err`;
    return (
      <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submitAsk}>
        <p className="register-note">
          Nhập tên đăng nhập. Mã {RESET_CODE_LEN} số sẽ được gửi tới Gmail đã đăng ký của tài khoản.
        </p>
        <div className={`field${err ? " has-error" : ""}`}>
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
            onChange={(e) => {
              setUsername(e.target.value);
              if (errors.username) setErrors({});
            }}
            readOnly={sending}
            aria-required="true"
            aria-invalid={err ? true : undefined}
            aria-describedby={err ? errId : undefined}
          />
          {err && <FieldError id={errId} text={err} />}
        </div>
        {alert}
        <button
          type="submit"
          className="btn-gold btn-lg register-submit"
          disabled={sending || wait > 0}
          aria-busy={sending}
        >
          {sending && <span className="spinner" aria-hidden />}
          {sending ? "Đang gửi mã…" : wait > 0 ? `Gửi mã (${wait} giây)` : "Gửi mã"}
        </button>
        <p className="auth-switch">
          Nhớ ra mật khẩu? <Link href={LOGIN_PATH}>Đăng nhập</Link>
        </p>
      </form>
    );
  }

  const { sent } = phase;
  const field = (k: ResetKey, label: string, extra: React.InputHTMLAttributes<HTMLInputElement>, hint?: string) => {
    const err = errors[k];
    const errId = `${id}-${k}-err`;
    const hintId = hint ? `${id}-${k}-hint` : undefined;
    const value = k === "code" ? code : k === "password" ? password : confirm;
    return (
      <div className={`field${err ? " has-error" : ""}`}>
        <label htmlFor={`${id}-${k}`}>{label}</label>
        <input
          id={`${id}-${k}`}
          ref={(el) => {
            inputs.current[k] = el;
          }}
          name={k}
          value={value}
          onChange={(e) => changeReset(k, k === "code" ? e.target.value.replace(/\D/g, "").slice(0, RESET_CODE_LEN) : e.target.value)}
          readOnly={sending}
          aria-required="true"
          aria-invalid={err ? true : undefined}
          aria-describedby={(err ? errId : hintId) || undefined}
          {...extra}
        />
        {err ? <FieldError id={errId} text={err} /> : hint && <p id={hintId} className="field-hint">{hint}</p>}
        {k === "confirm" && (
          <label className="show-pw">
            <input type="checkbox" checked={showPw} onChange={(e) => setShowPw(e.target.checked)} />
            Hiện mật khẩu
          </label>
        )}
      </div>
    );
  };

  return (
    <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submitReset}>
      <div className="auth-info" role="status">
        {info && <p>{info}</p>}
      </div>
      <p className="register-note">
        Tài khoản <strong className="register-name">{sent.username}</strong>.{" "}
        <button type="button" className="link-btn" onClick={restart} disabled={sending}>
          Đổi tài khoản
        </button>
      </p>
      {/* Cho trình quản lý mật khẩu biết mật khẩu mới thuộc tài khoản nào. */}
      <input type="text" name="username" autoComplete="username" value={sent.username} readOnly hidden />
      {field(
        "code",
        `Mã ${RESET_CODE_LEN} số trong thư`,
        {
          type: "text",
          inputMode: "numeric",
          pattern: "[0-9]*",
          autoComplete: "one-time-code",
          spellCheck: false,
          className: "code-input",
        },
        "Không thấy thư? Xem cả mục Thư rác (Spam) và Quảng cáo.",
      )}
      {field("password", "Mật khẩu mới", { type: showPw ? "text" : "password", autoComplete: "new-password", maxLength: 60 }, "6–50 ký tự.")}
      {field("confirm", "Nhập lại mật khẩu mới", { type: showPw ? "text" : "password", autoComplete: "new-password", maxLength: 60 })}
      {alert}
      <button type="submit" className="btn-gold btn-lg register-submit" disabled={sending} aria-busy={sending}>
        {sending && <span className="spinner" aria-hidden />}
        {sending ? "Đang đổi mật khẩu…" : "Đổi mật khẩu"}
      </button>
      <button
        type="button"
        className="btn-ghost register-submit forgot-resend"
        disabled={sending || wait > 0}
        onClick={() => sendCode(sent.username, true)}
      >
        {resendLabel}
      </button>
    </form>
  );
}
