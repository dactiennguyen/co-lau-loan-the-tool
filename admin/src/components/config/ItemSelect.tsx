import { useMemo, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Segmented, Select, Space, Tag, Typography, type RefSelectProps } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { MONEY_ITEMS, itemName } from '@/lib/constants'
import { fold } from '@/lib/text'
import type { ItemDef } from '@/types'

/** Tên các món theo mã (một request cho cả danh sách, cache theo tập mã). */
export function useItemNames(ids: number[]) {
  const key = useMemo(() => [...new Set(ids)].sort((a, b) => a - b), [ids])
  const q = useQuery({
    queryKey: ['admin-item-names', key.join(',')],
    queryFn: () => AdminConfigService.itemsByIds(key),
    enabled: key.length > 0,
    staleTime: 5 * 60_000,
  })
  return useMemo(() => {
    const m = new Map<number, ItemDef>()
    for (const it of q.data ?? []) m.set(it.id, { ...it, name: itemName(it.id, it.name) })
    // Tiền (40–42) không có trong bảng vật phẩm của server: tự đặt tên để khỏi hiện "Vật phẩm #41".
    for (const id of key) if (MONEY_ITEMS[id] && !m.has(id)) m.set(id, moneyDef(id))
    return m
  }, [q.data, key])
}

/** Món "tiền" giả cho `useItemNames` và ô chọn món. */
function moneyDef(id: number): ItemDef {
  return { id, name: MONEY_ITEMS[id], kind: 'Tiền', stack: 1_000_000_000, level: 0, rollable: false }
}

/** Cả bảng vật phẩm (`GET /items/all`, ≈ 740 món kể cả tiền): tải một lần, mọi ô chọn món dùng chung. */
export function useAllItems() {
  return useQuery({ queryKey: ['admin-items-all'], queryFn: AdminConfigService.allItems, staleTime: 10 * 60_000 })
}

/** Loại món như server (`view::item_kind`): lọc trong ô chọn món. */
export const ITEM_KINDS = ['Trang bị', 'Đá', 'Bùa', 'Dùng được', 'Khác', 'Tiền'] as const
const KIND_COLORS: Record<string, string> = {
  'Trang bị': 'blue',
  'Đá': 'purple',
  'Bùa': 'magenta',
  'Dùng được': 'green',
  'Tiền': 'gold',
}
const GENDER = ['nam', 'nữ']

type Option = { value: number; label: string; def?: ItemDef; search: string }

function toOption(id: number, def?: ItemDef): Option {
  const name = itemName(id, def?.name)
  return { value: id, label: `${name} · #${id}`, def, search: fold(`${name} ${id}`) }
}

/** Gõ "123" hay "#123": khớp mã bắt đầu bằng số đó; còn lại khớp mọi từ trong tên, bỏ dấu ("ao giap" ra "Áo Giáp"). */
function matches(o: Option, input: string): boolean {
  const q = fold(input)
  if (!q) return true
  const id = /^#?(\d+)$/.exec(q)?.[1]
  if (id) return String(o.value).startsWith(id) || o.search.includes(id)
  return q.split(/\s+/).every((w) => o.search.includes(w))
}

type Props = {
  names: Map<number, ItemDef>
  style?: React.CSSProperties
  status?: 'error' | 'warning'
  placeholder?: string
  /** Cho chọn cả tiền (40 Xu, 41 Xu khóa, 42 Lượng): chỉ những bảng server nhận tiền như món (đồ rơi, Mở hộp, Lật hình). */
  money?: boolean
  disabled?: boolean
  'aria-label'?: string
} & ({ mode: 'multiple'; value: number[]; onChange: (v: number[]) => void } | { mode?: undefined; value: number | null; onChange: (v: number) => void })

/**
 * Chọn món trong cả bảng vật phẩm và ba loại tiền: lọc theo loại (Trang bị, Đá, Bùa, Dùng được, Khác, Tiền), gõ tên (không
 * cần dấu) hay mã để tìm, trang bị hiện cấp và giới tính. Danh sách cuộn ảo nên mở cả bảng vẫn nhẹ.
 */
