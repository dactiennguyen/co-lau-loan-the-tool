import { useState } from 'react'
import { Link } from 'react-router-dom'
import {
  Alert,
  AutoComplete,
  Button,
  Card,
  Descriptions,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Select,
  Space,
  Switch,
  Table,
  Tag,
  Tooltip,
  Typography,
  type TableColumnsType,
} from 'antd'
import { useQuery } from '@tanstack/react-query'
import {
  ApiOutlined,
  GiftOutlined,
  ReloadOutlined,
  SettingOutlined,
  StopOutlined,
  SyncOutlined,
} from '@ant-design/icons'
import { DebouncedInput, FilterBar, FilterField } from '@/components/FilterBar'
import { Guarded } from '@/components/Guarded'
import { groupDigits } from '@/components/config/fields'
import { useDonateRules, useDonationActions, useDonations } from '@/hooks/useDonateQueries'
import { useCan } from '@/hooks/usePerms'
import { useUrlFilters } from '@/hooks/useUrlFilters'
import { useDebounce } from '@/hooks/useDebounce'
import { AdminPlayerService } from '@/services/adminPlayer.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount, formatTime } from '@/lib/format'
import { KIM_MAIL_MAX, NOTE_MAX, quote, vnd, webOrigin } from '@/lib/donate'
import type { Perm } from '@/lib/perms'
import { BRAND, tint } from '@/theme'
import type { DonationOut, DonationStatus } from '@/types/donate'
import { DayRange, Kim, StatusTag } from './common'

const PAGE = 20
const GIFT_NEED: Perm[] = ['economy.edit', 'gift']
const IGNORE_NEED: Perm[] = ['economy.edit']

const SCHEMA = {
  status: 'string',
  pending: 'bool',
  incoming: 'bool',
  manual: 'bool',
  search: 'string',
  from: 'number',
  to: 'number',
} as const

/** Bỏ qua được: chưa gửi quà (như server: chọn người nhận được, hay lỗi). */
const ignorable = (d: DonationOut) => d.assignable || (d.status === 'failed' && d.characterId == null)
/** Như `pending()` của server: chọn người nhận được, hay đang gửi / gửi lỗi. */
const needsLook = (d: DonationOut) => d.assignable || d.status === 'failed' || d.status === 'processing'

