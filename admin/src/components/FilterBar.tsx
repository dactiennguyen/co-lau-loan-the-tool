import { useEffect, useState, type ReactNode } from 'react'
import { Badge, Button, Input, InputNumber, Segmented, Space } from 'antd'
import { ClearOutlined, SearchOutlined } from '@ant-design/icons'
import { BRAND } from '@/theme'

/** Thanh lọc của màn danh sách: các ô có nhãn nhìn thấy được, nút Xoá lọc kèm số bộ lọc đang đặt. */
export function FilterBar({ children, active, onReset, extra }: { children: ReactNode; active: number; onReset: () => void; extra?: ReactNode }) {
  return (
    <div
      role="search"
      style={{
        display: 'flex',
        flexWrap: 'wrap',
        alignItems: 'flex-end',
        gap: 12,
        padding: 12,
        background: BRAND.surfaceAlt,
        border: `1px solid ${BRAND.border}`,
        borderRadius: 8,
      }}
    >
      {children}
      <Space style={{ marginLeft: 'auto' }}>
        {extra}
        <Badge count={active} size="small" offset={[-4, 4]}>
          <Button icon={<ClearOutlined />} disabled={!active} onClick={onReset}>
            Xoá lọc
          </Button>
        </Badge>
      </Space>
    </div>
  )
}

/** Một ô lọc: nhãn nhỏ phía trên. */
export function FilterField({ label, children, width }: { label: string; children: ReactNode; width?: number }) {
  return (
    <label style={{ display: 'flex', flexDirection: 'column', gap: 4, minWidth: 0, width }}>
      <span style={{ fontSize: 12, color: BRAND.textMuted }}>{label}</span>
      {children}
    </label>
  )
}

/** Ô chữ chỉ đẩy giá trị lên sau khi ngừng gõ 400 ms (hay Enter), để không gọi API mỗi phím. */
export function DebouncedInput({
  value,
  onChange,
  placeholder,
  width = 220,
  search,
}: {
  value?: string
  onChange: (v: string | undefined) => void
  placeholder?: string
  width?: number
  search?: boolean
}) {
  const [text, setText] = useState(value ?? '')
  useEffect(() => setText(value ?? ''), [value])
  useEffect(() => {
    if (text.trim() === (value ?? '')) return
    const t = setTimeout(() => onChange(text.trim() || undefined), 400)
    return () => clearTimeout(t)
  }, [text, value, onChange])
  return (
    <Input
      allowClear
      prefix={search ? <SearchOutlined aria-hidden /> : undefined}
      placeholder={placeholder}
      value={text}
      onChange={(e) => setText(e.target.value)}
      onPressEnter={() => onChange(text.trim() || undefined)}
      style={{ width }}
    />
  )
}

/** Khoảng số "từ – tới". */
export function RangeInput({
  min,
  max,
  onChange,
  width = 110,
  step,
}: {
  min?: number
  max?: number
  onChange: (min: number | undefined, max: number | undefined) => void
  width?: number
  step?: number
}) {
  const fmt = (v?: string | number) => (v === undefined || v === '' ? '' : `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.'))
  const parse = (v?: string) => (v ? Number(v.replace(/\./g, '')) : (undefined as unknown as number))
  return (
    <Space.Compact>
      <InputNumber
        aria-label="từ"
        placeholder="từ"
        min={0}
        step={step}
        value={min}
        formatter={fmt}
        parser={parse}
        onChange={(v) => onChange(v ?? undefined, max)}
        style={{ width }}
      />
      <InputNumber
        aria-label="tới"
        placeholder="tới"
        min={0}
        step={step}
        value={max}
        formatter={fmt}
        parser={parse}
        onChange={(v) => onChange(min, v ?? undefined)}
        style={{ width }}
      />
    </Space.Compact>
  )
}

/** Có / không / tất cả. */
export function TriState({
  value,
  onChange,
  yes,
  no,
}: {
  value?: boolean
  onChange: (v: boolean | undefined) => void
  yes: string
  no: string
}) {
  return (
    <Segmented
      value={value === undefined ? 'all' : value ? 'yes' : 'no'}
      onChange={(v) => onChange(v === 'all' ? undefined : v === 'yes')}
      options={[
        { value: 'all', label: 'Tất cả' },
        { value: 'yes', label: yes },
        { value: 'no', label: no },
      ]}
    />
  )
}
