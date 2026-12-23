"use client";

import { useRouter } from "next/navigation";
import { useEffect, useId, useRef, useState } from "react";
import { copyText } from "@/lib/donate";
import { enterReferral, getReferral, LOGIN_PATH, markLoggedIn, type Referral } from "@/lib/session";
import { FieldError } from "./FormBits";

/**
 * Thẻ Mã giới thiệu ở trang Tài khoản (game-server/docs/rules/referral.md#trên-web): mã của mình để gửi bạn bè, ô nhập mã
 * của người mời mình. Máy chủ tắt thì không hiện thẻ. Không nói Kim hay tỉ lệ, như trang Donate.
 */
export function ReferralCard() {
  const id = useId();
  const router = useRouter();
  const [data, setData] = useState<Referral | null>(null);
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [alert, setAlert] = useState("");
  const [copied, setCopied] = useState("");
  const [sending, setSending] = useState(false);
  const input = useRef<HTMLInputElement>(null);

  useEffect(() => {
    let live = true;
    // Đọc hỏng thì không hiện thẻ: phần còn lại của trang vẫn dùng được.
    getReferral().then((r) => {
      if (live && r.data) setData(r.data);
    });
    return () => {
      live = false;
    };
  }, []);

  if (!data?.enabled || !data.code) return null;
  const own = data.code;

  async function copy() {
    setCopied((await copyText(own)) ? "Đã chép mã." : "Chưa chép được, hãy tự chọn và chép mã.");
  }

  function fail(text: string) {
    setError(text);
    input.current?.focus();
  }

  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    setAlert("");
    setError("");
    if (!code.trim()) {
      fail("Hãy nhập mã giới thiệu.");
      return;
    }
    setSending(true);
    const r = await enterReferral(code.trim());
    setSending(false);
    if (r.data) {
      setData(r.data);
      return;
    }
    if (r.status === 401) {
      markLoggedIn(false);
      router.replace(LOGIN_PATH);
      return;
    }
    if (r.field === "code" && r.error) fail(r.error);
    else setAlert(r.error ?? "");
  }

  return (
    <section className="acc-card acc-referral" aria-labelledby={`${id}-title`}>
      <div className="acc-card-head">
        <h2 id={`${id}-title`}>Mã giới thiệu</h2>
      </div>
      <div className="acc-referral-code">
        <p className="acc-char-name">{own}</p>
        <button type="button" className="btn-ghost" onClick={copy}>
          Sao chép
        </button>
      </div>
      <p className="acc-char-sub" role="status" aria-live="polite">
        {copied}
      </p>
      <p className="register-note">Gửi mã này cho bạn bè. Khi họ nhập mã, mỗi lần họ donate bạn nhận quà trong game.</p>
      <dl className="acc-list">
        <div className="acc-row">
          <dt>Đã giới thiệu</dt>
          <dd>{data.invited} người</dd>
        </div>
        {data.inviter && (
          <div className="acc-row">
            <dt>Người mời bạn</dt>
            <dd>{data.inviter}</dd>
          </div>
        )}
      </dl>
      {data.canEnter && (
        <form className={`register-form${sending ? " is-sending" : ""}`} noValidate onSubmit={submit}>
          <div className="register-alert" role="alert" aria-live="assertive">
            {alert && <p>{alert}</p>}
          </div>
          <div className={`field${error ? " has-error" : ""}`}>
            <label htmlFor={`${id}-code`}>Mã của người mời bạn</label>
            <input
              id={`${id}-code`}
              ref={input}
              name="referral"
              type="text"
              autoComplete="off"
              autoCapitalize="characters"
              className="acc-referral-input"
              spellCheck={false}
              maxLength={20}
              value={code}
              onChange={(e) => {
                setCode(e.target.value);
                if (error) setError("");
              }}
              readOnly={sending}
              aria-required="true"
              aria-invalid={error ? true : undefined}
              aria-describedby={error ? `${id}-err` : `${id}-hint`}
            />
            {error ? (
              <FieldError id={`${id}-err`} text={error} />
            ) : (
              <p id={`${id}-hint`} className="field-hint">
                Chỉ nhập được một lần, không đổi được.
              </p>
            )}
          </div>
          <button type="submit" className="btn-gold register-submit" disabled={sending} aria-busy={sending}>
            {sending && <span className="spinner" aria-hidden />}
            {sending ? "Đang gửi…" : "Xác nhận"}
          </button>
        </form>
      )}
      {data.refused && <p className="register-note">{data.refused}</p>}
    </section>
  );
}
