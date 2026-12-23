import { writeFileSync } from 'node:fs';
import { DatabaseSync } from 'node:sqlite';
import { parseRecord } from '../battle/battle-data.ts';
import { N, kind, findRuns, settle, swap, applyResult, battleSetup, battleResult, timeoutResult, battleItemResult, MOB_AI } from '../battle/battle.ts';
import { Reader } from '../protocol/protocol.ts';

// How the mobs choose their swaps, by mob, by level tier and boss against the rest (07-auto-battle.md#quái-khôn-theo-cấp-boss-khôn-nhất-2811):
// replays every battle of battle_data of a cllt.db, scores each mob swap on a fully known board against all legal swaps,
// and fits the weights of MOB_AI (conditional logit, Newton) per group. Read only.
//   npm run mob-ai -- --db=captures/f3-2026-11-23/data/cllt.db [--out=reports/mob-ai.json] [--limit=N]
// Groups: mob:<name>, tier:T1..T4 (level ≤29, ≤46, ≤83, more) and tier:boss (boss of battles.boss), all.
const arg = (name: string) => process.argv.find(a => a.startsWith(`--${name}=`))?.slice(name.length + 3);
const dbFile = arg('db') ?? 'app/cllt.db', outFile = arg('out'), limit = Number(arg('limit') ?? Infinity);

const db = new DatabaseSync(dbFile, { readOnly: true });
const hasBattles = db.prepare("SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = 'battles'").get();
const bossNames = new Set(hasBattles ? db.prepare('SELECT DISTINCT mob_name FROM battles WHERE boss = 1').all().map(r => String(r.mob_name)) : []);

// Features: first-wave pieces (sword heart yinyang peach drop star gold), cascade pieces, extra turn, first found.
const NF = 10, PK = [0, 1, 2, 3, 4, 5, 0x46];
const SHARED = [...PK.map(k => MOB_AI.piece[k]), MOB_AI.cascade, MOB_AI.extraTurn, MOB_AI.firstFound];
const tier = (level: number) => level <= 29 ? 'T1' : level <= 46 ? 'T2' : level <= 83 ? 'T3' : 'T4';
type Cand = { from: number[]; to: number[]; f: number[]; value: number; swords: number; extra: boolean };
type Choice = { feats: Float32Array; n: number; chosen: number };
type Group = { battles: number; moves: number; first: number; best: number; extraAvail: number; extraTaken: number; swordAvail: number;
  swordTaken: number; smartSum: number; smartN: number; levels: Set<number>; sample: Choice[]; seen: number };
const SAMPLE = 6000;
const groups = new Map<string, Group>();
const group = (k: string) => groups.get(k) ?? groups.set(k, { battles: 0, moves: 0, first: 0, best: 0, extraAvail: 0, extraTaken: 0,
  swordAvail: 0, swordTaken: 0, smartSum: 0, smartN: 0, levels: new Set(), sample: [], seen: 0 }).get(k)!;
const mana = new Map<string, { keys: string[]; h: Map<number, [number, number]> }>();

function candidates(b: number[]) {
  const out: Cand[] = [];
  for (let r = 0; r < N; r++) for (let c = 0; c < N; c++) for (const [dr, dc] of [[1, 0], [0, 1]]) {
    const r2 = r + dr, c2 = c + dc; if (r2 >= N || c2 >= N) continue;
    const i = r * N + c, j = r2 * N + c2;
    if (b[i] < 0 || b[j] < 0 || kind(b[i]) === kind(b[j])) continue;
    const t = b.slice(); swap(t, { from: [r, c], to: [r2, c2] });
    const first = findRuns(t).cells; if (!first.size) continue;
    const f = new Array(NF).fill(0);
    for (const k of first) { const p = PK.indexOf(kind(t[k])); if (p >= 0) f[p]++; }
    const o = settle(t, null), cleared = Object.values(o.cleared as Record<number, number>).reduce((a, n) => a + n, 0);
    f[7] = cleared - first.size; f[8] = o.extraTurn ? 1 : 0; f[9] = out.length ? 0 : 1;
    // The value of a move for "khôn": the useful pieces of its first wave, 10 more for an extra turn.
    out.push({ from: [r, c], to: [r2, c2], f, value: f[0] + f[1] + f[2] + f[3] + (o.extraTurn ? 10 : 0), swords: f[0], extra: !!o.extraTurn });
  }
  return out;
}
const same = (a: { from: number[]; to: number[] }, m: { from: number[]; to: number[] }) =>
  (a.from[0] === m.from[0] && a.from[1] === m.from[1] && a.to[0] === m.to[0] && a.to[1] === m.to[1]) ||
  (a.from[0] === m.to[0] && a.from[1] === m.to[1] && a.to[0] === m.from[0] && a.to[1] === m.from[1]);

