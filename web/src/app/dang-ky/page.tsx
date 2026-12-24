import type { Metadata } from "next";
import Link from "next/link";
import { AuthShell } from "@/components/AuthShell";
import { RegisterForm } from "@/components/RegisterForm";
import { GAME, PRIVACY_PATH, REGISTER_PATH } from "@/lib/game";
import { LOGIN_PATH } from "@/lib/session";
import { getSite } from "@/lib/siteServer";

/**
 * Đăng ký tài khoản game trên web: form gọi API công khai của game-server (`POST /api/v1/account/register`,
 * game-server/docs/rules/public-api.md), cùng luật và câu báo với form đăng ký trong game.
 */
export const metadata: Metadata = {
  title: `Đăng ký tài khoản | ${GAME.name}`,
  description: `Lập tài khoản ${GAME.name} trên web, dùng để đăng nhập game trên Android, iOS, Windows và macOS.`,
  alternates: { canonical: REGISTER_PATH },
};

export default async function RegisterPage() {
  const site = await getSite();
  // Quản trị đóng Đăng ký trên web (API cũng từ chối): không vẽ form, chỉ đường lập tài khoản trong game.
  if (!site.register) {
    return (
      <AuthShell kicker="Tài khoản" title="Đăng ký tài khoản" lead="Đăng ký trên web đang tạm đóng.">
        <div className="register-card">
          <div className="auth-info is-warn" role="status">
            <p>Đăng ký trên web đang tạm đóng. Bạn vẫn lập được tài khoản ngay ở màn đăng nhập của game.</p>
          </div>
          <div className="register-done-actions closed-actions">
            {site.login && (
              <Link href={LOGIN_PATH} className="btn-ghost">
                Đăng nhập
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
      title="Đăng ký tài khoản"
      lead="Lập tài khoản ở đây rồi vào game đăng nhập. Một tài khoản chơi được trên mọi nền tảng."
    >
      <div className="register-card">
        <RegisterForm />
        {site.login && (
          <p className="auth-switch">
            Đã có tài khoản? <Link href={LOGIN_PATH}>Đăng nhập</Link>
          </p>
        )}
        <p className="register-legal">
          Bằng việc tạo tài khoản, bạn đồng ý với <Link href={PRIVACY_PATH}>Chính sách quyền riêng tư</Link>. Ban quản trị không bao
          giờ hỏi mật khẩu của bạn.
        </p>
      </div>
    </AuthShell>
  );
}
