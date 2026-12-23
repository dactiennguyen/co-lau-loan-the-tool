import { Alert, Button, Space, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { barColor } from '@/components/config/Explain'
import { GiftWheel } from '@/components/config/GiftWheel'
import { ItemSelect } from '@/components/config/ItemSelect'
import { LockCell } from '@/components/config/LockCell'
import { PercentSlider } from '@/components/config/PercentSlider'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { itemName } from '@/lib/constants'
import { keyed, type Keyed } from '@/lib/keyed'
import { addRow, removeRow } from '@/lib/rebalance'
import { SNOW_LIMITS, dropChances, dropLock, dropLockMode, dropQty, dropQtyError, fightsToCap, setDropLock, setDropLockMode, setDropQty } from '@/lib/snowEvent'
import { BRAND } from '@/theme'
import type { ItemDef, SnowDropRule } from '@/types'

type Row = Keyed<SnowDropRule['items'][number]>

const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Đồ rơi thêm ở một loại bản đồ: % số trận thắng ra một món (còn lại không rớt), giới hạn ngày, % từng món, số lượng và khóa. */
export function SnowDrops({ title, rule, names, set }: { title: string; rule: SnowDropRule; names: Map<number, ItemDef>; set: (fn: (d: SnowDropRule) => void) => void }) {
  const pins = usePins()
  const pinned = pins.get('drop')
  const weights = rule.items.map((x) => x.weight)
  const setWeights = (d: SnowDropRule, w: number[]) => d.items.forEach((x, i) => void (x.weight = w[i]))
  const fights = fightsToCap(rule)
  const chances = dropChances(rule)
  const nothing = Math.max(0, 100 - rule.percent)

  const columns: TableColumnsType<Row> = [
    {
      title: 'Món',
      key: 'item',
      render: (_, x, i) => <ItemSelect names={names} value={x.item} onChange={(v) => set((d) => void (d.items[i].item = v))} style={{ width: 220 }} />,
    },
    {
      title: '% trong các món',
      key: 'share',
      render: (_, _x, i) => (
        <ShareInput weights={weights} index={i} pinned={pinned} onPin={() => pins.toggle('drop', i)} onChange={(w) => set((d) => setWeights(d, w))} label={`Món ${i + 1}`} sliderWidth={100} showRaw={false} />
      ),
    },
    {
      title: '% mỗi trận',
      key: 'chance',
      align: 'right',
      render: (_, _x, i) => <span className="num">{pct(chances[i])}</span>,
    },
    {
      title: 'Số lượng (bốc đều)',
      key: 'qty',
      render: (_, x, i) => {
        const { min, max } = dropQty(x)
        const err = dropQtyError(x)
        const field = (key: 'min' | 'max', label: string, value: number) => (
          <IntInput
            size="small"
            aria-label={`Món ${i + 1}: ${label}`}
            min={1}
            max={SNOW_LIMITS.qtyMax}
            width={78}
            value={value}
            status={err ? 'error' : undefined}
            onChange={(v) => set((d) => setDropQty(d.items[i], key, v))}
          />
        )
        return (
          <Space orientation="vertical" size={2}>
            <Space size={4}>
              {field('min', 'ít nhất', min)}
              <Typography.Text type="secondary">–</Typography.Text>
              {field('max', 'nhiều nhất', max)}
            </Space>
            {err && <Hint danger>{err}</Hint>}
          </Space>
        )
      },
    },
    {
      title: 'Khóa',
      key: 'lock',
      render: (_, x, i) => (
        <LockCell
          mode={dropLockMode(x)}
          rate={dropLock(x)}
          autoLabel=""
          modes={['locked', 'free', 'random']}
          note="Mỗi lần rơi bốc một lần cho cả chồng."
          onMode={(m) => set((d) => setDropLockMode(d.items[i], m))}
          onRate={(v) => set((d) => setDropLock(d.items[i], v))}
          pins={pins}
          pinKey={`lock-${i}`}
          label={`Món ${i + 1}: khóa giao dịch`}
        />
      ),
    },
    {
      title: '',
      key: 'del',
      width: 44,
      render: (_, _x, i) => (
        <Button
          type="text"
          danger
          size="small"
          icon={<DeleteOutlined />}
          aria-label="Bỏ món"
          onClick={() => {
            set((d) => {
              const w = removeRow(weights, i, pinned)
              d.items.splice(i, 1)
              setWeights(d, w)
            })
            pins.remove('drop', i)
          }}
        />
      ),
    },
  ]

  return (
    <Space orientation="vertical" size={8} style={{ width: '100%', minWidth: 0 }}>
      <Space size={[24, 8]} wrap align="center">
        <Space size={8}>
          <span>Trận thắng ra đồ</span>
          <PercentSlider label={`${title}: % trận ra đồ`} value={rule.percent / 100} onChange={(v) => set((d) => void (d.percent = Math.round(v * 10_000) / 100))} />
          <Typography.Text type="secondary">
            → <b>{pct(nothing)}</b> không rớt
          </Typography.Text>
        </Space>
        <Space size={8}>
          <span>Nhiều nhất mỗi người mỗi ngày</span>
          <IntInput value={rule.per_day} max={SNOW_LIMITS.dailyMax} suffix="cái" width={130} onChange={(v) => set((d) => void (d.per_day = v))} />
        </Space>
      </Space>
      {fights == null ? (
        <Alert type="info" showIcon title="Không rơi món nào ở đây" />
      ) : (
        <Hint>Khoảng {fmt(fights)} trận thắng thì nhặt hết phần của một ngày (đếm theo số cái). Mỗi trận ra nhiều nhất một món.</Hint>
      )}
      {fights != null && (
        <GiftWheel
          parts={[
            ...rule.items.map((x, i) => ({ label: itemName(x.item, names.get(x.item)?.name), value: chances[i], color: barColor(i) })),
            ...(nothing > 0 ? [{ label: 'Không rớt', value: nothing, color: BRAND.borderStrong }] : []),
          ]}
          center={pct(rule.percent)}
          caption="trận ra đồ"
        />
      )}
      <Table<Row> rowKey="_key" size="small" columns={columns} dataSource={keyed(rule.items)} pagination={false} scroll={{ x: 'max-content' }} locale={{ emptyText: 'Chưa có món nào' }} />
      <Button
        size="small"
        icon={<PlusOutlined />}
        disabled={rule.items.length >= SNOW_LIMITS.dropItemsMax}
        onClick={() =>
          set((d) => {
            const w = addRow(weights, pinned)
            d.items.push({ item: 819, weight: 0 })
            setWeights(d, w)
          })
        }
      >
        Thêm món
      </Button>
      {rule.items.some((x) => (x.unlocked ?? 0) > 0) && (
        <Alert type="warning" showIcon title="Món không khóa gom được từ nhiều nick về một nick, nên giới hạn mỗi ngày bớt tác dụng. Hộp quà chế ra vẫn luôn khóa." />
      )}
    </Space>
  )
}