let rows = 0, used = 0, desyncs = 0, mobMoves = 0;
const t0 = Date.now();
for (const row of db.prepare('SELECT packets FROM battle_data ORDER BY id').iterate()) {
  if (rows++ >= limit) break;
  let b; try { b = parseRecord(Buffer.from(row.packets as Uint8Array), 'db'); } catch { continue; }
  const mob = b.header.mob; if (!mob?.name) continue;
  const setupPacket = b.packets.find(p => p.op === 's2c/22'); if (!setupPacket) continue;
  let s; try { s = battleSetup(setupPacket.payload); } catch { continue; }
  const boss = bossNames.has(mob.name);
  const keys = [`mob:${mob.name}${boss ? ' [boss]' : ''}`, boss ? 'tier:boss' : `tier:${tier(mob.level)}`, 'all'];
  let board = [...s.board], mobS1 = 0, desync = false;
  const decisions: { cands: Cand[]; chosen: number }[] = [], turns: { s1: number; cast: boolean }[] = [];
  try {
    for (const p of b.packets) {
      let x: any, what: string;
      if (p.op === 's2c/19' || p.op === 's2c/20') { x = battleResult(new Reader(p.payload), p.op === 's2c/19' ? 19 : 20); what = x.move ? 'swap' : 'skill'; }
      else if (p.op === 's2c/21') { x = timeoutResult(new Reader(p.payload)); what = 'timer'; }
      else if (p.op === 's2c/44') { x = { ...battleItemResult(new Reader(p.payload)), cells: [], newBoard: undefined }; what = 'item'; }
      else continue;
      if (x.actor !== s.me && (what === 'swap' || what === 'skill')) {
        turns.push({ s1: mobS1, cast: what === 'skill' });
        if (what === 'swap' && board.every(v => v >= 0)) {
          const cands = candidates(board), chosen = cands.findIndex(c => same(c, x.move));
          if (chosen >= 0 && cands.length > 1) decisions.push({ cands, chosen });
        }
      }
      if (applyResult(board, x).desync) { desync = true; break; }
      if (x.newBoard) board = [...x.newBoard];
      for (const u of x.units ?? []) if (u.name !== s.me && u.s1 >= 0) mobS1 = u.s1;
    }
  } catch { desync = true; }
  if (desync) { desyncs++; continue; }
  used++;
  const m = mana.get(mob.name) ?? mana.set(mob.name, { keys, h: new Map() }).get(mob.name)!;
  for (const t of turns) { const e = m.h.get(t.s1) ?? m.h.set(t.s1, [0, 0]).get(t.s1)!; e[0]++; if (t.cast) e[1]++; }
  for (const k of keys) { const g = group(k); g.battles++; g.levels.add(mob.level); }
  for (const d of decisions) {
    mobMoves++;
    const c = d.cands[d.chosen], values = d.cands.map(x => x.value);
    const max = Math.max(...values), mean = values.reduce((a, v) => a + v, 0) / values.length;
    const anyExtra = d.cands.some(x => x.extra), anySword = d.cands.some(x => x.swords > 0);
    const feats = new Float32Array(d.cands.length * NF); d.cands.forEach((x, i) => x.f.forEach((v, j) => feats[i * NF + j] = v));
    const choice = { feats, n: d.cands.length, chosen: d.chosen };
    for (const k of keys) {
      const g = group(k);
      g.moves++; if (d.chosen === 0) g.first++; if (c.value === max) g.best++;
      if (anyExtra) { g.extraAvail++; if (c.extra) g.extraTaken++; }
      if (anySword) { g.swordAvail++; if (c.swords > 0) g.swordTaken++; }
      if (max > mean) { g.smartSum += (c.value - mean) / (max - mean); g.smartN++; }
      g.seen++;
      if (g.sample.length < SAMPLE) g.sample.push(choice);
      else { const r = Math.floor(Math.random() * g.seen); if (r < SAMPLE) g.sample[r] = choice; }
    }
  }
  if (rows % 10000 === 0) console.error(`${rows} battles, ${mobMoves} mob moves, ${Math.round((Date.now() - t0) / 1000)} s`);
}

