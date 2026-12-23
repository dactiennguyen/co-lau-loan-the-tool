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
  description: `Đặt lại mật khẩu ${GAME.name} bằng mã gửi về Gmail của tài khoản.`,
  alternates: { canonical: FORGOT_PATH },
};

export default function ForgotPage() {
  return (
    <AuthShell
      kicker="Tài khoản"
      title="Quên mật khẩu"
      lead="Mã 6 số sẽ gửi về Gmail của tài khoản. Nhập mã rồi đặt mật khẩu mới, dùng chung cho game và web."
    >
      <div className="register-card">
        <ForgotForm />
      </div>
    </AuthShell>
  );
}
