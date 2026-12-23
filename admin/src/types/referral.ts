/** Mã giới thiệu (khoá `referral`, `[referral]` của world.toml, `core::referral::ReferralRules`). */
export interface ReferralRules {
  enabled: boolean
  /** % Kim gốc của mỗi lần donate mà người giới thiệu nhận. */
  percent: number
  /** % Kim gốc mà người nhập mã nhận thêm. */
  invitee_percent: number
  /** Thưởng trong bao nhiêu ngày từ lúc nhập mã; 0: mãi. */
  days: number
  /** Kim tối đa người giới thiệu nhận từ một người; 0: không giới hạn. */
  cap: number
  /** Tài khoản tạo chưa quá chừng này ngày mới nhập được mã; 0: ai cũng nhập được. */
  entry_days: number
  /** Hai tài khoản từng chơi trên cùng một máy thì không giới thiệu cho nhau. */
  block_same_device: boolean
  /** Bật: thưởng nằm trong thư. Tắt: cộng thẳng vào ví (ví đầy thì vẫn gửi thư). */
  via_mail: boolean
}

export interface ReferralOut {
  inviteeId: number
  inviteeName: string
  inviterId: number
  inviterName: string
  /** Mã đã nhập: mã của người giới thiệu. */
  code: string
  /** Lúc nhập mã, ms Unix. */
  at: number
  /** Số lần donate được thưởng và tổng tiền (đồng). */
  donations: number
  amount: number
  inviterKim: number
  inviteeKim: number
}

export interface ReferralsPage {
  items: ReferralOut[]
  total: number
  limit: number
  offset: number
}

export interface ReferralTop {
  inviterId: number
  name: string
  invited: number
  amount: number
  kim: number
}

export interface ReferralStats {
  links: number
  inviters: number
  donations: number
  amount: number
  inviterKim: number
  inviteeKim: number
  /** Kim gốc mỗi 1.000 đồng đang chạy. */
  kimPerThousand: number
  top: ReferralTop[]
}
