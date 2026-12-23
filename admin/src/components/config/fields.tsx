import { useState, type ReactNode } from 'react'
import { InputNumber, Space, Typography, type InputNumberProps } from 'antd'
import { ItemQtyList } from './ItemQtyList'
import type { RewardItem } from '@/types'

/** Tiền, phí trên 1 tỉ của server (`XU_MAX`). */
export const XU_MAX = 1_000_000_000_000

/** Số lớn có dấu chấm ngăn hàng nghìn (1.000.000) như các trang cấu hình khác. */
export const groupDigits: Pick<InputNumberProps<number>, 'formatter' | 'parser'> = {
  formatter: (v) => `${v ?? ''}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.'),
  // Ô trống trả nguyên chuỗi trống (thành null), không phải 0.
  parser: (v) => {
    const t = (v ?? '').replace(/\./g, '')
    return t.trim() === '' ? ('' as unknown as number) : Number(t)
  },
}

export const fmt = (v: number) => v.toLocaleString('vi-VN')

/**
 * Bề rộng nhỏ nhất để ô số còn đọc được khi bấm vào: lề hai bên, nút tăng giảm (hiện khi rê chuột, đè lên chữ), chữ số
 * và chữ kèm trước/sau ("%", "/999", "phần", "lương"). Chữ số: `max` tính tới 9.999 (trần lớn hơn thì người gọi tự cho rộng), hay giá trị
 * đang có thêm một chữ số, lấy cái dài hơn. 12/12: ô Số lượng "/999" trong Gửi thư và ô "phần" của Nhóm đồ chỉ còn chỗ
 * cho một chữ số.
 */
export function numberFieldWidth(max: number | undefined, value?: number | null, suffix?: ReactNode, controls = true, prefix?: ReactNode): number {
  const cap = Math.max(Math.min(max ?? 9999, 9999), 0)
  const digits = Math.max(fmt(cap).length, value == null ? 0 : fmt(Math.abs(Math.trunc(value))).length + 1)
  const affix = (a: ReactNode) => (typeof a === 'string' ? a.length * 8 + 6 : a ? 20 : 0)
  return 24 + (controls ? 28 : 0) + digits * 9 + affix(suffix) + affix(prefix)
}

/**
 * Ô số nguyên: để trống tính là `min`, nhưng ô vẫn trống tới khi rời ô, để xoá hết rồi gõ 35 không thành 350. Tự rộng ra
 * theo `numberFieldWidth` nếu `width` hẹp quá.
 */
export function IntInput({
  value,
  onChange,
  min = 0,
  max,
  width = 110,
  status,
  ...rest
}: {
  value: number
  onChange: (v: number) => void
  min?: number
  max?: number
  width?: number
  status?: 'error' | 'warning'
} & Omit<InputNumberProps<number>, 'value' | 'onChange' | 'min' | 'max' | 'status'>) {
  const [empty, setEmpty] = useState(false)
  return (
    <InputNumber<number>
      {...groupDigits}
      {...rest}
      min={min}
      max={max}
      precision={0}
      value={empty ? null : value}
      status={status}
      onChange={(v) => {
        setEmpty(v == null)
        onChange(Math.round(Number(v ?? min)))
      }}
      onBlur={(e) => {
        setEmpty(false)
        rest.onBlur?.(e)
      }}
      style={{ width, minWidth: numberFieldWidth(max, value, rest.suffix, rest.controls !== false, rest.prefix), ...rest.style }}
    />
  )
}

/** Quà gồm Xu (tuỳ chọn), Xu khóa và danh sách vật phẩm: quà Phúc lợi, Boss thế giới, thư thăng cấp, Đấu Trường; mỗi món chọn Khóa / Không khóa. */
export function PrizeFields<T extends { xu_khoa: number; items: RewardItem[]; xu?: number }>({
  value,
  onChange,
  withXu,
  itemsMax = 20,
}: {
  value: T
  onChange: (v: T) => void
  withXu?: boolean
  itemsMax?: number
}) {
  return (
    <Space wrap align="start" size={[16, 6]}>
      <Space orientation="vertical" size={6}>
        {withXu && (
          <IntInput value={value.xu ?? 0} max={XU_MAX} prefix="Xu" width={140} onChange={(v) => onChange({ ...value, xu: v })} />
        )}
        <IntInput
          value={value.xu_khoa}
          max={XU_MAX}
          prefix="Xu khóa"
          width={150}
          onChange={(v) => onChange({ ...value, xu_khoa: v })}
        />
      </Space>
      <ItemQtyList value={value.items} max={itemsMax} qtyMax={65535} selectWidth={240} lockable onChange={(items) => onChange({ ...value, items })} />
    </Space>
  )
}

/** Dòng chú thích nhỏ dưới ô. */
export function Hint({ children, danger }: { children: React.ReactNode; danger?: boolean }) {
  return (
    <Typography.Text type={danger ? 'danger' : 'secondary'} style={{ fontSize: 12 }}>
      {children}
    </Typography.Text>
  )
}
