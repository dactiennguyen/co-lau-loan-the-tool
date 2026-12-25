import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Alert,
  App,
  Button,
  Checkbox,
  Drawer,
  Form,
  Input,
  InputNumber,
  Modal,
  Progress,
  Segmented,
  Space,
  Table,
  Tag,
  Typography,
  type TableColumnsType,
} from 'antd'
import { ClockCircleOutlined, CopyOutlined, DownloadOutlined, EyeOutlined, PauseCircleOutlined, PlayCircleOutlined, PlusOutlined } from '@ant-design/icons'
import { useItemNames } from '@/components/config/ItemSelect'
import { Guarded } from '@/components/Guarded'
import { AdminWorldService } from '@/services/adminWorld.service'
import { errorMessage, toApiError } from '@/lib/apiError'
import { copyLater } from '@/lib/clipboard'
import { formatCount, formatTime } from '@/lib/format'
import { giftTimeBad, type GiftTimes } from '@/lib/giftTime'
import type { GiftBatch, GiftBatchCreate } from '@/types'
import { GiftFields, GiftSummary, templateErrors } from './GiftFields'
import { GiftTimeCell, GiftTimeFields } from './GiftTime'

/** Trùng `giftcode::BATCH_MAX`, `PREFIX_MAX`, `RANDOM_MIN/MAX` của game-server. */
const BATCH_MAX = 10_000
const PREFIX_MAX = 12
const RANDOM_MIN = 6
const RANDOM_MAX = 20
const KEY = 'admin-gift-batches'

const emptyBatch = (): GiftBatchCreate => ({
  name: '',
  prefix: '',
  length: 10,
  count: 100,
  perCharacter: true,
  template: { title: '', body: '', xu: 0, kim: 0, items: [], min_level: 0 },
})

/** Tải danh sách mã về máy: mỗi dòng một mã. */
function download(name: string, codes: string[]) {
  const url = URL.createObjectURL(new Blob([codes.join('\n') + '\n'], { type: 'text/plain;charset=utf-8' }))
  const a = document.createElement('a')
  a.href = url
  a.download = name
  a.click()
  URL.revokeObjectURL(url)
}

/** Sao chép mã chưa dùng của một lô, mỗi dòng một mã; có `count` thì chỉ lấy chừng đó mã đầu danh sách. */
function useCopyUnused() {
  const { message } = App.useApp()
  const [copying, setCopying] = useState<number | null>(null)
  async function copy(b: GiftBatch, count?: number) {
    setCopying(b.id)
    try {
      const codes = AdminWorldService.exportGiftBatch(b.id, false).then((all) => {
        if (all.length === 0) throw new Error('Lô không còn mã chưa dùng')
        return all.slice(0, count)
      })
      await copyLater(codes.then((c) => c.join('\n')))
      message.success(`Đã sao chép ${formatCount((await codes).length)} mã chưa dùng`)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setCopying(null)
    }
  }
  return { copying, copy }
}

function CreateModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  const [b, setB] = useState<GiftBatchCreate>(emptyBatch)
  const create = useMutation({
    mutationFn: AdminWorldService.createGiftBatch,
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: [KEY] })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
  const prefix = b.prefix.toUpperCase()
  const prefixError = prefix.length > PREFIX_MAX || !/^[A-Z0-9-]*$/.test(prefix) ? `0–${PREFIX_MAX} ký tự A–Z, 0–9, dấu -` : ''
  const nameError = b.name.trim() ? '' : 'Nhập tên lô'
  const bad = !!prefixError || !!nameError || templateErrors(b.template).bad || b.count < 1
  const sample = prefix + 'X'.repeat(b.length)

  async function onOk() {
    try {
      const t = b.template
      const r = await create.mutateAsync({
        ...b,
        name: b.name.trim(),
        prefix,
        template: { ...t, title: t.title.trim(), from: t.from || undefined, until: t.until || undefined },
      })
      message.success(`Đã tạo lô ${r.name}: ${formatCount(r.total)} mã`)
      setB(emptyBatch())
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Tạo lô thất bại'))
    }
  }

  return (
    <Modal
      title="Tạo lô mã dùng một lần"
      open={open}
      onCancel={onClose}
      okText="Tạo lô"
      cancelText="Thôi"
      okButtonProps={{ disabled: bad, loading: create.isPending }}
      onOk={onOk}
      width={720}
      destroyOnHidden
    >
      <Form layout="vertical" requiredMark={false}>
        <Form.Item label="Tên lô" validateStatus={nameError ? 'error' : undefined} help={nameError || 'Để quản lý, người chơi không thấy'}>
          <Input value={b.name} maxLength={100} onChange={(e) => setB({ ...b, name: e.target.value })} placeholder="Phát ở fanpage Tết 2027" />
        </Form.Item>
        <Space wrap align="start">
          <Form.Item label="Tiền tố" validateStatus={prefixError ? 'error' : undefined} help={prefixError || 'Có thể bỏ trống'}>
            <Input
              value={prefix}
              maxLength={PREFIX_MAX}
              onChange={(e) => setB({ ...b, prefix: e.target.value.toUpperCase().replace(/\s/g, '') })}
              style={{ width: 160, fontFamily: 'monospace' }}
              placeholder="TET-"
              spellCheck={false}
            />
          </Form.Item>
          <Form.Item label="Số ký tự ngẫu nhiên" help={`${RANDOM_MIN}–${RANDOM_MAX}`}>
            <InputNumber min={RANDOM_MIN} max={RANDOM_MAX} precision={0} value={b.length} onChange={(v) => setB({ ...b, length: Number(v ?? 10) })} />
          </Form.Item>
          <Form.Item label="Số mã" help={`1–${formatCount(BATCH_MAX)}`}>
            <InputNumber min={1} max={BATCH_MAX} precision={0} value={b.count} onChange={(v) => setB({ ...b, count: Number(v ?? 1) })} style={{ width: 120 }} />
          </Form.Item>
          <Form.Item label="Mã sẽ như">
            <Typography.Text code style={{ fontFamily: 'monospace' }}>
              {sample}
            </Typography.Text>
          </Form.Item>
        </Space>
        <Form.Item style={{ marginBottom: 12 }}>
          <Checkbox checked={b.perCharacter} onChange={(e) => setB({ ...b, perCharacter: e.target.checked })}>
            Mỗi nhân vật chỉ dùng một mã của lô
          </Checkbox>
          <Typography.Text type="secondary" style={{ display: 'block' }}>
            Bỏ chọn thì một người dùng được nhiều mã của lô (mỗi mã vẫn chỉ một lần).
          </Typography.Text>
        </Form.Item>
        <GiftFields g={b.template} setG={(template) => setB({ ...b, template })} />
      </Form>
    </Modal>
  )
}

/** Đổi giờ bắt đầu, kết thúc của lô đã tạo; áp dụng ngay cho mọi mã chưa dùng. */
function TimeModal({ batch, onClose }: { batch: GiftBatch | null; onClose: () => void }) {
  const { message } = App.useApp()
  const queryClient = useQueryClient()
  // Mỗi lần mở là một lần dựng mới (`key` ở chỗ gọi).
  const [t, setT] = useState<GiftTimes>({ from: batch?.template.from, until: batch?.template.until })
  const save = useMutation({
    mutationFn: (id: number) => AdminWorldService.setGiftBatchTime(id, t),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: [KEY] })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  async function onOk() {
    if (!batch) return
    try {
      await save.mutateAsync(batch.id)
      message.success(`Đã đổi thời gian của lô ${batch.name}`)
      onClose()
    } catch (err) {
      message.error(errorMessage(err, 'Không đổi được thời gian'))
    }
  }

  return (
    <Modal
      title={`Sửa thời gian lô ${batch?.name ?? ''}`}
      open={batch != null}
      onCancel={onClose}
      okText="Lưu"
      cancelText="Thôi"
      okButtonProps={{ disabled: giftTimeBad(t), loading: save.isPending }}
      onOk={onOk}
      destroyOnHidden
    >
      <Typography.Paragraph type="secondary">
        Có hiệu lực ngay cho các mã chưa dùng. Mã đã phát và quà giữ nguyên, người đã nhận vẫn giữ quà.
      </Typography.Paragraph>
      <Form layout="vertical" requiredMark={false}>
        <GiftTimeFields value={t} onChange={setT} />
      </Form>
    </Modal>
  )
}

