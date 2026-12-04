import type { Metadata } from "next";
import Link from "next/link";
import { AuthShell } from "@/components/AuthShell";
import { RegisterForm } from "@/components/RegisterForm";
import { GAME, PRIVACY_PATH, REGISTER_PATH } from "@/lib/game";
import { LOGIN_PATH } from "@/lib/session";

/**
 * Đăng ký tài khoản game trên web: form gọi API công khai của game-server (`POST /api/v1/account/register`,
 * game-server/docs/rules/public-api.md), cùng luật và câu báo với form đăng ký trong game.
 */
export const metadata: Metadata = {
  title: `Đăng ký tài khoản | ${GAME.name}`,
  description: `Tạo tài khoản ${GAME.name} ngay trên web, rồi tải game và đăng nhập trên Android, iOS, Windows hay macOS.`,
  alternates: { canonical: REGISTER_PATH },
};

export default function RegisterPage() {
  return (
    <AuthShell
      kicker="Tài khoản"
      title="Đăng ký tài khoản"
      lead="Tạo tài khoản ngay trên web, rồi tải game và đăng nhập. Một tài khoản dùng chung cho mọi nền tảng, miễn phí hoàn toàn."
      art
    >
      <div className="register-card">
        <RegisterForm />
        <p className="auth-switch">
          Đã có tài khoản? <Link href={LOGIN_PATH}>Đăng nhập</Link>
        </p>
        <p className="register-legal">
          Bằng việc tạo tài khoản, bạn đồng ý với <Link href={PRIVACY_PATH}>Chính sách quyền riêng tư</Link>. Ban quản trị không bao
          giờ hỏi mật khẩu của bạn.
        </p>
      </div>
    </AuthShell>
  );
}
