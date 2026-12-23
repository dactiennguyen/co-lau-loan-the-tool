// Tấm hình của mỗi loại quái đã đánh, cho tools/world-from-data.py: ghi data/mob-sprites.json (gốc repo).
//   node --experimental-strip-types game-server/tools/sprites-from-battles.ts [thư mục trận | cllt.db ...] [--out=file.json]
// Không đưa nguồn thì đọc captures/battles, app/cllt.db. Tấm là i32 sau cấp trong khối quái của s2c/22 (mobBlock,
// docs/app/events/07-auto-battle.md#s2c22-641-byte): hình trận N, hình đi trên bản đồ N + 8. Tên ra hai tấm thì bỏ
// (đọc nhầm) và in ra.
import { existsSync, statSync, writeFileSync } from 'node:fs';
const repo = new URL('../..', import.meta.url).pathname;
const { battlesIn, battlesInDb, mobIdOf } = await import(`${repo}src/battle/battle-data.ts`);
const { mobBlock } = await import(`${repo}src/battle/battle.ts`);
const args = process.argv.slice(2).filter(a => !a.startsWith('--out='));
const out = process.argv.slice(2).find(a => a.startsWith('--out='))?.slice(6) ?? `${repo}data/mob-sprites.json`;
const sources = args.length ? args : [`${repo}captures/battles`, `${repo}app/cllt.db`];
const seen = new Map<string, Map<number, number>>();
for (const source of sources.filter(s => existsSync(s))) {
  const battles = statSync(source).isDirectory() ? battlesIn(source) : await battlesInDb(source);
  for (const b of battles) {
    const setup = b.packets.find((p: any) => p.op === 's2c/22')?.payload;
    const id = setup && (b.header.mob?.id ?? mobIdOf(setup));
    const mob = setup && id ? mobBlock(setup, id) : undefined;
    if (!mob?.name || !(mob.sprite > 0)) continue;
    const m = seen.get(mob.name) ?? seen.set(mob.name, new Map()).get(mob.name)!;
    m.set(mob.sprite, (m.get(mob.sprite) ?? 0) + 1);
  }
}
const twice = [...seen].filter(([, m]) => m.size > 1);
for (const [name, m] of twice) console.error(`${name}: hai tấm ${[...m.keys()].join(', ')}, bỏ`);
const sprites = Object.fromEntries([...seen].filter(([, m]) => m.size === 1).sort(([a], [b]) => a.localeCompare(b, 'vi'))
  .map(([name, m]) => [name, { sprite: [...m.keys()][0], battles: [...m.values()][0] }]));
writeFileSync(out, JSON.stringify({ source: `${sources.map(s => s.replace(repo, '')).join(', ')}; game-server/tools/sprites-from-battles.ts`, sprites }, null, 1) + '\n');
console.log(`${Object.keys(sprites).length} loại quái -> ${out.replace(repo, '')}`);
