import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert, Button, Card, Col, Descriptions, Form, Input, Row, Space, Tag, Typography } from 'antd'
import { CheckCircleOutlined, SaveOutlined, SearchOutlined, StopOutlined } from '@ant-design/icons'
import { AccountVerifyCell } from '@/components/AccountVerifyCell'
import { Hint, IntInput } from '@/components/config/fields'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { useAccountVerify, useVerifyDraft } from '@/hooks/useEmailVerifyQueries'
import { errorMessage } from '@/lib/apiError'
import { VERIFY_FIELDS, numberProblem } from '@/lib/emailVerify'
import { formatCount, formatTime } from '@/lib/format'

/**
 * Hệ thống › Bảo vệ tài khoản › Xác minh Gmail (docs/rules/admin.md#xác-minh-gmail): giới hạn của mã 6 số gửi tới Gmail,
 * số nick mỗi Gmail, tra và sửa Gmail của một tài khoản. Công tắc bật xác minh và Chỉ nhắc / Bắt buộc nằm ở tab Đăng nhập
 * (cùng bảng luật `email-verify`, `useVerifyDraft`). Chỉ Super admin.
 */
export function EmailVerifyPage() {
  const v = useVerifyDraft()
  const { s, rules, dirty, problem, change } = v
  const [typed, setTyped] = useState('')
  const [username, setUsername] = useState<string | null>(null)
  const account = useAccountVerify(username)

  useLeaveGuard(dirty)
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
          Giới hạn của mã xác minh Gmail và việc tra, sửa Gmail của từng tài khoản. Công tắc bật xác minh nằm ở tab Đăng nhập. Mã
          gửi tới Gmail lúc đăng ký; người chơi không tự đổi được Gmail, chỉ quản trị viên đổi. Mỗi Gmail chỉ lập được số nick đặt
          ở dưới: áp dụng lúc tạo nick, cả khi xác minh đang tắt. Lưu có hiệu lực từ lần đăng nhập sau, không đẩy người đang chơi ra.
        </Typography.Paragraph>
        {v.error && <Alert type="error" showIcon title={errorMessage(v.error, 'Không đọc được cấu hình xác minh')} />}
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
                  <Space size={8} wrap>
                    {s.rules.enabled && <Tag>{s.rules.required ? 'Bắt buộc' : 'Chỉ nhắc'}</Tag>}
                    <Hint>
                      Bật, tắt và chọn Chỉ nhắc hay Bắt buộc ở tab <Link to="/account-guard/login">Đăng nhập</Link>.
                    </Hint>
                  </Space>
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
                  loading={v.saving}
                  onClick={v.submit}
                >
                  Lưu
                </Button>
                <Button disabled={!dirty || v.saving} onClick={v.reset}>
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
