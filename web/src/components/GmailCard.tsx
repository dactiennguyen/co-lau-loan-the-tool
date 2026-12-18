"use client";

import { useRouter } from "next/navigation";
import { useEffect, useId, useRef, useState } from "react";
import { checkEmail, checkResetCode, normalizeEmail, RESET_CODE_LEN } from "@/lib/account";
import {
  changeEmail,
  LOGIN_PATH,
  markLoggedIn,
  sendEmailChangeCode,
  sendVerifyCode,
  verifyEmail,
  type ApiResult,
  type CodeSent,
  type EmailState,
  type Me,
} from "@/lib/session";
import { FieldError, useCountdown } from "./FormBits";

/** Bước của phần xác minh và phần đổi Gmail. */
type Verify = { kind: "idle" } | { kind: "code"; sent: CodeSent };
type Change = { kind: "closed" } | { kind: "ask" } | { kind: "code"; sent: CodeSent; email: string };
type Key = "code" | "email" | "password" | "newCode" | "oldCode";

/** Câu chờ đổi Gmail; `hours` từ `/me` (`emailChangeWait`) hay `Retry-After`. */
function waitText(hours: number): string {
  return `Gmail vừa được xác minh hoặc vừa đổi. Đổi tiếp được sau ${hours} giờ nữa.`;
}

/**
 * Thẻ Gmail trong trang Tài khoản (game-server/docs/rules/verify.md#trên-web): Gmail đầy đủ, đã xác minh hay chưa, nút
 * gửi mã xác minh (khi máy chủ bật xác minh) và Đổi Gmail (mật khẩu hiện tại + mã gửi tới Gmail mới, và mã gửi tới Gmail cũ
 * khi Gmail cũ đã xác minh). Xong thì báo
 * `onChange` để trang cập nhật `/me`.
 */
