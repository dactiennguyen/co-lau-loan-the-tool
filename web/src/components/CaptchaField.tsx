"use client";

import type { RefObject } from "react";
import { FieldError } from "@/components/FormBits";
import { normalizeCaptcha, type Captcha } from "@/lib/account";

/**
 * Ô mã xác nhận (ảnh, ô nhập, nút Đổi mã) của form đăng ký và đăng nhập. Chỉ dựng khi server bắt nhập mã
 * (`toCaptcha` / `toLoginCaptcha` khác `null`).
 */
export function CaptchaField({
  id,
  captcha,
  answer,
  onAnswer,
  error,
  loading,
  sending,
  onRefresh,
  inputRef,
}: {
  id: string;
  captcha: Captcha;
  answer: string;
  /** Đáp án đã chuẩn hoá (in hoa, bỏ khoảng trắng, cắt theo số ký tự). */
  onAnswer: (v: string) => void;
  error: string;
  /** Đang xin ảnh mới. */
  loading: boolean;
  sending: boolean;
  onRefresh: () => void;
  inputRef: RefObject<HTMLInputElement | null>;
}) {
  return (
    <div className={`field captcha-field${error ? " has-error" : ""}`}>
      <div className="captcha-label">
        <label htmlFor={`${id}-captcha`}>Mã xác nhận</label>
        <button
          type="button"
          className="captcha-refresh"
          onClick={onRefresh}
          disabled={sending || loading}
          aria-controls={`${id}-captcha-img`}
        >
          <svg
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2.4"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden
            className={loading ? "is-spinning" : undefined}
          >
            <path d="M20 11a8 8 0 1 0-2.3 5.7" />
            <path d="M20 4v7h-7" />
          </svg>
          Đổi mã
        </button>
      </div>
      <div className="captcha-row">
        {/* eslint-disable-next-line @next/next/no-img-element -- ảnh data URL của server, hiện đúng cỡ gốc */}
        <img
          id={`${id}-captcha-img`}
          className={`captcha-img${loading ? " is-loading" : ""}`}
          src={captcha.image}
          height={60}
          alt="Ảnh mã xác nhận"
          draggable={false}
        />
        <input
          id={`${id}-captcha`}
          ref={inputRef}
          name="captcha"
          type="text"
          className="captcha-input"
          inputMode="text"
          autoComplete="off"
          autoCapitalize="characters"
          autoCorrect="off"
          spellCheck={false}
          maxLength={captcha.length}
          placeholder={"•".repeat(captcha.length)}
          value={answer}
          onChange={(e) => onAnswer(normalizeCaptcha(e.target.value).slice(0, captcha.length))}
          onPaste={(e) => {
            // Dán "K7R PX": bỏ khoảng trắng trước khi cắt theo số ký tự (maxLength cắt cả khoảng trắng).
            e.preventDefault();
            onAnswer(normalizeCaptcha(answer + e.clipboardData.getData("text")).slice(0, captcha.length));
          }}
          aria-required="true"
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `${id}-captcha-err` : `${id}-captcha-hint`}
          readOnly={sending}
        />
      </div>
      {error ? (
        <FieldError id={`${id}-captcha-err`} text={error} />
      ) : (
        <p id={`${id}-captcha-hint`} className="field-hint">
          Nhập {captcha.length} ký tự trong ảnh, không phân biệt hoa thường.
        </p>
      )}
    </div>
  );
}
