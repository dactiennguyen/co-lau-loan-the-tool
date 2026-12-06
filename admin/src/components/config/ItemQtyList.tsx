import { Button, InputNumber, Space, Typography } from 'antd'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { ItemSelect, useItemNames } from './ItemSelect'
import { LockMark } from './LockMark'
import type { ItemQty } from '@/types'

/**
 * Danh sách `[mã vật phẩm, số lượng]` sửa được (quà Phúc lợi, phần thưởng nhiệm vụ…). `locked`: món vào túi khoá giao
 * dịch hay không (server quyết, không sửa ở đây), hiện ổ khoá cạnh mỗi món; không đưa thì không hiện.
 */
export function ItemQtyList({
  value,
  onChange,
  max = 20,
  qtyMax = 9999,
  selectWidth = 300,
  locked,
}: {
  value: ItemQty[]
  onChange: (v: ItemQty[]) => void
  max?: number
  qtyMax?: number
  selectWidth?: number
  locked?: boolean
}) {
  const names = useItemNames(value.map((v) => v[0]))
  const set = (i: number, v: ItemQty) => onChange(value.map((x, j) => (j === i ? v : x)))
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      {value.length === 0 && <Typography.Text type="secondary">Không có vật phẩm</Typography.Text>}
      {value.map(([item, qty], i) => (
        <Space key={i} wrap>
          <ItemSelect names={names} value={item} onChange={(v) => set(i, [v, qty])} style={{ width: selectWidth }} />
          <InputNumber
            min={1}
            max={qtyMax}
            value={qty}
            onChange={(v) => set(i, [item, Number(v ?? 1)])}
            prefix="×"
            style={{ width: 110 }}
            status={qty > 0 ? undefined : 'error'}
          />
          {locked != null && <LockMark locked={locked} />}
          <Button
            type="text"
            danger
            icon={<DeleteOutlined />}
            aria-label="Bỏ vật phẩm"
            onClick={() => onChange(value.filter((_, j) => j !== i))}
          />
        </Space>
      ))}
      <Button size="small" icon={<PlusOutlined />} disabled={value.length >= max} onClick={() => onChange([...value, [1, 1]])}>
        Thêm vật phẩm
      </Button>
    </Space>
  )
}
