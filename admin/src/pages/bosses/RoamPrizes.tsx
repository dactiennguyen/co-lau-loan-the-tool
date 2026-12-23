import { Alert, Button, Card, Checkbox, Space, Table, Typography, type TableColumnsType } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { barColor } from '@/components/config/Explain'
import { GiftWheel } from '@/components/config/GiftWheel'
import { ItemSelect } from '@/components/config/ItemSelect'
import { ShareInput, usePins } from '@/components/config/ShareInput'
import { Hint, IntInput, fmt } from '@/components/config/fields'
import { itemName } from '@/lib/constants'
import { keyed, type Keyed } from '@/lib/keyed'
import { addRow, removeRow } from '@/lib/rebalance'
import type { ItemDef, RoamPick, RoamPrize } from '@/types'

/** Trần của server (`ROAM_PRIZE_KINDS_MAX`, `ROAM_PRIZES_MAX`, `REWARD_ITEMS_MAX` của crates/core/src/boss/map.rs). */
export const ROAM_PRIZE_LIMITS = { kinds: 50, parts: 500, picks: 20 }
/** Mã tiền: số lượng được quá 65.535. */
const MONEY = [40, 41, 42]
const XU_MAX = 1_000_000_000_000

/** Món mặc định khi thêm dòng: Xu. */
const NEW_PICK: RoamPick = { item: 40, qty: 10_000, weight: 0, locked: true }

export const prizeParts = (prizes: RoamPrize[]) => prizes.reduce((a, p) => a + p.count, 0)

type Row = Keyed<RoamPick>

/**
 * Các phần quà của một boss lang thang: mỗi loại có số phần giống nhau, mỗi phần là danh sách món bốc đúng một món theo %.
 * Boss chết: mỗi người đủ sát thương được tối đa một phần (docs/rules/boss.md#boss-lang-thang).
 */
export function RoamPrizes({
  prizes,
  lastHit,
  names,
  set,
  setLastHit,
}: {
  prizes: RoamPrize[]
  lastHit: RoamPick[]
  names: Map<number, ItemDef>
  set: (fn: (p: RoamPrize[]) => void) => void
  setLastHit: (fn: (p: RoamPick[]) => void) => void
}) {
  const pins = usePins()
  const parts = prizeParts(prizes)
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%', minWidth: 0 }}>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Boss chết: ai gây đủ sát thương được một phần. Đông hơn số phần thì bốc người, ai đánh nhiều thì dễ trúng hơn. Mỗi
        người trúng được bốc một phần trong các phần còn lại (loại có nhiều phần thì dễ ra hơn), rồi một món trong phần đó
        theo %. Quà gửi qua thư.
      </Typography.Paragraph>
      {prizes.length === 0 ? (
        <Alert type="warning" showIcon title="Chưa có phần quà nào: boss chết không ai được gì" />
      ) : parts > ROAM_PRIZE_LIMITS.parts ? (
        <Alert type="error" showIcon title={`Tổng ${fmt(parts)} phần, server chỉ nhận tối đa ${fmt(ROAM_PRIZE_LIMITS.parts)} phần`} />
      ) : (
        <Hint>
          Tổng {fmt(parts)} phần: mỗi lần boss chết tối đa {fmt(parts)} người được quà.
        </Hint>
      )}
      {prizes.map((p, k) => (
        <PrizeCard
          key={k}
          title={`Phần quà ${k + 1}`}
          picks={p.picks}
          count={p.count}
          setCount={(v) => set((d) => void (d[k].count = v))}
          names={names}
          pinned={pins.get(`p${k}`)}
          onPin={(i) => pins.toggle(`p${k}`, i)}
          onUnpin={(i) => pins.remove(`p${k}`, i)}
          set={(fn) => set((d) => fn(d[k].picks))}
          onRemove={() => {
            set((d) => void d.splice(k, 1))
            pins.reset()
          }}
        />
      ))}
      <Button
        icon={<PlusOutlined />}
        disabled={prizes.length >= ROAM_PRIZE_LIMITS.kinds}
        onClick={() => set((d) => void d.push({ count: 1, picks: [{ ...NEW_PICK, weight: 10_000 }] }))}
      >
        Thêm loại phần quà
      </Button>
      <Typography.Title level={5} style={{ margin: '8px 0 0' }}>
        Quà kết liễu
      </Typography.Title>
      <Typography.Paragraph type="secondary" style={{ margin: 0 }}>
        Người chém nhát hạ boss, nếu đã gây đủ sát thương, được thêm một món bốc theo % dưới đây, ngoài phần quà chia. Gửi
        thư riêng "Quà kết liễu".
      </Typography.Paragraph>
      {lastHit.length ? (
        <PrizeCard
          title="Quà kết liễu"
          picks={lastHit}
          names={names}
          pinned={pins.get('last')}
          onPin={(i) => pins.toggle('last', i)}
          onUnpin={(i) => pins.remove('last', i)}
          set={setLastHit}
          onRemove={() => {
            setLastHit((d) => void d.splice(0, d.length))
            pins.reset()
          }}
        />
      ) : (
        <Button icon={<PlusOutlined />} onClick={() => setLastHit((d) => void d.push({ ...NEW_PICK, weight: 10_000 }))}>
          Đặt quà kết liễu
        </Button>
      )}
    </Space>
  )
}

