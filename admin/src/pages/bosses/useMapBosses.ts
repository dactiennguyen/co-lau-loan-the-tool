import { useEffect, useMemo } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useConfigDraft, useLeaveGuard } from '@/hooks/useConfigDraft'
import { LIVE_MS } from '@/hooks/useStatusQueries'
import { mutate } from '@/pages/drops/BandsEditor'
import { AdminEventsService } from '@/services/adminEvents.service'
import type { MapBossDef } from '@/types'

export const MAP_BOSS_STATUS = ['admin-map-bosses']

const same = (a?: MapBossDef, b?: MapBossDef) => JSON.stringify(a) === JSON.stringify(b)

/** Bản nháp `map_bosses` và trạng thái sống, dùng chung cho tab Boss bản đồ và tab Yêu Ma Loạn Thế. */
export function useMapBosses() {
  const queryClient = useQueryClient()
  const cfg = useConfigDraft<MapBossDef[]>('map_bosses')
  useLeaveGuard(cfg.dirty)
  const status = useQuery({ queryKey: MAP_BOSS_STATUS, queryFn: AdminEventsService.mapBosses, refetchInterval: LIVE_MS })
  const bySpawn = useMemo(() => new Map((status.data?.bosses ?? []).map((b) => [b.spawn, b])), [status.data])
  const defaults = useMemo(() => new Map((cfg.info?.default ?? []).map((b) => [b.spawn, b])), [cfg.info])
  const running = useMemo(() => new Map((cfg.info?.value ?? []).map((b) => [b.spawn, b])), [cfg.info])
  // Áp dụng (hay về mặc định, quay lại bản cũ) xong thì server đã đồng bộ boss: tải lại trạng thái ngay.
  const version = cfg.info?.version
  useEffect(() => {
    if (version != null) void queryClient.invalidateQueries({ queryKey: MAP_BOSS_STATUS })
  }, [version, queryClient])

  return {
    cfg,
    status,
    bySpawn,
    /** Sửa một dòng của bản nháp. */
    set: (spawn: number, fn: (b: MapBossDef) => void) =>
      mutate(cfg, (d) => {
        const b = d.find((x) => x.spawn === spawn)
        if (b) fn(b)
      }),
    /** `draft`: khác bản đang chạy; `custom`: khác mặc định. */
    stateOf: (b: MapBossDef): 'draft' | 'custom' | null =>
      !same(b, running.get(b.spawn)) ? 'draft' : !same(b, defaults.get(b.spawn)) ? 'custom' : null,
  }
}
