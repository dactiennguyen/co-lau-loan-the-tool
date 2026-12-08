// Kiểu của màn Sứ quân (/clans): docs/rules/admin.md#sứ-quân, docs/admin-openapi.json.

/** Một dòng danh sách (GET /clans). */
export interface ClanRow {
  id: number
  name: string
  /** Cờ 0–7. */
  flag: number
  level: number
  /** Thanh thế. */
  prestige: number
  /** Quân lương (Xu). */
  fund: number
  members: number
  capacity: number
  leaderId: number
  leaderName: string
  /** Số đơn xin đang chờ. */
  applications: number
  createdAt: number
  /** Lúc giải tán xong (ms), 0 khi không giải tán. */
  disbandAt: number
}

export interface ClanMember {
  id: number
  name: string
  level: number
  /** 0 Quân sĩ, 1 Tinh binh, 2 Thống lĩnh, 3 Quân sư, 4 Chủ soái. */
  role: number
  roleName: string
  joinedAt: number
  meritWeek: number
  meritTotal: number
  winsWeek: number
  activityWeek: number
  /** Quân công còn dùng được ở Quân nhu (tổng − đã tiêu). */
  meritLeft: number
  /** Lượt Tiễu phỉ phá hết tuần này có người này đánh. */
  raidWeek: number
  online: boolean
}

/** Một Binh pháp theo dữ liệu với cấp của sứ quân. */
export interface ClanTactic {
  id: number
  name: string
  level: number
  max: number
  /** Chữ hiệu ứng của cấp đang có (rỗng ở cấp 0). */
  effect: string
}

/** Tiễu phỉ và Phỉ tướng tuần này. */
export interface ClanRaid {
  started: number
  left: number
  total: number
  cleared: number
  /** Lượt Phỉ tướng đã khởi binh, còn, tổng (có Hiệu triệu; 0 / 0 khi sứ quân chưa đủ cấp). */
  warlordStarted: number
  warlordLeft: number
  warlordTotal: number
  /** Thư thưởng chờ gửi. */
  unpaid: number
  current: {
    /** 0 Tiễu phỉ, 1 Phỉ tướng. */
    kind: number
    /** Ải đang đánh, từ 1; stages + 1 là sào huyệt (Phỉ tướng: 1 / 0, left / total là khí lực). */
    stage: number
    stages: number
    left: number
    total: number
    startedAt: number
    endsAt: number
    starter: string
    fighters: number
  } | null
}

/** Một dòng kênh sứ quân (from 0 là dòng hệ thống). */
export interface ClanChatLine {
  at: number
  from: number
  name: string
  text: string
}

export interface ClanApplication {
  id: number
  name: string
  level: number
  at: number
}

/** Chi tiết (GET /clans/{id}, cũng là kết quả của sửa cáo thị, đổi tên). */
export interface ClanDetail extends ClanRow {
  notice: string
  /** 0 Tự duyệt, 1 Xét duyệt, 2 Đóng. */
  admission: number
  minLevel: number
  levelAt: number
  /** Thanh thế, Quân lương lên cấp kế (0 ở cấp tối đa). */
  prestigeNext: number
  upgradeCost: number
  /** Quân lương duy trì mỗi tuần. */
  upkeep: number
  unpaidWeeks: number
  /** Hạng ở tab Sứ quân của BXH, 0 ngoài top. */
  rank: number
  winsWeek: number
  goalDone: boolean
  activityWeek: number
  activityDone: boolean
  roster: ClanMember[]
  pending: ClanApplication[]
  /** Mới nhất trước. */
  logs: { at: number; text: string }[]
  tactics: ClanTactic[]
  raid: ClanRaid
  /** Cũ trước, tối đa 30 dòng. */
  chat: ClanChatLine[]
}

/** POST /clans/{id}/refund-raid: trả lại một lượt đã khởi binh tuần này. */
export interface ClanRefund {
  kind: 'bandits' | 'warlord'
  note: string
}

/** POST /clans/{id}/tactic: đặt cấp một Binh pháp (0 là bỏ). */
export interface ClanTacticSet {
  tactic: number
  level: number
  note: string
}

/** POST /clans/{id}/adjust: cộng (âm là trừ) Thanh thế, quân lương; đặt cấp. */
export interface ClanAdjust {
  prestige: number
  fund: number
  level?: number
  note: string
}

export interface ClanDisbanded {
  name: string
  members: number
}
