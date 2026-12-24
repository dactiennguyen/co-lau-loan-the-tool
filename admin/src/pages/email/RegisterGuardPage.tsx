import { Link } from 'react-router-dom'
import { Alert, Card, Form, Radio, Space, Statistic, Tag } from 'antd'
import { Hint } from '@/components/config/fields'
import { useEmailVerify } from '@/hooks/useEmailVerifyQueries'
import { useGuardDraft } from '@/hooks/useRegisterGuardQueries'
import { formatCount } from '@/lib/format'
import { LIMIT_FIELDS, SUSPICIOUS_FIELD } from '@/lib/registerGuard'
import type { CaptchaWhen } from '@/types/registerGuard'
import { CaptchaImageCard, GUARD_FORM, GuardShell, NumberRow, OnTag, SwitchRow } from './guardParts'

/**
 * Hệ thống › Bảo vệ tài khoản › Đăng ký (docs/rules/admin.md#chống-lập-nick): captcha khi đăng ký (trong game, trên
 * web) và giới hạn số nick mới mỗi giờ theo IP, theo dải IP /24 và cả server. Lưu có hiệu lực từ lần đăng ký sau. Chỉ
 * Super admin.
 */
export function RegisterGuardPage() {
  const g = useGuardDraft()
  const verify = useEmailVerify().data
  return (
    <GuardShell
      g={g}
      intro={
        <>
          Chặn lập nick hàng loạt: hỏi mã captcha lúc đăng ký và giới hạn số nick mới mỗi giờ. Giới hạn áp dụng cả khi captcha
          tắt. Lưu có hiệu lực từ lần đăng ký sau, không ảnh hưởng người đang chơi.
        </>
      }
      side={(s) => (
        <>
          <Card size="small" title="Trạng thái" style={{ marginBottom: 12 }}>
            <Space orientation="vertical" size={12} style={{ width: '100%' }}>
              <Statistic title="Nick lập trong 1 giờ qua" value={s.signupsLastHour} formatter={(v) => formatCount(Number(v))} />
              <Space size={6} wrap>
                <OnTag on={s.rules.captchaGame}>Captcha trong game: {s.rules.captchaGame ? 'bật' : 'tắt'}</OnTag>
                <OnTag on={s.rules.captchaWeb}>Captcha trên web: {s.rules.captchaWeb ? 'bật' : 'tắt'}</OnTag>
                {(s.rules.captchaGame || s.rules.captchaWeb) && (
                  <Tag>{s.rules.captchaWhen === 'always' ? 'Luôn hỏi' : `Hỏi khi dải IP lập ≥ ${s.rules.suspiciousAfter} nick/giờ`}</Tag>
                )}
              </Space>
              <Hint>Tính cả game và web, đọc lại mỗi phút.</Hint>
            </Space>
          </Card>
          {verify && (
            <Card size="small" title="Số nick mỗi Gmail" style={{ marginBottom: 12 }}>
              <Space orientation="vertical" size={6}>
                <span>
                  {verify.rules.accountsPerGmail > 0 ? (
                    <>
                      Mỗi Gmail lập được tối đa <b className="num">{formatCount(verify.rules.accountsPerGmail)}</b> tài khoản.
                    </>
                  ) : (
                    'Mỗi Gmail lập được bao nhiêu tài khoản cũng được.'
                  )}
                </span>
                <Hint>
                  Sửa ở tab <Link to="/account-guard/gmail">Xác minh Gmail</Link>.
                </Hint>
              </Space>
            </Card>
          )}
        </>
      )}
    >
      {(rules, s) => {
        const captchaOn = rules.captchaGame || rules.captchaWeb
        return (
          <>
            <Card size="small" title="Captcha khi đăng ký" style={{ marginBottom: 12 }}>
              <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                <SwitchRow
                  label="Captcha khi đăng ký trong game"
                  checked={rules.captchaGame}
                  saved={s.rules.captchaGame}
                  onChange={(captchaGame) => g.change({ captchaGame })}
                />
                <Alert
                  type={rules.captchaGame ? 'warning' : 'info'}
                  showIcon
                  title="Bản game cũ không đăng ký được khi bật captcha trong game — chỉ bật khi đa số người chơi đã lên bản mới."
                />
                <SwitchRow
                  label="Captcha khi đăng ký trên web"
                  checked={rules.captchaWeb}
                  saved={s.rules.captchaWeb}
                  onChange={(captchaWeb) => g.change({ captchaWeb })}
                />
                <Form {...GUARD_FORM} disabled={!captchaOn}>
                  <Form.Item label="Khi nào hỏi mã" style={{ marginBottom: 10 }}>
                    <Radio.Group value={rules.captchaWhen} onChange={(e) => g.change({ captchaWhen: e.target.value as CaptchaWhen })}>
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
                  {rules.captchaWhen === 'suspicious' && <NumberRow f={SUSPICIOUS_FIELD} rules={rules} s={s} change={g.change} />}
                </Form>
                {!captchaOn && <Hint>Bật một trong hai công tắc trên thì mới sửa được cách hỏi mã.</Hint>}
              </Space>
            </Card>
            <CaptchaImageCard g={g} other="Đăng nhập" />
            <Card size="small" title="Giới hạn nick mới">
              <Form {...GUARD_FORM}>
                {LIMIT_FIELDS.map((f) => (
                  <NumberRow key={f.key} f={f} rules={rules} s={s} change={g.change} />
                ))}
              </Form>
              <Hint>Quá giới hạn thì nick mới không được tạo. Đếm chung cả đăng ký trong game lẫn trên web.</Hint>
            </Card>
          </>
        )
      }}
    </GuardShell>
  )
}
