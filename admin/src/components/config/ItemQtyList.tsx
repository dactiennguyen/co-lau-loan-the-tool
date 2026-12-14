import { Button, InputNumber, Select, Space, Typography, theme } from 'antd'
import { DeleteOutlined, LockOutlined, PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import { ItemSelect, useItemNames } from './ItemSelect'
import { LockMark } from './LockMark'
import { rewardLocked, withLock } from '@/lib/lock'
import type { RewardItem } from '@/types'

/** Ô chọn Khóa / Không khóa của một món quà (ổ khoá vàng / ổ mở xanh như `LockMark`). */
export function LockSelect({ locked, onChange }: { locked: boolean; onChange: (locked: boolean) => void }) {
  const { token } = theme.useToken()
  return (
    <Select<'locked' | 'free'>
      value={locked ? 'locked' : 'free'}
      onChange={(v) => onChange(v === 'locked')}
      style={{ width: 136 }}
      aria-label="Khóa giao dịch"
      options={[
        {
          value: 'locked',
          label: (
            <span title="Khoá giao dịch: không bán ở Chợ trời, không gửi thư">
              <LockOutlined style={{ color: token.colorWarning }} /> Khóa
            </span>
          ),
        },
        {
          value: 'free',
          label: (
            <span title="Không khoá: bán được ở Chợ trời, gửi thư được">
              <UnlockOutlined style={{ color: token.colorSuccess }} /> Không khóa
            </span>
          ),
        },
      ]}
    />
  )
}

/**
 * Danh sách `[mã vật phẩm, số lượng]` sửa được (quà Phúc lợi, phần thưởng nhiệm vụ…).
 * - `lockable`: mỗi món có ô Khóa / Không khóa, ghi vào phần tử thứ ba (`RewardItem`): quà cấu hình của server.
 * - `locked`: món vào túi khoá hay không do server quyết (không sửa ở đây), chỉ hiện ổ khoá cạnh mỗi món.
 * Không đưa cả hai thì không hiện khoá.
 */
export function ItemQtyList<T extends RewardItem>({
  value,
  onChange,
  max = 20,
  qtyMax = 9999,
  selectWidth = 300,
  locked,
  lockable,
}: {
  value: T[]
  onChange: (v: T[]) => void
  max?: number
  qtyMax?: number
  selectWidth?: number
  locked?: boolean
  lockable?: boolean
}) {
  const names = useItemNames(value.map((v) => v[0]))
  const set = (i: number, v: T) => onChange(value.map((x, j) => (j === i ? v : x)))
  // Đổi mã hay số lượng giữ cờ khoá của dòng.
  const edit = (row: T, item: number, qty: number) => withLock(row, rewardLocked(row), item, qty)
  return (
    <Space orientation="vertical" size={6} style={{ width: '100%' }}>
      {value.length === 0 && <Typography.Text type="secondary">Không có vật phẩm</Typography.Text>}
      {value.map((row, i) => {
        const [item, qty] = row
        return (
          <Space key={i} wrap>
            <ItemSelect names={names} value={item} onChange={(v) => set(i, edit(row, v, qty))} style={{ width: selectWidth }} />
            <InputNumber
              min={1}
              max={qtyMax}
              value={qty}
              onChange={(v) => set(i, edit(row, item, Number(v ?? 1)))}
              prefix="×"
              style={{ width: 110 }}
              status={qty > 0 ? undefined : 'error'}
            />
            {lockable ? (
              <LockSelect locked={rewardLocked(row)} onChange={(l) => set(i, withLock(row, l))} />
            ) : (
              locked != null && <LockMark locked={locked} />
            )}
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
      <Button size="small" icon={<PlusOutlined />} disabled={value.length >= max} onClick={() => onChange([...value, [1, 1] as RewardItem as T])}>
        Thêm vật phẩm
      </Button>
    </Space>
  )
}
