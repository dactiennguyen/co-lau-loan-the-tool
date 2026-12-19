import { useEffect, useMemo, useState } from 'react'
import { useBlocker } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { stableJson } from '@/lib/sameValue'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { ApplyResult, ConfigKey, ConfigValue } from '@/types'

export const CONFIG_KEY = 'admin-config'

/**
 * Một mục cấu hình: bản đang chạy từ server và bản nháp sửa trong trình duyệt. Áp dụng xong thì tải lại.
 * `version` gửi kèm mọi lệnh ghi để server báo 409 khi có người vừa sửa.
 */
export function useConfigDraft<T>(key: ConfigKey) {
  const queryClient = useQueryClient()
  const q = useQuery({ queryKey: [CONFIG_KEY, key], queryFn: () => AdminConfigService.get<T>(key) })
  const [draft, setDraft] = useState<T | null>(null)
  const [base, setBase] = useState<string>('')

  // Bản nháp bắt đầu từ bản đang chạy; tải lại (sau khi áp dụng) thì nháp về theo.
  useEffect(() => {
    if (q.data) {
      setDraft(structuredClone(q.data.value))
      setBase(stableJson(q.data.value))
    }
  }, [q.data])

  const dirty = useMemo(() => draft != null && stableJson(draft) !== base, [draft, base])
  const version = q.data?.version ?? 0

  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: [CONFIG_KEY] })
    void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
  }

  return {
    key,
    query: q,
    info: q.data as ConfigValue<T> | undefined,
    draft,
    setDraft,
    dirty,
    discard: () => q.data && setDraft(structuredClone(q.data.value)),
    check: (): Promise<ApplyResult> => AdminConfigService.set(key, draft, { version, dryRun: true }),
    apply: async (note: string) => {
      const r = await AdminConfigService.set(key, draft, { version, note })
      await refresh()
      return r
    },
    checkReset: () => AdminConfigService.reset(key, { version, dryRun: true }),
    reset: async (note: string) => {
      const r = await AdminConfigService.reset(key, { version, note })
      await refresh()
      return r
    },
    /** Nạp số world.toml hiện tại vào nháp (chưa lưu); khác `reset` (lưu ngay "về mặc định"). */
    loadDefault: () => q.data && setDraft(structuredClone(q.data.default)),
    checkKeep: () => AdminConfigService.keep(key, { version, dryRun: true }),
    keep: async (note: string) => {
      const r = await AdminConfigService.keep(key, { version, note })
      await refresh()
      return r
    },
    checkRestore: (id: number) => AdminConfigService.restore(key, id, { version, dryRun: true }),
    restore: async (id: number, note = '') => {
      const r = await AdminConfigService.restore(key, id, { version, note })
      await refresh()
      return r
    },
  }
}

export type ConfigDraft<T> = ReturnType<typeof useConfigDraft<T>>

/**
 * Hỏi trước khi rời trang (trong app và khi đóng tab) khi còn nháp chưa áp dụng. `scope`: trang giữ nháp qua các tab
 * (Quái & đồ rơi) chỉ hỏi khi ra ngoài đường dẫn này, chuyển tab trong trang thì không hỏi.
 */
export function useLeaveGuard(dirty: boolean, scope?: string) {
  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      dirty &&
      (scope
        ? nextLocation.pathname !== scope && !nextLocation.pathname.startsWith(`${scope}/`)
        : currentLocation.pathname !== nextLocation.pathname),
  )
  useEffect(() => {
    if (blocker.state === 'blocked') {
      if (window.confirm('Còn bản nháp chưa áp dụng. Rời trang và bỏ nháp?')) blocker.proceed()
      else blocker.reset()
    }
  }, [blocker])
  useEffect(() => {
    if (!dirty) return
    const onUnload = (e: BeforeUnloadEvent) => {
      e.preventDefault()
    }
    window.addEventListener('beforeunload', onUnload)
    return () => window.removeEventListener('beforeunload', onUnload)
  }, [dirty])
}
