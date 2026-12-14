import type { Metadata } from "next";
import { AuthShell } from "@/components/AuthShell";
import { ForgotForm } from "@/components/ForgotForm";
import { GAME } from "@/lib/game";
import { FORGOT_PATH } from "@/lib/session";

/**
 * Quên mật khẩu: mã 6 số gửi tới Gmail của tài khoản (`GET`/`POST /api/v1/account/forgot`), rồi đặt mật khẩu mới
 * (`POST /api/v1/account/reset`), game-server/docs/rules/public-api.md.
 */
export const metadata: Metadata = {
  title: `Quên mật khẩu | ${GAME.name}`,
  description: `Lấy lại mật khẩu tài khoản ${GAME.name} bằng mã gửi tới Gmail đã đăng ký.`,
  alternates: { canonical: FORGOT_PATH },
};

export default function ForgotPage() {
  return (
    <AuthShell
      kicker="Tài khoản"
      title="Quên mật khẩu"
      lead="Nhận mã 6 số qua Gmail đã đăng ký của tài khoản, rồi đặt mật khẩu mới. Mật khẩu mới dùng cho cả web và game."
      art
    >
      <div className="register-card">
        <ForgotForm />
      </div>
    </AuthShell>
  );
}
