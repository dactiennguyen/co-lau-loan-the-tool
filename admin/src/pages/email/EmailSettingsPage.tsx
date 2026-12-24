import { useState, type ReactNode } from 'react'
import { Alert, Button, Card, Col, Descriptions, Form, Input, Popconfirm, Row, Space, Switch, Tag, Typography } from 'antd'
import { CheckCircleOutlined, DeleteOutlined, KeyOutlined, MailOutlined, SaveOutlined, SendOutlined, StopOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { useEmailSettings, useSaveEmailSettings, useSendTestEmail } from '@/hooks/useEmailQueries'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { useCan } from '@/hooks/usePerms'
import { ApiError, errorMessage } from '@/lib/apiError'
import { SENDER_EXAMPLE, SENDER_MAX, inactiveReason, isAddress, keyProblem, senderProblem } from '@/lib/email'
import { formatCount, formatTime } from '@/lib/format'

function Section({ title, children }: { title: ReactNode; children: ReactNode }) {
  return (
    <Card size="small" title={title} style={{ marginBottom: 12 }}>
      {children}
    </Card>
  )
}

/** Lời Resend trả khi từ chối thư thử (`details.resend` của lỗi 400), nếu có. */
function resendDetail(e: unknown): string | null {
  const d = e instanceof ApiError ? e.details?.resend : undefined
  if (d == null || d === '') return null
  return typeof d === 'string' ? d : JSON.stringify(d)
}

/**
 * Hệ thống › Bảo vệ tài khoản › Gửi email (docs/rules/admin.md#gửi-email): gửi mã Quên mật khẩu qua Resend. Công tắc, địa chỉ gửi, key (server
 * không trả key, chỉ 4 ký tự cuối) lưu riêng, không thuộc khoá cấu hình nào; gửi thử dùng bản đã lưu. Chỉ Super admin.
 */
export function EmailSettingsPage() {
  const q = useEmailSettings()
  const save = useSaveEmailSettings()
  const test = useSendTestEmail()
  const canEdit = useCan('accounts')
  const s = q.data

  // Bản nháp: null = chưa đổi (theo bản đã lưu).
  const [enabledDraft, setEnabled] = useState<boolean | null>(null)
  const [senderDraft, setSender] = useState<string | null>(null)
  const [key, setKey] = useState('')
  const [to, setTo] = useState('')

  const enabled = enabledDraft ?? s?.enabled ?? false
  const sender = senderDraft ?? s?.sender ?? ''
  const newKey = key.trim()
  const dirty = !!s && (enabled !== s.enabled || sender.trim() !== s.sender || newKey !== '')
  useLeaveGuard(dirty)

  // Như server: địa chỉ gửi trống được khi tắt; bật cần key (đã lưu hay key mới).
  const senderErr = sender.trim() || enabled ? senderProblem(sender) : null
  const keyErr = s && newKey ? keyProblem(newKey, s.keyMin, s.keyMax) : null
  const noKey = s && enabled && !s.hasKey && !newKey ? 'Chưa nhập key Resend nên chưa bật được' : null
  const blocked = !!(senderErr || keyErr || noKey)

  const resetDraft = () => {
    setEnabled(null)
    setSender(null)
    setKey('')
  }
  const submit = () =>
    save.mutate({ enabled, sender: sender.trim(), apiKey: newKey || null }, { onSuccess: resetDraft })
  // Xoá key thì công tắc về Tắt (server không cho bật khi không có key); giữ địa chỉ gửi đã lưu, không lấy bản nháp.
  const clearKey = () => {
    if (!s) return
    save.mutate(
      { enabled: false, sender: s.sender, apiKey: '' },
      {
        onSuccess: () => {
          setEnabled(null)
          setKey('')
        },
      },
    )
  }

  const toValue = to.trim()
  const toErr = toValue && !isAddress(toValue) ? 'Địa chỉ nhận thư thử không hợp lệ' : null
  const testDetail = resendDetail(test.error)
  const reason = s && s.enabled && !s.active ? inactiveReason(s) : null

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Người chơi quên mật khẩu nhập tên tài khoản ở trang Quên mật khẩu của web; server gửi mã vào Gmail của tài khoản qua{' '}
          <Typography.Link href="https://resend.com" target="_blank" rel="noreferrer">
            Resend
          </Typography.Link>{' '}
          rồi người chơi nhập mã để đặt mật khẩu mới. Lưu có hiệu lực ngay, không cần khởi động lại server. Key Resend chỉ nằm trên
          server: trang và lịch sử thao tác chỉ hiện 4 ký tự cuối. Tắt thì trang Quên mật khẩu báo “đang tắt, hãy liên hệ quản trị
          viên”. Tab Xác minh Gmail cũng gửi thư qua đây: tắt thì xác minh tạm ngừng.
        </Typography.Paragraph>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được cấu hình gửi email')} />}
        {s && (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
              <Section title="Trạng thái">
                <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                  <Space size={10} align="center" wrap>
                    {s.active ? (
                      <Tag color="success" icon={<CheckCircleOutlined />}>
                        Đang chạy
                      </Tag>
                    ) : (
                      <Tag color="warning" icon={<StopOutlined />}>
                        Đang tắt
                      </Tag>
                    )}
                    <Typography.Text type="secondary">
                      {s.active ? 'Người chơi xin được mã qua email.' : 'Người chơi chưa lấy lại mật khẩu qua email được.'}
                    </Typography.Text>
                  </Space>
                  {s.enabled && !s.active && (
                    <Alert
                      type="warning"
                      showIcon
                      title="Công tắc đang bật nhưng chưa chạy"
                      description={`Thiếu: ${reason ?? 'cấu hình server chưa đủ (tải lại trang để xem bản mới)'}. Sửa bên dưới rồi Lưu.`}
                    />
                  )}
                  <Space size={10} align="center">
                    <Switch checked={enabled} disabled={!canEdit} onChange={(v) => setEnabled(v)} />
                    <Typography.Text strong>Bật gửi thư quên mật khẩu</Typography.Text>
                    {enabled !== s.enabled && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  {noKey && <Hint danger>{noKey}</Hint>}
                </Space>
              </Section>

              <Section title="Resend">
                <Form layout="vertical">
                  <Form.Item
                    label="Địa chỉ gửi"
                    validateStatus={senderErr ? 'error' : undefined}
                    help={senderErr ?? undefined}
                    extra={
                      <>
                        Dạng <Typography.Text code>no-reply@tên-miền</Typography.Text> hoặc{' '}
                        <Typography.Text code>Tên &lt;no-reply@tên-miền&gt;</Typography.Text>. Tên miền phải đã xác minh trên
                        Resend (Domains), nếu không Resend từ chối thư: dùng Gửi thử để kiểm.
                      </>
                    }
                  >
                    <Input
                      maxLength={SENDER_MAX}
                      style={{ maxWidth: 460 }}
                      placeholder={SENDER_EXAMPLE}
                      value={sender}
                      disabled={!canEdit}
                      onChange={(e) => setSender(e.target.value)}
                    />
                  </Form.Item>
                  <Form.Item
                    label={
                      <Space size={6}>
                        <KeyOutlined /> API key
                      </Space>
                    }
                    validateStatus={keyErr ? 'error' : undefined}
                    help={keyErr ?? undefined}
                    extra={`Dài ${s.keyMin}–${s.keyMax} ký tự, chữ, số và ký hiệu, không dấu cách (key Resend bắt đầu bằng re_). Bỏ trống thì giữ key đang dùng.`}
                  >
                    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
                      <Space size={8} wrap>
                        {s.hasKey ? (
                          <>
                            <Typography.Text>
                              Key đang dùng: <Typography.Text code>…{s.keyHint}</Typography.Text>
                            </Typography.Text>
                            <Popconfirm
                              title="Xoá key Resend?"
                              description={
                                s.enabled
                                  ? 'Công tắc về Tắt: người chơi không lấy lại mật khẩu qua email được cho tới khi nhập key mới và bật lại.'
                                  : 'Không gửi được thư (kể cả thư thử) cho tới khi nhập key mới.'
                              }
                              okText="Xoá key"
                              okButtonProps={{ danger: true }}
                              cancelText="Huỷ"
                              onConfirm={clearKey}
                              disabled={!canEdit}
                            >
                              <Button
                                danger
                                size="small"
                                icon={<DeleteOutlined />}
                                disabled={!canEdit}
                                loading={save.isPending && save.variables?.apiKey === ''}
                              >
                                Xoá key
                              </Button>
                            </Popconfirm>
                          </>
                        ) : (
                          <Typography.Text type="warning">Chưa có key</Typography.Text>
                        )}
                      </Space>
                      <Input.Password
                        className="num"
                        style={{ maxWidth: 460 }}
                        placeholder={s.hasKey ? 'Nhập key mới để thay (bỏ trống: giữ key đang dùng)' : 'Dán key Resend (re_…)'}
                        value={key}
                        status={keyErr ? 'error' : undefined}
                        disabled={!canEdit}
                        autoComplete="new-password"
                        onChange={(e) => setKey(e.target.value)}
                      />
                    </Space>
                  </Form.Item>
                </Form>
                <Space size={8} wrap>
                  <Button
                    type="primary"
                    icon={<SaveOutlined />}
                    disabled={!canEdit || !dirty || blocked}
                    loading={save.isPending && save.variables?.apiKey !== ''}
                    onClick={submit}
                  >
                    Lưu
                  </Button>
                  <Button disabled={!dirty || save.isPending} onClick={resetDraft}>
                    Bỏ thay đổi
                  </Button>
                </Space>
                {save.error && (
                  <Alert style={{ marginTop: 10 }} type="error" showIcon title={errorMessage(save.error, 'Không lưu được')} />
                )}
              </Section>
            </Col>

            <Col xs={24} xl={10}>
              <Section
                title={
                  <Space size={6}>
                    <SendOutlined /> Gửi thử
                  </Space>
                }
              >
                <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                  <Hint>
                    Gửi một thư bằng key và địa chỉ gửi <b>đã lưu</b> (cả khi công tắc tắt), để kiểm key và tên miền trước khi bật.
                  </Hint>
                  {dirty && <Alert type="info" showIcon title="Có thay đổi chưa lưu: thư thử vẫn dùng bản đã lưu." />}
                  <Form layout="vertical" onFinish={() => test.mutate(toValue)}>
                    <Form.Item label="Gửi thử tới" validateStatus={toErr ? 'error' : undefined} help={toErr ?? undefined} style={{ marginBottom: 0 }}>
                      <Space.Compact style={{ width: '100%', maxWidth: 420 }}>
                        <Input
                          type="email"
                          placeholder="ban@gmail.com"
                          value={to}
                          disabled={!canEdit}
                          onChange={(e) => {
                            setTo(e.target.value)
                            if (test.isError || test.isSuccess) test.reset()
                          }}
                        />
                        <Button
                          type="primary"
                          htmlType="submit"
                          icon={<MailOutlined />}
                          disabled={!canEdit || !toValue || !!toErr || !s.hasKey}
                          loading={test.isPending}
                        >
                          Gửi thử
                        </Button>
                      </Space.Compact>
                    </Form.Item>
                  </Form>
                  {!s.hasKey && <Hint danger>Chưa có key: lưu key trước rồi gửi thử.</Hint>}
                  {test.isError && (
                    <Alert
                      type="error"
                      showIcon
                      title={errorMessage(test.error, 'Không gửi được thư thử')}
                      description={
                        testDetail ? (
                          <>
                            Resend trả lời: <Typography.Text code>{testDetail}</Typography.Text>
                          </>
                        ) : undefined
                      }
                    />
                  )}
                  {test.isSuccess && (
                    <Alert
                      type="success"
                      showIcon
                      title={`Đã gửi tới ${test.data.to}`}
                      description="Mở hộp thư (cả mục Thư rác, Quảng cáo) để xem. Không thấy thư thì xem mục Emails trên Resend."
                    />
                  )}
                </Space>
              </Section>

              <Section title="Giới hạn và lần sửa">
                <Descriptions size="small" bordered column={1} styles={{ label: { whiteSpace: 'nowrap' } }}>
                  <Descriptions.Item label="Mã dùng được">
                    <span className="num">{formatCount(s.codeMinutes)}</span> phút, một lần
                  </Descriptions.Item>
                  <Descriptions.Item label="Gửi lại mã sau">
                    <span className="num">{formatCount(s.resendSecs)}</span> giây
                  </Descriptions.Item>
                  <Descriptions.Item label="Tối đa">
                    <span className="num">{formatCount(s.sendsPerHour)}</span> thư mỗi giờ mỗi tài khoản
                  </Descriptions.Item>
                  <Descriptions.Item label="Sửa lần cuối">
                    {s.updatedAt ? (
                      <>
                        {s.updatedBy ?? '—'} · <span className="num">{formatTime(s.updatedAt)}</span>
                      </>
                    ) : (
                      <Typography.Text type="secondary">chưa lưu lần nào</Typography.Text>
                    )}
                  </Descriptions.Item>
                </Descriptions>
                <div style={{ marginTop: 6 }}>
                  <Hint>Các giới hạn do server đặt, không sửa ở đây.</Hint>
                </div>
              </Section>
            </Col>
          </Row>
        )}
      </Space>
    </Card>
  )
}