function CodesDrawer({ batch, onClose }: { batch: GiftBatch | null; onClose: () => void }) {
  const [page, setPage] = useState(1)
  const [filter, setFilter] = useState<'all' | 'used' | 'unused'>('all')
  const [count, setCount] = useState(50)
  const { copying, copy } = useCopyUnused()
  const used = filter === 'all' ? undefined : filter === 'used'
  const q = useQuery({
    queryKey: [KEY, 'codes', batch?.id, filter, page],
    queryFn: () => AdminWorldService.giftBatchCodes(batch!.id, used, page),
    enabled: batch != null,
  })
  return (
    <Drawer title={batch ? `Mã của lô ${batch.name}` : ''} open={batch != null} onClose={onClose} size={560} destroyOnHidden>
      <Space wrap style={{ justifyContent: 'space-between', width: '100%', marginBottom: 12 }}>
        <Segmented
          value={filter}
          onChange={(v) => {
            setFilter(v as typeof filter)
            setPage(1)
          }}
          options={[
            { value: 'all', label: 'Tất cả' },
            { value: 'unused', label: 'Chưa dùng' },
            { value: 'used', label: 'Đã dùng' },
          ]}
        />
        <Space.Compact>
          <InputNumber
            min={1}
            max={BATCH_MAX}
            precision={0}
            value={count}
            onChange={(v) => setCount(Number(v ?? 1))}
            aria-label="Số mã sao chép"
            style={{ width: 80 }}
          />
          <Button
            icon={<CopyOutlined />}
            title="Lấy từ đầu danh sách mã chưa dùng"
            loading={copying != null}
            onClick={() => batch && void copy(batch, count)}
          >
            Sao chép mã chưa dùng
          </Button>
        </Space.Compact>
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được')} style={{ marginBottom: 12 }} />}
      <Table
        rowKey="code"
        size="small"
        loading={q.isLoading}
        dataSource={q.data?.items ?? []}
        pagination={{ current: page, total: q.data?.total ?? 0, pageSize: 50, onChange: setPage, size: 'small', showSizeChanger: false }}
        locale={{ emptyText: 'Không có mã' }}
        columns={[
          {
            title: 'Mã',
            dataIndex: 'code',
            render: (v: string) => (
              <Typography.Text copyable style={{ fontFamily: 'monospace' }}>
                {v}
              </Typography.Text>
            ),
          },
          {
            title: 'Người dùng',
            key: 'by',
            render: (_, c) =>
              c.usedAt == null ? (
                <Typography.Text type="secondary">chưa dùng</Typography.Text>
              ) : c.usedBy != null ? (
                <Link to={`/players/${c.usedBy}`}>{c.usedName ?? `#${c.usedBy}`}</Link>
              ) : (
                <Typography.Text type="secondary">nhân vật đã xoá</Typography.Text>
              ),
          },
          { title: 'Lúc dùng', dataIndex: 'usedAt', width: 150, render: (v: number | null) => (v ? formatTime(v) : '') },
        ]}
      />
    </Drawer>
  )
}

