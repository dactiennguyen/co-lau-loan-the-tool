import { useMemo, useRef, useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Button, Divider, Segmented, Select, Space, Tag, Typography, type RefSelectProps } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { ItemIcon } from '@/components/ItemIcon'
import { MONEY_ITEMS, itemName } from '@/lib/constants'
import {
  addedIds,
  DEFAULT_FILTERS,
  GENDER_FILTERS,
  genderMatches,
  inBand,
  isSampleItem,
  levelBands,
  parseFilters,
  parseRecent,
  pushRecent,
  SLOTS,
  type PickerFilters,
} from '@/lib/itemPicker'
import { fold } from '@/lib/text'
import { BRAND } from '@/theme'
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
const GEAR = 'Trang bị'
const KIND_COLORS: Record<string, string> = {
  'Trang bị': 'blue',
  'Đá': 'purple',
  'Bùa': 'magenta',
  'Dùng được': 'green',
  'Tiền': 'gold',
}
const GENDER = ['nam', 'nữ']
const SLOT_LABEL: Record<string, string> = Object.fromEntries(SLOTS.map((s) => [s.id, s.label]))

/** Bộ lọc và hàng "Vừa dùng" nhớ theo trình duyệt (mọi ô chọn món dùng chung). */
const FILTERS_KEY = 'cllt.admin.itemPicker.filters'
const RECENT_KEY = 'cllt.admin.itemPicker.recent'

function load(key: string): string | null {
  try {
    return localStorage.getItem(key)
  } catch {
    return null
  }
}

function save(key: string, value: unknown) {
  try {
    localStorage.setItem(key, JSON.stringify(value))
  } catch {
    /* trình duyệt chặn localStorage: chỉ không nhớ */
  }
}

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

/** Một chip lọc có số món (`Tag.CheckableTag`, xuống dòng được khi hẹp). */
function Chip({ on, label, count, onClick }: { on: boolean; label: ReactNode; count?: number; onClick: () => void }) {
  return (
    <Tag.CheckableTag
      checked={on}
      onChange={onClick}
      style={{ marginInlineEnd: 0, border: `1px solid ${on ? BRAND.primary : BRAND.border}`, opacity: count === 0 && !on ? 0.5 : 1 }}
    >
      {label}
      {count != null && (
        <span className="num" style={{ marginLeft: 4, fontSize: 11, opacity: 0.75 }}>
          {count}
        </span>
      )}
    </Tag.CheckableTag>
  )
}

type Props = {
  names: Map<number, ItemDef>
  style?: React.CSSProperties
  status?: 'error' | 'warning'
  placeholder?: string
  /** Cho chọn cả tiền (40 Xu, 41 Xu khóa, 42 Kim): chỉ những bảng server nhận tiền như món (đồ rơi, Mở hộp, Lật hình). */
  money?: boolean
  /** Mã không cho chọn (ví dụ Kim ở quà Boss thế giới). Truyền mảng cố định, không tạo mới mỗi lần vẽ. */
  exclude?: readonly number[]
  disabled?: boolean
  'aria-label'?: string
} & ({ mode: 'multiple'; value: number[]; onChange: (v: number[]) => void } | { mode?: undefined; value: number | null; onChange: (v: number) => void })

/**
 * Chọn món trong cả bảng vật phẩm và ba loại tiền: lọc theo loại (Trang bị, Đá, Bùa, Dùng được, Khác, Tiền), trang bị lọc
 * thêm theo ô mặc, khoảng cấp, giới tính; gõ tên (không cần dấu) hay mã để tìm. Mỗi dòng có icon của món. Bộ lọc và tối đa 8
 * món vừa chọn (hàng "Vừa dùng") nhớ theo trình duyệt. Danh sách cuộn ảo nên mở cả bảng vẫn nhẹ.
 */
