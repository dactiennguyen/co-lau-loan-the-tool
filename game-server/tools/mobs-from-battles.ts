// Chỉ số quái đo trên các trận đã ghi, cho tools/world-from-data.py: ghi data/mobs.json (gốc repo).
//   node --experimental-strip-types game-server/tools/mobs-from-battles.ts [cllt.db | thư mục trận ...] [--out=file.json]
// Thư mục: file trận của bot TS (captures/battles/<ngày>, battle-record.ts) và trace. --out: ghi chỗ khác data/mobs.json.
// Mỗi loại quái (theo tên): cấp, HP tối đa, hệ (khối quái của s2c/22, giá trị hay gặp nhất); Tấn công và P.Thủ từ đòn
// kiếm hai bên trong các nước đổi viên không nộ đầy, theo công thức đòn 3 kiếm của server (docs/app/events/
// 07-auto-battle.md#công-thức-theo-chỉ-số): Tấn công = H × (200 + P.Thủ mình) / (200 × (1 − 0,0175 × chênh cấp)),
// P.Thủ = 200 × (Tấn công mình × (1 + 0,0175 × chênh cấp) / H − 1); lấy trung vị, gộp các file theo số mẫu.
import { DatabaseSync } from 'node:sqlite';
import { statSync, writeFileSync } from 'node:fs';
const repo = new URL('../..', import.meta.url).pathname;
const { parseRecord, replay, battlesIn } = await import(`${repo}src/battle/battle-data.ts`);
const args = process.argv.slice(2).filter(a => !a.startsWith('--out='));
const out = process.argv.slice(2).find(a => a.startsWith('--out='))?.slice(6) ?? `${repo}data/mobs.json`;
const dbs = args.length ? args : [`${repo}captures/f3-2026-11-23/data/cllt.db`, `${repo}app/cllt.db`];
function* battles(file: string): Generator<any> {
  if (statSync(file).isDirectory()) { yield* battlesIn(file); return; }
  const db = new DatabaseSync(file, { readOnly: true });
  for (const r of db.prepare('SELECT packets FROM battle_data ORDER BY id').iterate() as any) {
    try { yield parseRecord(Buffer.from(r.packets as Uint8Array), 'x'); } catch { /* trận hỏng */ }
  }
}
type Acc = { n: number; lv: Record<string, number>; hp: Record<string, number>; el: Record<string, number>; atk: number[]; def: number[] };
const all: Record<string, Acc> = {};
const bump = (o: Record<string, number>, k: unknown) => { o[String(k)] = (o[String(k)] ?? 0) + 1; };
for (const file of dbs) {
  for (const b of battles(file)) {
    try {
      const h = b.header; const name = h?.mob?.name; if (!name) continue;
      const o = all[name] ??= { n: 0, lv: {}, hp: {}, el: {}, atk: [], def: [] };
      o.n++; bump(o.lv, h.mob.level); bump(o.hp, h.mob.maxHp); bump(o.el, h.mob.element);
      const x = replay(b); if (!x || x.desyncs) continue;
      const [A, D] = h.combat ?? []; const gap = h.level - h.mob.level;
      const hp: any = { me: h.hp, mob: h.mob.hp }, rage: any = { me: 0, mob: 0 };
      for (const m of x.moves) {
        const pre = { ...hp }, preR = { ...rage };
        for (const u of m.units) { if (u[2] >= 0) hp[u[0]] = u[2]; if (u[4] >= 0) rage[u[0]] = u[4]; }
        const sw = m.cleared[0] ?? 0; if (m.kind !== 'swap' || !sw) continue;
        const foe = m.actor === 'me' ? 'mob' : 'me'; const dmg = pre[foe] - hp[foe];
        if (!(dmg > 0) || preR[m.actor] >= 100) continue;
        const H = 3 * dmg / sw;
        if (m.actor === 'mob' && D !== undefined) o.atk.push(H * (200 + D) / (200 * Math.max(0.1, 1 - 0.0175 * gap)));
        if (m.actor === 'me' && A) o.def.push(200 * (A * Math.max(0.1, 1 + 0.0175 * gap) / H - 1));
      }
    } catch { /* trận hỏng */ }
  }
}
const mode = (o: Record<string, number>) => Number(Object.entries(o).sort((a, b) => b[1] - a[1])[0][0]);
const med = (a: number[]) => { const s = [...a].sort((x, y) => x - y); return s.length ? Math.round(s[Math.floor(s.length / 2)]) : null; };
const mobs = Object.fromEntries(Object.entries(all).sort().map(([k, o]) => [k, {
  battles: o.n, level: mode(o.lv), hp: mode(o.hp), element: mode(o.el), attack: med(o.atk), attackHits: o.atk.length, defense: med(o.def), defenseHits: o.def.length,
}]));
writeFileSync(out, JSON.stringify({ source: 'battle_data of cllt.db (F3 23/11 and app); game-server/tools/mobs-from-battles.ts', mobs }, null, 1) + '\n');
console.log(`${Object.keys(mobs).length} loại quái -> ${out}`);
