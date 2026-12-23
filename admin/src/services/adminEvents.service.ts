import http from '@/api/http'
import type {
  Boss,
  BossBoard,
  BossSession,
  BossSessionDetail,
  Events,
  MapBossesStatus,
  MobDef,
  Page,
  Percents,
  PvpReq,
  PvpResult,
  ScheduleReq,
  SimReq,
  SimResult,
  Validate,
} from '@/types'

/** Số phiên mỗi trang của tab Lịch sử (server: mặc định 20, tối đa 100). */
export const BOSS_HISTORY_PAGE = 20

export const AdminEventsService = {
  async bosses(): Promise<Boss[]> {
    const { data } = await http.get<Boss[]>('/bosses')
    return data
  },
  async startBoss(spawn: number): Promise<{ spawn: number; queued: boolean }> {
    const { data } = await http.post(`/bosses/${spawn}/start`, {})
    return data
  },
  /** Bảng sát thương từng bậc của phiên đang mở hay vừa hết. */
  async bossBoard(spawn: number): Promise<BossBoard> {
    const { data } = await http.get<BossBoard>(`/bosses/${spawn}/board`)
    return data
  },
  /** Các phiên đã xong, mới nhất trước (server giữ mãi); `spawn` để lọc một boss. */
  async bossHistory(params: { spawn?: number; page?: number }): Promise<Page<BossSession>> {
    const { page = 1, spawn } = params
    const { data } = await http.get<Page<BossSession>>('/bosses/history', {
      params: { spawn, limit: BOSS_HISTORY_PAGE, offset: (page - 1) * BOSS_HISTORY_PAGE },
    })
    return data
  },
  /** Một phiên đã xong: mọi bậc, mọi dòng. */
  async bossSession(id: number): Promise<BossSessionDetail> {
    const { data } = await http.get<BossSessionDetail>(`/bosses/history/${id}`)
    return data
  },
  /** Boss bản đồ: cấu hình đang chạy và trạng thái sống từng con. Sửa thì qua mục cấu hình `map_bosses`. */
  async mapBosses(): Promise<MapBossesStatus> {
    const { data } = await http.get<MapBossesStatus>('/map-bosses')
    return data
  },
  /** Các con đang chờ ra ngay; trả các khu vừa có con. */
  async respawnMapBoss(spawn: number): Promise<{ spawn: number; zones: number[] }> {
    const { data } = await http.post(`/map-bosses/${spawn}/respawn`, {})
    return data
  },
  async events(): Promise<Events> {
    const { data } = await http.get<Events>('/events')
    return data
  },
  /** Đổi mức gốc (lưu vào database). `version` lấy từ lần đọc, khác thì 409. */
  async setBase(body: Partial<Percents> & { version: number }): Promise<Events> {
    const { data } = await http.put<Events>('/events', body)
    return data
  },
  async addSchedule(body: ScheduleReq): Promise<Events> {
    const { data } = await http.post<Events>('/events/schedule', body)
    return data
  },
  async editSchedule(id: number, body: ScheduleReq): Promise<Events> {
    const { data } = await http.put<Events>(`/events/schedule/${id}`, body)
    return data
  },
  async deleteSchedule(id: number, version: number): Promise<Events> {
    const { data } = await http.delete<Events>(`/events/schedule/${id}`, { params: { version } })
    return data
  },
  async validateWorld(): Promise<Validate> {
    const { data } = await http.post<Validate>('/world/validate', {})
    return data
  },
  async mobs(): Promise<MobDef[]> {
    const { data } = await http.get<MobDef[]>('/mobs')
    return data
  },
  async sim(body: SimReq): Promise<SimResult> {
    // Server dừng mô phỏng sau 10 giây và trả phần đã chạy.
    const { data } = await http.post<SimResult>('/sim/battle', body, { timeout: 30000 })
    return data
  },
  async pvp(body: PvpReq): Promise<PvpResult> {
    const { data } = await http.post<PvpResult>('/sim/pvp', body)
    return data
  },
}
