import { useState } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { App, Avatar, Badge, Button, Drawer, Dropdown, Grid, Layout, Menu, Space, Tag, Typography } from 'antd'
import {
  AimOutlined,
  AppstoreOutlined,
  AuditOutlined,
  BarChartOutlined,
  BugOutlined,
  BuildOutlined,
  CalendarOutlined,
  CrownOutlined,
  EnvironmentOutlined,
  ExperimentOutlined,
  FireOutlined,
  GiftOutlined,
  HeartOutlined,
  KeyOutlined,
  LineChartOutlined,
  LogoutOutlined,
  MenuOutlined,
  MailOutlined,
  NotificationOutlined,
  ProfileOutlined,
  SafetyOutlined,
  ScheduleOutlined,
  ShopOutlined,
  ShoppingCartOutlined,
  TagsOutlined,
  TeamOutlined,
  ThunderboltOutlined,
  ToolOutlined,
  TrophyOutlined,
  UserOutlined,
} from '@ant-design/icons'
import { useAdminLogout } from '@/hooks/useAuthQueries'
import { ChangePasswordModal } from '@/components/ChangePasswordModal'
import { useStatus } from '@/hooks/useStatusQueries'
import { useAuthStore } from '@/store/authStore'
import { env } from '@/config/env'
import { formatCount, formatUptime } from '@/lib/format'
import { BRAND } from '@/theme'

const { Sider, Header, Content } = Layout

const MENU_ITEMS = [
  {
    type: 'group' as const,
    label: 'Theo dõi',
    children: [
      { key: '/', icon: <AppstoreOutlined />, label: 'Tổng quan' },
      { key: '/players', icon: <TeamOutlined />, label: 'Người chơi' },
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
      { key: '/market', icon: <ShopOutlined />, label: 'Chợ trời' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Sự kiện',
    children: [
      { key: '/bosses', icon: <FireOutlined />, label: 'Boss thế giới' },
      { key: '/map-bosses', icon: <AimOutlined />, label: 'Boss bản đồ' },
      { key: '/events', icon: <CalendarOutlined />, label: 'Sự kiện & dữ liệu' },
      { key: '/sim', icon: <ExperimentOutlined />, label: 'Mô phỏng trận' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Cấu hình',
    children: [
      { key: '/drops', icon: <GiftOutlined />, label: 'Đồ rơi' },
      { key: '/shops', icon: <ShoppingCartOutlined />, label: 'Cửa hàng' },
      { key: '/smith', icon: <ToolOutlined />, label: 'Pháp sư' },
      { key: '/crafts', icon: <BuildOutlined />, label: 'Chế tạo' },
      { key: '/lucky-flip', icon: <CrownOutlined />, label: 'Lật hình may mắn' },
      { key: '/welfare', icon: <HeartOutlined />, label: 'Phúc lợi' },
      { key: '/daily', icon: <ScheduleOutlined />, label: 'Nhiệm vụ hằng ngày' },
      { key: '/mobs', icon: <ThunderboltOutlined />, label: 'Quái' },
      { key: '/quests', icon: <ProfileOutlined />, label: 'Nhiệm vụ' },
      { key: '/maps', icon: <EnvironmentOutlined />, label: 'Bản đồ' },
      { key: '/gift-codes', icon: <TagsOutlined />, label: 'Mã quà tặng' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Nhật ký',
    children: [
      { key: '/stats/ops', icon: <LineChartOutlined />, label: 'Số liệu vận hành' },
      { key: '/stats/drops', icon: <BarChartOutlined />, label: 'Thống kê rơi' },
      { key: '/audit-logs', icon: <AuditOutlined />, label: 'Lịch sử thao tác' },
    ],
  },
  {
    type: 'group' as const,
    label: 'Hệ thống',
    children: [{ key: '/admin-accounts', icon: <SafetyOutlined />, label: 'Tài khoản quản trị' }],
  },
]

const LEAF_KEYS = MENU_ITEMS.flatMap((g) => g.children.map((c) => c.key))

const PAGE_TITLES: Record<string, string> = {
  '/': 'Tổng quan',
  '/players': 'Người chơi',
  '/quests/stuck': 'Nhiệm vụ kẹt',
  '/mail': 'Gửi thư',
  '/announce': 'Thông báo cả server',
  '/market': 'Chợ trời',
  '/bosses': 'Boss thế giới',
  '/map-bosses': 'Boss bản đồ',
  '/events': 'Sự kiện và dữ liệu',
  '/sim': 'Mô phỏng trận',
  '/drops': 'Đồ rơi',
  '/shops': 'Cửa hàng',
  '/smith': 'Pháp sư: nâng cấp, luyện đá, tách đá',
  '/crafts': 'Chế tạo',
  '/lucky-flip': 'Lật hình may mắn',
  '/welfare': 'Phúc lợi',
  '/daily': 'Nhiệm vụ hằng ngày',
  '/mobs': 'Chỉ số quái',
  '/quests': 'Nhiệm vụ',
  '/maps': 'Bản đồ, NPC, cổng và quái',
  '/gift-codes': 'Mã quà tặng',
  '/ranking': 'Bảng xếp hạng',
  '/stats/ops': 'Số liệu vận hành',
  '/stats/drops': 'Thống kê rơi',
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
          borderBottom: `1px solid ${BRAND.border}`,
          marginBottom: 8,
        }}
      >
        <Avatar
          shape="square"
          size={30}
          style={{ background: BRAND.primary, color: BRAND.onPrimary, fontWeight: 600, flex: 'none', borderRadius: 6 }}
        >
          CL
        </Avatar>
        {(mobile || !collapsed) && (
          <div style={{ lineHeight: 1.2, minWidth: 0 }}>
            <Typography.Text strong style={{ color: BRAND.text, fontSize: 14 }}>
              CLLT Admin
            </Typography.Text>
            <div style={{ color: BRAND.textMuted, fontSize: 11 }}>game-server{env.sample ? ' · dữ liệu mẫu' : ''}</div>
          </div>
        )}
      </div>
      <Menu
        theme="dark"
        mode="inline"
        selectedKeys={[selectedKey]}
        items={MENU_ITEMS}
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
            borderBottom: `1px solid ${BRAND.border}`,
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
