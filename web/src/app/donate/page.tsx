import type { Metadata } from "next";
import { AuthShell } from "@/components/AuthShell";
import { DonateView } from "@/components/DonateView";
import { GAME } from "@/lib/game";
import { DONATE_PATH } from "@/lib/donate";

/**
 * Donate cho game (`GET /api/v1/donate/config`, `/donate/mine`, game-server/docs/rules/public-api.md#ủng-hộ): cần đăng nhập
 * vì nội dung chuyển khoản có tên tài khoản; chưa đăng nhập thì sang /dang-nhap?next=/donate.
 */
export const metadata: Metadata = {
  title: `Donate | ${GAME.name}`,
  description: `Donate cho ${GAME.name}: chung tay duy trì máy chủ và nội dung mới cho game.`,
  alternates: { canonical: DONATE_PATH },
  robots: { index: false, follow: false },
};

export default function DonatePage() {
  return (
    <AuthShell
      kicker="Donate"
      title="Donate cho game"
      lead={`${GAME.name} là dự án phi thương mại. Nếu bạn quý game, một lần donate tự nguyện giúp nhóm duy trì máy chủ và làm thêm nội dung mới.`}
      wide
    >
      <DonateView />
    </AuthShell>
  );
}
