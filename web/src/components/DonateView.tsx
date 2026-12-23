"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useId, useRef, useState } from "react";
import {
  buildVietQrImageUrl,
  copyText,
  DONATE_CONFIG_URL,
  DONATE_MAX_AMOUNT,
  DONATE_MINE_URL,
  DONATE_PATH,
  downloadQrAsPng,
  fillMemoTemplate,
  formatNumber,
  formatVnd,
  isValidAmount,
  QR_HEIGHT,
  QR_WIDTH,
  type DonateConfig,
  type DonateMine,
  type Donation,
} from "@/lib/donate";
import { ACCOUNT_PATH, callApi, loginPathFor, markLoggedIn } from "@/lib/session";

/** Hỏi lại `/donate/mine` mỗi 5 s trong 10 phút sau khi hiện mã QR (dừng khi thẻ bị ẩn, mở lại thì hỏi ngay). */
const POLL_MS = 5_000;
const WATCH_MS = 10 * 60_000;
/** Gõ số tiền khác: chờ ngừng gõ mới đổi mã QR (mỗi lần đổi là một lần tải ảnh). */
const TYPE_DELAY_MS = 600;
/** Số chữ số tối đa của ô số tiền (dưới 10 tỉ; trên DONATE_MAX_AMOUNT thì báo lỗi). */
const MAX_DIGITS = 10;
/** Mở trang lúc lần donate vừa nhận chưa lâu (thẻ bị trình duyệt đóng khi đang ở app ngân hàng): vẫn cảm ơn. */
const RECENT_MS = 15 * 60_000;
/** Các lần đã cảm ơn trong phiên trình duyệt (sessionStorage), để mở lại trang không cảm ơn lần nữa. */
const THANKED_KEY = "ahlt_donate_thanked";

function readThanked(): Set<number> {
  try {
    const raw = sessionStorage.getItem(THANKED_KEY);
    const list: unknown = raw ? JSON.parse(raw) : [];
    return new Set(Array.isArray(list) ? list.filter((v): v is number => typeof v === "number") : []);
  } catch {
    return new Set();
  }
}

function saveThanked(ids: Set<number>) {
  try {
    sessionStorage.setItem(THANKED_KEY, JSON.stringify([...ids].slice(-50)));
  } catch {
    // trình duyệt chặn sessionStorage: chỉ nhớ trong trang
  }
}

/**
 * Chữ số của số tiền dán vào: bỏ phần thập phân ở cuối (`100000.00`, `50,5`) trước. Chỉ dùng khi dán: lúc gõ, ô hiện số có
 * dấu chấm (`5.000`), xoá một số thành `5.00` không phải số thập phân.
 */
function pastedDigits(raw: string): string {
  return raw.trim().replace(/[.,]\d{1,2}$/, "").replace(/\D/g, "");
}

type Load<T> = { kind: "loading" } | { kind: "ok"; data: T } | { kind: "error"; status: number; message: string };

function HeartIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden className="donate-heart">
      <path
        d="M12 20.6 4.3 13a4.9 4.9 0 0 1 0-7 5 5 0 0 1 7 0l.7.7.7-.7a5 5 0 0 1 7 0 4.9 4.9 0 0 1 0 7L12 20.6Z"
        fill="currentColor"
      />
    </svg>
  );
}

function CheckIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round">
      <path d="m5 12.5 4.5 4.5L19 7.5" />
    </svg>
  );
}

/** Một dòng thông tin chuyển khoản có nút Chép. */
function CopyRow({
  label,
  value,
  display,
  strong,
  onCopied,
}: {
  label: string;
  value: string;
  display?: string;
  strong?: boolean;
  onCopied: (label: string, ok: boolean) => void;
}) {
  const [done, setDone] = useState(false);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);
  useEffect(() => () => {
    if (timer.current) clearTimeout(timer.current);
  }, []);
  async function copy() {
    const ok = await copyText(value);
    onCopied(label, ok);
    if (!ok) return;
    setDone(true);
    if (timer.current) clearTimeout(timer.current);
    timer.current = setTimeout(() => setDone(false), 2000);
  }
  return (
    <div className={`donate-row${strong ? " is-strong" : ""}`}>
      <dt>{label}</dt>
      <dd>
        <span className="donate-row-value">{display ?? value}</span>
        <button
          type="button"
          className={`donate-copy${done ? " is-done" : ""}`}
          onClick={copy}
          aria-label={`Chép ${label.toLowerCase()}`}
        >
          {done ? "Đã chép" : "Chép"}
        </button>
      </dd>
    </div>
  );
}

