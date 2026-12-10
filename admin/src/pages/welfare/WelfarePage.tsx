import { useMemo } from 'react'
import { Alert, Button, Card, Space, Table, Tabs, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, PrizeFields } from '@/components/config/fields'
import { OneIn, Rate } from '@/components/config/Explain'
import { formatPercent } from '@/lib/format'
import { useConfigDraft, useLeaveGuard, type ConfigDraft } from '@/hooks/useConfigDraft'
import { nextId } from '@/hooks/useWorldRefs'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { WelfareGift, WelfareMilestone, WelfareRules } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'

/** Số dòng mỗi phần nằm trong `u8` của gói WelfareInfo. */
const ROWS_MAX = 255
const ID_MAX = 2_147_483_647
const emptyGift = (): WelfareGift => ({ xu_khoa: 1000, items: [] })
const giftEmpty = (g: WelfareGift) => g.xu_khoa === 0 && g.items.length === 0

type Part = 'month' | 'level' | 'online'
const PARTS: { key: Part; label: string; need: string; top: number | null; help: string }[] = [
  { key: 'month', label: 'Điểm danh tháng', need: 'Số ngày đã điểm danh', top: 31, help: 'Mốc theo số ngày đã điểm danh trong tháng.' },
  { key: 'level', label: 'Quà thăng cấp', need: 'Cấp', top: null, help: 'Mỗi nhân vật nhận một lần mỗi mốc.' },
  { key: 'online', label: 'Quà online', need: 'Phút online hôm nay', top: 1440, help: 'Server đếm phút online, về 0 lúc 00:00.' },
]

function DayTable({ cfg, rows }: { cfg: ConfigDraft<WelfareRules>; rows: WelfareGift[] }) {
  const set = (fn: (d: WelfareGift[]) => void) => mutate(cfg, (d) => fn(d.day))
  const columns: TableColumnsType<Keyed<WelfareGift>> = [
    { title: '#', key: 'i', width: 50, render: (_, __, i) => <span className="num">{i}</span> },
    {
      title: '% mỗi lần',
      key: 'pct',
      width: 120,
      render: () => (
        <Space orientation="vertical" size={0}>
          <Rate pct={100 / rows.length} />
          <OneIn p={1 / rows.length} unit="ngày" />
        </Space>
      ),
    },
    {
      title: 'Quà',
      key: 'gift',
      render: (_, g, i) => (
        <Space orientation="vertical" size={2}>
          <PrizeFields value={g} onChange={(v) => set((d) => void (d[i] = { xu_khoa: v.xu_khoa, items: v.items }))} />
          {giftEmpty(g) && <Hint danger>Quà rỗng</Hint>}
        </Space>
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ quà" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        Mỗi lần điểm danh bốc đều một quà trong danh sách ({rows.length} quà: mỗi quà {formatPercent(1 / Math.max(1, rows.length))}).
        Trống: không điểm danh được. Mỗi món chọn Khóa (mặc định) hay Không khóa; món không khoá thì nick phụ điểm danh rồi bán ở Chợ trời được.
      </Typography.Text>
      <Table<Keyed<WelfareGift>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button icon={<PlusOutlined />} disabled={rows.length >= ROWS_MAX} onClick={() => set((d) => void d.push(emptyGift()))}>
        Thêm quà ngày
      </Button>
    </Space>
  )
}

function MilestoneTable({ cfg, part, top, allIds }: { cfg: ConfigDraft<WelfareRules>; part: (typeof PARTS)[number]; top: number; allIds: number[] }) {
  const rows = cfg.draft?.[part.key] ?? []
  const set = (fn: (d: WelfareMilestone[]) => void) => mutate(cfg, (d) => fn(d[part.key]))
  const dup = (id: number) => allIds.filter((x) => x === id).length > 1
  const columns: TableColumnsType<Keyed<WelfareMilestone>> = [
    {
      title: 'Mã',
      key: 'id',
      width: 110,
      render: (_, m, i) => (
        <Space orientation="vertical" size={2}>
          <IntInput size="small" aria-label="Mã mốc" min={1} max={ID_MAX} width={92} value={m.id} status={dup(m.id) ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].id = v))} />
          {dup(m.id) && <Hint danger>trùng mã</Hint>}
        </Space>
      ),
    },
    {
      title: part.need,
      key: 'need',
      width: 150,
      render: (_, m, i) => {
        const bad = m.need < 1 || m.need > top || (i > 0 && m.need <= rows[i - 1].need)
        return (
          <Space orientation="vertical" size={2}>
            <IntInput size="small" aria-label={part.need} min={1} max={top} width={110} value={m.need} status={bad ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].need = v))} />
            {bad && <Hint danger>tăng dần, 1–{top}</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Quà',
      key: 'gift',
      render: (_, m, i) => (
        <Space orientation="vertical" size={2}>
          <PrizeFields value={m.gift} onChange={(v) => set((d) => void (d[i].gift = { xu_khoa: v.xu_khoa, items: v.items }))} />
          {giftEmpty(m.gift) && <Hint danger>Quà rỗng</Hint>}
        </Space>
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ mốc" onClick={() => set((d) => void d.splice(i, 1))} />,
    },
  ]
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        {part.help} Mã là mã của game gốc, khác 0, không trùng giữa các phần; mốc tăng dần.
      </Typography.Text>
      <Table<Keyed<WelfareMilestone>> rowKey="_key" size="small" pagination={false} dataSource={keyed(rows)} columns={columns} scroll={{ x: 'max-content' }} />
      <Button
        icon={<PlusOutlined />}
        disabled={rows.length >= ROWS_MAX}
        onClick={() =>
          set((d) => void d.push({ id: nextId(allIds), need: Math.min(top, (d[d.length - 1]?.need ?? 0) + 1), gift: emptyGift() }))
        }
      >
        Thêm mốc
      </Button>
    </Space>
  )
}

/** Phúc lợi (khoá `welfare`): quà ngày, mốc tháng, quà thăng cấp, quà online. */
export function WelfarePage() {
  const cfg = useConfigDraft<WelfareRules>('welfare')
  useLeaveGuard(cfg.dirty)
  const w = cfg.draft
  const allIds = useMemo(() => (w ? [...w.month, ...w.level, ...w.online].map((m) => m.id) : []), [w])
  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Phúc lợi: Điểm danh tháng (quà mỗi ngày và mốc số ngày), quà thăng cấp, quà online. Mỗi món vào túi khoá giao dịch hay không theo ô Khóa cạnh món (mặc định Khóa).
          Số mặc định theo game gốc. Cả bốn phần trống thì tắt Phúc lợi.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {w && (
          <Tabs
            items={[
              { key: 'day', label: `Quà ngày (${w.day.length})`, children: <DayTable cfg={cfg} rows={w.day} /> },
              ...PARTS.map((p) => ({
                key: p.key,
                label: `${p.label} (${w[p.key].length})`,
                children: <MilestoneTable cfg={cfg} part={p} top={p.top ?? 65535} allIds={allIds} />,
              })),
            ]}
          />
        )}
      </Space>
    </Card>
  )
}
