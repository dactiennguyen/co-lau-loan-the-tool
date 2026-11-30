import http from '@/api/http'
import type { MapRow, Status } from '@/types'

export const AdminStatusService = {
  async status(): Promise<Status> {
    const { data } = await http.get<Status>('/dashboard/overview')
    return data
  },
  async maps(): Promise<MapRow[]> {
    const { data } = await http.get<MapRow[]>('/maps')
    return data
  },
}