/** Một danh sách món bốc đúng một món theo %: một loại phần quà (có Số phần) hay quà kết liễu (không có). */
function PrizeCard({
  title,
  picks,
  count,
  setCount,
  names,
  pinned,
  onPin,
  onUnpin,
  set,
  onRemove,
}: {
  title: string
  picks: RoamPick[]
  count?: number
  setCount?: (v: number) => void
  names: Map<number, ItemDef>
  pinned: boolean[]
  onPin: (i: number) => void
  onUnpin: (i: number) => void
  set: (fn: (p: RoamPick[]) => void) => void
  onRemove: () => void
}) {
  const weights = picks.map((x) => x.weight)
  const setWeights = (p: RoamPick[], w: number[]) => p.forEach((x, i) => void (x.weight = w[i]))

  const columns: TableColumnsType<Row> = [
    {
      title: 'Món',
      key: 'item',
      render: (_, x, i) => (
        <ItemSelect names={names} money value={x.item} onChange={(v) => set((p) => void (p[i].item = v))} style={{ width: 220 }} aria-label={`${title}: món ${i + 1}`} />
      ),
    },
    {
      title: 'Số lượng',
      key: 'qty',
      render: (_, x, i) => (
        <IntInput
          aria-label={`${title}: số lượng món ${i + 1}`}
          value={x.qty}
          min={1}
          max={MONEY.includes(x.item) ? XU_MAX : 65_535}
          width={120}
          onChange={(v) => set((p) => void (p[i].qty = v))}
        />
      ),
    },
    {
      title: '% trong phần',
      key: 'share',
      render: (_, _x, i) => (
        <ShareInput
          weights={weights}
          index={i}
          pinned={pinned}
          onPin={() => onPin(i)}
          onChange={(w) => set((p) => setWeights(p, w))}
          label={`${title}: món ${i + 1}`}
          sliderWidth={100}
          showRaw={false}
        />
      ),
    },
    {
      title: 'Khóa',
      key: 'locked',
      render: (_, x, i) =>
        MONEY.includes(x.item) ? (
          <Typography.Text type="secondary">—</Typography.Text>
        ) : (
          <Checkbox checked={x.locked} onChange={(e) => set((p) => void (p[i].locked = e.target.checked))}>
            Khóa
          </Checkbox>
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
          aria-label={`${title}: bỏ món ${i + 1}`}
          onClick={() => {
            set((p) => {
              const w = removeRow(weights, i, pinned)
              p.splice(i, 1)
              setWeights(p, w)
            })
            onUnpin(i)
          }}
        />
      ),
    },
  ]

  return (
    <Card
      size="small"
      title={title}
      extra={
        <Space size={8}>
          {count != null && setCount && (
            <>
              <span>Số phần</span>
              <IntInput aria-label={`${title}: số phần`} value={count} min={1} max={ROAM_PRIZE_LIMITS.parts} width={90} onChange={setCount} />
            </>
          )}
          <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label={`Bỏ ${title}`} onClick={onRemove} />
        </Space>
      }
    >
      {/* Màn rộng: vòng tròn cạnh bảng món; màn hẹp: xuống dòng. */}
      <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'flex-start', gap: '8px 20px' }}>
        <div style={{ flex: '1 1 240px', minWidth: 0 }}>
          <GiftWheel
            parts={picks.map((x, i) => ({ label: `${itemName(x.item, names.get(x.item)?.name)} ×${fmt(x.qty)}`, value: x.weight, color: barColor(i) }))}
          />
        </div>
        <Space orientation="vertical" size={8} style={{ flex: '4 1 640px', minWidth: 0 }}>
          <Table<Row>
            rowKey="_key"
            size="small"
            columns={columns}
            dataSource={keyed(picks)}
            pagination={false}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Chưa có món nào' }}
          />
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={picks.length >= ROAM_PRIZE_LIMITS.picks}
            onClick={() =>
              set((p) => {
                const w = addRow(weights, pinned)
                p.push({ ...NEW_PICK })
                setWeights(p, w)
              })
            }
          >
            Thêm món
          </Button>
        </Space>
      </div>
    </Card>
  )
}
