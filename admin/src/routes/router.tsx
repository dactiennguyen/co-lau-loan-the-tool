import { createBrowserRouter, Navigate } from 'react-router-dom'
import { LoginPage } from '@/pages/auth/LoginPage'
import { DashboardPage } from '@/pages/dashboard/DashboardPage'
import { PlayersPage } from '@/pages/players/PlayersPage'
import { PlayerDetailPage } from '@/pages/players/PlayerDetailPage'
import { StuckQuestsPage } from '@/pages/quests/StuckQuestsPage'
import { MailPage } from '@/pages/mail/MailPage'
import { AnnouncePage } from '@/pages/announce/AnnouncePage'
import { MarketPage } from '@/pages/market/MarketPage'
import { AdminAccountsPage } from '@/pages/admin-accounts/AdminAccountsPage'
import { SimPage } from '@/pages/sim/SimPage'
import { AuditLogsPage } from '@/pages/audit-logs/AuditLogsPage'
import { DropStatsPage } from '@/pages/stats/DropStatsPage'
import { OpsMetricsPage } from '@/pages/stats/OpsMetricsPage'
import { EconomyPage } from '@/pages/stats/EconomyPage'
import { MarketPricesPage } from '@/pages/stats/MarketPricesPage'
import { ScheduledAnnouncementsPage } from '@/pages/announce/ScheduledAnnouncementsPage'
import { ActionLogPage } from '@/pages/stats/ActionLogPage'
import { LoginLogPage } from '@/pages/stats/LoginLogPage'
import { RankingPage } from '@/pages/ranking/RankingPage'
import { ConfigOverviewPage } from '@/pages/config/ConfigOverviewPage'
import { AlertsPage } from '@/pages/alerts/AlertsPage'
import { CONFIG_PAGES } from '@/config/pages'
import { AdminLayout } from '@/layout/AdminLayout'
import { RedirectIfAuthed, RequireAuth } from './RequireAuth'

// game-server trả index.html cho mọi đường dẫn ngoài /api/v1/admin và /swagger, nên tải lại ở trang con vẫn ra trang.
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
      { index: true, element: <DashboardPage /> },
      { path: 'players', element: <PlayersPage /> },
      { path: 'players/:id', element: <PlayerDetailPage /> },
      { path: 'alerts', element: <AlertsPage /> },
      { path: 'quests/stuck', element: <StuckQuestsPage /> },
      { path: 'mail', element: <MailPage /> },
      { path: 'announce', element: <AnnouncePage /> },
      { path: 'announce/scheduled', element: <ScheduledAnnouncementsPage /> },
      { path: 'market', element: <MarketPage /> },
      { path: 'admin-accounts', element: <AdminAccountsPage /> },
      { path: 'sim', element: <SimPage /> },
      { path: 'config', element: <ConfigOverviewPage /> },
      // Các màn cấu hình game: dựng từ config/pages.ts (một dòng mỗi màn), đường dẫn giữ nguyên như trước.
      ...CONFIG_PAGES.map(({ path, page: Page }) => ({ path: path.slice(1), element: <Page /> })),
      { path: 'ranking', element: <RankingPage /> },
      { path: 'stats/ops', element: <OpsMetricsPage /> },
      { path: 'stats/drops', element: <DropStatsPage /> },
      { path: 'stats/economy', element: <EconomyPage /> },
      { path: 'stats/market', element: <MarketPricesPage /> },
      { path: 'stats/actions', element: <ActionLogPage /> },
      { path: 'stats/logins', element: <LoginLogPage /> },
      { path: 'audit-logs', element: <AuditLogsPage /> },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])
