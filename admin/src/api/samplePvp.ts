// Dữ liệu mẫu của `POST /sim/pvp` (chỉ `--mode sample`): tính gần đúng theo bảng ở game-server/docs/rules/characters.md#chỉ-số
// và battle.md#công-thức-sát-thương, không đồ, không thú. Server thật tính bằng `game_core::battle::pvp`.
import type { BattleRules, CharacterRules } from "@/types/rules";
import type { PvpReq, PvpResult, PvpSide, PvpSideReq } from "@/types";

/** Hệ: tiềm năng cấp 1, Tấn công, HP, Chính xác, Né tránh theo tiềm năng (Cường Lực, Thân Pháp, Nội Lực, Thể Lực). */
const ELEMENTS: Record<number, { name: string; start: number[]; attack: (p: number[]) => number; hp: number; acc: number; eva: number }> = {
  1: { name: "Hỏa", start: [20, 10, 10, 10], attack: (p) => p[0], hp: 6, acc: 3, eva: 2 },
  2: { name: "Lôi", start: [10, 10, 20, 10], attack: (p) => Math.floor(0.8 * p[1] + 0.15625 * p[0]), hp: 4, acc: 3, eva: 1.5 },
  4: { name: "Thủy", start: [10, 20, 10, 10], attack: (p) => Math.floor(1.3 * p[2]), hp: 5, acc: 2, eva: 3 },
};

const PVP_DEFENSE_K = 227;

export interface SampleFighter {
  name: string;
  characterId: number | null;
  level: number;
  element: number;
  alloc: number[];
}

/** Chỉ số mẫu của một nhân vật (cũng dùng cho tab Chỉ số của trang người chơi mẫu). */
export function sampleStats(f: SampleFighter, c: CharacterRules) {
  const el = ELEMENTS[f.element] ?? ELEMENTS[1];
  const pot = el.start.map((s, i) => s + (f.alloc[i] ?? 0) + (i === 3 ? c.vitality_per_level * (f.level - 1) : 0));
  const [power, agility, inner, vitality] = pot;
  return {
    potentials: pot,
    attack: el.attack(pot),
    defense: Math.floor(agility * c.defense_per_agility),
    accuracy: Math.floor(el.acc * agility),
    evasion: Math.floor(el.eva * agility),
    crit: Math.floor(Math.min(c.crit_base + agility / 8, c.crit_base_max)),
    maxHp: el.hp * vitality,
    heart: c.heart_per_vitality * vitality,
    yin: c.yin_per_sqrt_inner * Math.sqrt(inner),
    peach: c.peach_base + c.peach_per_power * power,
    elementName: el.name,
  };
}

const rowsToFill = (per: number, full: number) => {
  const row = Math.round(3 * per);
  return row >= 1 ? Math.ceil(full / row) : null;
};

export function samplePvp(req: PvpReq, resolve: (s: PvpSideReq) => SampleFighter, c: CharacterRules, b: BattleRules): PvpResult {
  const [fa, fb] = [resolve(req.a), resolve(req.b)];
  const [sa, sb] = [sampleStats(fa, c), sampleStats(fb, c)];
  const side = (f: SampleFighter, s: ReturnType<typeof sampleStats>, o: ReturnType<typeof sampleStats>): PvpSide => {
    const miss = 1 / (1 + Math.exp(-(o.evasion - s.accuracy) / b.miss_scale));
    const h = (s.attack * PVP_DEFENSE_K) / (PVP_DEFENSE_K + o.defense);
    const hit3 = s.attack ? Math.max(1, Math.round(h)) : 0;
    const crit3 = s.attack ? Math.max(1, Math.round(h * b.crit_multiplier)) : 0;
    const crit = Math.min(s.crit, 100) / 100;
    const expected3 = (1 - miss) * ((1 - crit) * hit3 + crit * crit3);
    return {
      name: f.name,
      characterId: f.characterId,
      level: f.level,
      element: f.element,
      elementName: s.elementName,
      potentials: s.potentials,
      maxHp: s.maxHp,
      attack: s.attack,
      defense: s.defense,
      accuracy: s.accuracy,
      evasion: s.evasion,
      crit: s.crit,
      heart: s.heart,
      yin: s.yin,
      peach: s.peach,
      heartRow: Math.round(3 * s.heart),
      yinRow: Math.round(3 * s.yin),
      peachRow: Math.round(3 * s.peach),
      mpRows: rowsToFill(s.yin, c.mp_max),
      rageRows: rowsToFill(s.peach, b.rage_full),
      absorb: 0,
      pierce: 0,
      block: 0,
      revive: 0,
      vs: { miss, blocked: 0, crit, hit3, crit3, expected3, strikes: expected3 > 0 ? Math.ceil(o.maxHp / expected3) : null },
    };
  };
  return {
    rules: {
      mpMax: c.mp_max,
      rageFull: b.rage_full,
      critMultiplier: b.crit_multiplier,
      missScale: b.miss_scale,
      defenseK: PVP_DEFENSE_K,
      levelGap: 0,
      reviveHpPercent: b.revive_hp_percent,
    },
    a: side(fa, sa, sb),
    b: side(fb, sb, sa),
  };
}
