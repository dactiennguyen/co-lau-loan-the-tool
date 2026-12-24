import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert, Button, Card, Col, Descriptions, Form, Input, Radio, Row, Space, Switch, Tag, Typography } from 'antd'
import { CheckCircleOutlined, SaveOutlined, SearchOutlined, StopOutlined } from '@ant-design/icons'
import { AccountVerifyCell } from '@/components/AccountVerifyCell'
import { Hint, IntInput } from '@/components/config/fields'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { useAccountVerify, useEmailVerify, useSaveEmailVerify } from '@/hooks/useEmailVerifyQueries'
import { errorMessage } from '@/lib/apiError'
import { VERIFY_FIELDS, numberProblem, sameRules, verifyProblem } from '@/lib/emailVerify'
import { formatCount, formatTime } from '@/lib/format'
import type { EmailVerifyRules } from '@/types/emailVerify'

/**
 * Hệ thống › Bảo vệ tài khoản › Xác minh Gmail (docs/rules/admin.md#xác-minh-gmail): hỏi mã 6 số gửi tới Gmail khi tài
 * khoản chưa xác minh đăng nhập game. Thư đi qua tab Gửi email nên phần đó phải đang chạy mới bật được. Chỉ Super admin.
 */
export function EmailVerifyPage() {
  const q = useEmailVerify()
  const save = useSaveEmailVerify()
  const s = q.data
  const [draft, setDraft] = useState<EmailVerifyRules | null>(null)
  const [typed, setTyped] = useState('')
  const [username, setUsername] = useState<string | null>(null)
  const account = useAccountVerify(username)

  const rules = draft ?? s?.rules
  const dirty = !!s && !!draft && !sameRules(draft, s.rules)
  useLeaveGuard(dirty)
  const problem = s && rules ? verifyProblem(rules, s) : null
  const change = (patch: Partial<EmailVerifyRules>) => rules && setDraft({ ...rules, ...patch })
  const search = () => {
    const u = typed.trim().toLowerCase()
    if (!u) return
    if (u === username) void account.refetch()
    else setUsername(u)
  }

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Khi bật, tài khoản chưa xác minh đăng nhập game sẽ thấy hộp nhập mã. Mã gửi tới Gmail lúc
          đăng ký; người chơi không tự đổi được Gmail, chỉ quản trị viên đổi. Mỗi Gmail chỉ lập
          được số nick đặt ở dưới: áp dụng lúc tạo nick, cả khi công tắc tắt. Lưu có hiệu lực từ lần đăng nhập sau, không đẩy người đang chơi ra.
        </Typography.Paragraph>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được cấu hình xác minh')} />}
        {s && rules && (
          <Row gutter={[16, 12]}>
            <Col xs={24} xl={14}>
              <Card size="small" title="Trạng thái" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                  <Space size={10} wrap>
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
                      <span className="num">{formatCount(s.verified)}</span> / <span className="num">{formatCount(s.accounts)}</span> tài
                      khoản đã xác minh
                    </Typography.Text>
                  </Space>
                  {!s.emailActive && (
                    <Alert
                      type={s.rules.enabled ? 'warning' : 'info'}
                      showIcon
                      title="Gửi email chưa chạy"
                      description={
                        <>
                          {s.rules.enabled
                            ? 'Xác minh tạm ngừng: không gửi được mã nên không ai bị hỏi. '
                            : 'Cần bật phần gửi thư trước rồi mới bật được xác minh. '}
                          <Link to="/account-guard/email">Mở tab Gửi email</Link>
                        </>
                      }
                    />
                  )}
                  <Space size={10} align="center">
                    <Switch
                      checked={rules.enabled}
                      disabled={!rules.enabled && !s.emailActive}
                      onChange={(enabled) => change({ enabled })}
                    />
                    <Typography.Text strong>Bật xác minh Gmail khi đăng nhập</Typography.Text>
                    {rules.enabled !== s.rules.enabled && <Tag color="processing">chưa lưu</Tag>}
                  </Space>
                  <Radio.Group value={rules.required} onChange={(e) => change({ required: e.target.value as boolean })}>
                    <Space orientation="vertical" size={6}>
                      <Radio value={false}>
                        Chỉ nhắc <Hint>(có nút Để sau, vẫn vào được game)</Hint>
                      </Radio>
                      <Radio value={true}>
                        Bắt buộc <Hint>(chưa xác minh thì không vào được game)</Hint>
                      </Radio>
                    </Space>
                  </Radio.Group>
                  {rules.enabled && rules.required && s.verified < s.accounts && (
                    <Alert
                      type="warning"
                      showIcon
                      title={`${formatCount(s.accounts - s.verified)} tài khoản sẽ bị hỏi mã ở lần đăng nhập sau`}
                      description="Người chơi cần bản game có hộp xác minh; bản cũ chỉ hiện câu báo phải cập nhật. Nên để Chỉ nhắc vài ngày trước, và xem hạn mức thư mỗi ngày của Resend."
                    />
                  )}
                  {s.stuck > 0 && (
                    <Alert
                      type="warning"
                      showIcon
                      title={`${formatCount(s.stuck)} tài khoản không tự xác minh được`}
                      description="Không có Gmail, hay chung Gmail với nick khác nhiều hơn giới hạn đang lưu. Tăng số nick mỗi Gmail, hoặc đổi Gmail, đánh dấu tay cho từng người."
                    />
                  )}
                </Space>
              </Card>
              <Card size="small" title="Giới hạn">
                <Form layout="horizontal" labelCol={{ flex: '230px' }} labelAlign="start" colon={false}>
                  {VERIFY_FIELDS.map((f) => {
                    const [min, max] = s.bounds[f.key]
                    const bad = numberProblem(rules[f.key], s.bounds[f.key])
                    return (
                      <Form.Item
                        key={f.key}
                        label={f.label}
                        validateStatus={bad ? 'error' : undefined}
                        help={bad ?? undefined}
                        style={{ marginBottom: 10 }}
                      >
                        <Space size={8} wrap>
                          <IntInput value={rules[f.key]} min={min} max={max} onChange={(v) => change({ [f.key]: v })} />
                          <span>{f.unit}</span>
                          <Hint>{f.hint}</Hint>
                        </Space>
                      </Form.Item>
                    )
                  })}
                </Form>
                <Hint>
                  Chỉ nhận @gmail.com. Địa chỉ kiểu ten+1@gmail.com bị từ chối; t.en@gmail.com và ten@gmail.com tính là cùng một Gmail.
                </Hint>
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
              <Card size="small" title="Tra và sửa một tài khoản" style={{ marginBottom: 12 }}>
                <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                  <Space.Compact style={{ width: '100%', maxWidth: 420 }}>
                    <Input
                      placeholder="Tên đăng nhập"
                      value={typed}
                      onChange={(e) => setTyped(e.target.value)}
                      onPressEnter={search}
                    />
                    <Button type="primary" icon={<SearchOutlined />} disabled={!typed.trim()} loading={account.isFetching} onClick={search}>
                      Tra
                    </Button>
                  </Space.Compact>
                  <Hint>Tra được cả tài khoản chưa tạo nhân vật.</Hint>
                  {account.error && <Alert type="error" showIcon title={errorMessage(account.error, 'Không có tài khoản này')} />}
                  {account.data && !account.error && (
                    <Descriptions size="small" bordered column={1} styles={{ label: { whiteSpace: 'nowrap' } }}>
                      <Descriptions.Item label="Tài khoản">{account.data.username}</Descriptions.Item>
                      <Descriptions.Item label="Nhân vật">
                        {account.data.characterId != null ? (
                          <Link to={`/players/${account.data.characterId}`}>{account.data.characterName}</Link>
                        ) : (
                          <Typography.Text type="secondary">chưa tạo</Typography.Text>
                        )}
                      </Descriptions.Item>
                      <Descriptions.Item label="Gmail">
                        <AccountVerifyCell account={account.data} />
                      </Descriptions.Item>
                    </Descriptions>
                  )}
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
