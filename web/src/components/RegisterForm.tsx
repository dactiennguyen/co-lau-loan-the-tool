"use client";

import Link from "next/link";
import { useCallback, useEffect, useId, useRef, useState } from "react";
import {
  CAPTCHA_URL,
  checkAll,
  checkCaptcha,
  checkField,
  FIELDS,
  formatYmd,
  normalizeCaptcha,
  normalizeUsername,
  REGISTER_URL,
  todayVn,
  toCaptcha,
  type Captcha,
  type CaptchaInfo,
  type FieldKey,
  type RegisterBody,
} from "@/lib/account";
import { callApi, LOGIN_PATH, SERVER_DOWN } from "@/lib/session";
import { CaptchaField } from "./CaptchaField";
import { StoreButtons } from "./InfoIcons";
import { useSite } from "./SiteContext";

type Errors = Partial<Record<FieldKey, string>>;

const EMPTY: RegisterBody = { username: "", password: "", confirm: "", fullName: "", birthday: "", email: "" };


/**
 * Mô tả từng ô: nhãn, gợi ý, kiểu và `autocomplete` cho trình quản lý mật khẩu. `note`: câu nhắc luôn hiện dưới ô, kể cả khi ô
 * đang báo lỗi (gợi ý thì nhường chỗ cho lỗi).
 */
const META: Record<
  FieldKey,
  {
    label: string;
    hint?: string;
    note?: string;
    type: string;
    autoComplete: string;
    extra?: React.InputHTMLAttributes<HTMLInputElement>;
  }
> = {
  username: {
    label: "Tên đăng nhập",
    hint: "6–50 ký tự: chữ không dấu, số, dấu gạch dưới.",
    type: "text",
    autoComplete: "username",
    extra: { autoCapitalize: "none", spellCheck: false, maxLength: 60 },
  },
  password: { label: "Mật khẩu", hint: "6–50 ký tự.", type: "password", autoComplete: "new-password", extra: { maxLength: 60 } },
  confirm: { label: "Nhập lại mật khẩu", type: "password", autoComplete: "new-password", extra: { maxLength: 60 } },
  fullName: { label: "Họ và tên", type: "text", autoComplete: "name", extra: { maxLength: 120 } },
  birthday: { label: "Ngày sinh", type: "date", autoComplete: "bday" },
  email: {
    label: "Gmail",
    hint: "Chỉ nhận địa chỉ @gmail.com.",
    // Như dòng nhắc dưới ô Gmail của màn Đăng ký trong game: mã xác minh chỉ gửi về Gmail lúc đăng ký.
    note: "Nhập đúng Gmail bạn đang dùng để nhận mã xác minh.",
    type: "email",
    autoComplete: "email",
    extra: { inputMode: "email", autoCapitalize: "none", spellCheck: false, maxLength: 80, placeholder: "ten.ban@gmail.com" },
  },
};

/** Ô mã cần hiện; server cũ chưa có API captcha (404) hay lỗi mạng thì coi như không bắt nhập. */
async function fetchCaptcha(): Promise<Captcha | null> {
  const r = await callApi<CaptchaInfo>(CAPTCHA_URL);
  return r.data ? toCaptcha(r.data) : null;
}

function isField(k: unknown): k is FieldKey {
  return typeof k === "string" && (FIELDS as string[]).includes(k);
}

