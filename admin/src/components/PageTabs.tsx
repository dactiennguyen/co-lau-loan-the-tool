import type { ReactNode } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Tabs } from 'antd'
import type { MenuPage } from '@/config/pages'

/** Tab đang mở của một mục có tab: khớp dài nhất với đường dẫn, không khớp thì tab đầu. */
export function activeTab(page: MenuPage, pathname: string): string {
  const tabs = page.tabs ?? []
  const hit = tabs
    .filter((t) => pathname === t.path || pathname.startsWith(`${t.path}/`))
    .sort((a, b) => b.path.length - a.path.length)[0]
  return (hit ?? tabs[0])?.path ?? page.path
}

/**
 * Thanh tab của một mục gộp (config/pages.ts): mỗi tab một đường dẫn, bấm tab là chuyển trang (link, nút Lùi giữ tab;
 * chuyển tab bỏ bộ lọc `?…` của tab cũ). `labels` thay nhãn của tab (thêm thẻ "nháp").
 */
export function PageTabs({ page, labels }: { page: MenuPage; labels?: Record<string, ReactNode> }) {
  const navigate = useNavigate()
  const { pathname } = useLocation()
  return (
    <Tabs
      activeKey={activeTab(page, pathname)}
      onChange={(path) => navigate(path)}
      items={(page.tabs ?? []).map((t) => ({ key: t.path, label: labels?.[t.path] ?? t.label }))}
      style={{ marginBottom: 4 }}
    />
  )
}

/** Route cha của mục có tab: thanh tab rồi trang của tab (route con). */
export function TabbedLayout({ page }: { page: MenuPage }) {
  return (
    <>
      <PageTabs page={page} />
      <Outlet />
    </>
  )
}
