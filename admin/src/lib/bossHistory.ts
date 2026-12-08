// Nhãn chung của màn Boss thế giới (bảng đang mở và tab Lịch sử): khoảng cấp của bậc, kết quả phiên, máu còn.

/** Khoảng cấp của một bậc như bảng Bạch Hổ: `Cấp 30–50`, bậc không có trần (`maxLevel` 0) thì `Cấp 151+`. */
export function tierRange(t: { minLevel: number; maxLevel: number }): string {
  return t.maxLevel ? `Cấp ${t.minLevel}–${t.maxLevel}` : `Cấp ${t.minLevel}+`
}

/** Trạng thái boss thế giới (GET /bosses) và kết quả phiên đã xong (GET /bosses/history): cùng chữ, cùng màu thẻ. */
export const BOSS_PHASE = {
  waiting: { label: 'Chờ giờ', color: 'default' },
  open: { label: 'Đang mở', color: 'green' },
  killed: { label: 'Đã bị hạ', color: 'gold' },
  escaped: { label: 'Tẩu thoát', color: 'red' },
} as const satisfies Record<string, { label: string; color: string }>

/** Kết quả một phiên đã xong; giá trị lạ (server mới hơn) thì hiện nguyên chữ. */
export function outcomeTag(outcome: string): { label: string; color: string } {
  return outcome === 'killed' || outcome === 'escaped' ? BOSS_PHASE[outcome] : { label: outcome, color: 'default' }
}

/** Phần trăm máu còn (0–100, làm tròn); máu tối đa 0 thì 0. Còn một chút máu thì ít nhất 1 để không trông như bị hạ. */
export function hpPercent(hp: number, maxHp: number): number {
  if (maxHp <= 0 || hp <= 0) return 0
  return Math.min(100, Math.max(1, Math.round((hp / maxHp) * 100)))
}
