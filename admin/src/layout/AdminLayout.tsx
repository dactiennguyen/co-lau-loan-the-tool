import { cloneElement, useState, type CSSProperties, type ReactElement } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { App, Avatar, Badge, Button, Drawer, Dropdown, Grid, Layout, Menu, Space, Tag, Typography } from 'antd'
import {
  AlertOutlined,
  AppstoreOutlined,
  AuditOutlined,
  BarChartOutlined,
  BugOutlined,
  ControlOutlined,
  DollarOutlined,
  ExperimentOutlined,
  FieldTimeOutlined,
  KeyOutlined,
  LineChartOutlined,
  LoginOutlined,
  LogoutOutlined,
  MenuOutlined,
  MailOutlined,
  NotificationOutlined,
  SafetyOutlined,
  ShopOutlined,
  StockOutlined,
  ThunderboltOutlined,
  TeamOutlined,
  TrophyOutlined,
  UserOutlined,
} from '@ant-design/icons'
import { CONFIG_GROUPS, CONFIG_PAGES } from '@/config/pages'
import { useAdminLogout } from '@/hooks/useAuthQueries'
import { ChangePasswordModal } from '@/components/ChangePasswordModal'
import { useStatus } from '@/hooks/useStatusQueries'
import { useAlertCounts } from '@/hooks/useAlertCounts'
import { useAuthStore } from '@/store/authStore'
import { env } from '@/config/env'
import { formatCount, formatUptime } from '@/lib/format'
import { BRAND, MENU_TONES, tint } from '@/theme'

const { Sider, Header, Content } = Layout

