import http from '@/api/http'
import type { ItemDef, MailReq, MailResult } from '@/types'

export const AdminMailService = {
  async send(body: MailReq): Promise<MailResult> {
    const { data } = await http.post<MailResult>('/mail', body)
    return data
  },
  async announce(text: string): Promise<{ recipients: number }> {
    const { data } = await http.post('/announce', { text })
    return data
  },
  async items(q: string): Promise<ItemDef[]> {
    const { data } = await http.get<ItemDef[]>('/items', { params: { q } })
    return data
  },
}
