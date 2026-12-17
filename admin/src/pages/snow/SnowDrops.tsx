import { Alert, Button, Space, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { barColor } from '@/components/config/Explain'
import { GiftWheel } from '@/components/config/GiftWheel'
import { ItemSelect } from '@/components/config/ItemSelect'
import { PercentSlider } from '@/components/config/PercentSlider'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { itemName } from '@/lib/constants'
import { keyed, type Keyed } from '@/lib/keyed'
import { addRow, removeRow } from '@/lib/rebalance'
import { SNOW_LIMITS, fightsToCap } from '@/lib/snowEvent'
import type { ItemDef, SnowDropRule } from '@/types'

type Row = Keyed<SnowDropRule['items'][number]>

/** Đồ rơi thêm ở một loại bản đồ: % số trận thắng ra một món, giới hạn ngày, món nào ra nhiều hơn. */
export function SnowDrops({ title, rule, names, set }: { title: string; rule: SnowDropRule; names: Map<number, ItemDef>; set: (fn: (d: SnowDropRule) => void) => void }) {
  const pins = usePins()
  const pinned = pins.get('drop')
  const weights = rule.items.map((x) => x.weight)
  const setWeights = (d: SnowDropRule, w: number[]) => d.items.forEach((x, i) => void (x.weight = w[i]))
  const fights = fightsToCap(rule)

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
      <Typography.Text strong>{title}</Typography.Text>
      <Space size={[24, 8]} wrap align="center">
        <Space size={8}>
          <span>Trận thắng ra đồ</span>
          <PercentSlider label={`${title}: % trận ra đồ`} value={rule.percent / 100} onChange={(v) => set((d) => void (d.percent = Math.round(v * 10_000) / 100))} />
        </Space>
        <Space size={8}>
          <span>Nhiều nhất mỗi người mỗi ngày</span>
          <IntInput value={rule.per_day} max={SNOW_LIMITS.dailyMax} suffix="món" width={130} onChange={(v) => set((d) => void (d.per_day = v))} />
        </Space>
      </Space>
      {fights == null ? (
        <Alert type="info" showIcon title="Không rơi món nào ở đây" />
      ) : (
        <Hint>Khoảng {fmt(fights)} trận thắng thì nhặt hết phần của một ngày. Mỗi trận ra nhiều nhất một món.</Hint>
      )}
      <GiftWheel parts={rule.items.map((x, i) => ({ label: itemName(x.item, names.get(x.item)?.name), value: x.weight, color: barColor(i) }))} />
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
    </Space>
  )
}
