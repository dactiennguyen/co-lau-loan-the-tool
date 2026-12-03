import { createBrowserRouter, Navigate } from 'react-router-dom'
import { LoginPage } from '@/pages/auth/LoginPage'
import { DashboardPage } from '@/pages/dashboard/DashboardPage'
import { PlayersPage } from '@/pages/players/PlayersPage'
import { PlayerDetailPage } from '@/pages/players/PlayerDetailPage'
import { StuckQuestsPage } from '@/pages/quests/StuckQuestsPage'
import { MailPage } from '@/pages/mail/MailPage'
import { AnnouncePage } from '@/pages/announce/AnnouncePage'
import { MarketPage } from '@/pages/market/MarketPage'
import { BossesPage } from '@/pages/bosses/BossesPage'
import { MapBossesPage } from '@/pages/bosses/MapBossesPage'
import { AdminAccountsPage } from '@/pages/admin-accounts/AdminAccountsPage'
import { EventsPage } from '@/pages/events/EventsPage'
import { SimPage } from '@/pages/sim/SimPage'
import { DropsPage } from '@/pages/drops/DropsPage'
import { ShopsPage } from '@/pages/shops/ShopsPage'
import { SmithPage } from '@/pages/smith/SmithPage'
import { CraftsPage } from '@/pages/crafts/CraftsPage'
import { LuckyFlipPage } from '@/pages/lucky/LuckyFlipPage'
import { WelfarePage } from '@/pages/welfare/WelfarePage'
import { DailyPage } from '@/pages/daily/DailyPage'
import { AuditLogsPage } from '@/pages/audit-logs/AuditLogsPage'
import { DropStatsPage } from '@/pages/stats/DropStatsPage'
import { OpsMetricsPage } from '@/pages/stats/OpsMetricsPage'
import { GiftCodesPage } from '@/pages/gift-codes/GiftCodesPage'
import { RankingPage } from '@/pages/ranking/RankingPage'
import { MobsPage } from '@/pages/mobs/MobsPage'
import { MapsPage } from '@/pages/world/MapsPage'
import { QuestsPage } from '@/pages/world/QuestsPage'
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
      { path: 'quests/stuck', element: <StuckQuestsPage /> },
      { path: 'mail', element: <MailPage /> },
      { path: 'announce', element: <AnnouncePage /> },
      { path: 'market', element: <MarketPage /> },
      { path: 'bosses', element: <BossesPage /> },
      { path: 'map-bosses', element: <MapBossesPage /> },
      { path: 'admin-accounts', element: <AdminAccountsPage /> },
      { path: 'events', element: <EventsPage /> },
      { path: 'sim', element: <SimPage /> },
      { path: 'drops', element: <DropsPage /> },
      { path: 'shops', element: <ShopsPage /> },
      { path: 'smith', element: <SmithPage /> },
      { path: 'crafts', element: <CraftsPage /> },
      { path: 'lucky-flip', element: <LuckyFlipPage /> },
      { path: 'welfare', element: <WelfarePage /> },
      { path: 'daily', element: <DailyPage /> },
      { path: 'mobs', element: <MobsPage /> },
      { path: 'quests', element: <QuestsPage /> },
      { path: 'maps', element: <MapsPage /> },
      { path: 'gift-codes', element: <GiftCodesPage /> },
      { path: 'ranking', element: <RankingPage /> },
      { path: 'stats/ops', element: <OpsMetricsPage /> },
      { path: 'stats/drops', element: <DropStatsPage /> },
      { path: 'audit-logs', element: <AuditLogsPage /> },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])
