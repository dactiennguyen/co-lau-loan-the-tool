import type { Metadata, Viewport } from "next";
import { Be_Vietnam_Pro, Phudu } from "next/font/google";
import { FloatingSocial } from "@/components/FloatingSocial";
import { GAME } from "@/lib/game";
import "./globals.css";

const display = Phudu({
  variable: "--font-display",
  subsets: ["latin", "vietnamese"],
  weight: ["600", "800", "900"],
});

const body = Be_Vietnam_Pro({
  variable: "--font-body",
  subsets: ["latin", "vietnamese"],
  weight: ["400", "500", "600", "700"],
});

const description =
  "Anh Hùng Loạn Thế: nhập vai kiếm hiệp miễn phí, không nạp tiền, đánh trận bằng bàn xếp kim cương. Ba hệ Hỏa, Lôi, Thủy, 13 vùng đất, boss thế giới và boss bản đồ.";

export const metadata: Metadata = {
  // Đặt NEXT_PUBLIC_SITE_URL khi triển khai để ảnh chia sẻ (Open Graph) có địa chỉ tuyệt đối đúng.
  metadataBase: new URL(process.env.NEXT_PUBLIC_SITE_URL ?? "http://localhost:3000"),
  title: `${GAME.name} | ${GAME.tagline}`,
  description,
  openGraph: {
    title: GAME.name,
    description,
    type: "website",
    locale: "vi_VN",
    images: [{ url: "/og.jpg", width: 1200, height: 630, alt: GAME.name }],
  },
};

export const viewport: Viewport = {
  themeColor: "#1a1538",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="vi" className={`${display.variable} ${body.variable}`}>
      <body>
        {children}
        <FloatingSocial />
      </body>
    </html>
  );
}