/** Thẻ đầu trang: webhook bật hay tắt, đường dẫn dán vào SieuThiCode, giao dịch mới nhất, số đang chờ. */
function WebhookCard({
  webhook,
  path,
  lastAt,
  pending,
  enabled,
  onPending,
}: {
  webhook?: boolean
  path?: string
  lastAt?: number | null
  pending?: { count: number; amount: number; kim: number }
  enabled?: boolean
  onPending: () => void
}) {
  const origin = webOrigin(window.location.hostname)
  const url = `${origin ?? 'https://<tên miền trang web>'}${path ?? '/api/v1/donate/webhook/sieuthicode'}`
  return (
    <Card size="small">
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Người chơi chuyển khoản trên trang web với nội dung có tên tài khoản (mẫu ở tab Cài đặt). SieuThiCode báo biến
          động số dư về webhook, server ghi giao dịch rồi cộng Kim thẳng (hay gửi thư cảm ơn kèm Kim, theo tab Cài đặt) cho nhân
          vật của tài khoản khớp. Giao
          dịch không khớp, dưới mức hay nhận lúc đang tắt nằm ở <b>Cần xem</b>: chọn người nhận rồi Gửi quà, hay Bỏ qua.
          Trang web không bao giờ nhắc tới Kim.
        </Typography.Paragraph>
        {webhook === false && (
          <Alert
            type="warning"
            showIcon
            title="Webhook đang tắt: chưa có khoá SieuThiCode"
            description={
              <>
                Chuyển khoản tới sẽ không được ghi nhận tự động. Vào <Link to="/donate/settings">Cài đặt › SieuThiCode</Link> để sinh
                và lưu khoá (có hiệu lực ngay), rồi dán đường dẫn bên dưới và cùng khoá đó vào SieuThiCode.
              </>
            }
          />
        )}
        <Descriptions size="small" bordered column={{ xs: 1, md: 2, xl: 4 }}>
          <Descriptions.Item label="Webhook">
            {webhook == null ? (
              '—'
            ) : webhook ? (
              <Tag color="success" icon={<ApiOutlined />}>
                Đang bật
              </Tag>
            ) : (
              <Tag color="warning" icon={<StopOutlined />}>
                Đang tắt
              </Tag>
            )}
          </Descriptions.Item>
          <Descriptions.Item label="Ủng hộ trên web">
            {enabled == null ? (
              '—'
            ) : (
              <Space size={6}>
                <Tag color={enabled ? 'success' : 'default'}>{enabled ? 'Đang mở' : 'Đang đóng'}</Tag>
                <Link to="/donate/settings">
                  <SettingOutlined /> Cài đặt
                </Link>
              </Space>
            )}
          </Descriptions.Item>
          <Descriptions.Item label="Giao dịch mới nhất">{lastAt ? formatTime(lastAt) : 'chưa có'}</Descriptions.Item>
          <Descriptions.Item label="Cần xem">
            {pending ? (
              <Space size={6} wrap>
                <span
                  className="num"
                  style={{
                    color: pending.count ? BRAND.warning : undefined,
                    fontWeight: 600,
                  }}
                >
                  {formatCount(pending.count)} giao dịch · {vnd(pending.amount)}
                </span>
                {pending.count > 0 && (
                  <Button size="small" onClick={onPending}>
                    Xem
                  </Button>
                )}
              </Space>
            ) : (
              '—'
            )}
          </Descriptions.Item>
        </Descriptions>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          Dán vào SieuThiCode (webhook biến động số dư):{' '}
          <Typography.Text code copyable={{ text: url }} style={{ fontSize: 12 }}>
            {url}
          </Typography.Text>
          , header <Typography.Text code>signature</Typography.Text> = khoá webhook (
          <Link to="/donate/settings">Cài đặt › SieuThiCode</Link>).
        </Typography.Text>
      </Space>
    </Card>
  )
}

