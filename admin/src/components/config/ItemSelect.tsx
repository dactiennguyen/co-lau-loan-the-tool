import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Select } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { AdminMailService } from '@/services/adminMail.service'
import { useDebounce } from '@/hooks/useDebounce'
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
    for (const it of q.data ?? []) m.set(it.id, it)
    return m
  }, [q.data])
}

type Props = {
  names: Map<number, ItemDef>
  style?: React.CSSProperties
  status?: 'error' | 'warning'
  placeholder?: string
} & ({ mode: 'multiple'; value: number[]; onChange: (v: number[]) => void } | { mode?: undefined; value: number | null; onChange: (v: number) => void })

/** Chọn món theo tên hay mã (gõ để tìm, `GET /items?q=`). */
export function ItemSelect(props: Props) {
  const [search, setSearch] = useState('')
  const q = useDebounce(search.trim())
  const found = useQuery({
    queryKey: ['admin-items', q],
    queryFn: () => AdminMailService.items(q),
    staleTime: 60_000,
  })
  const selected = props.mode === 'multiple' ? props.value : props.value != null ? [props.value] : []
  const options = useMemo(() => {
    const seen = new Set<number>()
    const out: { value: number; label: string }[] = []
    const add = (id: number, name?: string, kind?: string) => {
      if (seen.has(id)) return
      seen.add(id)
      out.push({ value: id, label: `${name ?? `Vật phẩm #${id}`} · #${id}${kind ? ` · ${kind}` : ''}` })
    }
    for (const id of selected) add(id, props.names.get(id)?.name, props.names.get(id)?.kind)
    for (const it of found.data ?? []) add(it.id, it.name, it.kind)
    return out
  }, [found.data, props.names, selected])

  return (
    <Select
      showSearch={{ filterOption: false, onSearch: setSearch }}
      mode={props.mode}
      value={props.value as never}
      onChange={props.onChange as never}
      options={options}
      loading={found.isFetching}
      placeholder={props.placeholder ?? 'Gõ tên hay mã món'}
      style={{ minWidth: 220, ...props.style }}
      status={props.status}
      maxTagCount="responsive"
    />
  )
}