const logLik = (sample: Choice[], w: number[]) => {
  let ll = 0;
  for (const s of sample) {
    const lg: number[] = [];
    for (let i = 0; i < s.n; i++) { let a = 0; for (let j = 0; j < NF; j++) a += s.feats[i * NF + j] * w[j]; lg.push(a); }
    const mx = Math.max(...lg); ll += lg[s.chosen] - mx - Math.log(lg.reduce((a, l) => a + Math.exp(l - mx), 0));
  }
  return ll / sample.length;
};
/** Conditional logit by Newton, a small ridge towards the shared weights. */
function fit(sample: Choice[]) {
  let w = SHARED.slice();
  for (let it = 0; it < 30; it++) {
    const g = new Array(NF).fill(0), H = Array.from({ length: NF }, () => new Array(NF).fill(0));
    for (const s of sample) {
      const lg: number[] = [];
      for (let i = 0; i < s.n; i++) { let a = 0; for (let j = 0; j < NF; j++) a += s.feats[i * NF + j] * w[j]; lg.push(a); }
      const mx = Math.max(...lg); let z = 0; const p = lg.map(l => { const e = Math.exp(l - mx); z += e; return e; }).map(e => e / z);
      const mean = new Array(NF).fill(0);
      for (let i = 0; i < s.n; i++) for (let j = 0; j < NF; j++) mean[j] += p[i] * s.feats[i * NF + j];
      for (let j = 0; j < NF; j++) g[j] += s.feats[s.chosen * NF + j] - mean[j];
      for (let i = 0; i < s.n; i++) for (let j = 0; j < NF; j++) {
        const dj = s.feats[i * NF + j] - mean[j]; if (!dj) continue;
        for (let k = 0; k < NF; k++) H[j][k] -= p[i] * dj * (s.feats[i * NF + k] - mean[k]);
      }
    }
    for (let j = 0; j < NF; j++) { g[j] -= w[j] - SHARED[j]; H[j][j] -= 1; }
    const A = H.map((r, i) => [...r.map(v => -v), g[i]]);
    for (let i = 0; i < NF; i++) {
      let piv = i; for (let r = i + 1; r < NF; r++) if (Math.abs(A[r][i]) > Math.abs(A[piv][i])) piv = r;
      [A[i], A[piv]] = [A[piv], A[i]]; const d = A[i][i] || 1e-9;
      for (let k = i; k <= NF; k++) A[i][k] /= d;
      for (let r = 0; r < NF; r++) if (r !== i) { const f = A[r][i]; for (let k = i; k <= NF; k++) A[r][k] -= f * A[i][k]; }
    }
    const step = A.map(r => r[NF]);
    w = w.map((v, j) => v + step[j]);
    if (Math.max(...step.map(Math.abs)) < 1e-4) break;
  }
  return w;
}

const cast = new Map<string, [number, number]>(), threshold: Record<string, number> = {};
for (const [name, m] of mana) {
  const casts: number[] = []; for (const [s1, [, c]] of m.h) for (let i = 0; i < c; i++) casts.push(s1);
  if (casts.length < 5) continue;
  casts.sort((a, b) => a - b); const thr = casts[Math.floor(casts.length * 0.05)]; threshold[name] = thr;
  let t = 0, c = 0; for (const [s1, [n, k]] of m.h) if (s1 >= thr) { t += n; c += k; }
  for (const key of m.keys) { const e = cast.get(key) ?? cast.set(key, [0, 0]).get(key)!; e[0] += t; e[1] += c; }
}
const pct = (a: number, b: number) => b ? Math.round(1000 * a / b) / 10 : null;
const out = [...groups].sort((a, b) => a[0] < b[0] ? -1 : 1).map(([key, g]) => {
  const w = g.sample.length >= 150 ? fit(g.sample) : undefined;
  const levels = [...g.levels].sort((a, b) => a - b), c = cast.get(key);
  return { key, battles: g.battles, levels: levels.length > 2 ? `${levels[0]}-${levels.at(-1)}` : levels.join(','), moves: g.moves,
    smart: pct(g.smartSum, g.smartN), best: pct(g.best, g.moves), firstFound: pct(g.first, g.moves),
    extraTaken: pct(g.extraTaken, g.extraAvail), swordTaken: pct(g.swordTaken, g.swordAvail), castWithMana: c ? pct(c[1], c[0]) : null,
    weights: w && { piece: w.slice(0, 7).map(v => +v.toFixed(3)), cascade: +w[7].toFixed(3), extraTurn: +w[8].toFixed(3), firstFound: +w[9].toFixed(3) },
    logLikGain: w && +(logLik(g.sample, w) - logLik(g.sample, SHARED)).toFixed(3) };
});
console.log(`${used} battles replayed (${desyncs} with a desync left out), ${mobMoves} mob swaps, ${Math.round((Date.now() - t0) / 1000)} s`);
console.table(out.map(({ weights, ...r }) => r));
if (outFile) { writeFileSync(outFile, JSON.stringify({ db: dbFile, battles: used, mobMoves, castThreshold: threshold, groups: out }, null, 1) + '\n'); console.log(`wrote ${outFile}`); }
