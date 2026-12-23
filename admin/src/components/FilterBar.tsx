import { useEffect, useRef, useState, type ReactNode } from 'react'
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
  // Trang cha truyền hàm mới mỗi lần vẽ lại; giữ trong ref để đồng hồ chờ không bị đặt lại.
  const cb = useRef(onChange)
  cb.current = onChange
  // URL đổi từ ngoài (Xoá lọc, quay lại): chỉ ghi đè chữ đang gõ khi khác thật, để không cắt dấu cách cuối.
  useEffect(() => setText((t) => (t.trim() === (value ?? '') ? t : (value ?? ''))), [value])
  useEffect(() => {
    if (text.trim() === (value ?? '')) return
    const t = setTimeout(() => cb.current(text.trim() || undefined), 400)
    return () => clearTimeout(t)
  }, [text, value])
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

/**
 * Khoảng số "từ – tới". Chỉ đẩy lên sau khi ngừng gõ 500 ms, rời ô hay Enter (gõ "60" không gửi "6" trước);
 * nhập ngược (từ > tới) thì tự đổi chỗ.
 */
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
  const [lo, setLo] = useState(min)
  const [hi, setHi] = useState(max)
  const cb = useRef(onChange)
  cb.current = onChange
  useEffect(() => {
    setLo(min)
    setHi(max)
  }, [min, max])
  const commit = (a = lo, b = hi) => {
    if (a === min && b === max) return
    if (a != null && b != null && a > b) [a, b] = [b, a]
    cb.current(a, b)
  }
  const commitRef = useRef(commit)
  commitRef.current = commit
  useEffect(() => {
    if (lo === min && hi === max) return
    const t = setTimeout(() => commitRef.current(), 500)
    return () => clearTimeout(t)
  }, [lo, hi, min, max])
  return <RangeFields lo={lo} hi={hi} setLo={setLo} setHi={setHi} commit={() => commit()} width={width} step={step} />
}

function RangeFields({
  lo,
  hi,
  setLo,
  setHi,
  commit,
  width,
  step,
}: {
  lo?: number
  hi?: number
  setLo: (v: number | undefined) => void
  setHi: (v: number | undefined) => void
  commit: () => void
  width: number
  step?: number
}) {
  const fmt = (v?: string | number) => (v === undefined || v === '' ? '' : `${v}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.'))
  const parse = (v?: string) => (v ? Number(v.replace(/\./g, '')) : (undefined as unknown as number))
  const common = { min: 0, step, formatter: fmt, parser: parse, onBlur: commit, onPressEnter: commit, style: { width } }
  return (
    <Space.Compact>
      <InputNumber {...common} aria-label="từ" placeholder="từ" value={lo} onChange={(v) => setLo(v ?? undefined)} />
      <InputNumber {...common} aria-label="tới" placeholder="tới" value={hi} onChange={(v) => setHi(v ?? undefined)} />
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
