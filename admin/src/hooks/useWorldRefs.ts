import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { AdminConfigService } from '@/services/adminConfig.service'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import type { MapDef, MobStats, NpcDef } from '@/types'

const opts = { staleTime: 60_000 }

/** Bản đồ, NPC, quái đang chạy (cho ô chọn và tên hiển thị); dùng chung cache với `useConfigDraft`. */
export function useWorldRefs() {
  const maps = useQuery({ queryKey: [CONFIG_KEY, 'maps'], queryFn: () => AdminConfigService.get<MapDef[]>('maps'), ...opts })
  const npcs = useQuery({ queryKey: [CONFIG_KEY, 'npcs'], queryFn: () => AdminConfigService.get<NpcDef[]>('npcs'), ...opts })
  const mobs = useQuery({ queryKey: [CONFIG_KEY, 'mobs'], queryFn: () => AdminConfigService.get<MobStats[]>('mobs'), ...opts })
  return useMemo(() => {
    const mapList = maps.data?.value ?? []
    const npcList = npcs.data?.value ?? []
    const mobList = mobs.data?.value ?? []
    const mapName = (id: number) => mapList.find((m) => m.id === id)?.name ?? `Bản đồ #${id}`
    const npcName = (id: number) => npcList.find((n) => n.id === id)?.name ?? `NPC #${id}`
    const mobName = (id: number) => mobList.find((m) => m.id === id)?.name ?? `Quái #${id}`
    return {
      maps: mapList,
      npcs: npcList,
      mobs: mobList,
      mapName,
      npcName,
      mobName,
      mapOptions: mapList.map((m) => ({ value: m.id, label: `${m.name} · #${m.id}` })),
      npcOptions: npcList.map((n) => ({ value: n.id, label: `${n.name} · ${mapName(n.map)} · #${n.id}` })),
      mobOptions: mobList.map((m) => ({ value: m.id, label: `${m.name} · cấp ${m.level} · #${m.id}${m.boss ? ' · boss' : ''}` })),
    }
  }, [maps.data, npcs.data, mobs.data])
}

/** Tìm trong nhãn ô chọn, không phân biệt hoa thường. */
export const searchLabel = {
  filterOption: (input: string, o?: { label?: unknown }) => String(o?.label ?? '').toLowerCase().includes(input.toLowerCase()),
}

/** Mã mới: lớn nhất + 1. */
export const nextId = (ids: number[]) => (ids.length ? Math.max(...ids) : 0) + 1