export function ItemSelect(props: Props) {
  const all = useAllItems()
  const [kind, setKind] = useState<string>('all')
  const ref = useRef<RefSelectProps>(null)
  const kinds = props.money ? ITEM_KINDS : ITEM_KINDS.filter((k) => k !== 'Tiền')
  const usable = useMemo(() => (all.data ?? []).filter((d) => props.money || d.kind !== 'Tiền'), [all.data, props.money])
  const selected = useMemo(
    () => (props.mode === 'multiple' ? props.value : props.value != null ? [props.value] : []),
    [props.mode, props.value],
  )
  const byId = useMemo(() => new Map((all.data ?? []).map((d) => [d.id, d])), [all.data])
  const options = useMemo(() => {
    const seen = new Set<number>()
    const out: Option[] = []
    // Món đang chọn luôn có (kể cả khác loại đang lọc) để ô hiện đúng tên.
    for (const id of selected) {
      if (seen.has(id)) continue
      seen.add(id)
      out.push(toOption(id, byId.get(id) ?? props.names.get(id) ?? (MONEY_ITEMS[id] ? moneyDef(id) : undefined)))
    }
    for (const d of usable) {
      if (seen.has(d.id) || (kind !== 'all' && d.kind !== kind)) continue
      seen.add(d.id)
      out.push(toOption(d.id, d))
    }
    return out
  }, [usable, byId, props.names, selected, kind])
  const count = kind === 'all' ? usable.length : usable.filter((d) => d.kind === kind).length

  return (
    <Select<number | number[], Option>
      ref={ref}
      showSearch={{
        filterOption: (input, o) => (o ? matches(o, input) : false),
        // Gõ đúng mã thì món đó lên đầu.
        filterSort: (a, b, { searchValue }) => {
          const id = Number(/^#?(\d+)$/.exec(searchValue.trim())?.[1] ?? NaN)
          return Number(b.value === id) - Number(a.value === id)
        },
      }}
      mode={props.mode}
      value={props.value as never}
      onChange={props.onChange as never}
      options={options}
      loading={all.isLoading}
      placeholder={props.placeholder ?? 'Chọn hay gõ tên, mã món'}
      style={{ minWidth: 220, ...props.style }}
      status={props.status}
      aria-label={props['aria-label']}
      disabled={props.disabled}
      maxTagCount="responsive"
      popupMatchSelectWidth={false}
      listHeight={320}
      notFoundContent={all.isError ? 'Không tải được bảng vật phẩm' : 'Không có món nào khớp'}
      optionRender={(o) => {
        const d = o.data.def
        return (
          <Space size={6} style={{ width: '100%', minWidth: 0 }}>
            <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{itemName(o.data.value, d?.name)}</span>
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
              #{o.data.value}
            </Typography.Text>
            {d?.kind && (
              <Tag color={KIND_COLORS[d.kind]} style={{ marginInlineEnd: 0, fontSize: 11, lineHeight: '16px' }}>
                {d.kind}
              </Tag>
            )}
            {d?.kind === 'Trang bị' && d.level > 0 && (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                cấp {d.level}
              </Typography.Text>
            )}
            {d?.gender != null && (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                {GENDER[d.gender] ?? ''}
              </Typography.Text>
            )}
          </Space>
        )
      }}
      popupRender={(menu) => (
        <div style={{ minWidth: 400 }}>
          <div style={{ padding: '4px 8px 8px' }} onMouseDown={(e) => e.preventDefault()}>
            <Segmented
              size="small"
              value={kind}
              onChange={(v) => {
                setKind(String(v))
                // Bấm loại xong vẫn gõ tìm được ngay.
                ref.current?.focus()
              }}
              options={[{ value: 'all', label: 'Tất cả' }, ...kinds.map((k) => ({ value: k, label: k }))]}
            />
            <Typography.Text type="secondary" style={{ fontSize: 12, marginLeft: 8 }}>
              {count} món
            </Typography.Text>
          </div>
          {menu}
        </div>
      )}
    />
  )
}
