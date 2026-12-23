import { useState } from 'react'
import { Alert, Button, Card, Col, Form, Radio, Row, Space, Statistic, Switch, Tag, Typography } from 'antd'
import { SaveOutlined } from '@ant-design/icons'
import { Hint, IntInput } from '@/components/config/fields'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { useRegisterGuard, useSaveRegisterGuard } from '@/hooks/useRegisterGuardQueries'
import { errorMessage } from '@/lib/apiError'
import { numberProblem } from '@/lib/emailVerify'
import {
  CAPTCHA_FIELDS,
  LIMIT_FIELDS,
  LOGIN_FAILS_FIELD,
  LOGIN_LOCK_FIELDS,
  SUSPICIOUS_FIELD,
  guardProblem,
  sameGuardRules,
  type GuardField,
} from '@/lib/registerGuard'
import { formatCount, formatTime } from '@/lib/format'
import type { CaptchaWhen, LoginWhen, RegisterGuardRules, RegisterGuardSettings } from '@/types/registerGuard'

/**
 * Hệ thống › Chống lập nick: captcha khi đăng ký và khi đăng nhập (trong game, trên web), giới hạn số nick mới mỗi giờ theo
 * IP, theo dải IP /24 và cả server, chặn dò mật khẩu theo IP và theo tài khoản. Lưu có hiệu lực từ lần đăng ký, đăng nhập sau.
 * Chỉ Super admin, như Xác minh Gmail.
 */
