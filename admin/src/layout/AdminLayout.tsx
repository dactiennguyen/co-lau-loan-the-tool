import { useState } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { App, Avatar, Badge, Dropdown, Grid, Layout, Menu, Space, Tag, Typography } from 'antd'
import {
  AppstoreOutlined,
  AuditOutlined,
  BugOutlined,
  CalendarOutlined,
  ExperimentOutlined,
  FireOutlined,
  GiftOutlined,
  LogoutOutlined,
  MailOutlined,
  NotificationOutlined,
  ShopOutlined,
  ShoppingCartOutlined,
  TeamOutlined,
  UserOutlined,
} from '@ant-design/icons'
import { useAdminLogout } from '@/hooks/useAuthQueries'
import { useStatus } from '@/hooks/useStatusQueries'
import { useAuthStore } from '@/store/authStore'
import { env } from '@/config/env'
import { formatCount, formatUptime } from '@/lib/format'

const { Sider, Header, Content } = Layout

const MENU_ITEMS = [
  {
    type: 'group' as const,
    label: 'Theo dõi',
    children: [
      { key: '/', icon: <AppstoreOutlined />, label: 'Tổng quan' },
      { key: '/players', icon: <TeamOutlined />, label: 'Người chơi' },
      { key: '/quests/stuck', icon: <BugOutlined />, label: 'Nhiệm vụ kẹt' },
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
      { key: '/bosses', icon: <FireOutlined />, label: 'Boss' },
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
    ],
  },
  {
    type: 'group' as const,
    label: 'Nhật ký',
    children: [{ key: '/audit-logs', icon: <AuditOutlined />, label: 'Lịch sử thao tác' }],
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
  '/events': 'Sự kiện và dữ liệu',
  '/sim': 'Mô phỏng trận',
  '/drops': 'Đồ rơi',
  '/shops': 'Cửa hàng',
  '/audit-logs': 'Lịch sử thao tác',
}

export function AdminLayout() {
  const { message } = App.useApp()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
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

  const s = status.data
  return (
    <Layout style={{ minHeight: '100dvh' }}>
      <Sider
        collapsible
        collapsed={collapsed}
        onCollapse={setCollapsed}
        breakpoint="lg"
        collapsedWidth={screens.sm ? 80 : 0}
        width={232}
      >
        <div style={{ height: 60, display: 'flex', alignItems: 'center', gap: 10, padding: '0 20px' }}>
          <Avatar shape="square" size={32} style={{ background: '#b07d2b', fontWeight: 700, flex: 'none' }}>
            CL
          </Avatar>
          {!collapsed && (
            <div style={{ lineHeight: 1.15 }}>
              <Typography.Text strong style={{ color: '#fff', fontSize: 15 }}>
                CLLT Admin
              </Typography.Text>
              <div style={{ color: '#a8987f', fontSize: 11 }}>game-server{env.sample ? ' · dữ liệu mẫu' : ''}</div>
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
            if (!screens.lg) setCollapsed(true)
          }}
        />
      </Sider>

      <Layout style={{ minWidth: 0 }}>
        <Header
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 16,
            borderBottom: '1px solid #e8e1d6',
            position: 'sticky',
            top: 0,
            zIndex: 10,
          }}
        >
          <Space size={16} style={{ minWidth: 0 }}>
            <Typography.Title level={4} style={{ margin: 0, whiteSpace: 'nowrap' }}>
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
          </Space>
          <Dropdown
            menu={{
              items: [
                { key: 'actor', label: <span style={{ color: '#7b7268' }}>{session?.actor}</span>, disabled: true },
                { type: 'divider' },
                { key: 'logout', icon: <LogoutOutlined />, label: 'Đăng xuất', danger: true, onClick: logout },
              ],
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, cursor: 'pointer', flex: 'none' }}>
              <Avatar icon={<UserOutlined />} style={{ background: '#2a211b' }} />
              {screens.sm && (
                <div style={{ lineHeight: 1.2 }}>
                  <div style={{ fontWeight: 600 }}>Quản trị viên</div>
                  <div style={{ fontSize: 12, color: '#7b7268' }}>phiên 8 giờ</div>
                </div>
              )}
            </div>
          </Dropdown>
        </Header>

        <Content style={{ margin: screens.md ? 24 : 12, minWidth: 0 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  )
}
