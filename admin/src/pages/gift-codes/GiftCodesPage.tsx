import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Card,
  DatePicker,
  Drawer,
  Form,
  Input,
  InputNumber,
  Modal,
  Space,
  Table,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { DeleteOutlined, EditOutlined, PlusOutlined, TeamOutlined } from '@ant-design/icons'
import dayjs from 'dayjs'
import { ConfigBar } from '@/components/config/ConfigBar'
import { ItemQtyList } from '@/components/config/ItemQtyList'
import { useItemNames } from '@/components/config/ItemSelect'
import { OnlineTag } from '@/components/GameCells'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminWorldService } from '@/services/adminWorld.service'
import { errorMessage } from '@/lib/apiError'
import { formatCount } from '@/lib/format'
import type { GiftCode } from '@/types'

const CODE_MAX = 32
const MONEY_MAX = 2_000_000_000
const today = () => dayjs().format('YYYY-MM-DD')

const empty = (): GiftCode => ({ code: '', title: '', body: '', xu: 0, xu_khoa: 0, luong: 0, items: [], min_level: 0 })

/** Tóm tắt quà: tiền rồi vật phẩm. */
function GiftSummary({ g, names }: { g: GiftCode; names: Map<number, { name: string }> }) {
  const parts = [
    g.xu ? `${formatCount(g.xu)} Xu` : '',
    g.xu_khoa ? `${formatCount(g.xu_khoa)} Xu khóa` : '',
    g.luong ? `${formatCount(g.luong)} Lượng` : '',
    ...g.items.map(([id, qty]) => `${names.get(id)?.name ?? `#${id}`} ×${qty}`),
  ].filter(Boolean)
  return parts.length ? <span>{parts.join(', ')}</span> : <Typography.Text type="danger">không có quà</Typography.Text>
}

function CodeModal({
  value,
  taken,
  onClose,
  onSave,
}: {
  value: { index: number; code: GiftCode } | null
  taken: string[]
  onClose: () => void
  onSave: (g: GiftCode) => void
}) {
  // Mỗi lần mở là một lần dựng mới (`key` ở chỗ gọi), nên chỉ nạp một lần.
  const [g, setG] = useState<GiftCode>(() => structuredClone(value?.code ?? empty()))
  const code = g.code.trim().toUpperCase()
  const codeError = !code
    ? 'Nhập mã'
    : code.length > CODE_MAX
      ? `Tối đa ${CODE_MAX} ký tự`
      : /\s/.test(code)
        ? 'Không có dấu cách'
        : taken.includes(code)
          ? 'Mã đã có'
          : ''
  const noGift = !g.xu && !g.xu_khoa && !g.luong && g.items.length === 0
  const bad = !!codeError || !g.title.trim() || noGift || g.items.some(([, q]) => q <= 0)
  const money = (key: 'xu' | 'xu_khoa' | 'luong', label: string) => (
    <Form.Item label={label} style={{ marginBottom: 0 }}>
      <InputNumber
        min={0}
        max={MONEY_MAX}
        value={g[key]}
        onChange={(v) => setG({ ...g, [key]: Number(v ?? 0) })}
        formatter={(v) => `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
        parser={(v) => Number((v ?? '').replace(/\./g, ''))}
        style={{ width: 160 }}
      />
    </Form.Item>
  )
  return (
    <Modal
      title={value?.index === -1 ? 'Thêm mã quà' : `Sửa mã ${value?.code.code ?? ''}`}
      open={value != null}
      onCancel={onClose}
      okText="Đưa vào nháp"
      cancelText="Thôi"
      okButtonProps={{ disabled: bad }}
      onOk={() => onSave({ ...g, code, title: g.title.trim(), until: g.until || undefined })}
      width={680}
      destroyOnHidden
    >
      <Form layout="vertical" requiredMark={false}>
        <Space wrap align="start">
          <Form.Item label="Mã" validateStatus={codeError ? 'error' : undefined} help={codeError || 'Người chơi gõ hoa thường đều được'}>
            <Input
              value={g.code}
              maxLength={CODE_MAX}
              onChange={(e) => setG({ ...g, code: e.target.value.toUpperCase().replace(/\s/g, '') })}
              style={{ width: 220, fontFamily: 'monospace' }}
              autoCapitalize="characters"
              spellCheck={false}
            />
          </Form.Item>
          <Form.Item label="Hạn dùng" help="Dùng được hết ngày này (giờ Việt Nam); trống là không hết hạn">
            <DatePicker
              value={g.until ? dayjs(g.until) : null}
              onChange={(d) => setG({ ...g, until: d ? d.format('YYYY-MM-DD') : undefined })}
              format="DD/MM/YYYY"
              style={{ width: 160 }}
            />
          </Form.Item>
          <Form.Item label="Cấp tối thiểu">
            <InputNumber min={0} max={150} value={g.min_level} onChange={(v) => setG({ ...g, min_level: Number(v ?? 0) })} />
          </Form.Item>
        </Space>
        <Form.Item label="Tiêu đề thư quà" validateStatus={g.title.trim() ? undefined : 'error'} help={g.title.trim() ? undefined : 'Nhập tiêu đề'}>
          <Input value={g.title} maxLength={100} onChange={(e) => setG({ ...g, title: e.target.value })} />
        </Form.Item>
        <Form.Item label="Nội dung thư">
          <Input.TextArea value={g.body} maxLength={1000} rows={2} onChange={(e) => setG({ ...g, body: e.target.value })} />
        </Form.Item>
        <Space wrap style={{ marginBottom: 16 }}>
          {money('xu', 'Xu')}
          {money('xu_khoa', 'Xu khóa')}
          {money('luong', 'Lượng')}
        </Space>
        <Form.Item label="Vật phẩm (luôn khoá, tối đa 20)" style={{ marginBottom: 8 }}>
          <ItemQtyList value={g.items} onChange={(items) => setG({ ...g, items })} />
        </Form.Item>
        {noGift && <Alert type="error" showIcon title="Mã phải có ít nhất một món quà (tiền hay vật phẩm)" />}
      </Form>
    </Modal>
  )
}

function RedeemersDrawer({ code, onClose }: { code: string | null; onClose: () => void }) {
  const [page, setPage] = useState(1)
  const q = useQuery({
    queryKey: ['admin-gift-players', code, page],
    queryFn: () => AdminWorldService.giftPlayers(code ?? '', page),
    enabled: code != null,
  })
  return (
    <Drawer title={`Đã nhận mã ${code ?? ''}`} open={code != null} onClose={onClose} size={480} destroyOnHidden>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được')} style={{ marginBottom: 12 }} />}
      <Table
        rowKey="id"
        size="small"
        loading={q.isLoading}
        dataSource={q.data?.items ?? []}
        pagination={{ current: page, total: q.data?.total ?? 0, pageSize: 50, onChange: setPage, size: 'small', showSizeChanger: false }}
        locale={{ emptyText: 'Chưa ai nhận' }}
        columns={[
          { title: 'Nhân vật', dataIndex: 'name', render: (v: string, r) => <Link to={`/players/${r.id}`}>{v}</Link> },
          { title: 'Cấp', dataIndex: 'level', width: 70, align: 'right' },
          { title: '', key: 'on', width: 110, render: (_, r) => <OnlineTag online={r.online} /> },
        ]}
      />
    </Drawer>
  )
}

export function GiftCodesPage() {
  const { modal } = App.useApp()
  const cfg = useConfigDraft<GiftCode[]>('gift_codes')
  useLeaveGuard(cfg.dirty)
  const usage = useQuery({ queryKey: ['admin-gift-usage'], queryFn: AdminWorldService.giftUsage })
  const [editing, setEditing] = useState<{ index: number; code: GiftCode } | null>(null)
  const [viewing, setViewing] = useState<string | null>(null)
  const codes = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const names = useItemNames(codes.flatMap((g) => g.items.map((i) => i[0])))
  const used = useMemo(() => new Map((usage.data ?? []).map((u) => [u.code, u.used])), [usage.data])
  // Mã đã có người nhận nhưng không còn trong cấu hình (đã bỏ).
  const gone = (usage.data ?? []).filter((u) => !codes.some((g) => g.code === u.code))
  const saved = cfg.info?.value ?? []

  const columns: TableColumnsType<GiftCode> = [
    {
      title: 'Mã',
      dataIndex: 'code',
      render: (v: string) => {
        const before = saved.find((s) => s.code === v)
        const row = codes.find((c) => c.code === v)
        return (
          <Space size={4}>
            <Typography.Text strong copyable style={{ fontFamily: 'monospace' }}>
              {v}
            </Typography.Text>
            {!before ? <Tag color="blue">mới</Tag> : JSON.stringify(before) !== JSON.stringify(row) ? <Tag color="gold">sửa</Tag> : null}
          </Space>
        )
      },
    },
    { title: 'Tiêu đề thư', dataIndex: 'title' },
    { title: 'Quà', key: 'gift', render: (_, g) => <GiftSummary g={g} names={names} /> },
    {
      title: 'Hạn',
      dataIndex: 'until',
      width: 140,
      render: (v?: string) =>
        !v ? (
          <Typography.Text type="secondary">không hết hạn</Typography.Text>
        ) : v < today() ? (
          <Tag color="red">hết hạn {dayjs(v).format('DD/MM/YYYY')}</Tag>
        ) : (
          dayjs(v).format('DD/MM/YYYY')
        ),
    },
    { title: 'Cấp từ', dataIndex: 'min_level', width: 80, align: 'right', render: (v: number) => v || '—' },
    {
      title: 'Đã nhận',
      key: 'used',
      width: 100,
      align: 'right',
      render: (_, g) => (
        <Button type="link" size="small" icon={<TeamOutlined />} onClick={() => setViewing(g.code)} style={{ padding: 0 }}>
          {formatCount(used.get(g.code) ?? 0)}
        </Button>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 110,
      render: (_, g, i) => (
        <Space size={4}>
          <Button size="small" icon={<EditOutlined />} aria-label="Sửa mã" onClick={() => setEditing({ index: i, code: g })} />
          <Button
            size="small"
            danger
            icon={<DeleteOutlined />}
            aria-label="Bỏ mã"
            onClick={() =>
              modal.confirm({
                title: `Bỏ mã ${g.code}?`,
                content: 'Người chơi nhập mã này sẽ nhận câu "Mã không tồn tại". Người đã nhận vẫn giữ quà. Chỉ bỏ trong nháp; bấm Áp dụng mới có hiệu lực.',
                okText: 'Bỏ',
                okButtonProps: { danger: true },
                cancelText: 'Thôi',
                onOk: () => mutate(cfg, (d) => void d.splice(i, 1)),
              })
            }
          />
        </Space>
      ),
    },
  ]

  return (
    <Card
      title="Mã quà tặng"
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ index: -1, code: empty() })}>
          Thêm mã
        </Button>
      }
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <ConfigBar cfg={cfg} />
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Người chơi nhập mã ở NPC, quà gửi vào hòm thư. Mỗi nhân vật nhận mỗi mã một lần (kể cả khi đã xoá thư quà). 10 lần
          nhập sai liền thì bị chặn 5 phút.
        </Typography.Paragraph>
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được mã quà')} />}
        <Table
          rowKey="code"
          size="small"
          loading={cfg.query.isLoading}
          dataSource={codes}
          columns={columns}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có mã nào' }}
        />
        {gone.length > 0 && (
          <Typography.Text type="secondary">
            Mã đã bỏ nhưng có người nhận:{' '}
            {gone.map((u) => (
              <Button key={u.code} type="link" size="small" onClick={() => setViewing(u.code)} style={{ padding: '0 6px' }}>
                {u.code} ({formatCount(u.used)})
              </Button>
            ))}
          </Typography.Text>
        )}
      </Space>
      <CodeModal
        key={editing ? `${editing.index}:${editing.code.code}` : 'closed'}
        value={editing}
        taken={codes.filter((_, i) => i !== editing?.index).map((g) => g.code)}
        onClose={() => setEditing(null)}
        onSave={(g) => {
          const index = editing?.index ?? -1
          mutate(cfg, (d) => {
            if (index < 0) d.push(g)
            else d[index] = g
          })
          setEditing(null)
        }}
      />
      <RedeemersDrawer code={viewing} onClose={() => setViewing(null)} />
    </Card>
  )
}
