"use client";

import { useEffect, useState } from "react";

/* Phần dùng chung của form có mã gửi qua Gmail (Quên mật khẩu, thẻ Gmail ở trang Tài khoản). */

/** Giây còn lại tới lúc được xin mã lại; đếm theo mốc giờ nên không trôi khi thẻ ở nền. */
export function useCountdown() {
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

export function FieldError({ id, text }: { id: string; text: string }) {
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
