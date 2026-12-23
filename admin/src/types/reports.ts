/** Một cặp người báo, người bị báo (`GET /reports`): nút Báo cáo trong menu người chơi của game. */
export interface PlayerReport {
  reporterId: number
  reporter: string
  targetId: number
  target: string
  /** Lý do lần báo gần nhất: 0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo. */
  reason: number
  reasonName: 'other' | 'spam' | 'insult' | 'scam'
  /** Số lần người này báo người kia. */
  count: number
  /** Lần báo gần nhất, ms Unix. */
  at: number
  /** Người bị báo đang trong game. */
  targetOnline: boolean
}
