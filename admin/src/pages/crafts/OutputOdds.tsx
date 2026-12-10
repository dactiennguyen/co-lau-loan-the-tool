import { useMemo } from 'react'
import { Button, Space, Tag, Typography } from 'antd'
import { UndoOutlined } from '@ant-design/icons'
import { ShareWheel } from '@/components/config/ShareDonut'
import type { Pins } from '@/components/config/ShareInput'
import { useAllItems } from '@/components/config/ItemSelect'
import { SHARE_TOTAL } from '@/lib/rebalance'
import { BAR_COLORS } from '@/theme'
import type { CraftDef, ItemDef } from '@/types'

/** Một vòng chọn món: nhân vật nam, nữ, hay mọi nhân vật khi ô không có đồ riêng giới tính. */
type Side = { name: string; items: ItemDef[] }

/**
 * Các trang bị một công thức ngẫu nhiên có thể ra, như server (`craft::pick_gear`): cùng ô, cùng cấp, không cố định, không
 * phải món có công thức riêng (Băng Kiếm).
 */
export function gearPool(all: ItemDef[], c: CraftDef, crafts: CraftDef[]): ItemDef[] {
  if (c.output.slot == null) return []
  const own = new Set(crafts.filter((x) => x.output.slot == null).map((x) => x.output.item))
  return all.filter((d) => d.slot === c.output.slot && d.level === c.output.level && !d.fixed && !own.has(d.id))
}

/** Chia vòng theo giới tính: có đồ riêng nam/nữ thì hai vòng (món chung có ở cả hai), không thì một vòng. */
function sides(pool: ItemDef[]): Side[] {
  if (!pool.some((d) => d.gender != null)) return [{ name: 'Mọi nhân vật', items: pool }]
  return [
    { name: 'Nhân vật nam', items: pool.filter((d) => d.gender == null || d.gender === 0) },
    { name: 'Nhân vật nữ', items: pool.filter((d) => d.gender == null || d.gender === 1) },
  ]
}

/** Trọng số đang chạy của từng món: theo `output.items`; vòng nào không có món > 0 (hay danh sách trống) thì chia đều như server. */
function weightsOf(c: CraftDef, groups: Side[]): Map<number, number> {
  const out = new Map<number, number>()
  const list = c.output.items ?? []
  list.forEach(([id, w]) => out.set(id, w))
  for (const g of groups) {
    // Vòng chưa có món nào > 0 (danh sách chỉ có món của giới kia): server bốc đều như cũ, hiện y vậy.
    if (g.items.some((d) => (out.get(d.id) ?? 0) > 0)) continue
    const n = g.items.length
    g.items.forEach((d, i) => out.set(d.id, Math.floor(SHARE_TOTAL / n) + (i < SHARE_TOTAL % n ? 1 : 0)))
  }
  return out
}

/** Số món ra đang được bốc (trọng số > 0) và có chọn riêng chưa. */
export function outputSummary(c: CraftDef, pool: ItemDef[]): { picked: number; total: number; custom: boolean } {
  const list = c.output.items ?? []
  if (!list.length) return { picked: pool.length, total: pool.length, custom: false }
  const on = new Set(list.filter(([, w]) => w > 0).map(([id]) => id))
  return { picked: pool.filter((d) => on.has(d.id)).length, total: pool.length, custom: true }
}

/** Ghi danh sách món ra (`undefined`: bỏ, về chia đều). */
export function setOutputItems(c: CraftDef, items: [number, number][] | undefined) {
  if (items?.length) c.output.items = items
  else delete c.output.items
}

/** Thẻ ngắn của cột Món ra: "chia đều 6 món" hay "chọn 4/6 món". */
export function OutputTag({ craft, pool }: { craft: CraftDef; pool: ItemDef[] }) {
  const s = outputSummary(craft, pool)
  return s.custom ? (
    <Tag color="blue" style={{ marginInlineEnd: 0 }}>
      chọn {s.picked}/{s.total} món
    </Tag>
  ) : (
    <Tag style={{ marginInlineEnd: 0 }}>chia đều {s.total} món</Tag>
  )
}

/** Danh sách món của công thức (dùng chung bảng vật phẩm `GET /items/all`). */
export function useGearPool(c: CraftDef, crafts: CraftDef[]) {
  const all = useAllItems()
  return useMemo(() => gearPool(all.data ?? [], c, crafts), [all.data, c, crafts])
}

/**
 * Chọn món ra của trang bị ngẫu nhiên và % từng món: mỗi giới tính một vòng tròn + thanh kéo (`ShareWheel`, như rương rơi
 * của quái), kéo về 0% là bỏ món. Mặc định (chưa chọn) chia đều như cũ; "Về chia đều" bỏ danh sách. Lưu `output.items`
 * `[mã, trọng số]`, mỗi vòng cộng 10 000; server chỉ bốc món đúng giới tính trong danh sách.
 */
export function OutputOddsEditor({
  craft,
  crafts,
  onChange,
  pins,
  pinKey,
}: {
  craft: CraftDef
  crafts: CraftDef[]
  onChange: (items: [number, number][] | undefined) => void
  pins: Pins
  pinKey: string
}) {
  const pool = useGearPool(craft, crafts)
  if (!pool.length) return <Typography.Text type="secondary">Không có trang bị nào cùng ô, cùng cấp</Typography.Text>
  const groups = sides(pool)
  const weights = weightsOf(craft, groups)
  const custom = !!craft.output.items?.length
  const write = (g: Side, w: number[]) => {
    const next = new Map(weights)
    g.items.forEach((d, i) => next.set(d.id, w[i] ?? 0))
    onChange(pool.map((d) => [d.id, next.get(d.id) ?? 0] as [number, number]).filter(([, x]) => x > 0))
  }
  return (
    <Space orientation="vertical" size={12}>
      <Space size={8} wrap>
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {custom ? 'Đang chọn riêng; kéo về 0% là bỏ món' : `Mặc định: chia đều ${pool.length} món cùng ô, cùng cấp`}
        </Typography.Text>
        {custom && (
          <Button size="small" icon={<UndoOutlined />} onClick={() => onChange(undefined)}>
            Về chia đều
          </Button>
        )}
      </Space>
      {groups.map((g, gi) => (
        <Space key={g.name} orientation="vertical" size={4}>
          {groups.length > 1 && <Typography.Text strong>{g.name}</Typography.Text>}
          <ShareWheel
            names={g.items.map((d) => d.name)}
            colors={g.items.map((_, i) => BAR_COLORS[i % BAR_COLORS.length])}
            weights={g.items.map((d) => weights.get(d.id) ?? 0)}
            onChange={(w) => write(g, w)}
            pins={pins}
            pinKey={`${pinKey}-${gi}`}
            label="Tỉ lệ ra"
            center={g.items.filter((d) => (weights.get(d.id) ?? 0) > 0).length}
            caption="món"
            nameWidth={150}
            sliderWidth={110}
          />
        </Space>
      ))}
    </Space>
  )
}
