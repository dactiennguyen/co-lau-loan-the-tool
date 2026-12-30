import type { NpcDef, NpcMenuRow } from '@/types'

/** Khoá `npc_menu` (`[npc_menu]` của world.toml): nút của hộp thoại NPC đang tắt, theo chữ trên nút (docs/rules/npc-menu.md#tắt-một-nút). */
export interface NpcMenuRules {
  off: NpcMenuOff[]
}

export interface NpcMenuOff {
  npc: number
  label: string
}

/** Như `npc_menu::OFF_MAX` của server. */
export const NPC_MENU_OFF_MAX = 200

/** Dòng đóng hộp thoại: app mới có nút X nên không vẽ, tắt hay bật không khác gì. */
const CLOSE_LABEL = 'Đóng'

/** Chữ trên nút viết trên một dòng, như `npc_menu::plain` của server. */
export function plainLabel(label: string): string {
  return label.replaceAll('\n', ' ')
}

export function isOff(rules: NpcMenuRules, npc: number, label: string): boolean {
  return rules.off.some((o) => o.npc === npc && plainLabel(o.label) === plainLabel(label))
}

/** Danh sách mới sau khi bật/tắt một nút; giữ nguyên các dòng khác (cả dòng không còn nút nào khớp). */
export function setOff(rules: NpcMenuRules, npc: number, label: string, off: boolean): NpcMenuOff[] {
  const rest = rules.off.filter((o) => !(o.npc === npc && plainLabel(o.label) === plainLabel(label)))
  return off ? [...rest, { npc, label: plainLabel(label) }] : rest
}

/** Các nút tắt/bật được của một menu. */
export function menuRows(rows: NpcMenuRow[] | undefined): NpcMenuRow[] {
  return (rows ?? []).filter((r) => r.label !== CLOSE_LABEL)
}

/** NPC có menu, NPC nhiều nút trước (Pháp sư đứng đầu). */
export function npcsWithMenu(npcs: NpcDef[] | undefined): NpcDef[] {
  const size = (rows: NpcMenuRow[] | undefined): number => menuRows(rows).reduce((n, r) => n + 1 + size(r.menu), 0)
  return (npcs ?? [])
    .map((n) => ({ n, size: size(n.menu) }))
    .filter((x) => x.size > 0)
    .sort((a, b) => b.size - a.size || a.n.id - b.n.id)
    .map((x) => x.n)
}

/** Người chơi có thấy nút không: nút không tắt và (nhóm) còn ít nhất một nút con hiện, như `shown` của server. */
export function isShown(rules: NpcMenuRules, npc: number, row: NpcMenuRow): boolean {
  if (isOff(rules, npc, row.label)) return false
  return !row.menu?.length || row.menu.some((r) => isShown(rules, npc, r))
}

/** Dòng tắt không khớp nút nào (NPC đã đổi menu): server bỏ qua, màn cho dọn. */
export function staleOff(rules: NpcMenuRules, npcs: NpcDef[] | undefined): NpcMenuOff[] {
  if (!npcs) return []
  const has = (rows: NpcMenuRow[] | undefined, label: string): boolean =>
    (rows ?? []).some((r) => plainLabel(r.label) === plainLabel(label) || has(r.menu, label))
  return rules.off.filter((o) => !has(npcs.find((n) => n.id === o.npc)?.menu, o.label))
}
