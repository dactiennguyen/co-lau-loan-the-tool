import { useState } from 'react'
import { Select, Spin } from 'antd'
import { useDebounce } from '@/hooks/useDebounce'
import { usePlayers } from '@/hooks/usePlayerQueries'

/** Chọn nhiều nhân vật bằng ô tìm (tên nhân vật hay tài khoản, tiền tố). Giá trị là mã nhân vật. */
export function PlayerSelect({
  value,
  onChange,
  disabled,
}: {
  value?: number[]
  onChange?: (v: number[]) => void
  disabled?: boolean
}) {
  const [search, setSearch] = useState('')
  const q = useDebounce(search.trim(), 250)
  const { data, isFetching } = usePlayers({ q, page: 1 })
  const [known, setKnown] = useState<Record<number, string>>({})
  // Danh sách mặc định chỉ có người đã tạo nhân vật; bỏ dòng không mã cho chắc.
  const options = (data?.items ?? []).flatMap((p) =>
    p.id == null ? [] : [{ value: p.id, label: `${p.name} · #${p.id} · ${p.username} · cấp ${p.level}` }],
  )
  return (
    <Select
      mode="multiple"
      showSearch={{ filterOption: false, onSearch: setSearch }}
      placeholder="Tìm tên nhân vật hay tài khoản…"
      value={value}
      disabled={disabled}
      onChange={(v, opts) => {
        const add = Object.fromEntries((Array.isArray(opts) ? opts : []).map((o) => [o.value, String(o.label)]))
        setKnown((k) => ({ ...k, ...add }))
        onChange?.(v)
      }}
      notFoundContent={isFetching ? <Spin size="small" /> : 'Không thấy ai'}
      options={[
        ...options,
        ...(value ?? []).filter((id) => !options.some((o) => o.value === id)).map((id) => ({ value: id, label: known[id] ?? `#${id}` })),
      ]}
      style={{ width: '100%' }}
    />
  )
}
