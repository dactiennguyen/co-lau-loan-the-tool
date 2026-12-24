import { Link } from 'react-router-dom'
import { Alert, Card, Form, Radio, Space, Tag, Typography } from 'antd'
import { CheckCircleOutlined, StopOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { useEmailVerify } from '@/hooks/useEmailVerifyQueries'
import { useGuardDraft } from '@/hooks/useRegisterGuardQueries'
import { LOGIN_FAILS_FIELD, LOGIN_LOCK_FIELDS } from '@/lib/registerGuard'
import type { LoginWhen } from '@/types/registerGuard'
import { CaptchaImageCard, GUARD_FORM, GuardShell, NumberRow, OnTag, SwitchRow } from './guardParts'

/**
 * Hệ thống › Bảo vệ tài khoản › Đăng nhập (docs/rules/admin.md#chống-lập-nick): captcha khi đăng nhập (trong game,
 * trên web) và chặn dò mật khẩu theo IP, theo tài khoản. Cùng bảng luật với tab Đăng ký. Cột phải nhắc bước mã Gmail
 * (tab Xác minh Gmail) để thấy đủ các bước người chơi bị hỏi lúc đăng nhập. Chỉ Super admin.
 */
export function LoginGuardPage() {
  const g = useGuardDraft()
  const verify = useEmailVerify().data
  return (
    <GuardShell
      g={g}
      intro={
        <>
          Chặn dò mật khẩu: hỏi mã captcha lúc đăng nhập và giới hạn số lần đăng nhập sai. Giới hạn luôn chạy, cả khi captcha
          tắt. Lưu có hiệu lực từ lần đăng nhập sau, không đẩy người đang chơi ra.
        </>
      }
      side={(s) => (
        <>
          <Card size="small" title="Trạng thái" style={{ marginBottom: 12 }}>
            <Space orientation="vertical" size={12} style={{ width: '100%' }}>
              <Space size={6} wrap>
                <OnTag on={s.rules.captchaLoginGame}>Captcha trong game: {s.rules.captchaLoginGame ? 'bật' : 'tắt'}</OnTag>
                <OnTag on={s.rules.captchaLoginWeb}>Captcha trên web: {s.rules.captchaLoginWeb ? 'bật' : 'tắt'}</OnTag>
                {(s.rules.captchaLoginGame || s.rules.captchaLoginWeb) && (
                  <Tag>{s.rules.loginWhen === 'always' ? 'Luôn hỏi' : `Hỏi khi tài khoản sai ≥ ${s.rules.loginFailsAfter} lần/giờ`}</Tag>
                )}
              </Space>
              <Space size={6} wrap>
                <OnTag on={s.rules.loginIpFails > 0}>
                  Chặn IP: {s.rules.loginIpFails ? `${s.rules.loginIpFails} lần sai/${s.rules.loginLockMinutes} phút` : 'tắt'}
                </OnTag>
                <OnTag on={s.rules.loginAccountFails > 0}>
                  Chặn tài khoản: {s.rules.loginAccountFails ? `${s.rules.loginAccountFails} lần sai/${s.rules.loginLockMinutes} phút` : 'tắt'}
                </OnTag>
              </Space>
            </Space>
          </Card>
          {verify && (
            <Card size="small" title="Mã Gmail khi đăng nhập game" style={{ marginBottom: 12 }}>
              <Space orientation="vertical" size={6}>
                <Space size={8} wrap>
                  {verify.active ? (
                    <Tag color="success" icon={<CheckCircleOutlined />}>
                      Đang chạy
                    </Tag>
                  ) : (
                    <Tag color="warning" icon={<StopOutlined />}>
                      Đang tắt
                    </Tag>
                  )}
                  {verify.rules.enabled && <Tag>{verify.rules.required ? 'Bắt buộc' : 'Chỉ nhắc'}</Tag>}
                </Space>
                <Typography.Text type="secondary">
                  Tài khoản chưa xác minh Gmail bị hỏi mã 6 số sau khi nhập đúng mật khẩu.
                </Typography.Text>
                <Hint>
                  Bật, tắt ở tab <Link to="/account-guard/gmail">Xác minh Gmail</Link>.
                </Hint>
              </Space>
            </Card>
          )}
        </>
      )}
    >
      {(rules, s) => {
        const loginOn = rules.captchaLoginGame || rules.captchaLoginWeb
        return (
          <>
            <Card size="small" title="Captcha khi đăng nhập" style={{ marginBottom: 12 }}>
              <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                <SwitchRow
                  label="Captcha khi đăng nhập trong game"
                  checked={rules.captchaLoginGame}
                  saved={s.rules.captchaLoginGame}
                  onChange={(captchaLoginGame) => g.change({ captchaLoginGame })}
                />
                <Alert
                  type={rules.captchaLoginGame ? 'warning' : 'info'}
                  showIcon
                  title={
                    rules.loginWhen === 'always'
                      ? 'Luôn hỏi: bản game chưa có ô mã đăng nhập sẽ không đăng nhập được. Đặt bản tối thiểu (bắt cập nhật) lên bản có ô mã trước khi bật.'
                      : 'Chỉ sau khi sai mật khẩu: chỉ tài khoản vừa bị gõ sai nhiều lần (từ cùng IP) mới bị hỏi mã, trong 1 giờ; người khác chung IP không bị hỏi. Bản game cũ lúc đó không đăng nhập được tài khoản ấy.'
                  }
                />
                <SwitchRow
                  label="Captcha khi đăng nhập trên web"
                  checked={rules.captchaLoginWeb}
                  saved={s.rules.captchaLoginWeb}
                  onChange={(captchaLoginWeb) => g.change({ captchaLoginWeb })}
                />
                <Form {...GUARD_FORM} disabled={!loginOn}>
                  <Form.Item label="Khi nào hỏi mã" style={{ marginBottom: 10 }}>
                    <Radio.Group value={rules.loginWhen} onChange={(e) => g.change({ loginWhen: e.target.value as LoginWhen })}>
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
                  {rules.loginWhen === 'afterFails' && <NumberRow f={LOGIN_FAILS_FIELD} rules={rules} s={s} change={g.change} />}
                </Form>
                {!loginOn && <Hint>Bật một trong hai công tắc trên thì mới sửa được cách hỏi mã.</Hint>}
              </Space>
            </Card>
            <CaptchaImageCard g={g} other="Đăng ký" />
            <Card size="small" title="Chặn dò mật khẩu">
              <Form {...GUARD_FORM}>
                {LOGIN_LOCK_FIELDS.map((f) => (
                  <NumberRow key={f.key} f={f} rules={rules} s={s} change={g.change} />
                ))}
              </Form>
              <Hint>
                Luôn chạy, không phụ thuộc captcha; đếm chung đăng nhập trong game và trên web. Quá số lần thì báo "Đăng nhập sai
                quá nhiều lần", không kiểm mật khẩu nữa tới khi lần sai cũ hết hạn.
              </Hint>
            </Card>
          </>
        )
      }}
    </GuardShell>
  )
}