/** Gửi quà tay: chọn tài khoản nhận, Kim (trống = theo cài đặt), ghi chú. */
function AssignModal({ d, onClose }: { d: DonationOut | null; onClose: () => void }) {
  const [form] = Form.useForm<{
    username: string
    kim?: number | null
    note?: string
  }>()
  const { assign } = useDonationActions()
  const rules = useDonateRules()
  const canWatch = useCan('watch.view')
  const [search, setSearch] = useState('')
  const q = useDebounce(search.trim(), 250)
  const players = useQuery({
    queryKey: ['admin-players', { q, page: 1 }],
    queryFn: () => AdminPlayerService.list({ q, page: 1 }),
    enabled: canWatch && q.length >= 2,
  })
  // Đợt khuyến mại theo giờ giao dịch tới, như server; đợt "chỉ lần đầu" server còn xét tài khoản đã ủng hộ trong đợt chưa.
  const auto = d && rules.data ? quote(rules.data, d.amount, d.createdAt) : null
  const below = d && rules.data && d.amount < rules.data.min_amount
  return (
    <Modal
      open={!!d}
      title={d ? `Gửi quà cho giao dịch ${d.txId}` : ''}
      okText="Gửi quà"
      cancelText="Thôi"
      onCancel={onClose}
      confirmLoading={assign.isPending}
      onOk={() => form.submit()}
      destroyOnHidden
      width={620}
    >
      {d && (
        <Form
          form={form}
          layout="vertical"
          preserve={false}
          initialValues={{ username: d.username ?? '', kim: null, note: '' }}
          onFinish={(v) =>
            assign.mutate(
              {
                id: d.id,
                body: {
                  username: v.username.trim(),
                  kim: v.kim == null ? undefined : v.kim,
                  note: v.note?.trim() || undefined,
                },
              },
              { onSuccess: onClose },
            )
          }
        >
          <Descriptions size="small" bordered column={1} style={{ marginBottom: 16 }}>
            <Descriptions.Item label="Số tiền">
              <span className="num">{vnd(d.amount)}</span>
            </Descriptions.Item>
            <Descriptions.Item label="Nội dung">{d.description || '—'}</Descriptions.Item>
            <Descriptions.Item label="Trạng thái">
              <StatusTag status={d.status} name={d.statusName} />
            </Descriptions.Item>
          </Descriptions>
          {(below || d.status === 'disabled') && (
            <Alert
              type="info"
              showIcon
              style={{ marginBottom: 12 }}
              title={
                below
                  ? 'Giao dịch dưới mức tối thiểu: gửi tay vẫn tính Kim theo tỉ lệ hiện tại.'
                  : 'Giao dịch nhận lúc đang tắt ủng hộ: gửi tay tính Kim theo cài đặt hiện tại.'
              }
            />
          )}
          <Form.Item
            name="username"
            label="Tài khoản nhận"
            tooltip="Tên đăng nhập; Kim gửi cho nhân vật của tài khoản này"
            rules={[
              {
                required: true,
                whitespace: true,
                message: 'Nhập tên tài khoản',
              },
            ]}
          >
            <AutoComplete
              placeholder={canWatch ? 'Gõ tên tài khoản hay tên nhân vật…' : 'Tên tài khoản'}
              onSearch={setSearch}
              options={(players.data?.items ?? []).map((p) => ({
                value: p.username,
                label: `${p.username} · ${p.name} · cấp ${p.level}`,
              }))}
            />
          </Form.Item>
          <Form.Item
            name="kim"
            label="Kim gửi"
            extra={
              auto
                ? `Để trống: tính theo cài đặt đang chạy, ${formatCount(auto.kim)} Kim${auto.bonusPercent ? ` (gồm thưởng ${auto.bonusPercent}%${auto.promo ? `, đợt ${auto.promo}` : ''})` : ''}${auto.promo && rules.data?.promos?.some((p) => p.name === auto.promo && p.first_only) ? '; tài khoản đã ủng hộ trong đợt thì ít hơn' : ''}.`
                : 'Để trống: tính theo cài đặt đang chạy.'
            }
          >
            <InputNumber<number>
              {...groupDigits}
              min={0}
              max={KIM_MAIL_MAX}
              precision={0}
              style={{ width: 200 }}
              placeholder={auto ? formatCount(auto.kim) : 'theo cài đặt'}
            />
          </Form.Item>
          <Form.Item name="note" label="Ghi chú">
            <Input.TextArea
              maxLength={NOTE_MAX}
              showCount
              autoSize={{ minRows: 2, maxRows: 4 }}
              placeholder="Đã hỏi người chơi qua Zalo…"
            />
          </Form.Item>
        </Form>
      )}
    </Modal>
  )
}

/** Bỏ qua: không gửi gì, không còn ở Cần xem. */
function IgnoreModal({ d, onClose }: { d: DonationOut | null; onClose: () => void }) {
  const [note, setNote] = useState('')
  const { ignore } = useDonationActions()
  return (
    <Modal
      open={!!d}
      title={d ? `Bỏ qua giao dịch ${d.txId}` : ''}
      okText="Bỏ qua"
      okButtonProps={{ danger: true }}
      cancelText="Thôi"
      confirmLoading={ignore.isPending}
      onCancel={onClose}
      afterClose={() => setNote('')}
      onOk={() => d && ignore.mutate({ id: d.id, note: note.trim() || undefined }, { onSuccess: onClose })}
      destroyOnHidden
    >
      {d && (
        <Space orientation="vertical" size={10} style={{ width: '100%' }}>
          <Typography.Text>
            <span className="num">{vnd(d.amount)}</span> · {d.description || '—'}
          </Typography.Text>
          <Typography.Text type="secondary">
            Không gửi quà, giao dịch rời khỏi Cần xem (chuyển nhầm, đã hoàn tiền…). Không đổi lại được.
          </Typography.Text>
          <Input.TextArea
            value={note}
            onChange={(e) => setNote(e.target.value)}
            maxLength={NOTE_MAX}
            showCount
            autoSize={{ minRows: 2, maxRows: 4 }}
            placeholder="Lý do (không bắt buộc)"
          />
        </Space>
      )}
    </Modal>
  )
}

