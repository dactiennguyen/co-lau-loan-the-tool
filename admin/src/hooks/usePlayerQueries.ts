import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AdminPlayerService, type PlayerListParams } from '@/services/adminPlayer.service'
import type { EditReq, GiveReq, LockItemReq, RemoveReq } from '@/types'

export const PLAYERS_KEY = 'admin-players'

export function usePlayers(params: PlayerListParams) {
  return useQuery({
    queryKey: [PLAYERS_KEY, params],
    queryFn: () => AdminPlayerService.list(params),
    placeholderData: (prev) => prev,
  })
}

export function usePlayerDetail(id: number | null) {
  return useQuery({
    queryKey: [PLAYERS_KEY, 'detail', id],
    queryFn: () => AdminPlayerService.get(id as number),
    enabled: id != null && Number.isFinite(id),
  })
}

function useInvalidatePlayers() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: [PLAYERS_KEY] })
    void queryClient.invalidateQueries({ queryKey: ['admin-audit'] })
  }
}

export function useKickPlayer() {
  const invalidate = useInvalidatePlayers()
  return useMutation({ mutationFn: (id: number) => AdminPlayerService.kick(id), onSettled: invalidate })
}

export function useRemovePinLock() {
  const invalidate = useInvalidatePlayers()
  return useMutation({ mutationFn: (id: number) => AdminPlayerService.removePinLock(id), onSettled: invalidate })
}

export function useResetTrial() {
  const invalidate = useInvalidatePlayers()
  return useMutation({ mutationFn: (id: number) => AdminPlayerService.resetTrial(id), onSettled: invalidate })
}

export function useEditPlayer() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ id, body }: { id: number; body: EditReq }) => AdminPlayerService.edit(id, body),
    onSettled: invalidate,
  })
}

export function useGiveItem() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ id, body }: { id: number; body: GiveReq }) => AdminPlayerService.giveItem(id, body),
    onSettled: invalidate,
  })
}

export function useRemoveItem() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ id, body }: { id: number; body: RemoveReq }) => AdminPlayerService.removeItem(id, body),
    onSettled: invalidate,
  })
}

export function useLockItem() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ id, body }: { id: number; body: LockItemReq }) => AdminPlayerService.lockItem(id, body),
    onSettled: invalidate,
  })
}

export function useLockAccount() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ username, untilMs, reason }: { username: string; untilMs: number | null; reason: string }) =>
      AdminPlayerService.lock(username, untilMs, reason),
    onSettled: invalidate,
  })
}

/** Kết quả (có thể chứa mật khẩu mới) không giữ trong cache sau khi modal đóng. */
export function useResetPassword() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ username, password }: { username: string; password: string | null }) =>
      AdminPlayerService.resetPassword(username, password),
    onSettled: invalidate,
    gcTime: 0,
  })
}

export function useUnlockAccount() {
  const invalidate = useInvalidatePlayers()
  return useMutation({ mutationFn: (username: string) => AdminPlayerService.unlock(username), onSettled: invalidate })
}

/** Đánh dấu (hay bỏ đánh dấu) tài khoản clone. */
export function useSetClone() {
  const invalidate = useInvalidatePlayers()
  return useMutation({
    mutationFn: ({ username, clone }: { username: string; clone: boolean }) => AdminPlayerService.setClone(username, clone),
    onSettled: invalidate,
  })
}

export function useStuckQuests() {
  return useQuery({ queryKey: ['admin-quests-stuck'], queryFn: AdminPlayerService.stuckQuests })
}
