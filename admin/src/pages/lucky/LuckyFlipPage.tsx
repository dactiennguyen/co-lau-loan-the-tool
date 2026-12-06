import { useMemo } from 'react'
import { Alert, Button, Card, Form, Space, Switch, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, LockOutlined, PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import { ConfigBar } from '@/components/config/ConfigBar'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { ItemSelect, useItemNames } from '@/components/config/ItemSelect'
import { ShareHint, ShareInput, usePins } from '@/components/config/ShareInput'
import { addRow, removeRow } from '@/lib/rebalance'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { mutate } from '@/pages/drops/BandsEditor'
import { errorMessage } from '@/lib/apiError'
import type { LuckyPrize, LuckyRules } from '@/types'
import { keyed, type Keyed } from '@/lib/keyed'

/** Mã tiền (`wallet::Currency::of_item`): 40 Xu, 41 Xu khóa, 42 Lượng; số lượng tới `MONEY_MAX`, bỏ qua khoá. */
const MONEY = new Set([40, 41, 42])
const MONEY_MAX = 1_000_000
const QTY_MAX = 999
const BATCH_MAX = 10
const PRIZES_MAX = 100

/** Lật hình may mắn (khoá `lucky_flip`): vé, Lật x10, giới hạn ngày, bảng quà theo weight. */
export function LuckyFlipPage() {
  const cfg = useConfigDraft<LuckyRules>('lucky_flip')
  useLeaveGuard(cfg.dirty)
  const r = cfg.draft
  const prizes = useMemo(() => r?.prizes ?? [], [r])
  const names = useItemNames([...prizes.map((p) => p.item), ...(r ? [r.ticket] : [])])
  const total = prizes.reduce((s, p) => s + p.weight, 0)
  const set = (fn: (d: LuckyRules) => void) => mutate(cfg, fn)
  const setPrize = (i: number, fn: (p: LuckyPrize) => void) => set((d) => fn(d.prizes[i]))
  const pins = usePins()
  const pinned = pins.get('prizes')
  const weights = prizes.map((p) => p.weight)
  const setWeights = (d: LuckyRules, w: number[]) => d.prizes.forEach((p, j) => void (p.weight = w[j]))

  const columns: TableColumnsType<Keyed<LuckyPrize>> = [
    {
      title: '% ra',
      key: 'pct',
      width: 150,
      render: (_, __, i) => (
        <ShareInput
          label={`Quà ${i + 1}`}
          weights={weights}
          index={i}
          pinned={pinned}
          onPin={() => pins.toggle('prizes', i)}
          onChange={(w) => set((d) => setWeights(d, w))}
          showRaw={false}
        />
      ),
    },
    {
      title: <Typography.Text type="secondary">weight</Typography.Text>,
      key: 'weight',
      width: 110,
      render: (_, p, i) => <IntInput size="small" aria-label="Weight" max={1_000_000_000} width={96} value={p.weight} onChange={(v) => setPrize(i, (x) => void (x.weight = v))} />,
    },
    {
      title: 'Quà',
      key: 'item',
      render: (_, p, i) => <ItemSelect money names={names} value={p.item} onChange={(v) => setPrize(i, (x) => void (x.item = v))} style={{ width: 280 }} />,
    },
    {
      title: 'Số lượng (bốc đều)',
      key: 'qty',
      render: (_, p, i) => {
        const most = MONEY.has(p.item) ? MONEY_MAX : QTY_MAX
        const bad = p.min < 1 || p.min > p.max || p.max > most
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              <IntInput size="small" aria-label="Ít nhất" min={1} max={most} width={96} value={p.min} status={bad ? 'error' : undefined} onChange={(v) => setPrize(i, (x) => void (x.min = v))} />
              <Typography.Text type="secondary">–</Typography.Text>
              <IntInput size="small" aria-label="Nhiều nhất" min={1} max={most} width={96} value={p.max} status={bad ? 'error' : undefined} onChange={(v) => setPrize(i, (x) => void (x.max = v))} />
            </Space>
            {bad && <Hint danger>cần 1 ≤ ít nhất ≤ nhiều nhất ≤ {fmt(most)}</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Khoá',
      key: 'locked',
      width: 70,
      render: (_, p, i) =>
        MONEY.has(p.item) ? (
          <Hint>tiền</Hint>
        ) : (
          <Switch size="small" aria-label="Khoá giao dịch" checkedChildren={<LockOutlined />} unCheckedChildren={<UnlockOutlined />} checked={p.locked} onChange={(v) => setPrize(i, (x) => void (x.locked = v))} />
        ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, __, i) => (
        <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ quà" onClick={() => {
            set((d) => {
              const w = removeRow(d.prizes.map((p) => p.weight), i, pinned)
              d.prizes.splice(i, 1)
              setWeights(d, w)
            })
            pins.remove('prizes', i)
          }} />
      ),
    },
  ]

  return (
    <Card>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
          Nút Sự kiện của game: mỗi lượt lật tốn một vé, ra một quà chọn theo weight (số lượng bốc đều trong khoảng). Bảng quà
          trống thì trò chơi tắt. Bảng quà mặc định là số đặt tạm của project, chưa đo trên game gốc.
        </Typography.Paragraph>
        <ConfigBar cfg={cfg} extra={<Typography.Text type="secondary">{prizes.length} quà · tổng weight {fmt(total)}</Typography.Text>} />
        {cfg.query.error && <Alert type="error" showIcon title={errorMessage(cfg.query.error, 'Không đọc được cấu hình')} />}
        {r && (
          <Form layout="inline" style={{ rowGap: 12 }}>
            <Form.Item label="Vé mỗi lượt">
              <ItemSelect names={names} value={r.ticket} onChange={(v) => set((d) => void (d.ticket = v))} style={{ width: 260 }} />
            </Form.Item>
            <Form.Item label="Số lượt của Lật x10">
              <IntInput min={1} max={BATCH_MAX} width={80} value={r.batch} onChange={(v) => set((d) => void (d.batch = v))} />
            </Form.Item>
            <Form.Item label="Tối đa mỗi ngày" tooltip="Số lượt mỗi ngày (giờ Việt Nam); 0 là không giới hạn">
              <IntInput width={110} max={1_000_000} value={r.daily_max} onChange={(v) => set((d) => void (d.daily_max = v))} />
            </Form.Item>
          </Form>
        )}
        {prizes.length > 0 && total === 0 && <Alert type="error" showIcon title="Tổng weight phải lớn hơn 0" />}
        <ShareHint />
        <Table<Keyed<LuckyPrize>>
          rowKey="_key"
          size="small"
          columns={columns}
          dataSource={keyed(prizes)}
          loading={cfg.query.isLoading}
          pagination={false}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Bảng quà trống: trò lật hình đang tắt' }}
        />
        <Button
          icon={<PlusOutlined />}
          disabled={prizes.length >= PRIZES_MAX}
          onClick={() =>
            set((d) => {
              const w = addRow(d.prizes.map((p) => p.weight), pinned)
              d.prizes.push({ weight: 0, item: 1, min: 1, max: 1, locked: true })
              setWeights(d, w)
            })
          }
        >
          Thêm quà
        </Button>
      </Space>
    </Card>
  )
}