/** Donate › Giao dịch: mọi giao dịch SieuThiCode báo về, lọc, gửi quà tay, gửi lại, bỏ qua. */
export function DonationsPage() {
  const f = useUrlFilters(SCHEMA)
  const filter = {
    ...f.values,
    status: f.values.status as DonationStatus | undefined,
  }
  const q = useDonations(filter, PAGE, (f.page - 1) * PAGE)
  const rules = useDonateRules()
  const { retry } = useDonationActions()
  const [assigning, setAssigning] = useState<DonationOut | null>(null)
  const [ignoring, setIgnoring] = useState<DonationOut | null>(null)
  const d = q.data

  const cols: TableColumnsType<DonationOut> = [
    {
      title: 'Lúc',
      dataIndex: 'createdAt',
      width: 140,
      render: (v: number, r) => (
        <Tooltip title={r.updatedAt !== v ? `Cập nhật ${formatTime(r.updatedAt)}` : undefined}>
          <span className="num">{formatTime(v)}</span>
        </Tooltip>
      ),
    },
    {
      title: 'Mã GD',
      dataIndex: 'txId',
      width: 125,
      render: (v: string) => (
        <Typography.Text
          className="num"
          copyable={{ text: v }}
          ellipsis={{ tooltip: v }}
          style={{ maxWidth: 105, fontSize: 12 }}
        >
          {v}
        </Typography.Text>
      ),
    },
    {
      title: 'Nội dung',
      dataIndex: 'description',
      ellipsis: { showTitle: false },
      render: (v: string) => (
        <Tooltip title={v} placement="topLeft">
          <span>{v || '—'}</span>
        </Tooltip>
      ),
    },
    {
      title: 'Số tiền',
      dataIndex: 'amount',
      width: 115,
      align: 'right',
      render: (v: number, r) => (
        <span
          className="num"
          style={{
            color: r.incoming ? BRAND.text : BRAND.textMuted,
            fontWeight: r.incoming ? 600 : undefined,
          }}
        >
          {r.incoming ? '' : '−'}
          {vnd(v)}
        </span>
      ),
    },
    {
      title: 'Người nhận',
      key: 'who',
      width: 140,
      render: (_, r) =>
        r.username ? (
          <Space orientation="vertical" size={0}>
            <span className="num">{r.username}</span>
            {r.characterId != null && (
              <Link to={`/players/${r.characterId}`} style={{ fontSize: 12 }}>
                nhân vật #{r.characterId}
              </Link>
            )}
          </Space>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Kim',
      dataIndex: 'kim',
      width: 140,
      align: 'right',
      render: (v: number, r) =>
        v ? (
          <Space orientation="vertical" size={0} style={{ alignItems: 'flex-end' }}>
            <Kim v={v} bonus={r.bonusPercent} />
            {r.promo && (
              <Tag color="magenta" style={{ marginInlineEnd: 0, fontSize: 11 }} title="Đợt khuyến mại">
                {r.promo}
              </Tag>
            )}
          </Space>
        ) : (
          <Typography.Text type="secondary">—</Typography.Text>
        ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 210,
      render: (_, r) => (
        <Space orientation="vertical" size={2}>
          <StatusTag status={r.status} name={r.statusName} />
          {r.note && (
            <Typography.Text
              type="secondary"
              ellipsis={{ tooltip: r.note }}
              style={{ display: 'block', maxWidth: 190, fontSize: 12 }}
            >
              {r.note}
            </Typography.Text>
          )}
          {r.actor && (
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>
              bởi {r.actor}
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 200,
      fixed: 'right',
      render: (_, r) => (
        <Space size={4} wrap>
          {r.assignable && (
            <Guarded need={GIFT_NEED}>
              <Button size="small" type="primary" icon={<GiftOutlined />} onClick={() => setAssigning(r)}>
                Gửi quà
              </Button>
            </Guarded>
          )}
          {r.retryable && (
            <Guarded need={GIFT_NEED}>
              <Popconfirm
                title="Gửi lại quà"
                description={`Gửi lại cho ${r.username ?? 'nhân vật đã ghi'}? Kim đã cộng hay thư đã gửi thì không gửi hai lần.`}
                okText="Gửi lại"
                cancelText="Thôi"
                onConfirm={() => retry.mutate(r.id)}
              >
                <Button size="small" icon={<SyncOutlined />} loading={retry.isPending && retry.variables === r.id}>
                  Gửi lại
                </Button>
              </Popconfirm>
            </Guarded>
          )}
          {ignorable(r) && (
            <Guarded need={IGNORE_NEED}>
              <Button size="small" icon={<StopOutlined />} onClick={() => setIgnoring(r)}>
                Bỏ qua
              </Button>
            </Guarded>
          )}
        </Space>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <WebhookCard
        webhook={d?.webhook}
        path={d?.webhookPath}
        lastAt={d?.lastAt}
        pending={d?.pending}
        enabled={rules.data?.enabled}
        onPending={() => f.set({ pending: true, status: undefined, incoming: undefined, manual: undefined })}
      />
      <FilterBar
        active={f.active}
        onReset={f.reset}
        extra={
          <Button icon={<ReloadOutlined />} onClick={() => q.refetch()} loading={q.isFetching}>
            Tải lại
          </Button>
        }
      >
        <FilterField label="Cần xem">
          <Space size={6} style={{ height: 32 }}>
            <Switch checked={!!f.values.pending} onChange={(v) => f.set(v ? { pending: v, manual: undefined } : { pending: undefined })} />
            <Typography.Text type="secondary">chỉ giao dịch cần xem</Typography.Text>
          </Space>
        </FilterField>
        <FilterField label="Tiền">
          <Select
            allowClear
            placeholder="Vào và ra"
            style={{ width: 130 }}
            value={f.values.incoming}
            // Tiền ra không có quà để cộng: bỏ lọc Cách cộng, không thì bảng luôn trống.
            onChange={(v: boolean | undefined) => f.set(v === false ? { incoming: v, manual: undefined } : { incoming: v })}
            options={[
              { value: true, label: 'Tiền vào (+)' },
              { value: false, label: 'Tiền ra (−)' },
            ]}
          />
        </FilterField>
        <FilterField label="Cách cộng">
          <Select
            allowClear
            placeholder="Tay và tự động"
            style={{ width: 150 }}
            value={f.values.manual}
            // Chỉ giao dịch đã gửi quà mới có cách cộng: bỏ các lọc loại trừ nó.
            onChange={(v: boolean | undefined) =>
              f.set(v == null ? { manual: v } : { manual: v, incoming: undefined, status: undefined, pending: undefined })
            }
            options={[
              { value: true, label: 'Cộng tay' },
              { value: false, label: 'Tự động' },
            ]}
          />
        </FilterField>
        <FilterField label="Trạng thái">
          <Select
            allowClear
            placeholder="Mọi trạng thái"
            style={{ width: 190 }}
            value={f.values.status}
            onChange={(v: string | undefined) =>
              f.set(v && v !== 'credited' ? { status: v, manual: undefined } : { status: v })
            }
            options={(d?.statuses ?? []).map((s) => ({
              value: s.code,
              label: s.name,
            }))}
          />
        </FilterField>
        <FilterField label="Tìm">
          <DebouncedInput
            search
            width={240}
            value={f.values.search}
            onChange={(v) => f.set({ search: v })}
            placeholder="Mã GD, nội dung, tài khoản"
          />
        </FilterField>
        <FilterField label="Ngày (giờ Việt Nam)">
          <DayRange from={f.values.from} to={f.values.to} onChange={(from, to) => f.set({ from, to })} />
        </FilterField>
      </FilterBar>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được giao dịch')} />}
      <Card size="small">
        <Table
          rowKey="id"
          size="small"
          columns={cols}
          dataSource={d?.items}
          loading={q.isLoading || q.isPlaceholderData}
          scroll={{ x: 1280 }}
          locale={{
            emptyText: f.values.pending ? 'Không có giao dịch cần xem' : 'Chưa có giao dịch',
          }}
          onRow={(r) => ({
            style: needsLook(r) ? { background: tint(BRAND.warning, 0.06) } : undefined,
          })}
          pagination={{
            current: f.page,
            pageSize: PAGE,
            total: d?.total,
            showSizeChanger: false,
            onChange: f.setPage,
            showTotal: (t) => `${formatCount(t)} giao dịch`,
          }}
        />
      </Card>
      <AssignModal d={assigning} onClose={() => setAssigning(null)} />
      <IgnoreModal d={ignoring} onClose={() => setIgnoring(null)} />
    </Space>
  )
}
