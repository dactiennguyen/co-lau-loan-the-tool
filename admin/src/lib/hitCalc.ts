// Một đòn của bên đánh vào bên bị đánh theo luật trận: hụt, chí mạng, sát thương trung bình (bảng "Tính thử" của Luật trận).
import { critRate, skillCritRate, type CritRules } from './crit.ts'
import { missRate, type MissRules } from './miss.ts'

export type HitRules = MissRules & CritRules & { crit_multiplier: number; skill_miss_rate: number }

/** Chỉ số một bên trong bảng tính thử. */
export interface Fighter {
  acc: number
  eva: number
  crit: number
}

/** Kết quả một chiều đánh, mọi số là %. */
export interface HitOutcome {
  /** Đòn kiếm hụt. */
  miss: number
  /** Kỹ năng có K bị né. */
  skillMiss: number
  /** Đòn kiếm chí mạng. */
  crit: number
  /** Kỹ năng có K chí mạng. */
  skillCrit: number
  /** Sát thương trung bình mỗi đòn kiếm so với một đòn trúng thường (100% = như đòn thường luôn trúng). */
  avgHit: number
}

/** `atk` đánh `def` theo luật `b` (như `battle::miss_chance`, `crit_chance`, `skill_crit_chance` của server). */
export function hitOutcome(b: HitRules, atk: Fighter, def: Fighter): HitOutcome {
  const miss = missRate(b, atk.acc, def.eva) * 100
  const crit = critRate(b, atk.crit, def.crit)
  return {
    miss,
    skillMiss: (miss * b.skill_miss_rate) / 100,
    crit,
    skillCrit: skillCritRate(b, atk.crit, def.crit),
    avgHit: (1 - miss / 100) * (1 + (crit / 100) * (b.crit_multiplier - 1)) * 100,
  }
}
