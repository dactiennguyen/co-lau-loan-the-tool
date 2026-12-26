import { useState, type ReactNode } from 'react'
import { Alert, Badge, Button, Card, Col, Descriptions, Form, Input, InputNumber, Popconfirm, Progress, Row, Select, Space, Switch, Tabs, Tag, Typography } from 'antd'
import { CheckCircleOutlined, ClockCircleOutlined, DeleteOutlined, HolderOutlined, KeyOutlined, MailOutlined, SaveOutlined, SendOutlined, StopOutlined, WarningOutlined } from '@ant-design/icons'
import { Hint } from '@/components/config/fields'
import { SendOrder, draftState } from './SendOrder'
import { useEmailSettings, useSaveEmailSettings, useSendTestEmail } from '@/hooks/useEmailQueries'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { useCan } from '@/hooks/usePerms'
import { ApiError, errorMessage } from '@/lib/apiError'
import {
  PROVIDER_INFO,
  SENDER_EXAMPLE,
  SENDER_MAX,
  clearKeyRequest,
  inactiveReason,
  isAddress,
  keyProblem,
  limitProblem,
  pausedMinutes,
  priorityProblem,
  routeLine,
  routeSummary,
  senderProblem,
  usedPercent,
} from '@/lib/email'
import { formatCount, formatTime } from '@/lib/format'
import type { EmailProvider, EmailSettings, MailProvider, ProviderStateCode } from '@/types/email'

function Section({ title, children }: { title: ReactNode; children: ReactNode }) {
  return (
    <Card size="small" title={title} style={{ marginBottom: 12 }}>
      {children}
    </Card>
  )
}

/** Lời dịch vụ gửi thư trả khi từ chối thư thử (`details.reply` của lỗi 400), nếu có. */
function replyDetail(e: unknown): string | null {
  const d = e instanceof ApiError ? e.details?.reply : undefined
  if (d == null || d === '') return null
  return typeof d === 'string' ? d : JSON.stringify(d)
}

/** Bản nháp của một dịch vụ: công tắc, ưu tiên, giới hạn (undefined = theo bản đã lưu) và key mới đang gõ. */
interface ProviderDraft {
  enabled: boolean | null
  key: string
  priority?: number | null
  dayLimit?: number | null
  monthLimit?: number | null
}

const NO_DRAFT: ProviderDraft = { enabled: null, key: '' }

/** Giá trị đang hiện của một ô số: bản nháp nếu đã gõ (null = ô trống), không thì bản đã lưu. */
function numOf(draft: number | null | undefined, saved: number): number | null {
  return draft === undefined ? saved : draft
}
type Drafts = Partial<Record<MailProvider, ProviderDraft>>

/** Thẻ trạng thái của một dịch vụ theo bản đã lưu (server tính: `state`). */
function ProviderTag({ p }: { p: EmailProvider }) {
  switch (p.state) {
    case 'off':
      return <Tag>Tắt</Tag>
    case 'noKey':
      return <Tag color="warning">Chưa có key</Tag>
    case 'dayFull':
      return (
        <Tag color="error" icon={<WarningOutlined />}>
          Hết lượt hôm nay
        </Tag>
      )
    case 'monthFull':
      return (
        <Tag color="error" icon={<WarningOutlined />}>
          Hết lượt tháng này
        </Tag>
      )
    case 'paused':
      return (
        <Tag color="warning" icon={<ClockCircleOutlined />}>
          Vừa lỗi, xếp sau {formatCount(pausedMinutes(p.pausedSecs))} phút
        </Tag>
      )
    default:
      return (
        <Tag color="success" icon={<CheckCircleOutlined />}>
          Sẵn sàng
        </Tag>
      )
  }
}

/** Chấm màu trên tab dịch vụ theo trạng thái (tính cả bản nháp chưa lưu). */
const STATE_BADGE: Record<ProviderStateCode, 'success' | 'warning' | 'error' | 'default'> = {
  ready: 'success',
  paused: 'warning',
  noKey: 'warning',
  dayFull: 'error',
  monthFull: 'error',
  off: 'default',
}

