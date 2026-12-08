import { useMemo, useState } from 'react'
import { Alert, App, Button, Card, Input, Select, Space, Table, Tag, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Explain, RateLegend, rateInput } from '@/components/config/Explain'
import { ConfigBar } from '@/components/config/ConfigBar'
import { IntInput, XU_MAX } from '@/components/config/fields'
import { useItemNames } from '@/components/config/ItemSelect'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { nextId } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import { QUALITY_COLORS, QUALITY_NAMES, itemName as nameOf } from '@/lib/constants'
import type { CraftDef } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'
import { CraftDetail, slotLabel } from './CraftDetail'

const GROUPS = ['Trang bị', 'Cánh', 'Băng Kiếm']
const GROUP_OPTIONS = GROUPS.map((label, value) => ({ value, label }))

/** Chế tạo ở Pháp sư (khoá `crafts`): mỗi dòng một công thức; mở dòng để sửa nguyên liệu, món ra, món mất khi thất bại. */
export function CraftsPage() {
  const { modal } = App.useApp()
  const cfg = useConfigDraft<CraftDef[]>('crafts')
  useLeaveGuard(cfg.dirty)
  const rows = useMemo(() => cfg.draft ?? [], [cfg.draft])
  const [expanded, setExpanded] = useState<string[]>([])
  const names = useItemNames(rows.flatMap((c) => [...c.inputs.map((x) => x[0]), ...(c.output.slot == null ? [c.output.item] : [])]))
  const defaults = useMemo(() => new Map((cfg.info?.default ?? []).map((c) => [c.id, JSON.stringify(c)])), [cfg.info])
  const dupIds = useMemo(() => {
    const seen = new Set<number>()
    const dup = new Set<number>()
    for (const c of rows) (seen.has(c.id) ? dup : seen).add(c.id)
    return dup
  }, [rows])

  const set = (i: number, fn: (c: CraftDef) => void) => mutate(cfg, (d) => fn(d[i]))
  const itemName = (id: number) => nameOf(id, names.get(id)?.name)

  const columns: TableColumnsType<Keyed<CraftDef>> = [
    {
      title: 'Mã',
      key: 'id',
      width: 92,
      render: (_, c, i) => (
        <Space orientation="vertical" size={2}>
          <IntInput
            size="small"
            aria-label="Mã công thức"
            min={0}
            max={65535}
            width={72}
            value={c.id}
            status={dupIds.has(c.id) ? 'error' : undefined}
            onChange={(v) => set(i, (x) => void (x.id = v))}
          />
          {!defaults.has(c.id) ? <Tag color="blue">mới</Tag> : defaults.get(c.id) !== JSON.stringify(rows[i]) ? <Tag color="gold">sửa</Tag> : null}
        </Space>
      ),
    },
    {
      title: 'Tên',
      key: 'name',
      render: (_, c, i) => (
        <Input
          size="small"
          aria-label="Tên công thức"
          value={c.name}
          maxLength={100}
          status={c.name.trim() ? undefined : 'error'}
          onChange={(e) => set(i, (x) => void (x.name = e.target.value))}
          style={{ width: 150 }}
        />
      ),
    },
    {
      title: 'Nhóm',
      key: 'group',
      render: (_, c, i) => (
        <Select size="small" aria-label="Nhóm" value={c.group} options={GROUP_OPTIONS} onChange={(v) => set(i, (x) => void (x.group = v))} style={{ width: 108 }} popupMatchSelectWidth={false} />
      ),
    },
    {
      title: 'Nguyên liệu → món ra',
      key: 'io',
      render: (_, c) => (
        <div style={{ fontSize: 12.5, lineHeight: 1.4, maxWidth: 230 }}>
          <div>{c.inputs.length ? c.inputs.map(([id, q]) => `${q} ${itemName(id)}`).join(', ') : <Typography.Text type="danger">chưa có nguyên liệu</Typography.Text>}</div>
          <Typography.Text type="secondary">
            → {c.output.slot != null ? `${slotLabel(c.output.slot)} cấp ${c.output.level} ngẫu nhiên` : itemName(c.output.item)}
            {c.output.qty > 1 ? ` ×${c.output.qty}` : ''}
          </Typography.Text>
          {(c.locked || c.xu_khoa || c.lock_from.length > 0 || ((c.output.slot != null || c.output.roll) && c.quality > 0)) && (
            <div>
              {(c.output.slot != null || c.output.roll) && c.quality > 0 && <Tag color={QUALITY_COLORS[c.quality]}>{QUALITY_NAMES[c.quality]}</Tag>}
              {(c.output.slot != null || c.output.roll) && c.quality < 3 && c.epic_rate > 0 && <Tag color={QUALITY_COLORS[3]}>{c.epic_rate}% {QUALITY_NAMES[3]}</Tag>}
              {c.locked && <Tag>khoá</Tag>}
              {c.xu_khoa && <Tag>Xu khóa hoặc Xu</Tag>}
              {c.lock_from.length > 0 && <Tag>khoá theo nguyên liệu</Tag>}
            </div>
          )}
        </div>
      ),
    },
    {
      title: 'Cấp cần',
      key: 'level',
      render: (_, c, i) => <IntInput size="small" aria-label="Cấp nhân vật cần" max={65535} width={64} value={c.level} onChange={(v) => set(i, (x) => void (x.level = v))} />,
    },
    {
      title: 'Phí',
      key: 'xu',
      render: (_, c, i) => <IntInput size="small" aria-label="Phí Xu" max={XU_MAX} width={86} value={c.xu} onChange={(v) => set(i, (x) => void (x.xu = v))} />,
    },
    {
      title: 'Tỉ lệ',
      key: 'rate',
      render: (_, c, i) => (
        <Space orientation="vertical" size={0}>
          <IntInput size="small" aria-label="Tỉ lệ thành công" min={1} max={100} width={68} suffix="%" {...rateInput(c.rate)} value={c.rate} onChange={(v) => set(i, (x) => void (x.rate = v))} />
          {c.rate < 100 && c.rate > 0 && (
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12, whiteSpace: 'nowrap' }}>
              TB {(100 / c.rate).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} lần/món
            </Typography.Text>
          )}
        </Space>
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, c, i) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label={`Xoá công thức ${c.id}`}
          onClick={() =>
            modal.confirm({
              title: `Xoá công thức #${c.id} ${c.name}?`,
              content: 'Chỉ xoá trong bản nháp; bấm Áp dụng mới có hiệu lực.',
              okText: 'Xoá',
              okButtonProps: { danger: true },
              cancelText: 'Thôi',
              onOk: () => {
                mutate(cfg, (d) => void d.splice(i, 1))
                setExpanded([])
              },
            })
          }
        />
      ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Explain title="Chế tạo tính thế nào">
          Mỗi lần chế trả phí rồi bốc theo <b>tỉ lệ</b>: thành công thì mất nguyên liệu và nhận món; thất bại thì mất phí và món
          ở ô “Thất bại thì mất” (trống: mất cả nguyên liệu). Tỉ lệ 50% là trung bình 2 lần mới ra 1 món, tức tốn gấp đôi phí và
          phần nguyên liệu mất khi thất bại. Trang bị ngẫu nhiên có thể ra Sử Thi theo % riêng (bốc sau khi thành công). Mở một
          dòng để xem chi phí trung bình mỗi món.
        </Explain>
        <RateLegend />
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Công thức Chế tạo ở Pháp sư. Mở một dòng (dấu + bên trái) để sửa nguyên liệu, món ra, phẩm chất, khoá và món mất khi thất bại. Client
          gửi mã công thức khi chế, nên giữ nguyên mã của công thức cũ; mã không được trùng. Số mặc định đo trên game gốc.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{rows.length} công thức</Typography.Text>} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {dupIds.size > 0 && <Alert type="error" showIcon title={`Mã trùng: ${[...dupIds].join(', ')}`} />}
        <Table<Keyed<CraftDef>>
          rowKey="_key"
          size="small"
          columns={columns}
          dataSource={keyed(rows)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          expandable={{
            expandedRowKeys: expanded,
            onExpand: (open, c) => setExpanded((e) => (open ? [...e, c._key] : e.filter((k) => k !== c._key))),
            expandedRowRender: (c, i) => <CraftDetail craft={c} onChange={(fn) => set(i, fn)} />,
          }}
          locale={{ emptyText: 'Chưa có công thức nào' }}
        />
        <Button
          icon={<PlusOutlined />}
          onClick={() => {
            const id = nextId(rows.map((c) => c.id))
            mutate(cfg, (d) =>
              void d.push({
                id,
                group: 0,
                name: 'Công thức mới',
                inputs: [[1, 1]],
                xu: 0,
                xu_khoa: false,
                level: 0,
                rate: 100,
                output: { item: 1, slot: null, level: 0, qty: 1 },
                fail_lose: [],
                quality: 0,
                epic_rate: 0,
                locked: false,
                lock_from: [],
              }),
            )
            setExpanded((e) => [...e, String(rows.length)])
          }}
        >
          Thêm công thức
        </Button>
      </Space>
    </Card>
  )
}
