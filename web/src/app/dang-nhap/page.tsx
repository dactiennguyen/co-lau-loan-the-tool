import type { Metadata } from "next";
import { AuthShell } from "@/components/AuthShell";
import { LoginForm } from "@/components/LoginForm";
import { GAME } from "@/lib/game";
import { LOGIN_PATH } from "@/lib/session";

/** Đăng nhập trên web (`POST /api/v1/account/login`, game-server/docs/rules/public-api.md#đăng-nhập). */
export const metadata: Metadata = {
  title: `Đăng nhập | ${GAME.name}`,
  description: `Đăng nhập tài khoản ${GAME.name} để xem thông tin tài khoản và nhân vật.`,
  alternates: { canonical: LOGIN_PATH },
};

export default function LoginPage() {
  return (
    <AuthShell
      kicker="Tài khoản"
      title="Đăng nhập"
      lead="Xem thông tin tài khoản và nhân vật của bạn ngay trên web."
      art
    >
      <div className="register-card">
        <LoginForm />
      </div>
    </AuthShell>
  );
}