/** Form đăng ký 6 ô: kiểm từng ô khi rời ô và khi gửi, lỗi của server hiện dưới đúng ô. */
export function RegisterForm() {
  const id = useId();
  const site = useSite();
  const [form, setForm] = useState<RegisterBody>(EMPTY);
  const [errors, setErrors] = useState<Errors>({});
  const [touched, setTouched] = useState<Partial<Record<FieldKey, boolean>>>({});
  const [showPw, setShowPw] = useState(false);
  const [sending, setSending] = useState(false);
  const [formError, setFormError] = useState("");
  const [done, setDone] = useState<string | null>(null);
  const inputs = useRef<Partial<Record<FieldKey, HTMLInputElement | null>>>({});
  const doneRef = useRef<HTMLHeadingElement>(null);
  // Captcha (chủ game bật ở admin): `null` là không bắt nhập, kể cả khi server cũ chưa có API captcha (404).
  const [captcha, setCaptcha] = useState<Captcha | null>(null);
  const [answer, setAnswer] = useState("");
  const [captchaErr, setCaptchaErr] = useState("");
  const [captchaLoading, setCaptchaLoading] = useState(false);
  const captchaInput = useRef<HTMLInputElement>(null);
  const captchaSeq = useRef(0);

  useEffect(() => {
    if (done) doneRef.current?.focus();
  }, [done]);

  /** Xin ảnh mã mới (mã dùng một lần); ô nhập xoá trắng. Trả ô mã đang hiện. Lần xin cũ về sau lần mới thì bỏ. */
  const loadCaptcha = useCallback(async (): Promise<Captcha | null> => {
    const seq = ++captchaSeq.current;
    setCaptchaLoading(true);
    const c = await fetchCaptcha();
    if (seq !== captchaSeq.current) return null;
    setCaptcha(c);
    setAnswer("");
    setCaptchaLoading(false);
    return c;
  }, []);

  // Hỏi server một lần, khi người dùng bắt đầu điền form (không phải lúc mở trang): mỗi ảnh tính vào số ảnh của IP, mở
  // trang rồi bỏ đi không tốn lượt của người khác dùng chung IP (mạng di động).
  const captchaAsked = useRef(false);
  const askCaptchaOnce = () => {
    if (captchaAsked.current) return;
    captchaAsked.current = true;
    const seq = ++captchaSeq.current;
    void fetchCaptcha().then((c) => {
      if (seq === captchaSeq.current) setCaptcha(c);
    });
  };

  const refreshCaptcha = async () => {
    setCaptchaErr("");
    await loadCaptcha();
    captchaInput.current?.focus();
  };

  const recheck = (next: RegisterBody, keys: FieldKey[]) => {
    const today = todayVn();
    setErrors((prev) => {
      const out = { ...prev };
      for (const k of keys) {
        const e = checkField(k, next, today);
        if (e) out[k] = e;
        else delete out[k];
      }
      return out;
    });
  };

  const change = (k: FieldKey, v: string) => {
    const next = { ...form, [k]: v };
    setForm(next);
    // Ô đã báo lỗi hay đã rời ô: kiểm lại ngay khi sửa; đổi mật khẩu thì kiểm lại cả ô nhập lại.
    const keys = [k, ...(k === "password" && (touched.confirm || errors.confirm) ? (["confirm"] as FieldKey[]) : [])];
    recheck(
      next,
      keys.filter((x) => touched[x] || errors[x]),
    );
  };

  const blur = (k: FieldKey) => {
    if (!form[k] && !touched[k]) return; // Chưa nhập gì: không báo lỗi khi chỉ đi qua ô.
    setTouched((t) => ({ ...t, [k]: true }));
    recheck(form, [k]);
  };

  const focusFirst = (errs: Errors) => {
    const first = FIELDS.find((k) => errs[k]);
    if (first) inputs.current[first]?.focus();
  };

  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (sending) return;
    setFormError("");
    const errs = checkAll(form, todayVn());
    setTouched(Object.fromEntries(FIELDS.map((k) => [k, true])));
    setErrors(errs);
    const capErr = captcha ? checkCaptcha(answer) : null;
    setCaptchaErr(capErr ?? "");
    if (Object.keys(errs).length > 0) {
      focusFirst(errs);
      return;
    }
    if (capErr) {
      captchaInput.current?.focus();
      return;
    }
    setSending(true);
    const body = captcha ? { ...form, captchaId: captcha.id, captcha: normalizeCaptcha(answer) } : form;
    const r = await callApi<{ username?: string }>(REGISTER_URL, { method: "POST", body: JSON.stringify(body) });
    setSending(false);
    if (r.data) {
      setDone(r.data.username ?? normalizeUsername(form.username));
      return;
    }
    // Mã dùng một lần: đăng ký lỗi gì cũng xin ảnh mới. Lỗi ô mã khi trang chưa hiện ô (chủ game vừa bật) cũng xin ảnh.
    const isCaptchaErr = r.field === "captcha" && !!r.error;
    const nextCaptcha = captcha || isCaptchaErr ? loadCaptcha() : null;
    if (isCaptchaErr) {
      setCaptchaErr(r.error ?? "");
      if (await nextCaptcha) {
        captchaInput.current?.focus();
      } else {
        // Không lấy được ảnh (mạng, hay chủ game vừa tắt): báo chung trên nút gửi, không để lỗi dưới ô đã ẩn.
        setCaptchaErr("");
        setFormError(r.error ?? SERVER_DOWN);
      }
    } else if (isField(r.field) && r.error) {
      const errs = { [r.field]: r.error };
      setErrors(errs);
      focusFirst(errs);
    } else {
      setFormError(r.error ?? SERVER_DOWN);
    }
  }

  if (done) {
    const zalo = site.socials.find((s) => s.key === "zalo" && s.url);
    return (
      <div className="register-done" role="status">
        <span className="register-done-mark" aria-hidden>
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round">
            <path d="m5 12.5 4.5 4.5L19 7.5" />
          </svg>
        </span>
        <h2 ref={doneRef} tabIndex={-1} className="title-gold">
          Tạo tài khoản thành công
        </h2>
        <p>
          Tên đăng nhập của bạn là <strong className="register-name">{done}</strong>. Tải game, rồi đăng nhập bằng tên này và mật khẩu
          vừa đặt.
        </p>
        <StoreButtons className="register-stores" />
        <div className="register-done-actions">
          {site.login && (
            <Link href={LOGIN_PATH} className="btn-gold">
              Đăng nhập trên web
            </Link>
          )}
          {zalo && (
            <a href={zalo.url} className="btn-ghost" target="_blank" rel="noopener noreferrer">
              Vào nhóm Zalo nhận mã quà
            </a>
          )}
        </div>
      </div>
    );
  }

  return (
    <form
      className={`register-form${sending ? " is-sending" : ""}`}
      noValidate
      onSubmit={submit}
      onFocus={askCaptchaOnce}
      aria-describedby={`${id}-note`}
    >
      <p id={`${id}-note`} className="register-note">
        Điền đủ 6 ô{captcha ? " và mã xác nhận" : ""}. Tài khoản dùng chung cho mọi bản game: Android, iOS, Windows, macOS.
      </p>
      {FIELDS.map((k) => {
        const m = META[k];
        const err = errors[k];
        const hintId = m.hint ? `${id}-${k}-hint` : undefined;
        const noteId = m.note ? `${id}-${k}-note` : undefined;
        const errId = err ? `${id}-${k}-err` : undefined;
        const isPw = k === "password" || k === "confirm";
        return (
          <div key={k} className={`field${err ? " has-error" : ""}`}>
            <label htmlFor={`${id}-${k}`}>{m.label}</label>
            <input
              id={`${id}-${k}`}
              ref={(el) => {
                inputs.current[k] = el;
                // Ngày chọn được: tới hôm nay, lùi 99 năm. Tính trong trình duyệt lúc gắn ô, không lúc render trên server.
                if (el && k === "birthday") {
                  const t = todayVn();
                  el.max = formatYmd(t);
                  el.min = formatYmd({ year: t.year - 99, month: 1, day: 1 });
                }
              }}
              name={k}
              type={isPw && showPw ? "text" : m.type}
              autoComplete={m.autoComplete}
              value={form[k]}
              onChange={(e) => change(k, e.target.value)}
              onBlur={() => blur(k)}
              aria-required="true"
              aria-invalid={err ? true : undefined}
              aria-describedby={[errId, hintId, noteId].filter(Boolean).join(" ") || undefined}
              readOnly={sending}
              {...m.extra}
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
              m.hint && (
                <p id={hintId} className="field-hint">
                  {m.hint}
                </p>
              )
            )}
            {m.note && (
              <p id={noteId} className="field-note">
                {m.note}
              </p>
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
          onRefresh={refreshCaptcha}
          inputRef={captchaInput}
        />
      )}
      <div className="register-alert" role="alert" aria-live="assertive">
        {formError && <p>{formError}</p>}
      </div>
      <button type="submit" className="btn-gold btn-lg register-submit" disabled={sending} aria-busy={sending}>
        {sending && <span className="spinner" aria-hidden />}
        {sending ? "Đang tạo tài khoản…" : "Tạo tài khoản"}
      </button>
    </form>
  );
}