/**
 * Trang Donate: chọn số tiền, mã VietQR có sẵn nội dung chuyển khoản, tự cập nhật khi donate được ghi nhận. Không hiện
 * lịch sử donate (chủ game chọn 08/12): `/donate/mine` chỉ dùng để biết lần mới đã nhận mà hiện lời cảm ơn.
 */
export function DonateView() {
  const id = useId();
  const router = useRouter();
  const [config, setConfig] = useState<Load<DonateConfig>>({ kind: "loading" });
  const [mine, setMine] = useState<Load<DonateMine>>({ kind: "loading" });
  const [reload, setReload] = useState(0);

  // Số tiền: chọn một mức gợi ý (`preset`) hay gõ số khác (`custom`, chỉ chữ số; `null` là đang dùng mức gợi ý).
  const [preset, setPreset] = useState<number | null>(null);
  const [custom, setCustom] = useState<string | null>(null);
  /** Số tiền đang dùng cho mã QR (trễ một chút khi gõ); 0 là chưa có mã. */
  const [qrAmount, setQrAmount] = useState(0);
  const [qrLoaded, setQrLoaded] = useState("");
  const [qrFailed, setQrFailed] = useState("");
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [saveNote, setSaveNote] = useState("");

  /** Hết hạn tự kiểm tra (ms); 0 là không tự kiểm tra. */
  const [watchUntil, setWatchUntil] = useState(0);
  const [thanks, setThanks] = useState<Donation | null>(null);
  /**
   * Các lần đã "Đã nhận" lúc mở trang (trừ lần vừa nhận trong RECENT_MS chưa cảm ơn): không cảm ơn lại. Lần đang chờ lúc mở
   * trang rồi chuyển sang "Đã nhận", hay lần mới, thì hiện lời cảm ơn.
   */
  const baseIds = useRef<Set<number> | null>(null);
  const thanked = useRef<Set<number> | null>(null);
  const inFlight = useRef(false);
  /** Trang đã đóng: câu trả lời về muộn không đổi state, không chuyển trang. */
  const alive = useRef(true);
  const thanksRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);

  const applyMine = useCallback((m: DonateMine) => {
    if (!thanked.current) thanked.current = readThanked();
    const seen = thanked.current;
    if (!baseIds.current) {
      const now = Date.now();
      baseIds.current = new Set(
        m.donations.filter((d) => d.status === "done" && !(now - d.at < RECENT_MS && !seen.has(d.id))).map((d) => d.id),
      );
    }
    const base = baseIds.current;
    setMine({ kind: "ok", data: m });
    const done = m.donations.filter((d) => d.status === "done" && !base.has(d.id) && !seen.has(d.id));
    if (done.length) {
      for (const d of done) seen.add(d.id);
      saveThanked(seen);
      setThanks(done[0]);
      setWatchUntil(0);
    }
  }, []);

  const goLogin = useCallback(() => {
    markLoggedIn(false);
    router.replace(loginPathFor(DONATE_PATH));
  }, [router]);

  // Tải cấu hình và các lần donate của mình cùng lúc.
  useEffect(() => {
    let live = true;
    Promise.all([callApi<DonateConfig>(DONATE_CONFIG_URL), callApi<DonateMine>(DONATE_MINE_URL)]).then(([c, m]) => {
      if (!live) return;
      if (c.data) setConfig({ kind: "ok", data: c.data });
      else setConfig({ kind: "error", status: c.status, message: c.error ?? "" });
      if (m.data) {
        markLoggedIn(true);
        applyMine(m.data);
      } else {
        if (m.status === 401 || m.status === 403) markLoggedIn(false);
        setMine({ kind: "error", status: m.status, message: m.error ?? "" });
      }
    });
    return () => {
      live = false;
    };
  }, [applyMine, reload]);

  const cfg = config.kind === "ok" ? config.data : null;
  const open = !!cfg && cfg.enabled && !!cfg.bank;
  const me = mine.kind === "ok" ? mine.data : null;
  const needLogin = open && mine.kind === "error" && mine.status === 401;

  // Donate cần đăng nhập (nội dung chuyển khoản có tên tài khoản): chưa đăng nhập thì sang Đăng nhập rồi quay lại đây.
  useEffect(() => {
    if (needLogin) goLogin();
  }, [needLogin, goLogin]);

  const minAmount = cfg?.minAmount ?? 0;
  const stepAmount = cfg?.stepAmount ?? 0;
  const presets = cfg?.presets ?? [];
  const amount = custom == null ? (preset ?? presets[0] ?? minAmount) : custom === "" ? 0 : Number(custom);
  // Mức gợi ý do quản trị đặt: không bắt bội của bước (bước chỉ cho số tự gõ).
  const valid = isValidAmount(amount, minAmount, custom == null ? 0 : stepAmount);
  const ready = open && !!me && !thanks;

  // Đổi số tiền: đổi mã QR (gõ thì chờ ngừng gõ) và tính lại 10 phút tự kiểm tra.
  useEffect(() => {
    if (!ready) return;
    const t = setTimeout(
      () => {
        setQrAmount(valid ? amount : 0);
        setWatchUntil(valid ? Date.now() + WATCH_MS : 0);
      },
      custom == null ? 0 : TYPE_DELAY_MS,
    );
    return () => clearTimeout(t);
  }, [ready, valid, amount, custom]);

  const refresh = useCallback(async () => {
    if (inFlight.current) return;
    inFlight.current = true;
    const r = await callApi<DonateMine>(DONATE_MINE_URL);
    inFlight.current = false;
    if (!alive.current) return;
    if (r.data) applyMine(r.data);
    else if (r.status === 401) goLogin();
  }, [applyMine, goLogin]);

  // Tự kiểm tra: mỗi 5 s khi thẻ đang hiện, tới hạn thì dừng.
  useEffect(() => {
    if (!ready || !watchUntil) return;
    const t = setInterval(() => {
      if (document.hidden) return;
      if (Date.now() > watchUntil) {
        setWatchUntil(0);
        return;
      }
      void refresh();
    }, POLL_MS);
    return () => clearInterval(t);
  }, [ready, watchUntil, refresh]);

  // Quay lại thẻ (thường là vừa chuyển khoản xong trong app ngân hàng): hỏi ngay và tự kiểm tra thêm 10 phút.
  useEffect(() => {
    if (!ready || !qrAmount) return;
    const on = () => {
      if (document.hidden) return;
      setWatchUntil(Date.now() + WATCH_MS);
      void refresh();
    };
    document.addEventListener("visibilitychange", on);
    return () => document.removeEventListener("visibilitychange", on);
  }, [ready, qrAmount, refresh]);

  useEffect(() => {
    if (thanks) thanksRef.current?.focus();
  }, [thanks]);

  function choosePreset(v: number) {
    setPreset(v);
    setCustom(null);
  }

  function typeCustom(digits: string) {
    setCustom(digits.replace(/^0+/, "").slice(0, MAX_DIGITS));
  }

  function copied(label: string, ok: boolean) {
    setNotice(ok ? `Đã chép ${label.toLowerCase()}.` : `Không chép được ${label.toLowerCase()}, hãy chọn chữ rồi chép tay.`);
  }

  function again() {
    setThanks(null);
    setWatchUntil(Date.now() + WATCH_MS);
  }

  // ---------- Trạng thái chờ / lỗi / chưa mở ----------
  if (config.kind === "loading" || (open && mine.kind === "loading") || needLogin) {
    return (
      <div className="acc-loading" role="status">
        <span className="spinner spinner-gold" aria-hidden />
        {needLogin ? "Đang chuyển tới trang đăng nhập…" : "Đang tải…"}
      </div>
    );
  }
  const loadError =
    config.kind === "error" ? config.message : open && mine.kind === "error" ? mine.message : "";
  if (loadError) {
    const locked = mine.kind === "error" && mine.status === 403;
    return (
      <div className="register-card acc-error">
        <div className="register-alert" role="alert">
          <p>{loadError}</p>
        </div>
        {locked ? (
          <Link href="/" className="btn-gold register-submit">
            Về trang chủ
          </Link>
        ) : (
          <button
            type="button"
            className="btn-gold register-submit"
            onClick={() => {
              setConfig({ kind: "loading" });
              setMine({ kind: "loading" });
              setReload((n) => n + 1);
            }}
          >
            Thử lại
          </button>
        )}
      </div>
    );
  }

  if (!open || !cfg?.bank) {
    return (
      <div className="donate-stack">
        <section className="acc-card donate-closed" aria-labelledby={`${id}-closed`}>
          <span className="donate-closed-mark" aria-hidden>
            <HeartIcon />
          </span>
          <h2 id={`${id}-closed`}>Donate chưa mở</h2>
          <p>Donate chưa mở, quay lại sau nhé. Cảm ơn bạn đã quan tâm và đồng hành cùng game!</p>
          <Link href="/" className="btn-ghost donate-closed-home">
            Về trang chủ
          </Link>
        </section>
      </div>
    );
  }

  const bank = cfg.bank;
  const username = me?.username ?? "";
  const memo = me?.memo || fillMemoTemplate(cfg.memoTemplate, username);

  // ---------- Đã nhận: lời cảm ơn ----------
  if (thanks) {
    return (
      <div className="donate-stack">
        <section className="acc-card donate-thanks" aria-labelledby={`${id}-thanks`}>
          <span className="register-done-mark" aria-hidden>
            <CheckIcon />
          </span>
          <h2 id={`${id}-thanks`} ref={thanksRef} tabIndex={-1} className="title-gold">
            Cảm ơn bạn đã donate!
          </h2>
          <p>
            Đã nhận <strong className="donate-thanks-amount">{formatVnd(thanks.amount)}</strong> từ tài khoản{" "}
            <strong className="register-name">{username}</strong>.
          </p>
          <p className="donate-thanks-sub">
            Mỗi lần donate giúp máy chủ chạy ổn định và nhóm có thêm sức làm nội dung mới. Hẹn gặp bạn trong game!
          </p>
          <div className="donate-thanks-actions">
            <button type="button" className="btn-ghost" onClick={again}>
              Donate thêm
            </button>
            <Link href={ACCOUNT_PATH} className="btn-gold">
              Về trang tài khoản
            </Link>
          </div>
        </section>
      </div>
    );
  }

  // ---------- Chọn số tiền + mã QR ----------
  const qrUrl = qrAmount
    ? buildVietQrImageUrl({
        bin: bank.bin,
        accountNumber: bank.accountNumber,
        amount: qrAmount,
        memo,
        accountName: bank.accountName,
      })
    : "";
  const qrReady = !!qrUrl && qrLoaded === qrUrl;
  const qrBroken = !!qrUrl && qrFailed === qrUrl;
  const amountHint =
    amount > DONATE_MAX_AMOUNT
      ? `Tối đa ${formatVnd(DONATE_MAX_AMOUNT)} một lần.`
      : `Tối thiểu ${formatVnd(minAmount)}${stepAmount > 1 ? `, là bội của ${formatVnd(stepAmount)}` : ""}.`;
  const showError = custom != null && custom !== "" && !valid;
  const watching = watchUntil > 0;

  async function saveQr() {
    if (!qrUrl || saving) return;
    setSaving(true);
    setSaveNote("");
    try {
      await downloadQrAsPng(qrUrl, `donate-anh-hung-loan-the-${qrAmount}.png`);
      setNotice("Đã lưu ảnh mã QR.");
    } catch {
      // Không mở thẻ mới ở đây: sau `await` trình duyệt chặn cửa sổ bật lên, nên đưa link để người chơi tự bấm.
      setSaveNote(qrUrl);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="donate-stack">
      <div className="donate-grid">
        <section className="acc-card donate-amount" aria-labelledby={`${id}-amt`}>
          <div className="acc-card-head">
            <h2 id={`${id}-amt`}>
              <span className="donate-step" aria-hidden>
                1
              </span>
              Chọn số tiền
            </h2>
          </div>
          <p className="donate-who">
            Donate từ tài khoản <strong className="register-name">{username}</strong>
          </p>
          {presets.length > 0 && (
            <div className="donate-chips" role="group" aria-labelledby={`${id}-amt`}>
              {presets.map((v) => {
                const on = custom == null && amount === v;
                return (
                  <button
                    key={v}
                    type="button"
                    className={`donate-chip${on ? " is-on" : ""}`}
                    aria-pressed={on}
                    onClick={() => choosePreset(v)}
                  >
                    {formatVnd(v)}
                  </button>
                );
              })}
            </div>
          )}
          <div className={`field donate-custom${showError ? " has-error" : ""}`}>
            <label htmlFor={`${id}-custom`}>Số tiền khác</label>
            <div className="donate-input">
              <input
                id={`${id}-custom`}
                type="text"
                inputMode="numeric"
                autoComplete="off"
                enterKeyHint="done"
                placeholder={formatNumber(minAmount || 10000)}
                value={custom ? formatNumber(Number(custom)) : ""}
                onChange={(e) => typeCustom(e.target.value.replace(/\D/g, ""))}
                onPaste={(e) => {
                  e.preventDefault();
                  typeCustom(pastedDigits(e.clipboardData.getData("text")));
                }}
                onBlur={() => {
                  if (custom === "") setCustom(null);
                }}
                aria-invalid={showError || undefined}
                aria-describedby={`${id}-hint`}
              />
              <span className="donate-input-unit" aria-hidden>
                đ
              </span>
            </div>
            {showError ? (
              <p id={`${id}-hint`} className="field-error">
                {amountHint}
              </p>
            ) : (
              <p id={`${id}-hint`} className="field-hint">
                {amountHint}
              </p>
            )}
          </div>
          <div className="donate-total">
            <span>Số tiền donate</span>
            <strong>{valid ? formatVnd(amount) : "—"}</strong>
          </div>
          <p className="donate-thanks-note">
            <HeartIcon />
            Donate là tự nguyện, bao nhiêu cũng quý. Cảm ơn bạn đã giúp game sống lâu hơn!
          </p>
        </section>

        <section className="acc-card donate-pay" aria-labelledby={`${id}-pay`}>
          <div className="acc-card-head">
            <h2 id={`${id}-pay`}>
              <span className="donate-step" aria-hidden>
                2
              </span>
              Quét mã để chuyển khoản
            </h2>
          </div>
          <div className="donate-qr-wrap">
            <div className={`donate-qr${qrReady ? " is-ready" : ""}`}>
              {qrUrl && !qrBroken && (
                // Ảnh từ img.vietqr.io: không qua next/image (không tối ưu ảnh ngoài); crossOrigin để lưu PNG qua canvas.
                // eslint-disable-next-line @next/next/no-img-element
                <img
                  key={qrUrl}
                  src={qrUrl}
                  width={QR_WIDTH}
                  height={QR_HEIGHT}
                  crossOrigin="anonymous"
                  referrerPolicy="no-referrer"
                  alt={`Mã VietQR: chuyển ${formatVnd(qrAmount)} tới ${bank.name} ${bank.accountNumber}, nội dung ${memo}`}
                  onLoad={() => setQrLoaded(qrUrl)}
                  onError={() => setQrFailed(qrUrl)}
                />
              )}
              {qrUrl && !qrReady && !qrBroken && (
                <span className="donate-qr-wait" role="status">
                  <span className="spinner" aria-hidden />
                  Đang tạo mã QR…
                </span>
              )}
              {qrBroken && (
                <p className="donate-qr-msg" role="alert">
                  Không tải được mã QR. Bạn vẫn có thể chuyển khoản theo thông tin bên dưới.
                </p>
              )}
              {!qrUrl && <p className="donate-qr-msg">Chọn hoặc nhập số tiền hợp lệ để tạo mã QR.</p>}
            </div>
            <button type="button" className="btn-ghost donate-save" onClick={saveQr} disabled={!qrReady || saving}>
              {saving ? "Đang lưu…" : "Lưu ảnh QR"}
            </button>
            {saveNote === qrUrl && (
              <p className="donate-save-note" role="alert">
                Không lưu được ảnh.{" "}
                <a href={qrUrl} target="_blank" rel="noopener noreferrer" referrerPolicy="no-referrer">
                  Mở mã QR ở thẻ mới
                </a>{" "}
                rồi nhấn giữ hoặc chuột phải vào ảnh để lưu.
              </p>
            )}
            <p className="donate-qr-tip">Mở ứng dụng ngân hàng, quét mã: số tiền và nội dung đã điền sẵn.</p>
          </div>

          <dl className="donate-rows">
            {bank.name && (
              <div className="donate-row">
                <dt>Ngân hàng</dt>
                <dd>
                  <span className="donate-row-value">{bank.name}</span>
                </dd>
              </div>
            )}
            <CopyRow label="Số tài khoản" value={bank.accountNumber} onCopied={copied} />
            {bank.accountName && <CopyRow label="Chủ tài khoản" value={bank.accountName} onCopied={copied} />}
            {qrAmount > 0 && (
              <CopyRow label="Số tiền" value={String(qrAmount)} display={formatVnd(qrAmount)} onCopied={copied} />
            )}
            <CopyRow label="Nội dung chuyển khoản" value={memo} strong onCopied={copied} />
          </dl>

          <div className="donate-warn" role="note">
            <strong>Giữ đúng nội dung chuyển khoản:</strong> <code>{memo}</code>. Sửa hay xoá nội dung thì không biết lần
            donate là của tài khoản nào.
          </div>

          <div className="donate-watch" aria-live="polite">
            {watching ? (
              <p>
                <span className="donate-pulse" aria-hidden />
                <span>Đang chờ ngân hàng báo về… Chuyển khoản xong, trang tự cập nhật.</span>
              </p>
            ) : (
              qrUrl && (
                <p>
                  Đã ngừng tự kiểm tra.{" "}
                  <button
                    type="button"
                    className="donate-link"
                    onClick={() => {
                      setWatchUntil(Date.now() + WATCH_MS);
                      void refresh();
                    }}
                  >
                    Kiểm tra lại
                  </button>
                </p>
              )
            )}
          </div>
        </section>
      </div>
      <p className="sr-only" role="status" aria-live="polite">
        {notice}
      </p>
    </div>
  );
}
