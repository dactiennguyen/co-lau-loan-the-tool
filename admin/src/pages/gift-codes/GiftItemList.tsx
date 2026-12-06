import { useMemo } from 'react'
import { Button, InputNumber, Select, Space, Switch, Tag, Typography } from 'antd'
import { DeleteOutlined, LockOutlined, UnlockOutlined } from '@ant-design/icons'
import { ItemSelect, useAllItems, useItemNames } from '@/components/config/ItemSelect'
import type { GiftItem } from '@/types'

/** Món khoá là `[mã, số lượng]` (như world.toml), món không khoá thêm `false`. */
export const giftItem = (id: number, qty: number, locked: boolean): GiftItem => (locked ? [id, qty] : [id, qty, false])
export const isLocked = (i: GiftItem) => i[2] !== false

/** Món quà của mã quà tặng: vật phẩm, trang bị, đá; mỗi món chọn khoá hay không khoá. */
export function GiftItemList({ value, onChange, max = 20 }: { value: GiftItem[]; onChange: (v: GiftItem[]) => void; max?: number }) {
  const names = useItemNames(value.map((v) => v[0]))
  const stones = useAllItems()
  // Đá nâng cấp, cấp thấp trước; trùng tên (bảng có hai mã cho vài cấp) thì giữ mã đầu.
  const stoneOptions = useMemo(() => {
    const seen = new Set<string>()
    return (stones.data ?? [])
      .filter((it) => it.kind === 'Đá' && it.name.includes('cấp'))
      .sort((a, b) => a.name.localeCompare(b.name, 'vi', { numeric: true }) || a.id - b.id)
      .filter((it) => !seen.has(it.name) && !!seen.add(it.name))
      .map((it) => ({ value: it.id, label: `${it.name} · #${it.id}` }))
  }, [stones.data])
  const set = (i: number, v: GiftItem) => onChange(value.map((x, j) => (j === i ? v : x)))
  const full = value.length >= max
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      {value.length === 0 && <Typography.Text type="secondary">Không có vật phẩm</Typography.Text>}
      {value.map((it, i) => {
        const [id, qty] = it
        const locked = isLocked(it)
        const kind = names.get(id)?.kind
        return (
          <Space key={i} wrap>
            <ItemSelect names={names} value={id} onChange={(v) => set(i, giftItem(v, qty, locked))} style={{ width: 300 }} />
            <InputNumber
              min={1}
              max={9999}
              value={qty}
              onChange={(v) => set(i, giftItem(id, Number(v ?? 1), locked))}
              prefix="×"
              style={{ width: 110 }}
              status={qty > 0 ? undefined : 'error'}
              aria-label="Số lượng"
            />
            <Switch
              checked={locked}
              onChange={(on) => set(i, giftItem(id, qty, on))}
              checkedChildren={<span style={{ display: 'inline-flex', gap: 4 }}><LockOutlined /> Khoá</span>}
              unCheckedChildren={<span style={{ display: 'inline-flex', gap: 4 }}><UnlockOutlined /> Không khoá</span>}
              aria-label="Món khoá"
            />
            {kind === 'Trang bị' && <Tag>trang bị +0</Tag>}
            <Button
              type="text"
              danger
              icon={<DeleteOutlined />}
              aria-label="Bỏ vật phẩm"
              onClick={() => onChange(value.filter((_, j) => j !== i))}
            />
          </Space>
        )
      })}
      <Space wrap>
        <ItemSelect
          names={names}
          value={null}
          onChange={(id) => onChange([...value, [id, 1]])}
          disabled={full}
          placeholder={full ? `Tối đa ${max} món` : '+ Thêm vật phẩm (chọn trong cả bảng)…'}
          aria-label="Thêm vật phẩm"
          style={{ width: 300 }}
        />
        <Select
          size="small"
          placeholder="Thêm đá…"
          value={null}
          disabled={full}
          loading={stones.isLoading}
          options={stoneOptions}
          onChange={(id: number) => onChange([...value, [id, 1]])}
          style={{ width: 200 }}
          aria-label="Thêm đá"
        />
      </Space>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        Món khoá không gửi thư, không rao bán ở Chợ trời được (như quà của game gốc). Món không khoá thì được.
      </Typography.Text>
    </Space>
  )
}