/** Tên tab, kèm chấm trạng thái, dấu chưa lưu và màu đỏ khi trong tab có ô sai (Lưu bị khoá vì ô đó). */
function TabLabel({ text, status, changed, error }: { text: string; status?: 'success' | 'warning' | 'error' | 'default'; changed?: boolean; error?: boolean }) {
  return (
    <Space size={6}>
      {status && <Badge status={status} />}
      <Typography.Text type={error ? 'danger' : undefined} style={{ color: error ? undefined : 'inherit' }}>
        {text}
        {changed ? ' •' : ''}
      </Typography.Text>
    </Space>
  )
}

/** Số thư đã gửi so với giới hạn của một kỳ. */
function Usage({ label, sent, limit }: { label: string; sent: number; limit: number }) {
  const pct = usedPercent(sent, limit)
  return (
    <div style={{ minWidth: 180, flex: 1 }}>
      <Typography.Text type="secondary">{label}: </Typography.Text>
      <span className="num">
        {formatCount(sent)}
        {limit > 0 ? ` / ${formatCount(limit)}` : ''}
      </span>
      {limit > 0 ? (
        <Progress percent={pct ?? 0} size="small" showInfo={false} status={pct !== null && pct >= 100 ? 'exception' : 'normal'} />
      ) : (
        <Typography.Text type="secondary"> (không giới hạn)</Typography.Text>
      )}
    </div>
  )
}

