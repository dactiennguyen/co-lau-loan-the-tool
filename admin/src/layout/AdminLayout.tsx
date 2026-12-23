import { Suspense, useEffect, useMemo, useState } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Alert, App, Avatar, Badge, Button, Drawer, Dropdown, Grid, Layout, Menu, Space, Tag, Typography, type MenuProps } from 'antd'
import { KeyOutlined, LogoutOutlined, MenuOutlined, UserOutlined } from '@ant-design/icons'
import { findPage, titleOf, visibleMenu, visibleTabs, type MenuGroup, type MenuGroupId } from '@/config/pages'
import { useAdminLogout } from '@/hooks/useAuthQueries'
import { ChangePasswordModal } from '@/components/ChangePasswordModal'
import { PageFallback } from '@/components/PageFallback'
import { InvalidConfigBanner } from '@/components/config/InvalidConfigBanner'
import { useStatus } from '@/hooks/useStatusQueries'
import { useAlertCounts } from '@/hooks/useAlertCounts'
import { useMe, usePerms } from '@/hooks/usePerms'
import { SampleRoleSelect } from '@/components/SampleRoleSelect'
import { useAuthStore } from '@/store/authStore'
import { env } from '@/config/env'
import { formatCount, formatUptime } from '@/lib/format'
import { errorMessage } from '@/lib/apiError'
import { BRAND, MENU_TONES, tint } from '@/theme'

const { Sider, Header, Content } = Layout

/**
 * Menu từ config/pages.ts: mỗi nhóm một mục gập được (icon nhóm và icon các mục cùng một màu, MENU_TONES), mỗi màn một dòng
 * (màn có tab vẫn một dòng). `newAlerts` thêm số cảnh báo mới cạnh Cảnh báo, và cạnh tên nhóm khi nhóm đang gập. `menu` chỉ
 * còn nhóm, mục tài khoản được xem (`visibleMenu`).
 */
function menuItems(menu: MenuGroup[], newAlerts: number, open: string[], collapsed: boolean): MenuProps['items'] {
  const badge = <Badge count={newAlerts} size="small" color={BRAND.error} overflowCount={99} />
  return menu.map((g) => {
    const tone = MENU_TONES[g.id] ?? BRAND.textMuted
    const hasAlerts = newAlerts > 0 && g.pages.some((p) => p.path === '/alerts')
    return {
      key: g.id,
      // Cột thu gọn không hiện chữ: chấm đỏ trên icon nhóm khi có cảnh báo mới.
      icon:
        hasAlerts && collapsed ? (
          <span className="anticon">
            <Badge dot color={BRAND.error} offset={[2, 2]}>
              <g.icon style={{ color: tone }} />
            </Badge>
          </span>
        ) : (
          <g.icon style={{ color: tone }} />
        ),
      label:
        hasAlerts && (collapsed || !open.includes(g.id)) ? (
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            {g.label}
            {badge}
          </span>
        ) : (
          g.label
        ),
      children: g.pages.map((p) => ({
        key: p.path,
        icon: <p.icon style={{ color: tone }} />,
        label:
          p.path === '/alerts' && newAlerts ? (
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              {p.label}
              {badge}
            </span>
          ) : (
            p.label
          ),
      })),
    }
  })
}

export function AdminLayout() {
  const { message } = App.useApp()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  // Điện thoại (< 576 px): không có cột menu, menu mở thành ngăn kéo đè lên trang (không bóp nội dung).
  // Lần vẽ đầu `screens` còn rỗng: coi như máy tính cho tới khi biết khổ màn.
  const mobile = screens.sm === false
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [pwOpen, setPwOpen] = useState(false)
  const session = useAuthStore((s) => s.session)
  const me = useMe()
  const perms = usePerms()
  const menu = useMemo(() => visibleMenu(perms), [perms])
  const clear = useAuthStore((s) => s.clear)
  const logoutMutation = useAdminLogout()
  const status = useStatus()
  const alertCounts = useAlertCounts()
  // Số cảnh báo mới cạnh mục Cảnh báo (đọc lại mỗi phút).
  const newAlerts = alertCounts.data?.new ?? 0
  const match = findPage(location.pathname)
  const selectedKey = match?.page.path ?? '/'
  // Đường dẫn cũ đang chuyển tab (REDIRECTS) chưa khớp mục nào: không mở nhóm nào thêm.
  const currentGroup: MenuGroupId | undefined = match?.group.id
  // Chỉ mở sẵn nhóm của trang đang xem; người dùng mở thêm nhóm khác thì giữ, sang trang ở nhóm khác thì mở nhóm đó.
  const [openKeys, setOpenKeys] = useState<string[]>(currentGroup ? [currentGroup] : [])
  useEffect(() => {
    if (currentGroup) setOpenKeys((k) => (k.includes(currentGroup) ? k : [...k, currentGroup]))
  }, [currentGroup])
  const narrow = !mobile && collapsed
  const items = useMemo(() => menuItems(menu, newAlerts, openKeys, narrow), [menu, newAlerts, openKeys, narrow])

  async function logout() {
    try {
      await logoutMutation.mutateAsync()
    } catch {
      message.warning('Đã đăng xuất trên trình duyệt này nhưng chưa xác nhận được với server')
    } finally {
      clear()
      // Bỏ mọi dữ liệu (kể cả quyền) của tài khoản vừa đăng xuất: người đăng nhập sau không thấy menu, số liệu cũ.
      queryClient.clear()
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
        // Cột thu gọn: nhóm mở thành menu nổi khi rê chuột, không giữ danh sách nhóm mở.
        {...(narrow ? {} : { openKeys, onOpenChange: setOpenKeys })}
        items={items}
        onClick={({ key }) => {
          // Mục có tab: mở tab đầu tiên xem được (Chợ trời với Cân bằng game chỉ còn tab Luật).
          const page = menu.flatMap((g) => g.pages).find((p) => p.path === key)
          navigate((page && visibleTabs(page, perms)[0]?.path) ?? key)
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
              {location.pathname.startsWith('/players/') ? 'Một người chơi' : match ? titleOf(match) : 'Tổng quan'}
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
          <Space size={12} style={{ flex: 'none' }}>
            {env.sample && <SampleRoleSelect />}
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
                    <div style={{ fontSize: 12, color: BRAND.textMuted }}>
                      {me.data?.roleName ?? '…'} · giữ đăng nhập 7 ngày
                    </div>
                  </div>
                )}
              </div>
            </Dropdown>
          </Space>
          <ChangePasswordModal open={pwOpen} onClose={() => setPwOpen(false)} />
        </Header>

        <Content style={{ margin: screens.md ? 20 : 12, minWidth: 0 }}>
          {/* Trang tải khi mở (config/pages.ts): chờ chunk thì vòng quay, khung và menu vẫn hiện. */}
          {/* Chưa biết quyền thì chưa vẽ trang (menu, nút tuỳ quyền). */}
          {me.isError && !me.data ? (
            <Alert type="error" showIcon title={errorMessage(me.error, 'Không đọc được quyền của tài khoản')} />
          ) : !perms ? (
            <PageFallback />
          ) : (
            <>
              {/* Bản sửa cấu hình lỗi lúc khởi động (server đang chạy mặc định): hiện trên mọi trang tới khi sửa xong. */}
              <InvalidConfigBanner />
              <Suspense fallback={<PageFallback />}>
                <Outlet />
              </Suspense>
            </>
          )}
        </Content>
      </Layout>
    </Layout>
  )
}
