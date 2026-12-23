import { Button, Card, Select, Space, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ItemSelect } from '@/components/config/ItemSelect'
import { PercentSlider } from '@/components/config/PercentSlider'
import { Hint, IntInput } from '@/components/config/fields'
import { itemName } from '@/lib/constants'
import { formatCount } from '@/lib/format'
import { SNOW_LIMITS, materialError, unreachableMilestone } from '@/lib/snowEvent'
import { CURRENCIES } from '@/pages/open/openMath'
import type { ItemDef, SnowRecipe, SnowRules } from '@/types'

export const CURRENCY_OPTIONS = CURRENCIES.map((label, value) => ({ value, label }))

/** Các loại hộp chế ở NPC: nguyên liệu, phí, số chế tối đa mỗi người, % ra thêm Khối Tuyết lúc mở. Quà trong hộp ở `SnowBoxes`. */
export function SnowRecipes({
  list,
  milestones,
  names,
  set,
}: {
  list: SnowRecipe[]
  milestones: SnowRules['box_milestones']
  names: Map<number, ItemDef>
  set: (fn: (d: SnowRecipe[]) => void) => void
}) {
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <div style={{ display: 'grid', gap: 12, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 430px), 1fr))' }}>
        {list.map((r, i) => (
          <Card
            key={i}
            size="small"
            title={itemName(r.item, names.get(r.item)?.name)}
            extra={<Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ loại hộp" onClick={() => set((d) => void d.splice(i, 1))} />}
          >
            <Space orientation="vertical" size={10} style={{ width: '100%' }}>
              <Space size={8} wrap>
                <span>Hộp</span>
                <ItemSelect
                  names={names}
                  value={r.item}
                  status={list.some((x, j) => j !== i && x.item === r.item) ? 'error' : undefined}
                  onChange={(v) => set((d) => void (d[i].item = v))}
                  style={{ width: 250 }}
                />
              </Space>
              <Typography.Text strong>Nguyên liệu cho một hộp</Typography.Text>
              {r.materials.map((m, k) => {
                const err = materialError(r, k)
                return (
                  <Space key={k} size={6}>
                    <ItemSelect names={names} value={m.item} onChange={(v) => set((d) => void (d[i].materials[k].item = v))} style={{ width: 230 }} />
                    <IntInput size="small" aria-label="Số lượng" min={1} max={SNOW_LIMITS.qtyMax} width={90} value={m.qty} status={err ? 'error' : undefined} onChange={(v) => set((d) => void (d[i].materials[k].qty = v))} />
                    <Button type="text" danger size="small" icon={<DeleteOutlined />} aria-label="Bỏ nguyên liệu" onClick={() => set((d) => void d[i].materials.splice(k, 1))} />
                    {err && <Hint danger>{err}</Hint>}
                  </Space>
                )
              })}
              {r.materials.length === 0 && <Hint danger>cần ít nhất một nguyên liệu</Hint>}
              <Button size="small" icon={<PlusOutlined />} disabled={r.materials.length >= SNOW_LIMITS.materialsMax} onClick={() => set((d) => void d[i].materials.push({ item: 819, qty: 1 }))}>
                Thêm nguyên liệu
              </Button>
              <Space size={8} wrap>
                <span>Phí chế</span>
                <IntInput value={r.fee} max={SNOW_LIMITS.moneyMax} width={140} onChange={(v) => set((d) => void (d[i].fee = v))} />
                <Select value={r.currency} options={CURRENCY_OPTIONS} onChange={(v) => set((d) => void (d[i].currency = v))} style={{ width: 110 }} aria-label="Loại tiền" />
              </Space>
              <Space size={8} wrap>
                <span>Mỗi người chế tối đa</span>
                <IntInput aria-label="Số hộp mỗi người chế tối đa" value={r.limit} max={SNOW_LIMITS.craftLimitMax} width={110} onChange={(v) => set((d) => void (d[i].limit = v))} />
                {unreachableMilestone(r, milestones) ? (
                  <Typography.Text type="warning" style={{ fontSize: 12 }}>
                    Ít hơn mốc {formatCount(unreachableMilestone(r, milestones) ?? 0)} hộp: không ai nhận được mốc đó
                  </Typography.Text>
                ) : (
                  <Hint>{r.limit > 0 ? 'hộp trong cả sự kiện' : '0: không giới hạn'}</Hint>
                )}
              </Space>
              <Space size={8} wrap>
                <span>Mở ra thêm Khối Tuyết</span>
                <PercentSlider label="% ra Khối Tuyết" value={r.snow_percent / 100} width={110} onChange={(v) => set((d) => void (d[i].snow_percent = Math.round(v * 10_000) / 100))} />
              </Space>
            </Space>
          </Card>
        ))}
      </div>
      <Button
        icon={<PlusOutlined />}
        disabled={list.length >= SNOW_LIMITS.recipesMax}
        onClick={() => set((d) => void d.push({ item: 823, fee: 0, currency: 1, snow_percent: 5, limit: 1000, materials: [{ item: 819, qty: 1 }], gifts: [{ weight: 1, item: 41, min: 100, max: 100 }] }))}
      >
        Thêm loại hộp
      </Button>
    </Space>
  )
}
