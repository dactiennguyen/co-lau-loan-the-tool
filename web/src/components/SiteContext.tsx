"use client";

import { createContext, useContext } from "react";
import { DEFAULT_SITE, type Site } from "@/lib/site";

const Ctx = createContext<Site>(DEFAULT_SITE);

/** Đưa cài đặt trang web (đọc ở server, `getSite`) xuống mọi thành phần chạy trong trình duyệt. */
export function SiteProvider({ site, children }: { site: Site; children: React.ReactNode }) {
  return <Ctx.Provider value={site}>{children}</Ctx.Provider>;
}

/** Cài đặt trang web đang chạy: có Đăng nhập, Đăng ký, nút tải không; link tải, link cộng đồng; thông báo. */
export function useSite(): Site {
  return useContext(Ctx);
}