const MENU_ITEMS = [
  {
    type: 'group' as const,
    label: 'Theo dõi',
    children: [
      { key: '/', icon: <AppstoreOutlined />, label: 'Tổng quan' },
      { key: '/players', icon: <TeamOutlined />, label: 'Người chơi' },
      { key: '/alerts', icon: <AlertOutlined />, label: 'Cảnh báo' },
      { key: '/quests/stuck', icon: <BugOutlined />, label: 'Nhiệm vụ kẹt' },
      { key: '/ranking', icon: <TrophyOutlined />, label: 'Bảng xếp hạng' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Lệnh',
    children: [
      { key: '/mail', icon: <MailOutlined />, label: 'Gửi thư' },
      { key: '/announce', icon: <NotificationOutlined />, label: 'Thông báo' },
      { key: '/announce/scheduled', icon: <FieldTimeOutlined />, label: 'Thông báo hẹn giờ' },
      { key: '/market', icon: <ShopOutlined />, label: 'Chợ trời' },
    ],
  },
  // Cấu hình game: công cụ chung, rồi các nhóm theo phần của game, đọc từ config/pages.ts.
  {
    type: 'group' as const,
    label: 'Cấu hình game',
    children: [
      { key: '/config', icon: <ControlOutlined />, label: 'Tổng quan cấu hình' },
      { key: '/sim', icon: <ExperimentOutlined />, label: 'Mô phỏng trận' },
    ],
  },
  ...CONFIG_GROUPS.map((g) => ({
    type: 'group' as const,
    label: g.label,
    children: CONFIG_PAGES.filter((p) => p.group === g.id).map((p) => ({ key: p.path, icon: <p.icon />, label: p.label })),
  })),
  {
    type: 'group' as const,
    label: 'Nhật ký',
    children: [
      { key: '/stats/ops', icon: <LineChartOutlined />, label: 'Số liệu vận hành' },
      { key: '/stats/drops', icon: <BarChartOutlined />, label: 'Thống kê rơi' },
      { key: '/stats/economy', icon: <DollarOutlined />, label: 'Dòng tiền' },
      { key: '/stats/market', icon: <StockOutlined />, label: 'Giá Chợ trời' },
      { key: '/stats/actions', icon: <ThunderboltOutlined />, label: 'Lịch sử đập, mở' },
      { key: '/stats/logins', icon: <LoginOutlined />, label: 'Lịch sử đăng nhập' },
      { key: '/audit-logs', icon: <AuditOutlined />, label: 'Lịch sử thao tác' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Hệ thống',
    children: [{ key: '/admin-accounts', icon: <SafetyOutlined />, label: 'Tài khoản quản trị' }],
  },
]

// Icon mỗi nhóm menu một màu (MENU_TONES): nhóm cố định theo nhãn, nhóm cấu hình theo id của config/pages.ts.
const GROUP_TONES: Record<string, string> = {
  'Theo dõi': MENU_TONES.watch,
  'Lệnh': MENU_TONES.commands,
  'Cấu hình game': MENU_TONES.config,
  ...Object.fromEntries(CONFIG_GROUPS.map((g) => [g.label, MENU_TONES[g.id]])),
  'Nhật ký': MENU_TONES.logs,
  'Hệ thống': MENU_TONES.system,
}

const TONED_MENU = MENU_ITEMS.map((g) => ({
  ...g,
  children: g.children.map((c) => ({
    ...c,
    icon: cloneElement(c.icon as ReactElement<{ style?: CSSProperties }>, {
      style: { color: GROUP_TONES[g.label] ?? BRAND.textMuted },
    }),
  })),
}))

const LEAF_KEYS = MENU_ITEMS.flatMap((g) => g.children.map((c) => c.key))

const PAGE_TITLES: Record<string, string> = {
  '/': 'Tổng quan',
  '/players': 'Người chơi',
  '/alerts': 'Cảnh báo bất thường',
  '/quests/stuck': 'Nhiệm vụ kẹt',
  '/mail': 'Gửi thư',
  '/announce': 'Thông báo cả server',
  '/announce/scheduled': 'Thông báo hẹn giờ',
  '/market': 'Chợ trời',
  '/config': 'Tổng quan cấu hình',
  '/sim': 'Mô phỏng trận',
  ...Object.fromEntries(CONFIG_PAGES.map((p) => [p.path, p.title ?? p.label])),
  '/ranking': 'Bảng xếp hạng',
  '/stats/ops': 'Số liệu vận hành',
  '/stats/drops': 'Thống kê rơi',
  '/stats/economy': 'Dòng tiền server',
  '/stats/market': 'Giá Chợ trời',
  '/stats/actions': 'Lịch sử đập, mở',
  '/stats/logins': 'Lịch sử đăng nhập',
  '/audit-logs': 'Lịch sử thao tác',
  '/admin-accounts': 'Tài khoản quản trị',
}

export function AdminLayout() {
  const { message } = App.useApp()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  // Điện thoại (< 576 px): không có cột menu, menu mở thành ngăn kéo đè lên trang (không bóp nội dung).
  // Lần vẽ đầu `screens` còn rỗng: coi như máy tính cho tới khi biết khổ màn.
  const mobile = screens.sm === false
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [pwOpen, setPwOpen] = useState(false)
  const session = useAuthStore((s) => s.session)
  const clear = useAuthStore((s) => s.clear)
  const logoutMutation = useAdminLogout()
  const status = useStatus()
  const alertCounts = useAlertCounts()
  const newAlerts = alertCounts.data?.new ?? 0
  // Số cảnh báo mới cạnh mục Cảnh báo (đọc lại mỗi phút).
  const menuItems = newAlerts
    ? TONED_MENU.map((g) => ({
        ...g,
        children: g.children.map((c) =>
          c.key === '/alerts'
            ? {
                ...c,
                label: (
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                    {c.label}
                    <Badge count={newAlerts} size="small" color={BRAND.error} overflowCount={99} />
                  </span>
                ),
              }
            : c,
        ),
      }))
    : TONED_MENU

  const selectedKey =
    LEAF_KEYS.filter((key) => key !== '/' && location.pathname.startsWith(key)).sort((a, b) => b.length - a.length)[0] ??
    '/'

  async function logout() {
    try {
      await logoutMutation.mutateAsync()
    } catch {
      message.warning('Đã đăng xuất trên trình duyệt này nhưng chưa xác nhận được với server')
    } finally {
      clear()
      navigate('/login', { replace: true })
    }
  }

  const sidebar = (
    <>
      <div
        style={{
          height: 56,
          display: 'flex',
          alignItems: 'center',
          gap: 10,
          padding: '0 18px',
          borderBottom: `1px solid ${tint(BRAND.primary, 0.25)}`,
          marginBottom: 8,
          // Đầu cột menu: ánh vàng kim sang đỏ son rất nhạt trên nền tối.
          background: `linear-gradient(135deg, ${tint(BRAND.primary, 0.2)} 0%, ${tint(BRAND.error, 0.08)} 55%, transparent 100%)`,
        }}
      >
        <Avatar
          shape="square"
          size={30}
          style={{
            background: `linear-gradient(135deg, ${BRAND.primaryHover}, ${BRAND.primaryDark})`,
            color: BRAND.onPrimary,
            fontWeight: 700,
            flex: 'none',
            borderRadius: 6,
          }}
        >
          AH
        </Avatar>
        {(mobile || !collapsed) && (
          <div style={{ lineHeight: 1.2, minWidth: 0 }}>
            <Typography.Text strong style={{ color: BRAND.goldSoft, fontSize: 14, whiteSpace: 'nowrap' }}>
              Anh Hùng Loạn Thế
            </Typography.Text>
            <div style={{ color: BRAND.textMuted, fontSize: 11 }}>Quản trị{env.sample ? ' · dữ liệu mẫu' : ''}</div>
          </div>
        )}
      </div>
      <Menu
        theme="dark"
        mode="inline"
        selectedKeys={[selectedKey]}
        items={menuItems}
        onClick={({ key }) => {
          navigate(key)
          if (mobile) setDrawerOpen(false)
          else if (!screens.lg) setCollapsed(true)
        }}
      />
    </>
  )

  const s = status.data
  return (
    <Layout style={{ minHeight: '100dvh' }}>
      {mobile ? (
        <Drawer
          placement="left"
          size={256}
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
          closable={false}
          styles={{ body: { padding: 0, background: BRAND.sider }, section: { background: BRAND.sider } }}
        >
          {sidebar}
        </Drawer>
      ) : (
        <Sider
          collapsible
          collapsed={collapsed}
          onCollapse={setCollapsed}
          breakpoint="lg"
          collapsedWidth={80}
          width={224}
          // Cột menu cao đúng một màn và đứng yên khi cuộn trang: trang ngắn không bị kéo dài theo menu,
          // menu dài tự cuộn bên trong, phía trên nút thu gọn (nút này cố định ở đáy, cao 48 px).
          style={{ borderRight: `1px solid ${BRAND.border}`, position: 'sticky', top: 0, height: '100dvh' }}
        >
          <div style={{ height: '100%', overflowY: 'auto', overflowX: 'hidden' }}>{sidebar}</div>
        </Sider>
      )}

      <Layout style={{ minWidth: 0 }}>
        <Header
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 16,
            // Viền dưới là dải vàng kim → đỏ son → ngọc bích → viền thường.
            borderBottom: '2px solid transparent',
            borderImage: `linear-gradient(90deg, ${tint(BRAND.primary, 0.8)}, ${tint(BRAND.error, 0.6)} 35%, ${tint(BRAND.success, 0.5)} 65%, ${BRAND.border}) 1`,
            position: 'sticky',
            top: 0,
            zIndex: 10,
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: mobile ? 8 : 16, minWidth: 0 }}>
            {mobile && (
              <Button type="text" aria-label="Mở menu" icon={<MenuOutlined />} onClick={() => setDrawerOpen(true)} style={{ marginLeft: -8 }} />
            )}
            <Typography.Title
              level={5}
              style={{ margin: 0, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', minWidth: 0, fontWeight: 600 }}
            >
              {location.pathname.startsWith('/players/') ? 'Một người chơi' : (PAGE_TITLES[selectedKey] ?? 'Tổng quan')}
            </Typography.Title>
            {screens.md &&
              (s ? (
                <Space size={8}>
                  <Badge status="success" text={`${formatCount(s.online)} online`} />
                  <Tag variant="filled">chạy {formatUptime(s.uptimeSecs)}</Tag>
                  <Tag variant="filled">{s.store}</Tag>
                </Space>
              ) : status.isError ? (
                <Badge status="error" text="Không kết nối được server" />
              ) : null)}
          </div>
          <Dropdown
            menu={{
              items: [
                { key: 'password', icon: <KeyOutlined />, label: 'Đổi mật khẩu', onClick: () => setPwOpen(true) },
                { type: 'divider' },
                { key: 'logout', icon: <LogoutOutlined />, label: 'Đăng xuất', danger: true, onClick: logout },
              ],
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, cursor: 'pointer', flex: 'none' }}>
              <Avatar icon={<UserOutlined />} style={{ background: BRAND.muted, color: BRAND.textSoft }} />
              {screens.sm && (
                <div style={{ lineHeight: 1.2 }}>
                  <div style={{ fontWeight: 600 }}>{session?.username ?? 'Quản trị viên'}</div>
                  <div style={{ fontSize: 12, color: BRAND.textMuted }}>giữ đăng nhập 7 ngày</div>
                </div>
              )}
            </div>
          </Dropdown>
          <ChangePasswordModal open={pwOpen} onClose={() => setPwOpen(false)} />
        </Header>

        <Content style={{ margin: screens.md ? 20 : 12, minWidth: 0 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  )
}
