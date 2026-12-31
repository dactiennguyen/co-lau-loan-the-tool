import http from '@/api/http'
import { PAGE_SIZE } from '@/lib/constants'
import type {
  EditReq,
  EditResult,
  GiveReq,
  GiveResult,
  LockItemReq,
  LockItemResult,
  LockResult,
  Page,
  PlayerDetail,
  PlayerRow,
  RemoveReq,
  RemoveResult,
  ResetPasswordResult,
  StuckRow,
} from '@/types'

export interface PlayerListParams {
  q?: string
  page?: number
  minLevel?: number
  maxLevel?: number
  map?: number
  online?: boolean
  element?: number
  minXu?: number
  maxXu?: number
  minKim?: number
  maxKim?: number
  minGoldBar?: number
  maxGoldBar?: number
  locked?: boolean
  /** `true` chỉ tài khoản đánh dấu clone, `false` chỉ tài khoản không clone. */
  clone?: boolean
  /** `any` có sứ quân, `none` không sứ quân, hay mã sứ quân. */
  clan?: string
  /** Mã nền tảng (`PLATFORM_LABELS`), `unknown` là chưa có báo cáo thiết bị. */
  platform?: string
  /** Tài khoản từng đăng nhập thành công từ IP này. */
  ip?: string
  /** `with` (mặc định của server): chỉ tài khoản đã tạo nhân vật; `without`: chỉ tài khoản chưa tạo; `any`: cả hai. */
  character?: 'with' | 'without' | 'any'
  /** `id`; `level`, `xu`, `kim`, `goldBar` (lớn trước), thêm `-` phía trước là nhỏ trước. */
  sort?: string
}

export const AdminPlayerService = {
  async list(params: PlayerListParams): Promise<Page<PlayerRow>> {
    const { page = 1, ...filters } = params
    const { data } = await http.get<Page<PlayerRow>>('/players', {
      params: { ...filters, q: filters.q ?? '', limit: PAGE_SIZE, offset: (page - 1) * PAGE_SIZE },
    })
    return data
  },
  async get(id: number): Promise<PlayerDetail> {
    const { data } = await http.get<PlayerDetail>(`/players/${id}`)
    return data
  },
  async kick(id: number): Promise<{ kicked: boolean }> {
    const { data } = await http.post(`/players/${id}/kick`, {})
    return data
  },
  /** Gỡ mã khoá đồ; nhân vật chưa đặt mã thì 404. */
  async removePinLock(id: number): Promise<{ removed: boolean }> {
    const { data } = await http.delete(`/players/${id}/pin-lock`)
    return data
  },
  /** Bỏ lượt leo Thập Nhị Ải của hôm nay để leo lại; hôm nay chưa leo thì 404. */
  async resetTrial(id: number): Promise<{ cleared: number }> {
    const { data } = await http.delete(`/players/${id}/trial`)
    return data
  },
  async edit(id: number, body: EditReq): Promise<EditResult> {
    const { data } = await http.patch<EditResult>(`/players/${id}`, body)
    return data
  },
  async giveItem(id: number, body: GiveReq): Promise<GiveResult> {
    const { data } = await http.post<GiveResult>(`/players/${id}/items`, body)
    return data
  },
  async removeItem(id: number, body: RemoveReq): Promise<RemoveResult> {
    const { data } = await http.post<RemoveResult>(`/players/${id}/items/remove`, body)
    return data
  },
  async lockItem(id: number, body: LockItemReq): Promise<LockItemResult> {
    const { data } = await http.post<LockItemResult>(`/players/${id}/items/lock`, body)
    return data
  },
  async lock(username: string, untilMs: number | null, reason: string): Promise<LockResult> {
    const { data } = await http.post<LockResult>(`/accounts/${encodeURIComponent(username)}/lock`, {
      untilMs: untilMs,
      reason,
    })
    return data
  },
  /** `password` null: server tự tạo mật khẩu 10 ký tự và trả về một lần. */
  async resetPassword(username: string, password: string | null): Promise<ResetPasswordResult> {
    const { data } = await http.post<ResetPasswordResult>(`/accounts/${encodeURIComponent(username)}/password`, { password })
    return data
  },
  async unlock(username: string): Promise<{ unlocked: boolean }> {
    const { data } = await http.post(`/accounts/${encodeURIComponent(username)}/unlock`, {})
    return data
  },
  /** Đánh dấu (hay bỏ đánh dấu) tài khoản là nick clone. */
  async setClone(username: string, clone: boolean): Promise<{ clone: boolean }> {
    const { data } = await http.put(`/accounts/${encodeURIComponent(username)}/clone`, { clone })
    return data
  },
  async stuckQuests(): Promise<StuckRow[]> {
    const { data } = await http.get<StuckRow[]>('/quests/stuck')
    return data
  },
}
