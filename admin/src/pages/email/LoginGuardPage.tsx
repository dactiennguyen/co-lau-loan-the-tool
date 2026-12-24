import { Link } from 'react-router-dom'
import { Alert, Card, Form, Radio, Space, Switch, Tag, Typography } from 'antd'
import { CheckCircleOutlined, StopOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { useVerifyDraft } from '@/hooks/useEmailVerifyQueries'
import { errorMessage } from '@/lib/apiError'
import { useGuardDraft } from '@/hooks/useRegisterGuardQueries'
import { formatCount } from '@/lib/format'
import { LOGIN_FAILS_FIELD, LOGIN_LOCK_FIELDS } from '@/lib/registerGuard'
import type { LoginWhen } from '@/types/registerGuard'
import { CaptchaImageCard, GUARD_FORM, GuardShell, NumberRow, OnTag, SwitchRow } from './guardParts'

/**
 * Hệ thống › Bảo vệ tài khoản › Đăng nhập: mọi thứ người chơi bị hỏi lúc đăng nhập. Xác minh Gmail (công tắc, Chỉ nhắc hay
 * Bắt buộc: bảng luật `email-verify`, docs/rules/admin.md#xác-minh-gmail), captcha khi đăng nhập và chặn dò mật khẩu (bảng
 * luật `register-guard`, chung với tab Đăng ký: docs/rules/admin.md#chống-lập-nick). Một nút Lưu cho cả hai bảng: bảng nào
 * có ô đổi thì gửi bảng đó. Giới hạn mã Gmail và tra tài khoản ở tab Xác minh Gmail. Chỉ Super admin.
 */
export function LoginGuardPage() {
  const v = useVerifyDraft()
  const guard = useGuardDraft(v.dirty)
  const verify = v.s
  // Thanh Lưu của tab lo cả hai bản nháp.
  const g = {
    ...guard,
    dirty: guard.dirty || v.dirty,
    problem: guard.problem ?? (v.dirty ? v.problem : null),
    saving: guard.saving || v.saving,
    submit: () => {
      if (guard.dirty) guard.submit()
      if (v.dirty) v.submit()
    },
    reset: () => {
      guard.reset()
      v.reset()
    },
  }
  return (
    <GuardShell
      g={g}
      intro={
        <>
          Các bước người chơi gặp lúc đăng nhập: mã captcha, giới hạn số lần đăng nhập sai (luôn chạy, cả khi captcha tắt) và mã
          6 số gửi tới Gmail cho tài khoản chưa xác minh. Lưu có hiệu lực từ lần đăng nhập sau, không đẩy người đang chơi ra.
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
            <Card size="small" title="Xác minh Gmail" style={{ marginBottom: 12 }}>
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
                  <span className="num">{formatCount(verify.verified)}</span> / <span className="num">{formatCount(verify.accounts)}</span> tài
                  khoản đã xác minh
                </Typography.Text>
                <Hint>
                  Giới hạn mã, số nick mỗi Gmail và tra một tài khoản ở tab <Link to="/account-guard/gmail">Xác minh Gmail</Link>.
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
            {v.error && <Alert type="error" showIcon title={errorMessage(v.error, 'Không đọc được cấu hình xác minh Gmail')} style={{ marginBottom: 12 }} />}
            {verify && v.rules && (
              <Card size="small" title="Xác minh Gmail khi đăng nhập game" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Hint>
                    Tài khoản chưa xác minh Gmail, sau khi nhập đúng mật khẩu, thấy hộp nhập mã 6 số gửi tới Gmail lúc đăng ký. Xác
                    minh một lần là xong, lần sau không hỏi nữa.
                  </Hint>
                  {!verify.emailActive && (
                    <Alert
                      type={verify.rules.enabled ? 'warning' : 'info'}
                      showIcon
                      title="Gửi email chưa chạy"
                      description={
                        <>
                          {verify.rules.enabled
                            ? 'Xác minh tạm ngừng: không gửi được mã nên không ai bị hỏi. '
                            : 'Cần bật phần gửi thư trước rồi mới bật được xác minh. '}
                          <Link to="/account-guard/email">Mở tab Gửi email</Link>
                        </>
                      }
                    />
                  )}
                  <Space size={10} align="center">
                    <Switch
                      checked={v.rules.enabled}
                      disabled={!v.rules.enabled && !verify.emailActive}
                      onChange={(enabled) => v.change({ enabled })}
                    />
                    <Typography.Text strong>Bật xác minh Gmail khi đăng nhập</Typography.Text>
                    {v.rules.enabled !== verify.rules.enabled && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Radio.Group value={v.rules.required} onChange={(e) => v.change({ required: e.target.value as boolean })}>
                    <Space orientation="vertical" size={6}>
                      <Radio value={false}>
                        Chỉ nhắc <Hint>(có nút Để sau, vẫn vào được game)</Hint>
                      </Radio>
                      <Radio value={true}>
                        Bắt buộc <Hint>(chưa xác minh thì không vào được game)</Hint>
                      </Radio>
                    </Space>
                  </Radio.Group>
                  {v.rules.enabled && v.rules.required && verify.verified < verify.accounts && (
                    <Alert
                      type="warning"
                      showIcon
                      title={`${formatCount(verify.accounts - verify.verified)} tài khoản sẽ bị hỏi mã ở lần đăng nhập sau`}
                      description="Người chơi cần bản game có hộp xác minh; bản cũ chỉ hiện câu báo phải cập nhật. Nên để Chỉ nhắc vài ngày trước, và xem hạn mức thư mỗi ngày của dịch vụ gửi thư (tab Gửi email)."
                    />
                  )}
                </Space>
              </Card>
            )}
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
