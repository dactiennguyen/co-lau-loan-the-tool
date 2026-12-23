import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Alert, Button, Form, Grid, Input, Typography } from 'antd'
import {
  BarChartOutlined,
  GiftOutlined,
  LockOutlined,
  SafetyCertificateOutlined,
  TeamOutlined,
  UserOutlined,
} from '@ant-design/icons'
import { useAuthStore } from '@/store/authStore'
import { ApiError, errorMessage } from '@/lib/apiError'
import { BRAND, MENU_TONES, tint } from '@/theme'
import { useAdminLogin } from '@/hooks/useAuthQueries'
import { useQueryClient } from '@tanstack/react-query'
import { ME_KEY } from '@/hooks/usePerms'

const FEATURES = [
  { icon: <TeamOutlined />, tone: MENU_TONES.watch, title: 'Người chơi', text: 'Online, túi đồ, lịch sử trận và nhận mất đồ, khoá tài khoản' },
  { icon: <GiftOutlined />, tone: MENU_TONES.rewards, title: 'Cấu hình sống', text: 'Đồ rơi, cửa hàng, sự kiện có hiệu lực ngay, không khởi động lại' },
  { icon: <BarChartOutlined />, tone: MENU_TONES.logs, title: 'Số liệu', text: 'Tỉ lệ rơi thật so với cấu hình, mô phỏng trận' },
]

export function LoginPage() {
  const navigate = useNavigate()
  const screens = Grid.useBreakpoint()
  const setSession = useAuthStore((s) => s.setSession)
  const queryClient = useQueryClient()
  const login = useAdminLogin()
  const loading = login.isPending
  const [error, setError] = useState<string | null>(null)

  async function onFinish(values: { username: string; password: string }) {
    setError(null)
    try {
      const s = await login.mutateAsync({ username: values.username.trim(), password: values.password })
      // Quyền đọc lại cho tài khoản vừa đăng nhập (không dùng quyền còn trong bộ nhớ của lần trước).
      queryClient.removeQueries({ queryKey: ME_KEY })
      setSession({ username: s.username, expiresAt: s.expiresAt })
      navigate('/', { replace: true })
    } catch (err) {
      if (err instanceof ApiError && err.status === 429) setError(err.message)
      else setError(errorMessage(err, 'Đăng nhập thất bại, vui lòng thử lại.'))
    }
  }

  return (
    <div style={{ display: 'flex', minHeight: '100dvh', background: BRAND.bg }}>
      {screens.lg && (
        <div
          style={{
            flex: '0 0 44%',
            background: BRAND.sider,
            borderRight: `1px solid ${BRAND.border}`,
            // Ánh vàng kim góc trên, đỏ son góc dưới, trên lưới mảnh.
            backgroundImage: `radial-gradient(circle at 15% 10%, ${tint(BRAND.primary, 0.18)}, transparent 45%), radial-gradient(circle at 90% 95%, ${tint(BRAND.error, 0.12)}, transparent 40%), linear-gradient(${BRAND.border} 1px, transparent 1px), linear-gradient(90deg, ${BRAND.border} 1px, transparent 1px)`,
            backgroundSize: 'auto, auto, 48px 48px, 48px 48px',
            backgroundPosition: '0 0, 0 0, -1px -1px, -1px -1px',
            padding: 48,
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'space-between',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
            <div
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: 40,
                height: 40,
                borderRadius: 8,
                background: `linear-gradient(135deg, ${BRAND.primaryHover}, ${BRAND.primaryDark})`,
                color: BRAND.onPrimary,
                fontSize: 16,
                fontWeight: 700,
              }}
            >
              AH
            </div>
            <div>
              <div style={{ color: BRAND.goldSoft, fontWeight: 600 }}>Anh Hùng Loạn Thế</div>
              <div style={{ color: BRAND.textMuted, fontSize: 12 }}>Quản trị</div>
            </div>
          </div>
          <div style={{ background: BRAND.sider, padding: '20px 0' }}>
            <Typography.Title level={2} style={{ color: BRAND.text, marginBottom: 8, fontWeight: 600 }}>
              Trang quản trị Anh Hùng Loạn Thế
            </Typography.Title>
            <Typography.Paragraph style={{ color: BRAND.textMuted, fontSize: 15, maxWidth: 420, marginBottom: 28 }}>
              Một bảng điều khiển cho người vận hành server.
            </Typography.Paragraph>
            <div style={{ display: 'grid', gap: 12, maxWidth: 440 }}>
              {FEATURES.map((f) => (
                <div
                  key={f.title}
                  style={{
                    display: 'flex',
                    gap: 12,
                    padding: '12px 14px',
                    background: BRAND.surface,
                    border: `1px solid ${BRAND.border}`,
                    borderRadius: 8,
                  }}
                >
                  <span style={{ color: f.tone, fontSize: 18, lineHeight: '22px' }} aria-hidden>
                    {f.icon}
                  </span>
                  <div>
                    <div style={{ color: BRAND.text, fontWeight: 500 }}>{f.title}</div>
                    <div style={{ color: BRAND.textMuted, fontSize: 13 }}>{f.text}</div>
                  </div>
                </div>
              ))}
            </div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, color: BRAND.textMuted, fontSize: 13 }}>
            <SafetyCertificateOutlined aria-hidden />
            Chỉ mở trên máy chủ (đường hầm SSH) · Chỉ dành cho quản trị viên
          </div>
        </div>
      )}

      <div style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', padding: 24 }}>
        <div
          style={{
            width: '100%',
            maxWidth: 380,
            background: BRAND.surface,
            border: `1px solid ${BRAND.border}`,
            borderRadius: 10,
            padding: 28,
          }}
        >
          <div style={{ marginBottom: 24 }}>
            <Typography.Title level={3} style={{ marginBottom: 6 }}>
              Đăng nhập
            </Typography.Title>
            <Typography.Text type="secondary">
              Tài khoản quản trị của bạn. Sau khi vào, trình duyệt giữ đăng nhập 7 ngày (cookie HttpOnly), không giữ mật khẩu.
            </Typography.Text>
          </div>

          <Form layout="vertical" requiredMark={false} onFinish={onFinish} disabled={loading} size="large">
            <Form.Item
              name="username"
              label="Tên đăng nhập"
              rules={[{ required: true, message: 'Vui lòng nhập tên đăng nhập' }]}
            >
              <Input
                prefix={<UserOutlined style={{ color: BRAND.textMuted }} aria-hidden />}
                autoComplete="username"
                autoCapitalize="none"
                spellCheck={false}
                autoFocus
              />
            </Form.Item>
            <Form.Item name="password" label="Mật khẩu" rules={[{ required: true, message: 'Vui lòng nhập mật khẩu' }]}>
              <Input.Password
                prefix={<LockOutlined style={{ color: BRAND.textMuted }} aria-hidden />}
                autoComplete="current-password"
              />
            </Form.Item>
            {error && <Alert type="error" showIcon title={error} style={{ marginBottom: 16 }} role="alert" />}
            <Form.Item style={{ marginTop: 8, marginBottom: 0 }}>
              <Button type="primary" htmlType="submit" block loading={loading}>
                Đăng nhập
              </Button>
            </Form.Item>
          </Form>
        </div>
      </div>
    </div>
  )
}
