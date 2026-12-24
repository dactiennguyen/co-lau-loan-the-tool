import type { Metadata } from "next";
import Link from "next/link";
import { AuthShell } from "@/components/AuthShell";
import { LoginForm } from "@/components/LoginForm";
import { GAME, REGISTER_PATH } from "@/lib/game";
import { LOGIN_PATH } from "@/lib/session";
import { getSite } from "@/lib/siteServer";

/** Đăng nhập trên web (`POST /api/v1/account/login`, game-server/docs/rules/public-api.md#đăng-nhập). */
export const metadata: Metadata = {
  title: `Đăng nhập | ${GAME.name}`,
  description: `Đăng nhập ${GAME.name} trên web để xem tài khoản và nhân vật của bạn.`,
  alternates: { canonical: LOGIN_PATH },
};

export default async function LoginPage() {
  const site = await getSite();
  // Quản trị đóng Đăng nhập trên web (API cũng từ chối): không vẽ form.
  if (!site.login) {
    return (
      <AuthShell kicker="Tài khoản" title="Đăng nhập" lead="Đăng nhập trên web đang tạm đóng.">
        <div className="register-card">
          <div className="auth-info is-warn" role="status">
            <p>Đăng nhập trên web đang tạm đóng. Tài khoản của bạn vẫn đăng nhập trong game như thường.</p>
          </div>
          <div className="register-done-actions closed-actions">
            {site.register && (
              <Link href={REGISTER_PATH} className="btn-ghost">
                Đăng ký
              </Link>
            )}
            <Link href="/" className="btn-gold">
              Về trang chủ
            </Link>
          </div>
        </div>
      </AuthShell>
    );
  }
  return (
    <AuthShell
      kicker="Tài khoản"
      title="Đăng nhập"
      lead="Đăng nhập để xem tài khoản và nhân vật của bạn."
    >
      <div className="register-card">
        <LoginForm />
      </div>
    </AuthShell>
  );
}
