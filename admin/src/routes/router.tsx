import { lazy, Suspense } from 'react'
import { createBrowserRouter, Navigate, useLocation, type RouteObject } from 'react-router-dom'
import { PageFallback } from '@/components/PageFallback'
import { MENU, REDIRECTS, type MenuPage } from '@/config/pages'
import { RequirePerm } from './RequirePerm'
import { TabbedLayout } from '@/components/PageTabs'
import { AdminLayout } from '@/layout/AdminLayout'
import { RedirectIfAuthed, RequireAuth } from './RequireAuth'

// Tải khi mở, như các trang của config/pages.ts.
const LoginPage = lazy(() => import('@/pages/auth/LoginPage').then((m) => ({ default: m.LoginPage })))
const PlayerDetailPage = lazy(() => import('@/pages/players/PlayerDetailPage').then((m) => ({ default: m.PlayerDetailPage })))
const ClanDetailPage = lazy(() => import('@/pages/clans/ClanDetailPage').then((m) => ({ default: m.ClanDetailPage })))

/** Đường dẫn cũ → tab mới, giữ bộ lọc trên URL. */
function Redirect({ to }: { to: string }) {
  const { search, hash } = useLocation()
  return <Navigate to={{ pathname: to, search, hash }} replace />
}

const rel = (path: string) => path.slice(1)

/**
 * Route của một mục menu: trang một màn, hay route cha có thanh tab và mỗi tab một route con. Mỗi trang, mỗi tab bọc
 * `RequirePerm` theo quyền xem trong config/pages.ts: mở thẳng đường dẫn không có quyền thì ra "Không có quyền".
 */
function pageRoutes(p: MenuPage): RouteObject[] {
  if (p.path === '/')
    return p.page
      ? [
          {
            index: true,
            element: (
              <RequirePerm need={p.perm} home>
                <p.page />
              </RequirePerm>
            ),
          },
        ]
      : []
  if (!p.tabs?.length)
    return p.page
      ? [
          {
            path: rel(p.path),
            element: (
              <RequirePerm need={p.perm}>
                <p.page />
              </RequirePerm>
            ),
          },
        ]
      : []
  const Shared = p.shared ? p.page : undefined
  return [
    {
      path: rel(p.path),
      // Mục `shared`: một thành phần cho mọi tab (giữ bản nháp khi chuyển tab), route con chỉ để khớp đường dẫn; các tab
      // của mục này dùng chung quyền của mục.
      element: Shared ? (
        <RequirePerm need={p.perm}>
          <Shared />
        </RequirePerm>
      ) : (
        <TabbedLayout page={p} />
      ),
      children: p.tabs.map((t) => {
        const Page = t.page
        const element =
          Shared || !Page ? null : (
            <RequirePerm need={t.perm ?? p.perm}>
              <Page />
            </RequirePerm>
          )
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
        <Suspense fallback={<PageFallback />}>
          <LoginPage />
        </Suspense>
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
      {
        path: 'players/:id',
        element: (
          <RequirePerm need="watch.view">
            <PlayerDetailPage />
          </RequirePerm>
        ),
      },
      {
        path: 'clans/:id',
        element: (
          <RequirePerm need="watch.view">
            <ClanDetailPage />
          </RequirePerm>
        ),
      },
      ...Object.entries(REDIRECTS).map(([from, to]) => ({ path: rel(from), element: <Redirect to={to} /> })),
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])
