import { Suspense, type ReactNode } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Tabs } from 'antd'
import { visibleTabs, type MenuPage, type PageTab } from '@/config/pages'
import { usePerms } from '@/hooks/usePerms'
import { PageFallback } from './PageFallback'

/** Tab đang mở của một mục có tab: khớp dài nhất với đường dẫn, không khớp thì tab đầu. */
export function activeTab(page: MenuPage, pathname: string): string {
  const tabs = page.tabs ?? []
  const hit = tabs.filter((t) => pathname === t.path || pathname.startsWith(`${t.path}/`)).sort((a, b) => b.path.length - a.path.length)[0]
  return (hit ?? tabs[0])?.path ?? page.path
}

/**
 * Thanh tab của một mục gộp (config/pages.ts): mỗi tab một đường dẫn, bấm tab là chuyển trang (link, nút Lùi giữ tab;
 * chuyển tab bỏ bộ lọc `?…` của tab cũ). `labels` thay nhãn của tab (thêm thẻ "nháp"). Tab không có quyền xem bị ẩn.
 * Tab có `group` thì hai tầng: hàng tab lớn theo nhóm (bấm là sang tab đầu của nhóm; `groupLabels` thay nhãn nhóm), dưới
 * là tab nhỏ của nhóm đang mở.
 */
export function PageTabs({ page, labels, groupLabels }: { page: MenuPage; labels?: Record<string, ReactNode>; groupLabels?: Record<string, ReactNode> }) {
  const navigate = useNavigate()
  const { pathname } = useLocation()
  // Tab không có quyền xem thì ẩn (mở thẳng đường dẫn của nó vẫn ra "Không có quyền").
  const tabs = visibleTabs(page, usePerms())
  const active = activeTab(page, pathname)
  const item = (t: PageTab) => ({ key: t.path, label: labels?.[t.path] ?? t.label })
  if (!tabs.some((t) => t.group)) return <Tabs activeKey={active} onChange={(path) => navigate(path)} items={tabs.map(item)} style={{ marginBottom: 4 }} />
  const groups = [...new Set(tabs.map((t) => t.group ?? t.label))]
  const groupOf = (t: PageTab) => t.group ?? t.label
  const current = groupOf(tabs.find((t) => t.path === active) ?? tabs[0])
  const inGroup = tabs.filter((t) => groupOf(t) === current)
  return (
    <>
      <Tabs
        activeKey={current}
        onChange={(g) => navigate(tabs.find((t) => groupOf(t) === g)!.path)}
        items={groups.map((g) => ({ key: g, label: groupLabels?.[g] ?? g }))}
        style={{ marginBottom: inGroup.length > 1 ? 0 : 4 }}
      />
      {inGroup.length > 1 && <Tabs type="card" size="small" activeKey={active} onChange={(path) => navigate(path)} items={inGroup.map(item)} style={{ marginBottom: 4 }} />}
    </>
  )
}

/** Route cha của mục có tab: thanh tab rồi trang của tab (route con). */
export function TabbedLayout({ page }: { page: MenuPage }) {
  return (
    <>
      <PageTabs page={page} />
      {/* Chờ trang của tab thì thanh tab vẫn hiện. */}
      <Suspense fallback={<PageFallback />}>
        <Outlet />
      </Suspense>
    </>
  )
}
