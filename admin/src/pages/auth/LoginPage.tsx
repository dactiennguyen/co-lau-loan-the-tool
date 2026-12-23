import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Alert, Button, Form, Input, Typography } from 'antd'
import { LockOutlined, UserOutlined } from '@ant-design/icons'
import { useAuthStore } from '@/store/authStore'
import { ApiError, errorMessage } from '@/lib/apiError'
import { BRAND, tint } from '@/theme'
import { useAdminLogin } from '@/hooks/useAuthQueries'
import { useQueryClient } from '@tanstack/react-query'
import { ME_KEY } from '@/hooks/usePerms'

/** Số lá cờ của vòng nền: mười hai sứ quân. */
const BANNERS = 12
/** Bán kính vòng cờ và cỡ khung vẽ (đơn vị của SVG; hình co theo màn, không ảnh hưởng bố cục). */
const RING = 300
const VIEW = 760

/** Vòng mười hai lá cờ đuôi nheo quanh ô đăng nhập: chỉ để trang trí, nằm sau nội dung và không nhận chuột. */
function BannerRing() {
  return (
    <svg
      aria-hidden
      viewBox={`${-VIEW / 2} ${-VIEW / 2} ${VIEW} ${VIEW}`}
      style={{
        position: 'absolute',
        top: '50%',
        left: '50%',
        width: 'min(132vh, 1100px)',
        transform: 'translate(-50%, -50%)',
        pointerEvents: 'none',
      }}
    >
      <circle r={RING} fill="none" stroke={tint(BRAND.primary, 0.16)} strokeWidth={1} />
      <circle r={RING - 18} fill="none" stroke={tint(BRAND.primary, 0.1)} strokeWidth={1} strokeDasharray="2 10" />
      {Array.from({ length: BANNERS }, (_, i) => (
        <g key={i} transform={`rotate(${(360 / BANNERS) * (i + 0.5)})`}>
          <line y1={-RING} y2={-RING - 58} stroke={tint(BRAND.goldSoft, 0.34)} strokeWidth={2} strokeLinecap="round" />
          <path
            d={`M1 ${-RING - 56} L34 ${-RING - 45} L1 ${-RING - 30} Z`}
            fill={tint(i % 3 === 0 ? BRAND.error : BRAND.primary, i % 3 === 0 ? 0.3 : 0.24)}
          />
        </g>
      ))}
    </svg>
  )
}

export function LoginPage() {
  const navigate = useNavigate()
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
    <div
      style={{
        position: 'relative',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        minHeight: '100dvh',
        padding: '32px 20px',
        overflow: 'hidden',
        // Ánh vàng kim từ trên xuống, đỏ son rất nhạt ở đáy, trên nền trang.
        background: `radial-gradient(ellipse 70% 55% at 50% 0%, ${tint(BRAND.primary, 0.16)}, transparent 70%), radial-gradient(ellipse 60% 40% at 50% 100%, ${tint(BRAND.error, 0.08)}, transparent 70%), ${BRAND.bg}`,
      }}
    >
      <BannerRing />
      <div style={{ position: 'relative', width: '100%', maxWidth: 400 }}>
        <div style={{ textAlign: 'center', marginBottom: 22 }}>
          <div
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              justifyContent: 'center',
              width: 56,
              height: 56,
              borderRadius: 14,
              background: `linear-gradient(135deg, ${BRAND.primaryHover}, ${BRAND.primaryDark})`,
              boxShadow: `0 0 0 4px ${tint(BRAND.primary, 0.16)}, 0 10px 30px ${tint(BRAND.primary, 0.22)}`,
              color: BRAND.onPrimary,
              fontSize: 22,
              fontWeight: 700,
              marginBottom: 14,
            }}
          >
            TN
          </div>
          <Typography.Title level={2} style={{ color: BRAND.goldSoft, margin: 0, fontWeight: 600, letterSpacing: '0.02em' }}>
            Thập Nhị Sứ Quân
          </Typography.Title>
          <div style={{ color: BRAND.textMuted, fontSize: 13, marginTop: 6, letterSpacing: '0.14em', textTransform: 'uppercase' }}>
            Trang quản trị
          </div>
        </div>

        <div
          style={{
            background: BRAND.surface,
            border: `1px solid ${BRAND.border}`,
            borderRadius: 12,
            overflow: 'hidden',
            boxShadow: '0 18px 50px rgba(0,0,0,0.45)',
          }}
        >
          <div style={{ height: 3, background: `linear-gradient(90deg, ${BRAND.primaryDark}, ${BRAND.primaryHover} 50%, ${BRAND.primaryDark})` }} />
          <div style={{ padding: 28 }}>
            <Typography.Title level={4} style={{ marginTop: 0, marginBottom: 20 }}>
              Đăng nhập
            </Typography.Title>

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
    </div>
  )
}
