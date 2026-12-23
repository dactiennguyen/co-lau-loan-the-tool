// Dữ liệu mẫu của màn Tranh Bá (chạy không có server).
import type { WarBoardRow, WarLive, WarMail, WarWeek } from '@/types/clanWar'

const H = 3_600_000
const CLANS = ['Long Môn', 'Thiên Hạ', 'Bạch Vân', 'Hắc Phong', 'Tử Vi']

function board(seed: number, base: number, at: number): WarBoardRow[] {
  return CLANS.map((name, i) => ({ rank: i + 1, clan: i + 1, name, flag: i, value: Math.round(base / (i + 1 + seed)), at: at + i * 60_000 }))
}

export function sampleClanWarLive(): WarLive {
  const now = Date.now()
  const start = now - 40 * 60_000
  return {
    enabled: true,
    phase: 3,
    phaseEnd: now + 20 * 60_000,
    week: 2920,
    openAt: start - 5 * 60_000,
    startAt: start,
    switchAt: start + 30 * 60_000,
    endAt: start + 60 * 60_000,
    bookWeek: 2920,
    people: 112,
    duels: 9,
    zones: Array.from({ length: 10 }, (_, z) => ({
      zone: z,
      people: 14 - z,
      clans: CLANS.slice(0, 3 + (z % 3)).map((name, i) => ({ clan: i + 1, name, people: Math.max(1, 5 - i - (z % 2)) })),
      bossHp: z % 4 === 0 ? null : 10_000_000 - z * 700_000,
      bossMaxHp: 10_000_000,
    })),
    boss: board(0, 48_000_000, start),
    pk: board(1, 820, start + 30 * 60_000),
  }
}

export function sampleClanWarWeeks(): WarWeek[] {
  const now = Date.now()
  return [1, 2, 3].map((n) => ({
    week: 2920 - n,
    settledAt: now - n * 7 * 24 * H,
    boss: board(n, 52_000_000, now - n * 7 * 24 * H - H),
    pk: board(n + 1, 900, now - n * 7 * 24 * H - 30 * 60_000),
    // Tuần gần nhất đang gửi, tuần trước đã gửi xong, tuần trước nữa không có thư nào.
    mailed: n > 1,
    mails: n === 3 ? 0 : 12 * n,
  }))
}

export function sampleClanWarMails(week: number): WarMail[] {
  const at = Date.now() - (2920 - week) * 7 * 24 * H
  return ['Kiếm Thần', 'Bot Một', 'Bot Hai', 'Tiểu Long'].flatMap((name, i) => [
    { board: 0 as const, rank: 1, clan: 1, clanName: 'Long Môn', characterId: 100 + i, name, sentAt: at },
    { board: 1 as const, rank: 2, clan: 1, clanName: 'Long Môn', characterId: 100 + i, name, sentAt: at },
  ])
}