export function ItemSelect(props: Props) {
  const all = useAllItems()
  const [filters, setFiltersState] = useState<PickerFilters>(() => parseFilters(load(FILTERS_KEY)))
  const [recent, setRecent] = useState<number[]>(() => parseRecent(load(RECENT_KEY)))
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const ref = useRef<RefSelectProps>(null)
  const multiple = props.mode === 'multiple'

  const setFilters = (patch: Partial<PickerFilters>) => {
    const next = { ...filters, ...patch }
    setFiltersState(next)
    save(FILTERS_KEY, next)
    // Bấm lọc xong vẫn gõ tìm được ngay.
    ref.current?.focus()
  }

  const kinds: readonly string[] = props.money ? ITEM_KINDS : ITEM_KINDS.filter((k) => k !== 'Tiền')
  const usable = useMemo(
    () => (all.data ?? []).filter((d) => !isSampleItem(d.id) && (props.money || d.kind !== 'Tiền') && !props.exclude?.includes(d.id)),
    [all.data, props.money, props.exclude],
  )
  const byId = useMemo(() => new Map((all.data ?? []).map((d) => [d.id, d])), [all.data])
  const gear = useMemo(() => usable.filter((d) => d.kind === GEAR), [usable])
  const bands = useMemo(() => levelBands(gear.map((d) => d.level)), [gear])
  // Bộ lọc đã nhớ mà bảng không còn (Tiền ở ô không nhận tiền, khoảng cấp không còn món) thì như "Tất cả".
  const kind = kinds.includes(filters.kind) ? filters.kind : 'all'
  const band = bands.find((b) => b.key === filters.band)
  const slot = SLOTS.some((s) => s.id === filters.slot) ? filters.slot : 'all'
  const gender = filters.gender
  const slotOk = (d: ItemDef, s = slot) => s === 'all' || d.slot === s
  const bandOk = (d: ItemDef, b = band) => !b || inBand(d.level, b)
  const genderOk = (d: ItemDef, g = gender) => genderMatches(d.gender, g)

  const shown = useMemo(() => {
    if (kind === 'all') return usable
    const k = usable.filter((d) => d.kind === kind)
    return kind === GEAR ? k.filter((d) => (slot === 'all' || d.slot === slot) && (!band || inBand(d.level, band)) && genderMatches(d.gender, gender)) : k
  }, [usable, kind, slot, band, gender])

  const selected = useMemo(
    () => (props.mode === 'multiple' ? props.value : props.value != null ? [props.value] : []),
    [props.mode, props.value],
  )
  const options = useMemo(() => {
    const seen = new Set<number>()
    const out: Option[] = []
    // Món đang chọn luôn có (kể cả khác loại đang lọc) để ô hiện đúng tên.
    for (const id of selected) {
      if (seen.has(id)) continue
      seen.add(id)
      out.push(toOption(id, byId.get(id) ?? props.names.get(id) ?? (MONEY_ITEMS[id] ? moneyDef(id) : undefined)))
    }
    for (const d of shown) {
      if (seen.has(d.id)) continue
      seen.add(d.id)
      out.push(toOption(d.id, d))
    }
    return out
  }, [shown, byId, props.names, selected])

  // Hàng "Vừa dùng": món còn trong bảng và được chọn ở ô này (ô không nhận tiền thì bỏ tiền).
  const recentDefs = recent.map((id) => usable.find((d) => d.id === id)).filter((d): d is ItemDef => !!d)

  function remember(ids: number[]) {
    if (!ids.length) return
    const next = pushRecent(parseRecent(load(RECENT_KEY)), ids)
    setRecent(next)
    save(RECENT_KEY, next)
  }

  function change(v: number | number[]) {
    if (props.mode === 'multiple') {
      const next = v as number[]
      remember(addedIds(props.value, next))
      props.onChange(next)
    } else {
      remember([v as number])
      props.onChange(v as number)
    }
  }

  function pickRecent(id: number) {
    if (props.mode === 'multiple') {
      if (!props.value.includes(id)) change([...props.value, id])
      ref.current?.focus()
    } else {
      change(id)
      setOpen(false)
    }
  }

  const filtering = kind !== 'all'
  const iconSize = multiple ? 16 : 18

  return (
    <Select<number | number[], Option>
      ref={ref}
      open={open}
      onOpenChange={(o) => {
        setOpen(o)
        // Ô khác vừa thêm món vào "Vừa dùng": đọc lại khi mở.
        if (o) setRecent(parseRecent(load(RECENT_KEY)))
      }}
      showSearch={{
        filterOption: (input, o) => (o ? matches(o, input) : false),
        // Gõ đúng mã thì món đó lên đầu.
        filterSort: (a, b, { searchValue }) => {
          const id = Number(/^#?(\d+)$/.exec(searchValue.trim())?.[1] ?? NaN)
          return Number(b.value === id) - Number(a.value === id)
        },
        onSearch: setSearch,
      }}
      mode={props.mode}
      value={props.value as never}
      onChange={change as never}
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
      notFoundContent={
        all.isError ? (
          'Không tải được bảng vật phẩm'
        ) : filtering && search ? (
          <span>
            Không có món nào khớp trong bộ lọc đang chọn.{' '}
            <Button type="link" size="small" style={{ padding: 0 }} onMouseDown={(e) => e.preventDefault()} onClick={() => setFilters(DEFAULT_FILTERS)}>
              Bỏ lọc
            </Button>
          </span>
        ) : (
          'Không có món nào khớp'
        )
      }
      labelRender={(p) => {
        const id = Number(p.value)
        const name = itemName(id, byId.get(id)?.name ?? props.names.get(id)?.name)
        return (
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, maxWidth: '100%', verticalAlign: 'top' }}>
            <ItemIcon id={id} name={name} size={iconSize} />
            <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{p.label ?? name}</span>
          </span>
        )
      }}
      optionRender={(o) => {
        const d = o.data.def
        const name = itemName(o.data.value, d?.name)
        return (
          <Space size={6} style={{ width: '100%', minWidth: 0 }}>
            <ItemIcon id={o.data.value} name={name} />
            <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{name}</span>
            <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
              #{o.data.value}
            </Typography.Text>
            {d?.kind && (
              <Tag color={KIND_COLORS[d.kind]} style={{ marginInlineEnd: 0, fontSize: 11, lineHeight: '16px' }}>
                {d.kind === GEAR && d.slot ? SLOT_LABEL[d.slot] ?? d.kind : d.kind}
              </Tag>
            )}
            {d?.kind === GEAR && d.level > 0 && (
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
        <div style={{ minWidth: 460, maxWidth: 800 }}>
          <div style={{ padding: '4px 8px 6px', display: 'flex', flexDirection: 'column', gap: 6 }} onMouseDown={(e) => e.preventDefault()}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
              <Segmented
                size="small"
                value={kind}
                onChange={(v) => setFilters({ kind: String(v) })}
                options={[{ value: 'all', label: 'Tất cả' }, ...kinds.map((k) => ({ value: k, label: k }))]}
              />
              <Typography.Text type="secondary" className="num" style={{ fontSize: 12 }}>
                {shown.length} món
              </Typography.Text>
            </div>
            {kind === GEAR && (
              <>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }} aria-label="Lọc theo ô mặc">
                  <Chip on={slot === 'all'} label="Mọi ô" count={gear.filter((d) => bandOk(d) && genderOk(d)).length} onClick={() => setFilters({ slot: 'all' })} />
                  {SLOTS.map((s) => (
                    <Chip
                      key={s.id}
                      on={slot === s.id}
                      label={s.label}
                      count={gear.filter((d) => slotOk(d, s.id) && bandOk(d) && genderOk(d)).length}
                      onClick={() => setFilters({ slot: s.id })}
                    />
                  ))}
                </div>
                <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', columnGap: 12, rowGap: 4 }}>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }} aria-label="Lọc theo cấp">
                    <Chip on={!band} label="Mọi cấp" count={gear.filter((d) => slotOk(d) && genderOk(d)).length} onClick={() => setFilters({ band: 'all' })} />
                    {bands.map((b) => (
                      <Chip
                        key={b.key}
                        on={band?.key === b.key}
                        label={`Cấp ${b.label}`}
                        count={gear.filter((d) => slotOk(d) && bandOk(d, b) && genderOk(d)).length}
                        onClick={() => setFilters({ band: b.key })}
                      />
                    ))}
                  </div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, paddingLeft: 12, borderLeft: `1px solid ${BRAND.border}` }} aria-label="Lọc theo giới tính">
                    {GENDER_FILTERS.map((g) => (
                      <Chip
                        key={g.id}
                        on={gender === g.id}
                        label={g.label}
                        count={gear.filter((d) => slotOk(d) && bandOk(d) && genderOk(d, g.id)).length}
                        onClick={() => setFilters({ gender: g.id })}
                      />
                    ))}
                  </div>
                </div>
              </>
            )}
            {recentDefs.length > 0 && (
              <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 4, paddingTop: 2 }}>
                <Typography.Text type="secondary" style={{ fontSize: 12, marginRight: 2 }}>
                  Vừa dùng
                </Typography.Text>
                {recentDefs.map((d) => {
                  const on = selected.includes(d.id)
                  return (
                    <Button
                      key={d.id}
                      size="small"
                      type={on ? 'primary' : 'default'}
                      ghost={on}
                      title={`${d.name} · #${d.id}`}
                      icon={<ItemIcon id={d.id} name={d.name} size={16} />}
                      onClick={() => pickRecent(d.id)}
                      style={{ maxWidth: 170, paddingInline: 6 }}
                    >
                      <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>{d.name}</span>
                    </Button>
                  )
                })}
              </div>
            )}
          </div>
          <Divider style={{ margin: '0 0 4px' }} />
          {menu}
        </div>
      )}
    />
  )
}