/** Một dịch vụ gửi thư: công tắc, key đang dùng, ô nhập key mới, lời lỗi gần nhất. */
function ProviderCard({
  p,
  s,
  draft,
  canEdit,
  onDraft,
  onClearKey,
  clearing,
}: {
  p: EmailProvider
  s: EmailSettings
  draft: ProviderDraft
  canEdit: boolean
  onDraft: (d: ProviderDraft) => void
  onClearKey: () => void
  clearing: boolean
}) {
  const info = PROVIDER_INFO[p.provider]
  const enabled = draft.enabled ?? p.enabled
  const newKey = draft.key.trim()
  const keyErr = newKey ? keyProblem(newKey, s.keyMin, s.keyMax) : null
  const noKey = enabled && !p.hasKey && !newKey
  const priority = numOf(draft.priority, p.priority)
  const dayLimit = numOf(draft.dayLimit, p.dayLimit)
  const monthLimit = numOf(draft.monthLimit, p.monthLimit)
  const dayErr = limitProblem(dayLimit, s.sendLimitMax)
  const monthErr = limitProblem(monthLimit, s.sendLimitMax)
  const planChanged = dayLimit !== p.dayLimit || monthLimit !== p.monthLimit
  const isFree = dayLimit === info.freeDay && monthLimit === info.freeMonth
  // Xoá key của dịch vụ cuối cùng còn dùng được thì công tắc chung cũng tắt.
  const lastOne = s.enabled && !clearKeyRequest(s, p.provider).enabled
  return (
    <Section
      title={
        <Space size={8}>
          {p.name}
          <ProviderTag p={p} />
          <Tag color={priority !== p.priority ? 'processing' : 'default'}>
            Lượt {priority}
            {priority !== p.priority ? ' (chưa lưu)' : ''}
          </Tag>
        </Space>
      }
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Space size={10} align="center">
          <Switch checked={enabled} disabled={!canEdit} onChange={(v) => onDraft({ ...draft, enabled: v })} />
          <Typography.Text strong>Gửi thư qua {p.name}</Typography.Text>
          {enabled !== p.enabled && <Tag color="processing">chưa lưu</Tag>}
        </Space>
        {noKey && <Hint danger>Chưa nhập key {p.name} nên chưa bật được.</Hint>}
        {p.lastError && (
          <Alert
            type="warning"
            showIcon
            title={p.pausedSecs > 0 ? `${p.name} vừa từ chối thư: thư đang thử dịch vụ khác trước` : `Lần lỗi gần nhất của ${p.name}`}
            description={<Typography.Text code>{p.lastError}</Typography.Text>}
          />
        )}
        <Space size={16} wrap style={{ width: '100%' }} align="start">
          <Usage label="Hôm nay" sent={p.sentToday} limit={p.dayLimit} />
          <Usage label="Tháng này" sent={p.sentMonth} limit={p.monthLimit} />
        </Space>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {p.lastOkAt ? (
            <>
              Gửi được thư gần nhất lúc <span className="num">{formatTime(p.lastOkAt)}</span>.
            </>
          ) : (
            'Chưa gửi thư nào qua dịch vụ này từ lần khởi động server gần nhất.'
          )}{' '}
          Ngày, tháng tính theo giờ UTC (sang ngày mới lúc 7 giờ sáng giờ Việt Nam), như các dịch vụ tính hạn mức.
        </Typography.Text>
        <Form layout="vertical">
          <Space size={12} wrap align="start">
            <Form.Item
              label="Giới hạn mỗi ngày"
              validateStatus={dayErr ? 'error' : undefined}
              help={dayErr ?? '0: không giới hạn'}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                className="num"
                min={0}
                max={s.sendLimitMax}
                precision={0}
                value={dayLimit}
                disabled={!canEdit}
                onChange={(v) => onDraft({ ...draft, dayLimit: v })}
              />
            </Form.Item>
            <Form.Item
              label="Giới hạn mỗi tháng"
              validateStatus={monthErr ? 'error' : undefined}
              help={monthErr ?? '0: không giới hạn'}
              style={{ marginBottom: 0 }}
            >
              <InputNumber
                className="num"
                min={0}
                max={s.sendLimitMax}
                precision={0}
                value={monthLimit}
                disabled={!canEdit}
                onChange={(v) => onDraft({ ...draft, monthLimit: v })}
              />
            </Form.Item>
          </Space>
          <Space size={8} wrap style={{ marginTop: 8 }}>
            <Button
              size="small"
              disabled={!canEdit || isFree}
              onClick={() => onDraft({ ...draft, dayLimit: info.freeDay, monthLimit: info.freeMonth })}
            >
              Theo gói miễn phí: {formatCount(info.freeDay)}/ngày
              {info.freeMonth > 0 ? `, ${formatCount(info.freeMonth)}/tháng` : ''}
            </Button>
            {planChanged && <Tag color="processing">chưa lưu</Tag>}
          </Space>
        </Form>
        <Form layout="vertical">
          <Form.Item
            label={
              <Space size={6}>
                <KeyOutlined /> API key
              </Space>
            }
            validateStatus={keyErr ? 'error' : undefined}
            help={keyErr ?? undefined}
            extra={
              <>
                Lấy ở{' '}
                <Typography.Link href={info.site} target="_blank" rel="noreferrer">
                  {p.name}
                </Typography.Link>{' '}
                › {info.keyWhere}
                {info.keyPrefix && (
                  <>
                    , thường bắt đầu bằng <Typography.Text code>{info.keyPrefix}</Typography.Text>
                  </>
                )}
                . Dài {s.keyMin}–{s.keyMax} ký tự, không dấu cách. Bỏ trống thì giữ key đang dùng.
              </>
            }
            style={{ marginBottom: 0 }}
          >
            <Space orientation="vertical" size={6} style={{ width: '100%' }}>
              <Space size={8} wrap>
                {p.hasKey ? (
                  <>
                    <Typography.Text>
                      Key đang dùng: <Typography.Text code>…{p.keyHint}</Typography.Text>
                    </Typography.Text>
                    <Popconfirm
                      title={`Xoá key ${p.name}?`}
                      description={
                        lastOne
                          ? `Không còn dịch vụ nào gửi được nên công tắc gửi thư về Tắt, tới khi nhập key mới và bật lại.`
                          : `${p.name} tắt, không gửi được thư qua ${p.name} (kể cả thư thử) tới khi nhập key mới.`
                      }
                      okText="Xoá key"
                      okButtonProps={{ danger: true }}
                      cancelText="Huỷ"
                      onConfirm={onClearKey}
                      disabled={!canEdit}
                    >
                      <Button danger size="small" icon={<DeleteOutlined />} disabled={!canEdit} loading={clearing}>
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
                placeholder={p.hasKey ? 'Nhập key mới để thay (bỏ trống: giữ key đang dùng)' : `Dán key ${p.name}${info.keyPrefix ? ` (${info.keyPrefix}…)` : ''}`}
                value={draft.key}
                status={keyErr ? 'error' : undefined}
                disabled={!canEdit}
                autoComplete="new-password"
                // Dịch vụ chưa có key: dán key thì bật luôn công tắc của nó (đỡ một bước), xoá hết chữ thì công tắc về như đã lưu
                // (không có key thì không bật được).
                onChange={(e) => {
                  const key = e.target.value
                  onDraft({ key, enabled: p.hasKey ? draft.enabled : key.trim() ? (draft.enabled ?? true) : null })
                }}
              />
            </Space>
          </Form.Item>
        </Form>
      </Space>
    </Section>
  )
}

/**
 * Hệ thống › Bảo vệ tài khoản › Gửi email (docs/rules/admin.md#gửi-email): gửi mã Quên mật khẩu và mã Gmail qua Resend,
 * Brevo, Mailtrap. Công tắc chung, địa chỉ gửi; mỗi dịch vụ một công tắc, một key (server không trả key, chỉ 4 ký tự cuối),
 * độ ưu tiên, giới hạn thư mỗi ngày / tháng và số thư đã gửi; lưu riêng, không thuộc khoá cấu hình nào; gửi thử dùng bản
 * đã lưu. Thư đi qua dịch vụ ưu tiên cao nhất còn dùng được, cùng ưu tiên thì chia lần lượt. Chỉ Super admin.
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
  const [drafts, setDrafts] = useState<Drafts>({})
  const [to, setTo] = useState('')
  const [via, setVia] = useState<MailProvider | 'auto'>('auto')
  const [tab, setTab] = useState('general')

  const enabled = enabledDraft ?? s?.enabled ?? false
  const sender = senderDraft ?? s?.sender ?? ''
  const draftOf = (p: MailProvider) => drafts[p] ?? NO_DRAFT
  // Từng dịch vụ sau khi áp bản nháp: để báo lỗi như server sẽ báo.
  const next = (s?.providers ?? []).map((p) => {
    const d = draftOf(p.provider)
    const newKey = d.key.trim()
    const priority = numOf(d.priority, p.priority)
    const dayLimit = numOf(d.dayLimit, p.dayLimit)
    const monthLimit = numOf(d.monthLimit, p.monthLimit)
    return {
      ...p,
      enabled: d.enabled ?? p.enabled,
      hasKey: p.hasKey || newKey !== '',
      newKey,
      priority: priority ?? p.priority,
      dayLimit: dayLimit ?? p.dayLimit,
      monthLimit: monthLimit ?? p.monthLimit,
      changed:
        (d.enabled ?? p.enabled) !== p.enabled ||
        newKey !== '' ||
        priority !== p.priority ||
        dayLimit !== p.dayLimit ||
        monthLimit !== p.monthLimit,
      keyErr: s && newKey ? keyProblem(newKey, s.keyMin, s.keyMax) : null,
      planErr: !!s && !!(priorityProblem(priority, s.priorityMax) || limitProblem(dayLimit, s.sendLimitMax) || limitProblem(monthLimit, s.sendLimitMax)),
    }
  })
  const dirty = !!s && (enabled !== s.enabled || sender.trim() !== s.sender || next.some((p) => p.changed))
  useLeaveGuard(dirty)

  // Như server: địa chỉ gửi trống được khi tắt; dịch vụ bật cần key; công tắc chung bật cần ít nhất một dịch vụ bật.
  const senderErr = sender.trim() || enabled ? senderProblem(sender) : null
  const noProvider = s && enabled && !next.some((p) => p.enabled) ? 'Chưa bật dịch vụ gửi thư nào: hãy bật Resend, Brevo hoặc Mailtrap ở tab của dịch vụ đó' : null
  const blocked = !!(senderErr || noProvider || next.some((p) => p.keyErr || p.planErr || (p.enabled && !p.hasKey)))

  const resetDraft = () => {
    setEnabled(null)
    setSender(null)
    setDrafts({})
  }
  const submit = () =>
    save.mutate(
      {
        enabled,
        sender: sender.trim(),
        providers: next.map((p) => ({
          provider: p.provider,
          enabled: p.enabled,
          apiKey: p.newKey || null,
          priority: p.priority,
          dayLimit: p.dayLimit,
          monthLimit: p.monthLimit,
        })),
      },
      { onSuccess: resetDraft },
    )
  const clearing = save.isPending ? save.variables?.providers?.find((p) => p.apiKey === '')?.provider : undefined
  // Xoá key: dịch vụ đó tắt (và công tắc chung tắt nếu không còn dịch vụ nào); bỏ nháp của riêng dịch vụ đó.
  const clearKey = (p: MailProvider) => {
    if (!s) return
    const req = clearKeyRequest(s, p)
    save.mutate(req, {
      onSuccess: () => {
        setDrafts((old) => ({ ...old, [p]: NO_DRAFT }))
        if (!req.enabled) setEnabled(null)
      },
    })
  }

  const toValue = to.trim()
  const toErr = toValue && !isAddress(toValue) ? 'Địa chỉ nhận thư thử không hợp lệ' : null
  const testDetail = replyDetail(test.error)
  const reason = s && s.enabled && !s.active ? inactiveReason(s) : null
  const withKey = (s?.providers ?? []).filter((p) => p.hasKey)
  const nameOf = (p: MailProvider) => s?.providers.find((x) => x.provider === p)?.name ?? p
  // Dịch vụ đang chọn để thử vừa bị xoá key thì về "như thư thật".
  const viaValue = via !== 'auto' && !withKey.some((p) => p.provider === via) ? 'auto' : via
  const resetTest = () => {
    if (test.isError || test.isSuccess) test.reset()
  }

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Người chơi quên mật khẩu nhập tên tài khoản ở trang Quên mật khẩu của web; server gửi mã vào Gmail của tài khoản rồi người
          chơi nhập mã để đặt mật khẩu mới. Tab Xác minh Gmail cũng gửi mã qua đây. Thư đi qua Resend, Brevo, Mailtrap: mỗi dịch vụ
          có hạn mức miễn phí riêng, bật nhiều dịch vụ thì dùng được cả các hạn mức. Lưu có hiệu lực ngay, không cần khởi động lại
          server. Key chỉ nằm trên server: trang và lịch sử thao tác chỉ hiện 4 ký tự cuối.
        </Typography.Paragraph>
        {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được cấu hình gửi email')} />}
        {s && (
          <Row gutter={[16, 0]}>
            <Col xs={24} xl={14}>
              <Tabs
                activeKey={tab}
                onChange={setTab}
                items={[
                  {
                    key: 'general',
                    label: <TabLabel text="Chung" changed={enabled !== s.enabled || sender.trim() !== s.sender} error={!!(senderErr || noProvider)} />,
                    children: (
                      <>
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
                                {s.active ? routeSummary(s.providers) : 'Người chơi chưa lấy lại mật khẩu qua email được.'}
                              </Typography.Text>
                            </Space>
                            {routeLine(s.providers) && (
                              <Typography.Text>
                                Thứ tự gửi: <Typography.Text strong>{routeLine(s.providers)}</Typography.Text>
                                <Typography.Text type="secondary"> (dấu = là cùng ưu tiên, chia lần lượt)</Typography.Text>
                              </Typography.Text>
                            )}
                            {s.enabled && !s.active && (
                              <Alert
                                type="warning"
                                showIcon
                                title="Công tắc đang bật nhưng chưa chạy"
                                description={`Thiếu: ${reason ?? 'cấu hình server chưa đủ (tải lại trang để xem bản mới)'}. Sửa ở các tab rồi Lưu.`}
                              />
                            )}
                            <Space size={10} align="center">
                              <Switch checked={enabled} disabled={!canEdit} onChange={(v) => setEnabled(v)} />
                              <Typography.Text strong>Bật gửi thư quên mật khẩu</Typography.Text>
                              {enabled !== s.enabled && <Tag color="processing">chưa lưu</Tag>}
                            </Space>
                            {noProvider && <Hint danger>{noProvider}</Hint>}
                            <Hint>Tắt thì trang Quên mật khẩu báo “đang tắt, hãy liên hệ quản trị viên” và xác minh Gmail tạm ngừng.</Hint>
                          </Space>
                        </Section>

                        <Section title="Địa chỉ gửi">
                          <Form layout="vertical">
                            <Form.Item
                              validateStatus={senderErr ? 'error' : undefined}
                              help={senderErr ?? undefined}
                              extra={
                                <>
                                  Dạng <Typography.Text code>no-reply@tên-miền</Typography.Text> hoặc{' '}
                                  <Typography.Text code>Tên &lt;no-reply@tên-miền&gt;</Typography.Text>. Dùng chung cho mọi dịch vụ: tên miền phải
                                  đã xác minh trên từng dịch vụ đang bật, nếu không dịch vụ đó từ chối thư. Dùng Gửi thử để kiểm từng bên.
                                </>
                              }
                              style={{ marginBottom: 0 }}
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
                          </Form>
                        </Section>
                      </>
                    ),
                  },
                  {
                    key: 'order',
                    label: <TabLabel text="Thứ tự gửi" changed={next.some((p) => p.priority !== s.providers.find((x) => x.provider === p.provider)?.priority)} />,
                    children: (
                      <>
                        <Section title="Thứ tự gửi">
                          <Hint>
                            Kéo dòng (giữ nút <HolderOutlined /> bên trái) để đổi thứ tự: mỗi thư đi qua dịch vụ ở lượt nhỏ nhất còn gửi được.
                            Bấm <b>Gộp với dòng trên</b> để hai bên cùng một lượt, chia thư lần lượt (bấm lại để tách). Dòng mờ là dịch vụ
                            đang bị bỏ qua (tắt, chưa có key, hết lượt hôm nay hay tháng này). Bên nào từ chối thư (hết hạn mức, sai key) thì thư
                            đó chuyển ngay sang bên kế tiếp và bên vừa lỗi bị xếp sau trong {formatCount(s.pauseMinutes)} phút. Bấm Lưu để áp dụng.
                          </Hint>
                          <div style={{ marginTop: 10 }}>
                            <SendOrder
                              providers={next}
                              canEdit={canEdit}
                              onChange={(pr) =>
                                setDrafts((old) => {
                                  const out: Drafts = { ...old }
                                  for (const p of s.providers) out[p.provider] = { ...(old[p.provider] ?? NO_DRAFT), priority: pr[p.provider] ?? p.priority }
                                  return out
                                })
                              }
                            />
                          </div>
                        </Section>
                      </>
                    ),
                  },
                  ...s.providers.map((p) => {
                    const n = next.find((x) => x.provider === p.provider)
                    return {
                      key: p.provider,
                      label: (
                        <TabLabel
                          text={p.name}
                          status={n ? STATE_BADGE[draftState(n)] : undefined}
                          changed={!!n?.changed}
                          error={!!n && !!(n.keyErr || n.planErr || (n.enabled && !n.hasKey))}
                        />
                      ),
                      children: (
                        <>
                          <Hint>
                            Công tắc, key và giới hạn thư mỗi ngày / tháng của {p.name}. Đủ <b>giới hạn ngày</b> hay <b>tháng</b> thì server bỏ
                            qua {p.name} tới ngày / tháng sau. Thứ tự giữa các dịch vụ đặt ở tab Thứ tự gửi.
                          </Hint>
                          <div style={{ marginTop: 10 }}>
                            <ProviderCard
                              p={p}
                              s={s}
                              draft={draftOf(p.provider)}
                              canEdit={canEdit}
                              onDraft={(d) => setDrafts((old) => ({ ...old, [p.provider]: d }))}
                              onClearKey={() => clearKey(p.provider)}
                              clearing={clearing === p.provider}
                            />
                          </div>
                        </>
                      ),
                    }
                  }),
                ]}
              />

              <Space size={8} wrap style={{ marginBottom: 12 }}>
                <Button
                  type="primary"
                  icon={<SaveOutlined />}
                  disabled={!canEdit || !dirty || blocked}
                  loading={save.isPending && clearing === undefined}
                  onClick={submit}
                >
                  Lưu
                </Button>
                <Button disabled={!dirty || save.isPending} onClick={resetDraft}>
                  Bỏ thay đổi
                </Button>
              </Space>
              {save.error && <Alert style={{ marginBottom: 12 }} type="error" showIcon title={errorMessage(save.error, 'Không lưu được')} />}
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
                    Gửi một thư bằng key và địa chỉ gửi <b>đã lưu</b> (cả khi công tắc tắt), để kiểm key và tên miền trước khi bật. Chọn
                    một dịch vụ để thử riêng nó, kể cả khi nó đang tắt.
                  </Hint>
                  {dirty && <Alert type="info" showIcon title="Có thay đổi chưa lưu: thư thử vẫn dùng bản đã lưu." />}
                  <Form layout="vertical" onFinish={() => test.mutate({ to: toValue, provider: viaValue === 'auto' ? null : viaValue })}>
                    <Form.Item label="Gửi qua" style={{ marginBottom: 10 }}>
                      <Select
                        style={{ width: '100%', maxWidth: 420 }}
                        value={viaValue}
                        disabled={!canEdit}
                        onChange={(v) => {
                          setVia(v)
                          resetTest()
                        }}
                        options={[
                          { value: 'auto', label: 'Như thư thật (các dịch vụ đang bật)' },
                          ...withKey.map((p) => ({ value: p.provider, label: `Chỉ ${p.name}${p.enabled ? '' : ' (đang tắt)'}` })),
                        ]}
                      />
                    </Form.Item>
                    <Form.Item label="Gửi thử tới" validateStatus={toErr ? 'error' : undefined} help={toErr ?? undefined} style={{ marginBottom: 0 }}>
                      <Space.Compact style={{ width: '100%', maxWidth: 420 }}>
                        <Input
                          type="email"
                          placeholder="ban@gmail.com"
                          value={to}
                          disabled={!canEdit}
                          onChange={(e) => {
                            setTo(e.target.value)
                            resetTest()
                          }}
                        />
                        <Button
                          type="primary"
                          htmlType="submit"
                          icon={<MailOutlined />}
                          disabled={!canEdit || !toValue || !!toErr || withKey.length === 0}
                          loading={test.isPending}
                        >
                          Gửi thử
                        </Button>
                      </Space.Compact>
                    </Form.Item>
                  </Form>
                  {withKey.length === 0 && <Hint danger>Chưa có key nào: lưu key của một dịch vụ trước rồi gửi thử.</Hint>}
                  {test.isError && (
                    <Alert
                      type="error"
                      showIcon
                      title={errorMessage(test.error, 'Không gửi được thư thử')}
                      description={
                        testDetail ? (
                          <>
                            Dịch vụ trả lời: <Typography.Text code>{testDetail}</Typography.Text>
                          </>
                        ) : undefined
                      }
                    />
                  )}
                  {test.isSuccess && (
                    <Alert
                      type="success"
                      showIcon
                      title={`Đã gửi tới ${test.data.to} qua ${nameOf(test.data.provider)}`}
                      description={`Mở hộp thư (cả mục Thư rác, Quảng cáo) để xem. Không thấy thư thì xem nhật ký gửi trên ${nameOf(test.data.provider)}.`}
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
                  <Hint>
                    Các giới hạn trên do server đặt, không sửa ở đây. Giới hạn thư mỗi ngày / tháng của từng dịch vụ đặt ở tab của dịch vụ
                    đó; số đã gửi chỉ đếm thư server gửi được, xem số chính xác trên trang của dịch vụ.
                  </Hint>
                </div>
              </Section>
            </Col>
          </Row>
        )}
      </Space>
    </Card>
  )
}