export function GmailCard({ me, onChange }: { me: Me; onChange: (next: Partial<Me>) => void }) {
  const id = useId();
  const router = useRouter();
  const [verify, setVerify] = useState<Verify>({ kind: "idle" });
  const [change, setChange] = useState<Change>({ kind: "closed" });
  const [code, setCode] = useState("");
  const [newEmail, setNewEmail] = useState("");
  const [password, setPassword] = useState("");
  const [newCode, setNewCode] = useState("");
  const [oldCode, setOldCode] = useState("");
  const [showPw, setShowPw] = useState(false);
  const [errors, setErrors] = useState<Partial<Record<Key, string>>>({});
  const [alert, setAlert] = useState("");
  const [info, setInfo] = useState("");
  const [done, setDone] = useState("");
  const [sending, setSending] = useState(false);
  const [wait, startWait] = useCountdown();
  const inputs = useRef<Partial<Record<Key, HTMLInputElement | null>>>({});

  const focusKey = verify.kind === "code" ? "code" : change.kind === "ask" ? "email" : change.kind === "code" ? "newCode" : null;
  useEffect(() => {
    if (focusKey) inputs.current[focusKey]?.focus();
  }, [focusKey]);

  function reset() {
    setErrors({});
    setAlert("");
    setInfo("");
    setDone("");
  }

  function fail(k: Key, msg: string) {
    setErrors({ [k]: msg });
    inputs.current[k]?.focus();
  }

  /** Lỗi chung: 401 về trang Đăng nhập, 429 đếm ngược theo `Retry-After`; lỗi của ô thì `fieldOf` đổi tên ô của server. */
  function failWith(r: ApiResult<unknown>, fieldOf: (f: string | undefined) => Key | null) {
    if (r.status === 401) {
      markLoggedIn(false);
      router.replace(LOGIN_PATH);
      return;
    }
    if (r.status === 403) markLoggedIn(false);
    if (r.status === 429 && r.retryAfter) startWait(r.retryAfter);
    const k = fieldOf(r.field);
    if (k && r.error) fail(k, r.error);
    else setAlert(r.error ?? "");
  }

  function codeSentText(sent: CodeSent): string {
    return `Đã gửi mã ${RESET_CODE_LEN} số tới ${sent.email}. Không thấy thư thì xem cả mục Thư rác (Spam).`;
  }

  async function askVerifyCode() {
    if (sending) return;
    reset();
    setSending(true);
    const r = await sendVerifyCode();
    setSending(false);
    if (r.data) {
      startWait(r.data.resendAfter);
      setInfo(codeSentText(r.data));
      setCode("");
      setVerify({ kind: "code", sent: r.data });
      inputs.current.code?.focus();
      return;
    }
    if (r.status === 503) onChange({ verifyOn: false });
    failWith(r, () => null);
  }

  async function submitVerify(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    setAlert("");
    const bad = checkResetCode(code);
    if (bad) {
      fail("code", bad);
      return;
    }
    setErrors({});
    setSending(true);
    const r = await verifyEmail(code.trim());
    setSending(false);
    if (r.data) {
      finish(r.data, "Đã xác minh Gmail.");
      return;
    }
    failWith(r, (f) => (f === "code" ? "code" : null));
  }

  function finish(state: EmailState, text: string) {
    setVerify({ kind: "idle" });
    setChange({ kind: "closed" });
    setCode("");
    setNewCode("");
    setPassword("");
    setNewEmail("");
    setShowPw(false);
    reset();
    setDone(text);
    startWait(0);
    // Vừa xác minh hay vừa đổi: máy chủ bắt chờ 24 giờ mới đổi tiếp.
    onChange({ ...state, emailChangeWait: 24 });
  }

  function openChange() {
    reset();
    startWait(0);
    setVerify({ kind: "idle" });
    setChange({ kind: "ask" });
  }

  function closeChange() {
    reset();
    setChange({ kind: "closed" });
    setNewCode("");
    setOldCode("");
    setPassword("");
    setShowPw(false);
  }

  async function askChangeCode(again: boolean) {
    if (sending) return;
    setAlert("");
    setInfo("");
    const bad = checkEmail(newEmail);
    if (bad) {
      fail("email", bad);
      return;
    }
    if (normalizeEmail(newEmail) === normalizeEmail(me.email)) {
      fail("email", "Gmail mới phải khác Gmail đang dùng!");
      return;
    }
    if (!password) {
      fail("password", "Vui lòng nhập mật khẩu hiện tại!");
      return;
    }
    setErrors({});
    setSending(true);
    const email = normalizeEmail(newEmail);
    const r = await sendEmailChangeCode(password, email);
    setSending(false);
    if (r.data) {
      startWait(r.data.resendAfter);
      setInfo(
        r.data.oldEmail
          ? `Đã gửi mã ${RESET_CODE_LEN} số tới Gmail mới ${r.data.email} và một mã khác tới Gmail cũ ${r.data.oldEmail}. Không thấy thư thì xem cả mục Thư rác (Spam).`
          : codeSentText(r.data),
      );
      setNewCode("");
      setOldCode("");
      setChange({ kind: "code", sent: r.data, email });
      if (again) inputs.current.newCode?.focus();
      return;
    }
    if (r.status === 503) onChange({ emailChangeOn: false });
    if (r.status === 429 && r.retryAfter && r.retryAfter >= 3600) {
      // Chờ theo giờ (vừa xác minh hay vừa đổi): đóng form, thẻ hiện câu chờ.
      onChange({ emailChangeWait: Math.ceil(r.retryAfter / 3600) });
      closeChange();
      return;
    }
    if (again && (r.field === "email" || r.field === "password")) setChange({ kind: "ask" });
    if (r.field === "password") setPassword("");
    failWith(r, (f) => (f === "email" ? "email" : f === "password" ? "password" : null));
  }

  async function submitChange(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    if (change.kind === "ask") {
      await askChangeCode(false);
      return;
    }
    if (change.kind !== "code") return;
    setAlert("");
    const bad = checkResetCode(newCode);
    if (bad) {
      fail("newCode", bad);
      return;
    }
    const needOld = !!change.sent.oldEmail;
    const badOld = needOld ? checkResetCode(oldCode) : null;
    if (badOld) {
      fail("oldCode", badOld);
      return;
    }
    setErrors({});
    setSending(true);
    const r = await changeEmail(change.email, newCode.trim(), needOld ? oldCode.trim() : undefined);
    setSending(false);
    if (r.data) {
      // Thư báo tới Gmail cũ chỉ gửi khi nick có Gmail cũ, và máy chủ gửi được thì gửi (không chờ kết quả ở đây).
      const notice = me.email ? " Máy chủ gửi thư báo việc đổi này tới Gmail cũ." : "";
      finish(r.data, `Đã đổi Gmail sang ${r.data.email}.${notice}`);
      return;
    }
    if (r.field === "email") setChange({ kind: "ask" });
    if (r.field === "oldCode") setOldCode("");
    failWith(r, (f) => (f === "code" ? "newCode" : f === "oldCode" ? "oldCode" : f === "email" ? "email" : null));
  }

  /** Một ô nhập; `k` là tên ô trong state lỗi. */
  function field(
    k: Key,
    label: string,
    value: string,
    set: (v: string) => void,
    props: React.InputHTMLAttributes<HTMLInputElement>,
    hint?: string,
  ) {
    const err = errors[k];
    const errId = `${id}-${k}-err`;
    const hintId = `${id}-${k}-hint`;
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
          onChange={(e) => {
            set(e.target.value);
            if (errors[k]) setErrors((x) => ({ ...x, [k]: undefined }));
          }}
          readOnly={sending}
          aria-required="true"
          aria-invalid={err ? true : undefined}
          aria-describedby={err ? errId : hint ? hintId : undefined}
          {...props}
        />
        {err ? <FieldError id={errId} text={err} /> : hint && <p id={hintId} className="field-hint">{hint}</p>}
      </div>
    );
  }

  const codeProps: React.InputHTMLAttributes<HTMLInputElement> = {
    type: "text",
    inputMode: "numeric",
    pattern: "[0-9]*",
    autoComplete: "one-time-code",
    spellCheck: false,
    maxLength: 12,
    className: "code-input",
  };
  const resendLabel = wait > 0 ? `Gửi lại mã sau ${wait} giây` : "Gửi lại mã";
  const messages = (
    <>
      <div className="auth-info" role="status" aria-live="polite">
        {info && <p>{info}</p>}
      </div>
      <div className="register-alert" role="alert" aria-live="assertive">
        {alert && <p>{alert}</p>}
      </div>
    </>
  );

  let verifyPart: React.ReactNode = null;
  if (!me.emailVerified && change.kind === "closed") {
    if (!me.email) {
      verifyPart = <p className="register-note">Tài khoản chưa có Gmail. Bấm Đổi Gmail để thêm Gmail cho tài khoản.</p>;
    } else if (!me.verifyOn) {
      verifyPart = <p className="register-note">Máy chủ chưa bật xác minh Gmail. Khi bật, bạn xác minh được ngay tại đây.</p>;
    } else if (verify.kind === "idle") {
      verifyPart = (
        <>
          <p className="register-note">
            Xác minh để chắc Gmail này là của bạn. Mã quên mật khẩu và thông báo tài khoản đều gửi tới Gmail này.
          </p>
          {messages}
          <button type="button" className="btn-gold register-submit" onClick={askVerifyCode} disabled={sending} aria-busy={sending}>
            {sending && <span className="spinner" aria-hidden />}
            {sending ? "Đang gửi…" : "Gửi mã xác minh"}
          </button>
        </>
      );
    } else {
      verifyPart = (
        <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submitVerify}>
          {messages}
          {field("code", `Mã ${RESET_CODE_LEN} số trong thư`, code, setCode, codeProps)}
          <button type="submit" className="btn-gold register-submit" disabled={sending} aria-busy={sending}>
            {sending && <span className="spinner" aria-hidden />}
            {sending ? "Đang xác minh…" : "Xác minh"}
          </button>
          <button type="button" className="btn-ghost register-submit forgot-resend" disabled={sending || wait > 0} onClick={askVerifyCode}>
            {resendLabel}
          </button>
        </form>
      );
    }
  }

  let changePart: React.ReactNode;
  if (change.kind === "closed") {
    changePart = !me.emailChangeOn ? (
      <p className="register-note">Chưa đổi Gmail được lúc này vì máy chủ chưa gửi được thư, hãy thử lại sau.</p>
    ) : me.emailChangeWait > 0 ? (
      <p className="register-note">{waitText(me.emailChangeWait)}</p>
    ) : (
      <button type="button" className="btn-ghost register-submit acc-gmail-change" onClick={openChange} disabled={sending}>
        Đổi Gmail
      </button>
    );
  } else {
    const asking = change.kind === "ask";
    changePart = (
      <form className={`register-form acc-gmail-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submitChange}>
        <h3 className="acc-gmail-title">Đổi Gmail</h3>
        {asking ? (
          <>
            <p className="register-note">
              {me.emailVerified
                ? "Nhập Gmail mới và mật khẩu hiện tại. Máy chủ gửi một mã tới Gmail mới và một mã tới Gmail cũ (đã xác minh): cần cả hai mã mới đổi được, để người biết mật khẩu cũng không chiếm được Gmail của bạn."
                : "Nhập Gmail mới và mật khẩu hiện tại. Mã xác nhận sẽ gửi tới Gmail mới; đổi xong, Gmail cũ nhận thư báo."}
            </p>
            {messages}
            {/* Cho trình quản lý mật khẩu biết mật khẩu này thuộc tài khoản nào. */}
            <input type="text" name="username" autoComplete="username" value={me.username} readOnly hidden />
            {field("email", "Gmail mới", newEmail, setNewEmail, {
              type: "email",
              inputMode: "email",
              autoComplete: "email",
              autoCapitalize: "none",
              spellCheck: false,
              maxLength: 60,
            }, "Chỉ nhận Gmail (đuôi @gmail.com).")}
            {field("password", "Mật khẩu hiện tại", password, setPassword, {
              type: showPw ? "text" : "password",
              autoComplete: "current-password",
              maxLength: 60,
            })}
            <label className="show-pw">
              <input type="checkbox" checked={showPw} onChange={(e) => setShowPw(e.target.checked)} />
              Hiện mật khẩu
            </label>
            <button type="submit" className="btn-gold register-submit" disabled={sending || wait > 0} aria-busy={sending}>
              {sending && <span className="spinner" aria-hidden />}
              {sending
                ? "Đang gửi…"
                : wait > 0
                  ? `Gửi mã sau ${wait} giây`
                  : me.emailVerified
                    ? "Gửi mã tới Gmail mới và Gmail cũ"
                    : "Gửi mã tới Gmail mới"}
            </button>
          </>
        ) : (
          <>
            <p className="register-note">
              Gmail mới <strong className="register-name">{change.email}</strong>.{" "}
              <button type="button" className="link-btn" onClick={() => setChange({ kind: "ask" })} disabled={sending}>
                Sửa Gmail
              </button>
            </p>
            {messages}
            {field("newCode", `Mã ${RESET_CODE_LEN} số trong thư gửi tới Gmail mới`, newCode, setNewCode, codeProps)}
            {change.sent.oldEmail &&
              field(
                "oldCode",
                `Mã ${RESET_CODE_LEN} số trong thư gửi tới Gmail cũ (${change.sent.oldEmail})`,
                oldCode,
                setOldCode,
                codeProps,
                "Thư \"Xác nhận đổi Gmail\" gửi tới Gmail đang dùng.",
              )}
            <button type="submit" className="btn-gold register-submit" disabled={sending} aria-busy={sending}>
              {sending && <span className="spinner" aria-hidden />}
              {sending ? "Đang đổi…" : "Xác nhận đổi Gmail"}
            </button>
            <button
              type="button"
              className="btn-ghost register-submit forgot-resend"
              disabled={sending || wait > 0}
              onClick={() => askChangeCode(true)}
            >
              {resendLabel}
            </button>
          </>
        )}
        <button type="button" className="link-btn acc-gmail-cancel" onClick={closeChange} disabled={sending}>
          Huỷ đổi Gmail
        </button>
      </form>
    );
  }

  return (
    <section className="acc-card acc-gmail" aria-labelledby={`${id}-h`}>
      <div className="acc-card-head">
        <h2 id={`${id}-h`}>Gmail</h2>
        <span className={`acc-online${me.emailVerified ? " is-on" : ""}`}>
          <span aria-hidden className="acc-dot" />
          {me.emailVerified ? "Đã xác minh" : "Chưa xác minh"}
        </span>
      </div>
      <p className="acc-gmail-address">{me.email || "Chưa có Gmail"}</p>
      <div role="status" aria-live="polite">
        {done && <p className="acc-pw-done">{done}</p>}
      </div>
      {verifyPart}
      {changePart}
    </section>
  );
}
