import Link from "next/link";
import { DONATE_PATH } from "@/lib/donate";

/**
 * Nút Donate có hiệu ứng (tim đập, vệt sáng lướt qua; tắt khi người dùng chọn giảm chuyển động). Dùng ở thanh đầu trang
 * (`size="sm"`) và đầu trang Tài khoản. Chưa đăng nhập thì /ung-ho tự chuyển sang Đăng nhập rồi quay lại.
 */
export function DonateButton({
  size = "md",
  className,
  onClick,
}: {
  size?: "sm" | "md";
  className?: string;
  onClick?: () => void;
}) {
  return (
    <Link href={DONATE_PATH} className={`donate-cta is-${size}${className ? ` ${className}` : ""}`} onClick={onClick}>
      <svg viewBox="0 0 24 24" aria-hidden className="donate-cta-heart">
        <path
          d="M12 20.6 4.3 13a4.9 4.9 0 0 1 0-7 5 5 0 0 1 7 0l.7.7.7-.7a5 5 0 0 1 7 0 4.9 4.9 0 0 1 0 7L12 20.6Z"
          fill="currentColor"
        />
      </svg>
      Donate
    </Link>
  );
}
