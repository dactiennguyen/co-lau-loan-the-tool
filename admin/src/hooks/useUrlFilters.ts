import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router-dom'

type Kind = 'string' | 'number' | 'bool'
type Schema = Record<string, Kind>
export type FilterValues<S extends Schema> = {
  [K in keyof S]?: S[K] extends 'number' ? number : S[K] extends 'bool' ? boolean : string
}

/**
 * Bộ lọc của một màn danh sách nằm trên URL (`?minLevel=10&online=true&page=2`): tải lại hay gửi link vẫn giữ
 * nguyên. Đổi bộ lọc thì về trang 1. Giá trị rỗng không ghi lên URL.
 */
export function useUrlFilters<S extends Schema>(schema: S) {
  const [sp, setSp] = useSearchParams()

  const values = useMemo(() => {
    const out: Record<string, unknown> = {}
    for (const [k, kind] of Object.entries(schema)) {
      const raw = sp.get(k)
      if (raw == null || raw === '') continue
      if (kind === 'number') {
        const n = Number(raw)
        if (Number.isFinite(n)) out[k] = n
      } else if (kind === 'bool') {
        if (raw === 'true' || raw === 'false') out[k] = raw === 'true'
      } else out[k] = raw
    }
    return out as FilterValues<S>
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sp])

  const page = Math.max(1, Number(sp.get('page')) || 1)

  const set = useCallback(
    (patch: FilterValues<S>) =>
      setSp(
        (prev) => {
          const next = new URLSearchParams(prev)
          for (const [k, v] of Object.entries(patch)) {
            if (v === undefined || v === null || v === '') next.delete(k)
            else next.set(k, String(v))
          }
          next.delete('page')
          return next
        },
        { replace: true },
      ),
    [setSp],
  )

  const setPage = useCallback(
    (p: number) =>
      setSp(
        (prev) => {
          const next = new URLSearchParams(prev)
          if (p <= 1) next.delete('page')
          else next.set('page', String(p))
          return next
        },
        { replace: true },
      ),
    [setSp],
  )

  const reset = useCallback(() => setSp(new URLSearchParams(), { replace: true }), [setSp])

  /** Số bộ lọc đang đặt (không kể sắp xếp). */
  const active = Object.keys(values).filter((k) => k !== 'sort').length

  return { values, set, page, setPage, reset, active }
}
