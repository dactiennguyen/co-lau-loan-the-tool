import { createBrowserRouter, Navigate, useLocation, type RouteObject } from 'react-router-dom'
import { LoginPage } from '@/pages/auth/LoginPage'
import { PlayerDetailPage } from '@/pages/players/PlayerDetailPage'
import { MENU, REDIRECTS, type MenuPage } from '@/config/pages'
import { TabbedLayout } from '@/components/PageTabs'
import { AdminLayout } from '@/layout/AdminLayout'
import { RedirectIfAuthed, RequireAuth } from './RequireAuth'

/** Đường dẫn cũ → tab mới, giữ bộ lọc trên URL. */
function Redirect({ to }: { to: string }) {
  const { search, hash } = useLocation()
  return <Navigate to={{ pathname: to, search, hash }} replace />
}

const rel = (path: string) => path.slice(1)

/** Route của một mục menu: trang một màn, hay route cha có thanh tab và mỗi tab một route con. */
function pageRoutes(p: MenuPage): RouteObject[] {
  if (p.path === '/') return p.page ? [{ index: true, element: <p.page /> }] : []
  if (!p.tabs?.length) return p.page ? [{ path: rel(p.path), element: <p.page /> }] : []
  const Shared = p.shared ? p.page : undefined
  return [
    {
      path: rel(p.path),
      // Mục `shared`: một thành phần cho mọi tab (giữ bản nháp khi chuyển tab), route con chỉ để khớp đường dẫn.
      element: Shared ? <Shared /> : <TabbedLayout page={p} />,
      children: p.tabs.map((t) => {
        const Page = t.page
        const element = Shared || !Page ? null : <Page />
        return t.path === p.path ? { index: true, element } : { path: t.path.slice(p.path.length + 1), element }
      }),
    },
  ]
}

// game-server trả index.html cho mọi đường dẫn ngoài /api/v1/admin và /swagger, nên tải lại ở trang con vẫn ra trang.
// Mọi trang (kể cả tab) dựng từ config/pages.ts; đường dẫn cũ trước khi gộp tab chuyển sang tab mới (REDIRECTS).
export const router = createBrowserRouter([
  {
    path: '/login',
    element: (
      <RedirectIfAuthed>
        <LoginPage />
      </RedirectIfAuthed>
    ),
  },
  {
    path: '/',
    element: (
      <RequireAuth>
        <AdminLayout />
      </RequireAuth>
    ),
    children: [
      ...MENU.flatMap((g) => g.pages.flatMap(pageRoutes)),
      { path: 'players/:id', element: <PlayerDetailPage /> },
      ...Object.entries(REDIRECTS).map(([from, to]) => ({ path: rel(from), element: <Redirect to={to} /> })),
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])
