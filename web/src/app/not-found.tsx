import type { Metadata } from "next";
import Link from "next/link";
import { AuthShell } from "@/components/AuthShell";
import { GAME } from "@/lib/game";

/** Trang 404 của cả web: cùng khung với các trang tài khoản, một nút về trang chủ. */
export const metadata: Metadata = {
  title: `Không tìm thấy trang | ${GAME.name}`,
};

export default function NotFound() {
  return (
    <AuthShell kicker="Lạc đường" title="Không tìm thấy trang" lead="Đường dẫn này không có trên web, hoặc trang đã được gỡ.">
      <div className="register-card not-found">
        <p>Bạn có thể quay về trang chủ rồi đi tiếp từ đó.</p>
        <Link href="/" className="btn-gold">
          Về trang chủ
        </Link>
      </div>
    </AuthShell>
  );
}