export function GiftBatchesTab() {
  const { message, modal } = App.useApp()
  const queryClient = useQueryClient()
  const q = useQuery({ queryKey: [KEY], queryFn: AdminWorldService.giftBatches })
  const batches = useMemo(() => q.data ?? [], [q.data])
  const names = useItemNames(batches.flatMap((b) => b.template.items.map((i) => i[0])))
  const [creating, setCreating] = useState(false)
  const [viewing, setViewing] = useState<GiftBatch | null>(null)
  const [timing, setTiming] = useState<GiftBatch | null>(null)
  const [busy, setBusy] = useState<number | null>(null)
  const { copying, copy } = useCopyUnused()
  const toggle = useMutation({
    mutationFn: ({ id, disabled }: { id: number; disabled: boolean }) => AdminWorldService.setGiftBatchDisabled(id, disabled),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: [KEY] })
      void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })

  async function exportUnused(b: GiftBatch) {
    setBusy(b.id)
    try {
      const codes = await AdminWorldService.exportGiftBatch(b.id, false)
      download(`lo-${b.id}${b.prefix ? `-${b.prefix.replace(/-+$/, '')}` : ''}.txt`, codes)
      message.success(`Đã tải ${formatCount(codes.length)} mã chưa dùng`)
    } catch (err) {
      message.error(errorMessage(err, 'Tải mã thất bại'))
    } finally {
      setBusy(null)
    }
  }

  function confirmToggle(b: GiftBatch) {
    modal.confirm({
      title: b.disabled ? `Mở lại lô ${b.name}?` : `Ngừng lô ${b.name}?`,
      content: b.disabled
        ? 'Các mã chưa dùng lại dùng được.'
        : `Người chơi nhập mã chưa dùng của lô sẽ nhận "Mã đã ngừng sử dụng". Người đã nhận vẫn giữ quà. Mở lại được.`,
      okText: b.disabled ? 'Mở lại' : 'Ngừng',
      okButtonProps: { danger: !b.disabled },
      cancelText: 'Thôi',
      onOk: async () => {
        try {
          await toggle.mutateAsync({ id: b.id, disabled: !b.disabled })
          message.success(b.disabled ? 'Đã mở lại lô' : 'Đã ngừng lô')
        } catch (err) {
          message.error(errorMessage(err, 'Không đổi được'))
        }
      },
    })
  }

  const columns: TableColumnsType<GiftBatch> = [
    {
      title: 'Lô',
      key: 'name',
      render: (_, b) => (
        <Space orientation="vertical" size={0}>
          <Space size={4}>
            <Typography.Text strong>{b.name}</Typography.Text>
            {b.disabled && <Tag color="red">đã ngừng</Tag>}
          </Space>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            #{b.id} · {b.prefix ? <span style={{ fontFamily: 'monospace' }}>{b.prefix}…</span> : 'không tiền tố'} · {b.createdBy},{' '}
            {formatTime(b.createdAt)}
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Thư quà',
      key: 'gift',
      render: (_, b) => (
        <Space orientation="vertical" size={0}>
          <Typography.Text>{b.template.title}</Typography.Text>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>
            <GiftSummary g={b.template} names={names} />
          </Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Thời gian',
      key: 'time',
      width: 170,
      render: (_, b) => <GiftTimeCell value={b.template} stopped={b.disabled} />,
    },
    {
      title: 'Luật',
      key: 'rule',
      width: 130,
      render: (_, b) => (
        <Space size={4} wrap>
          <Tag>{b.perCharacter ? 'mỗi người 1 mã' : 'nhiều mã/người'}</Tag>
          {b.template.min_level ? <Tag>cấp {b.template.min_level}+</Tag> : null}
          {b.template.characters?.length ? <Tag color="purple">{b.template.characters.length} nhân vật</Tag> : null}
          {b.template.no_clone ? <Tag color="orange">Chặn clone</Tag> : null}
        </Space>
      ),
    },
    {
      title: 'Đã dùng',
      key: 'used',
      width: 140,
      render: (_, b) => (
        <Space orientation="vertical" size={0} style={{ width: '100%' }}>
          <Typography.Text>
            {formatCount(b.used)} / {formatCount(b.total)}
          </Typography.Text>
          <Progress percent={b.total ? Math.round((b.used / b.total) * 100) : 0} size="small" showInfo={false} />
        </Space>
      ),
    },
    {
      title: '',
      key: 'act',
      width: 195,
      render: (_, b) => (
        <Space size={4}>
          {/* Gia hạn làm mã hết hạn lại đổi được ra quà: cần thêm Tặng đồ/tiền. */}
          <Guarded need={['rewards.edit', 'gift']}>
            <Button
              size="small"
              icon={<ClockCircleOutlined />}
              aria-label={`Sửa thời gian lô ${b.name}`}
              title="Sửa thời gian"
              onClick={() => setTiming(b)}
            />
          </Guarded>
          {/* Mã chưa dùng đổi được ra quà: xem, tải mã cần thêm Tặng đồ/tiền. */}
          <Guarded need={['rewards.view', 'gift']}>
            <Button size="small" icon={<EyeOutlined />} aria-label={`Xem mã của lô ${b.name}`} title="Xem mã" onClick={() => setViewing(b)} />
          </Guarded>
          <Guarded need={['rewards.view', 'gift']}>
            <Button
              size="small"
              icon={<CopyOutlined />}
              aria-label={`Sao chép mã chưa dùng của lô ${b.name}`}
              title="Sao chép hết mã chưa dùng"
              disabled={b.used >= b.total}
              loading={copying === b.id}
              onClick={() => void copy(b)}
            />
          </Guarded>
          <Guarded need={['rewards.view', 'gift']}>
            <Button
              size="small"
              icon={<DownloadOutlined />}
              aria-label={`Tải mã chưa dùng của lô ${b.name}`}
              title="Tải mã chưa dùng (.txt)"
              loading={busy === b.id}
              onClick={() => void exportUnused(b)}
            />
          </Guarded>
          {/* Ngừng lô chỉ cần Sửa; mở lại làm mã dùng được lần nữa nên cần thêm Tặng đồ/tiền. */}
          <Guarded need={b.disabled ? ['rewards.edit', 'gift'] : 'rewards.edit'}>
            <Button
              size="small"
              danger={!b.disabled}
              icon={b.disabled ? <PlayCircleOutlined /> : <PauseCircleOutlined />}
              aria-label={b.disabled ? `Mở lại lô ${b.name}` : `Ngừng lô ${b.name}`}
              title={b.disabled ? 'Mở lại' : 'Ngừng'}
              onClick={() => confirmToggle(b)}
            />
          </Guarded>
        </Space>
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap style={{ justifyContent: 'space-between', width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0, maxWidth: 760 }}>
          Tạo hàng loạt mã ngẫu nhiên cùng một phần quà, tải danh sách về để phát (fanpage, sự kiện). Mỗi mã chỉ một người dùng
          được. Lưu trong database, áp dụng ngay, không cần bấm Áp dụng.
        </Typography.Paragraph>
        <Guarded need={['rewards.edit', 'gift']}>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            Tạo lô
          </Button>
        </Guarded>
      </Space>
      {q.error && <Alert type="error" showIcon title={errorMessage(q.error, 'Không đọc được lô mã')} />}
      <Table
        rowKey="id"
        size="small"
        loading={q.isLoading}
        dataSource={batches}
        columns={columns}
        pagination={false}
        scroll={{ x: 'max-content' }}
        locale={{ emptyText: 'Chưa có lô nào' }}
      />
      <CreateModal open={creating} onClose={() => setCreating(false)} />
      <TimeModal key={timing?.id ?? 'closed'} batch={timing} onClose={() => setTiming(null)} />
      <CodesDrawer batch={viewing} onClose={() => setViewing(null)} />
    </Space>
  )
}
