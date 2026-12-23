// Tranh Bá Sứ Quân: buổi đang chạy, kết quả các tuần, thư quà (`crates/admin/src/clan_war.rs`).

/** Một dòng bảng xếp hạng (một sứ quân). */
export interface WarBoardRow {
  rank: number
  clan: number
  name: string
  flag: number
  /** Sát thương (bảng boss) hay điểm PK (bảng PK). */
  value: number
  /** Lúc đạt số này (ms). */
  at: number
}

export interface WarLiveClan {
  clan: number
  name: string
  people: number
}

export interface WarLiveZone {
  zone: number
  people: number
  clans: WarLiveClan[]
  /** Máu chung của Đại Thú Vương ở khu; `null` khi không có con nào. */
  bossHp: number | null
  bossMaxHp: number
}

/** 0 đóng, 1 mở cửa, 2 săn boss, 3 Tàn Sát, 4 đã hết. */
export type WarPhase = 0 | 1 | 2 | 3 | 4

export interface WarLive {
  enabled: boolean
  phase: WarPhase
  phaseEnd: number
  week: number
  openAt: number
  startAt: number
  switchAt: number
  endAt: number
  /** Tuần của sổ đang giữ (`null`: không có buổi đang chạy). */
  bookWeek: number | null
  people: number
  duels: number
  zones: WarLiveZone[]
  boss: WarBoardRow[]
  pk: WarBoardRow[]
}

export interface WarWeek {
  week: number
  settledAt: number
  boss: WarBoardRow[]
  pk: WarBoardRow[]
  /** Đã gửi xong mọi thư quà (tuần không có thư nào để gửi cũng `true`: xem `mails`). */
  mailed: boolean
  /** Số thư quà đã gửi của tuần. */
  mails: number
}

export interface WarMail {
  /** 0 Sát Thương Boss, 1 Chiến PK. */
  board: 0 | 1
  rank: number
  clan: number
  clanName: string
  characterId: number
  name: string
  sentAt: number
}