export function RegisterGuardPage() {
  const q = useRegisterGuard()
  const save = useSaveRegisterGuard()
  const s = q.data
  const [draft, setDraft] = useState<RegisterGuardRules | null>(null)

  const rules = draft ?? s?.rules
  const dirty = !!s && !!draft && !sameGuardRules(draft, s.rules)
  useLeaveGuard(dirty)
  const problem = s && rules ? guardProblem(rules, s) : null
  const change = (patch: Partial<RegisterGuardRules>) => rules && setDraft({ ...rules, ...patch })
  const captchaOn = !!rules && (rules.captchaGame || rules.captchaWeb)
  const loginOn = !!rules && (rules.captchaLoginGame || rules.captchaLoginWeb)

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Chặn lập nick hàng loạt và dò mật khẩu: hỏi mã captcha lúc đăng ký, lúc đăng nhập, giới hạn số nick mới mỗi giờ và
          số lần đăng nhập sai. Các giới hạn áp dụng cả khi captcha tắt. Lưu có hiệu lực từ lần đăng ký, đăng nhập sau, không
          ảnh hưởng người đang chơi.
        </Typography.Paragraph>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được cấu hình chống lập nick')} />}
        {s && rules && (
          <Row gutter={[16, 12]}>
            <Col xs={24} xl={14}>
              <Card size="small" title="Captcha khi đăng ký" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Space size={10} align="center">
                    <Switch checked={rules.captchaGame} onChange={(captchaGame) => change({ captchaGame })} />
                    <Typography.Text strong>Captcha khi đăng ký trong game</Typography.Text>
                    {rules.captchaGame !== s.rules.captchaGame && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Alert
                    type={rules.captchaGame ? 'warning' : 'info'}
                    showIcon
                    title="Bản game cũ không đăng ký được khi bật captcha trong game — chỉ bật khi đa số người chơi đã lên bản mới."
                  />
                  <Space size={10} align="center">
                    <Switch checked={rules.captchaWeb} onChange={(captchaWeb) => change({ captchaWeb })} />
                    <Typography.Text strong>Captcha khi đăng ký trên web</Typography.Text>
                    {rules.captchaWeb !== s.rules.captchaWeb && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false} disabled={!captchaOn}>
                    <Form.Item label="Khi nào hỏi mã" style={{ marginBottom: 10 }}>
                      <Radio.Group
                        value={rules.captchaWhen}
                        onChange={(e) => change({ captchaWhen: e.target.value as CaptchaWhen })}
                      >
                        <Space orientation="vertical" size={6}>
                          <Radio value="always">
                            Luôn hỏi <Hint>(mọi lần đăng ký)</Hint>
                          </Radio>
                          <Radio value="suspicious">
                            Chỉ khi nghi <Hint>(dải IP đang lập nhiều nick)</Hint>
                          </Radio>
                        </Space>
                      </Radio.Group>
                    </Form.Item>
                    {rules.captchaWhen === 'suspicious' && <NumberRow f={SUSPICIOUS_FIELD} rules={rules} s={s} change={change} />}
                  </Form>
                  {!captchaOn && <Hint>Bật một trong hai công tắc trên thì mới sửa được cách hỏi mã.</Hint>}
                </Space>
              </Card>
              <Card size="small" title="Captcha khi đăng nhập" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Space size={10} align="center">
                    <Switch checked={rules.captchaLoginGame} onChange={(captchaLoginGame) => change({ captchaLoginGame })} />
                    <Typography.Text strong>Captcha khi đăng nhập trong game</Typography.Text>
                    {rules.captchaLoginGame !== s.rules.captchaLoginGame && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Alert
                    type={rules.captchaLoginGame ? 'warning' : 'info'}
                    showIcon
                    title={
                      rules.loginWhen === 'always'
                        ? 'Luôn hỏi: bản game chưa có ô mã đăng nhập sẽ không đăng nhập được. Đặt bản tối thiểu (bắt cập nhật) lên bản có ô mã trước khi bật.'
                        : 'Chỉ sau khi sai mật khẩu: chỉ tài khoản vừa bị gõ sai nhiều lần (từ cùng IP) mới bị hỏi mã, trong 1 giờ; người khác chung IP không bị hỏi. Bản game cũ lúc đó không đăng nhập được tài khoản ấy.'
                    }
                  />
                  <Space size={10} align="center">
                    <Switch checked={rules.captchaLoginWeb} onChange={(captchaLoginWeb) => change({ captchaLoginWeb })} />
                    <Typography.Text strong>Captcha khi đăng nhập trên web</Typography.Text>
                    {rules.captchaLoginWeb !== s.rules.captchaLoginWeb && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false} disabled={!loginOn}>
                    <Form.Item label="Khi nào hỏi mã" style={{ marginBottom: 10 }}>
                      <Radio.Group value={rules.loginWhen} onChange={(e) => change({ loginWhen: e.target.value as LoginWhen })}>
                        <Space orientation="vertical" size={6}>
                          <Radio value="afterFails">
                            Chỉ sau khi sai mật khẩu <Hint>(tài khoản đó bị sai nhiều lần trong 1 giờ)</Hint>
                          </Radio>
                          <Radio value="always">
                            Luôn hỏi <Hint>(mọi lần đăng nhập; tự nối lại trong game không hỏi, người đang chơi lúc bật không bị đẩy ra)</Hint>
                          </Radio>
                        </Space>
                      </Radio.Group>
                    </Form.Item>
                    {rules.loginWhen === 'afterFails' && <NumberRow f={LOGIN_FAILS_FIELD} rules={rules} s={s} change={change} />}
                  </Form>
                  {!loginOn && <Hint>Bật một trong hai công tắc trên thì mới sửa được cách hỏi mã.</Hint>}
                </Space>
              </Card>
              <Card size="small" title="Ảnh mã" style={{ marginBottom: 12 }}>
                <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false} disabled={!captchaOn && !loginOn}>
                  {CAPTCHA_FIELDS.map((f) => (
                    <NumberRow key={f.key} f={f} rules={rules} s={s} change={change} />
                  ))}
                </Form>
                <Hint>Dùng chung cho đăng ký và đăng nhập.</Hint>
              </Card>
              <Card size="small" title="Chặn dò mật khẩu" style={{ marginBottom: 12 }}>
                <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false}>
                  {LOGIN_LOCK_FIELDS.map((f) => (
                    <NumberRow key={f.key} f={f} rules={rules} s={s} change={change} />
                  ))}
                </Form>
                <Hint>
                  Luôn chạy, không phụ thuộc captcha; đếm chung đăng nhập trong game và trên web. Quá số lần thì báo "Đăng nhập sai
                  quá nhiều lần", không kiểm mật khẩu nữa tới khi lần sai cũ hết hạn.
                </Hint>
              </Card>
              <Card size="small" title="Giới hạn nick mới">
                <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false}>
                  {LIMIT_FIELDS.map((f) => (
                    <NumberRow key={f.key} f={f} rules={rules} s={s} change={change} />
                  ))}
                </Form>
                <Hint>Quá giới hạn thì nick mới không được tạo. Đếm chung cả đăng ký trong game lẫn trên web.</Hint>
              </Card>
              <Space size={8} wrap style={{ marginTop: 12 }}>
                <Button
                  type="primary"
                  icon={<SaveOutlined />}
                  disabled={!dirty || !!problem}
                  loading={save.isPending}
                  onClick={() => save.mutate(rules, { onSuccess: () => setDraft(null) })}
                >
                  Lưu
                </Button>
                <Button disabled={!dirty || save.isPending} onClick={() => setDraft(null)}>
                  Bỏ thay đổi
                </Button>
                {problem && <Hint danger>{problem}</Hint>}
              </Space>
            </Col>
            <Col xs={24} xl={10}>
              <Card size="small" title="Trạng thái" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Statistic title="Nick lập trong 1 giờ qua" value={s.signupsLastHour} formatter={(v) => formatCount(Number(v))} />
                  <Space size={6} wrap>
                    <Tag color={s.rules.captchaGame ? 'success' : 'default'}>Đăng ký trong game: {s.rules.captchaGame ? 'bật' : 'tắt'}</Tag>
                    <Tag color={s.rules.captchaWeb ? 'success' : 'default'}>Đăng ký trên web: {s.rules.captchaWeb ? 'bật' : 'tắt'}</Tag>
                    {(s.rules.captchaGame || s.rules.captchaWeb) && (
                      <Tag>{s.rules.captchaWhen === 'always' ? 'Luôn hỏi' : `Hỏi khi dải IP lập ≥ ${s.rules.suspiciousAfter} nick/giờ`}</Tag>
                    )}
                  </Space>
                  <Space size={6} wrap>
                    <Tag color={s.rules.captchaLoginGame ? 'success' : 'default'}>
                      Đăng nhập trong game: {s.rules.captchaLoginGame ? 'bật' : 'tắt'}
                    </Tag>
                    <Tag color={s.rules.captchaLoginWeb ? 'success' : 'default'}>
                      Đăng nhập trên web: {s.rules.captchaLoginWeb ? 'bật' : 'tắt'}
                    </Tag>
                    {(s.rules.captchaLoginGame || s.rules.captchaLoginWeb) && (
                      <Tag>{s.rules.loginWhen === 'always' ? 'Luôn hỏi' : `Hỏi khi tài khoản sai ≥ ${s.rules.loginFailsAfter} lần/giờ`}</Tag>
                    )}
                  </Space>
                  <Space size={6} wrap>
                    <Tag color={s.rules.loginIpFails ? 'success' : 'default'}>
                      Chặn IP: {s.rules.loginIpFails ? `${s.rules.loginIpFails} lần sai/${s.rules.loginLockMinutes} phút` : 'tắt'}
                    </Tag>
                    <Tag color={s.rules.loginAccountFails ? 'success' : 'default'}>
                      Chặn tài khoản:{' '}
                      {s.rules.loginAccountFails ? `${s.rules.loginAccountFails} lần sai/${s.rules.loginLockMinutes} phút` : 'tắt'}
                    </Tag>
                  </Space>
                  <Hint>Tính cả game và web, đọc lại mỗi phút.</Hint>
                </Space>
              </Card>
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

/** Một ô số có ngưỡng từ server, như trang Xác minh Gmail. */
function NumberRow({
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
