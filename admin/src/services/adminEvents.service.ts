import http from '@/api/http'
import type { Boss, Events, MobDef, SimReq, SimResult, Validate } from '@/types'

export const AdminEventsService = {
  async bosses(): Promise<Boss[]> {
    const { data } = await http.get<Boss[]>('/bosses')
    return data
  },
  async startBoss(spawn: number): Promise<{ spawn: number; queued: boolean }> {
    const { data } = await http.post(`/bosses/${spawn}/start`, {})
    return data
  },
  async events(): Promise<Events> {
    const { data } = await http.get<Events>('/events')
    return data
  },
  async setXuKhoa(percent: number): Promise<{ before: number }> {
    const { data } = await http.put('/events', { xu_khoa_percent: percent })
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
}
