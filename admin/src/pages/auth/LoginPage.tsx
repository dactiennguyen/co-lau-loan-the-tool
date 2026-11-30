import { useNavigate } from 'react-router-dom'
import { App, Button, Form, Grid, Input, Typography } from 'antd'
import { KeyOutlined, SafetyCertificateOutlined } from '@ant-design/icons'
import { useAuthStore } from '@/store/authStore'
import { ApiError, errorMessage } from '@/lib/apiError'
import { BRAND } from '@/theme'
import { useAdminLogin } from '@/hooks/useAuthQueries'

export function LoginPage() {
  const navigate = useNavigate()
  const screens = Grid.useBreakpoint()
  const { message } = App.useApp()
  const setSession = useAuthStore((s) => s.setSession)
  const login = useAdminLogin()
  const loading = login.isPending

  async function onFinish(values: { token: string }) {
    try {
      const s = await login.mutateAsync(values.token.trim())
      setSession({ actor: s.actor, expiresAt: s.expires_at })
      navigate('/', { replace: true })
    } catch (err) {
      if (err instanceof ApiError && err.status === 429) message.error(`${err.message}. Thử lại sau 1 phút.`)
      else message.error(errorMessage(err, 'Đăng nhập thất bại, vui lòng thử lại.'))
    }
  }

  return (
    <div style={{ display: 'flex', minHeight: '100vh', background: '#fff' }}>
      {screens.lg && (
        <div
          style={{
            flex: '0 0 46%',
            position: 'relative',
            overflow: 'hidden',
            background: `linear-gradient(150deg, ${BRAND.ink} 0%, ${BRAND.inkSoft} 45%, ${BRAND.primaryDark} 100%)`,
            color: '#fff',
            padding: 56,
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'space-between',
          }}
        >
          <Decoration />
          <div style={{ position: 'relative', zIndex: 1 }}>
            <div
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: 48,
                height: 48,
                borderRadius: 14,
                background: BRAND.primary,
                fontSize: 18,
                fontWeight: 700,
              }}
            >
              CL
            </div>
          </div>
          <div style={{ position: 'relative', zIndex: 1 }}>
            <Typography.Title level={2} style={{ color: '#fff', marginBottom: 12, fontWeight: 700 }}>
              Trang quản trị Cổ Lâu Loạn Thế
            </Typography.Title>
            <Typography.Paragraph style={{ color: 'rgba(255,255,255,0.8)', fontSize: 16, maxWidth: 400 }}>
              Theo dõi người đang online, xử lý tài khoản, gửi quà, chạy sự kiện và mô phỏng trận trong một bảng điều
              khiển.
            </Typography.Paragraph>
          </div>
          <div
            style={{
              position: 'relative',
              zIndex: 1,
              display: 'flex',
              alignItems: 'center',
              gap: 8,
              color: 'rgba(255,255,255,0.75)',
              fontSize: 13,
            }}
          >
            <SafetyCertificateOutlined />
            Chỉ mở trên máy chủ (đường hầm SSH) &middot; Chỉ dành cho quản trị viên
          </div>
        </div>
      )}

      <div style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', padding: 24 }}>
        <div style={{ width: '100%', maxWidth: 380 }}>
          <div style={{ marginBottom: 32 }}>
            <Typography.Title level={3} style={{ marginBottom: 6 }}>
              Đăng nhập
            </Typography.Title>
            <Typography.Text type="secondary">
              Nhập token quản trị (GAME_ADMIN_TOKEN). Sau khi vào, trình duyệt chỉ giữ cookie phiên 8 giờ, không giữ
              token.
            </Typography.Text>
          </div>

          <Form layout="vertical" requiredMark={false} onFinish={onFinish} disabled={loading} size="large">
            <Form.Item
              name="token"
              label="Token quản trị"
              rules={[{ required: true, message: 'Vui lòng nhập token' }]}
            >
              <Input.Password
                prefix={<KeyOutlined style={{ color: BRAND.textMuted }} />}
                placeholder="••••••••••••••••"
                autoComplete="current-password"
                autoFocus
              />
            </Form.Item>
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

function Decoration() {
  return (
    <>
      <span
        style={{
          position: 'absolute',
          top: -80,
          right: -60,
          width: 260,
          height: 260,
          borderRadius: '50%',
          background: 'rgba(201,150,63,0.16)',
        }}
      />
      <span
        style={{
          position: 'absolute',
          bottom: -100,
          left: -70,
          width: 320,
          height: 320,
          borderRadius: '50%',
          background: 'rgba(255,255,255,0.05)',
        }}
      />
    </>
  )
}
