import type { Metadata } from "next";
import { AccountView } from "@/components/AccountView";
import { AuthShell } from "@/components/AuthShell";
import { GAME } from "@/lib/game";

/** Tài khoản của người đang đăng nhập (`GET /api/v1/account/me`), chỉ đọc; chưa đăng nhập thì sang /dang-nhap. */
export const metadata: Metadata = {
  title: `Tài khoản | ${GAME.name}`,
  robots: { index: false, follow: false },
};

export default function AccountPage() {
  return (
    <AuthShell kicker="Tài khoản" title="Tài khoản của bạn" lead="Tài khoản, nhân vật và Gmail của bạn. Số liệu lấy mới mỗi lần mở trang." wide>
      <AccountView />
    </AuthShell>
  );
}
