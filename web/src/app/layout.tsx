import type { Metadata, Viewport } from "next";
import { Be_Vietnam_Pro, Grenze } from "next/font/google";
import { SiteProvider } from "@/components/SiteContext";
import { GAME } from "@/lib/game";
import { getSite } from "@/lib/siteServer";
import "./globals.css";

const display = Grenze({
  variable: "--font-display",
  subsets: ["latin", "vietnamese"],
  weight: ["600", "700", "800", "900"],
});

const body = Be_Vietnam_Pro({
  variable: "--font-body",
  subsets: ["latin", "vietnamese"],
  weight: ["400", "500", "600", "700"],
});

const description =
  `${GAME.name}: game nhập vai thời loạn mười hai sứ quân. Lập nhân vật, chọn một trong ba hệ Hỏa, Lôi, Thủy, kết bằng hữu dựng sứ quân và giành lấy một châu.`;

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
  themeColor: "#0e282b",
  // Trang phủ cả vùng quanh tai thỏ và vạch home của iPhone; thanh đáy và nội dung tự chừa lề bằng env(safe-area-inset-*).
  viewportFit: "cover",
};

export default async function RootLayout({ children }: LayoutProps<"/">) {
  // Cài đặt do quản trị đặt (có cache, lib/siteServer.ts): các thành phần phía dưới đọc qua `useSite()`.
  const site = await getSite();
  return (
    <html lang="vi" className={`${display.variable} ${body.variable}`}>
      <body>
        <SiteProvider site={site}>
          {children}
        </SiteProvider>
      </body>
    </html>
  );
}
