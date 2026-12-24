import type { ReactNode } from 'react'
import { Alert, Button, Card, Col, Form, Row, Space, Switch, Tag, Typography } from 'antd'
import { SaveOutlined } from '@ant-design/icons'
import { Hint, IntInput } from '@/components/config/fields'
import type { GuardDraft } from '@/hooks/useRegisterGuardQueries'
import { errorMessage } from '@/lib/apiError'
import { numberProblem } from '@/lib/emailVerify'
import { formatTime } from '@/lib/format'
import { CAPTCHA_FIELDS, type GuardField } from '@/lib/registerGuard'
import type { RegisterGuardRules, RegisterGuardSettings } from '@/types/registerGuard'

/** Phần chung của hai tab Đăng ký và Đăng nhập (Hệ thống › Bảo vệ tài khoản): cùng một bảng luật `register-guard`. */

export const GUARD_FORM = { layout: 'horizontal', labelCol: { flex: '230px' }, labelAlign: 'start', colon: false } as const

/** Khung của một tab: lời dẫn, cột trái là các thẻ sửa và thanh Lưu, cột phải là trạng thái. */
export function GuardShell({
  g,
  intro,
  children,
  side,
}: {
  g: GuardDraft
  intro: ReactNode
  children: (rules: RegisterGuardRules, s: RegisterGuardSettings) => ReactNode
  side: (s: RegisterGuardSettings) => ReactNode
}) {
  const { s, rules } = g
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          {intro}
        </Typography.Paragraph>
        {g.error && <Alert type="error" showIcon title={errorMessage(g.error, 'Không đọc được cấu hình đăng ký, đăng nhập')} />}
        {s && rules && (
          <Row gutter={[16, 12]}>
            <Col xs={24} xl={14}>
              {children(rules, s)}
              <Space size={8} wrap style={{ marginTop: 12 }}>
                <Button type="primary" icon={<SaveOutlined />} disabled={!g.dirty || !!g.problem} loading={g.saving} onClick={g.submit}>
                  Lưu
                </Button>
                <Button disabled={!g.dirty || g.saving} onClick={g.reset}>
                  Bỏ thay đổi
                </Button>
                {g.problem && <Hint danger>{g.problem}</Hint>}
              </Space>
            </Col>
            <Col xs={24} xl={10}>
              {side(s)}
              <Hint>
                Sửa lần cuối:{' '}
                {s.updatedAt ? (
                  <>
                    {s.updatedBy ?? '—'} · <span className="num">{formatTime(s.updatedAt)}</span>
                  </>
                ) : (
                  'chưa lưu lần nào'
                )}
              </Hint>
            </Col>
          </Row>
        )}
      </Space>
    </Card>
  )
}

/** Công tắc có nhãn và thẻ "chưa lưu". */
export function SwitchRow({ label, checked, saved, onChange }: { label: string; checked: boolean; saved: boolean; onChange: (v: boolean) => void }) {
  return (
    <Space size={10} align="center">
      <Switch checked={checked} onChange={onChange} />
      <Typography.Text strong>{label}</Typography.Text>
      {checked !== saved && <Tag color="processing">chưa lưu</Tag>}
    </Space>
  )
}

/** Một ô số có ngưỡng từ server, như tab Xác minh Gmail. */
export function NumberRow({
  f,
  rules,
  s,
  change,
}: {
  f: GuardField
  rules: RegisterGuardRules
  s: RegisterGuardSettings
  change: (patch: Partial<RegisterGuardRules>) => void
}) {
  const [min, max] = s.bounds[f.key]
  const bad = numberProblem(rules[f.key], s.bounds[f.key])
  return (
    <Form.Item label={f.label} validateStatus={bad ? 'error' : undefined} help={bad ?? undefined} style={{ marginBottom: 10 }}>
      <Space size={8} wrap>
        <IntInput value={rules[f.key]} min={min} max={max} onChange={(v) => change({ [f.key]: v })} />
        <span>{f.unit}</span>
        {f.hint && <Hint>{f.hint}</Hint>}
      </Space>
    </Form.Item>
  )
}

/** Ảnh mã: một bộ số dùng chung cho captcha đăng ký và đăng nhập, nên hiện ở cả hai tab. */
export function CaptchaImageCard({ g, other }: { g: GuardDraft; other: string }) {
  const { s, rules } = g
  if (!s || !rules) return null
  const anyOn = rules.captchaGame || rules.captchaWeb || rules.captchaLoginGame || rules.captchaLoginWeb
  return (
    <Card size="small" title="Ảnh mã" style={{ marginBottom: 12 }}>
      <Form {...GUARD_FORM} disabled={!anyOn}>
        {CAPTCHA_FIELDS.map((f) => (
          <NumberRow key={f.key} f={f} rules={rules} s={s} change={g.change} />
        ))}
      </Form>
      <Hint>Dùng chung cho đăng ký và đăng nhập: sửa ở đây thì tab {other} cũng đổi theo.</Hint>
    </Card>
  )
}

/** Thẻ bật / tắt trong cột trạng thái. */
export function OnTag({ on, children }: { on: boolean; children: ReactNode }) {
  return <Tag color={on ? 'success' : 'default'}>{children}</Tag>
}
