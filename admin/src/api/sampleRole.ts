// Tài khoản mẫu (`npm run sample`): đổi ở ô "Xem như" trên đầu trang để chụp giao diện theo từng bộ quyền. Chỉ có ở chế
// độ mẫu; trang thật không có mẫu quyền, Super admin tích từng quyền cho Admin thường.
import { ALL_PERMS, VIEWS, normalize, type Perm, type RoleId } from '@/lib/perms'

const KEY = 'cllt.admin.sampleRole'

export interface SampleView {
  id: string
  name: string
  role: RoleId
  perms: Perm[]
}

export const SAMPLE_VIEWS: SampleView[] = [
  { id: 'super', name: 'Super admin', role: 'super', perms: ALL_PERMS },
  { id: 'admin', name: 'Admin: chỉ xem', role: 'admin', perms: VIEWS },
  {
    id: 'ops',
    name: 'Admin: lệnh',
    role: 'admin',
    perms: normalize(['watch.view', 'commands.edit', 'logs.view']),
  },
  {
    id: 'balance',
    name: 'Admin: cân bằng',
    role: 'admin',
    perms: normalize(['watch.view', 'config.view', 'world.edit', 'economy.edit', 'rewards.edit', 'events.edit', 'logs.view']),
  },
]

export function sampleView(): SampleView {
  const v = typeof localStorage === 'undefined' ? null : localStorage.getItem(KEY)
  return SAMPLE_VIEWS.find((r) => r.id === v) ?? SAMPLE_VIEWS[0]
}

export function setSampleView(id: string): void {
  localStorage.setItem(KEY, id)
}
