import { createWriteStream } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { runClient } from '../net/client.ts';
import { QuestBot, statPlan } from '../bot/quest.ts';
import { envConnection } from '../net/env.ts';
import { STRATEGIES } from '../battle/battle.ts';
import { Items } from '../protocol/items.ts';
import { humanPace } from '../net/human.ts';

// Logs in directly (CLLT_USERNAME/CLLT_PASSWORD from .env) and plays the current main quest.
// The account must not be online on another device: the server then answers s2c/0 and refuses the login.
const connection = envConnection();
const arg = (name: string) => process.argv.find(a => a.startsWith(`--${name}=`))?.slice(name.length + 3);
const trace = process.env.CLLT_TRACE ? createWriteStream(process.env.CLLT_TRACE) : undefined;
// Printed elsewhere by the bot, or too frequent to read; CLLT_TRACE still keeps every packet.
const quiet = new Set(['s2c/1263', 's2c/30', 's2c/1262', 's2c/1253', 's2c/1', 'c2s/1', 's2c/1166', 's2c/1167', 's2c/1170', 's2c/1182', 's2c/1183', 's2c/1212', 's2c/45',
  'c2s/15', 'c2s/1178', 's2c/22', 'c2s/18', 's2c/18', 's2c/24', 'c2s/14', 'c2s/19', 's2c/19', 's2c/20', 's2c/10', 's2c/36', 's2c/1214', 's2c/1205', 's2c/1261', 's2c/46', 's2c/1187', 's2c/1201', 's2c/1177', 's2c/13', 'c2s/13', 's2c/11', 'c2s/11', 's2c/43', 'c2s/43']);
const show = (e: Record<string, unknown>) => console.log(JSON.stringify(e));

// Every own turn is chosen among the swaps, the learnt skills (s2c/30 and their levels) and the potions of the bag by
// bestAction (07-auto-battle.md#chọn-hành-động). --skills=none plays swaps only, --skills=4000,4001 only those skills;
// --skill=1000:25 is the older form for one skill. --potions=<HP> lets it use a potion when that beats every other action
// by this much HP (300: only when the mob could end the battle; default none). After a won battle it picks up its own
// drops with c2s/1188 (13-drops-items.md#c2s-1188); --no-pickup leaves them.
const [skillId, skillCost] = (arg('skill') ?? '').split(':').map(Number);
const skill = skillId ? { id: skillId, cost: skillCost || 25 } : undefined;
const skillsArg = arg('skills'), skills = skillsArg === undefined || skillsArg === 'auto' ? 'auto' as const : skillsArg === 'none' ? 'none' as const : skillsArg.split(',').map(Number);
if (Array.isArray(skills) && skills.some(id => !Number.isInteger(id))) throw new Error('--skills must be auto, none or skill ids like 4000,4001');
const potionCost = arg('potions') === undefined ? undefined : Number(arg('potions'));
if (potionCost !== undefined && !(potionCost >= 0)) throw new Error('--potions must be a number of HP, such as 300');
// --goal=kill (default: end battles fast) or --goal=exp (collect stars, drops and gold), the Q20 search; --goal=win and
// --goal=farm are the same goals with the mob as it really plays and a look past an extra turn (07-auto-battle.md#thuật-toán-v2).
const goal = (arg('goal') ?? 'kill') as keyof typeof STRATEGIES;
if (!STRATEGIES[goal]) throw new Error('--goal must be kill, exp, win or farm');
// Every battle goes to captures/battles/<day>/<time>-<character>-<mob>.jsonl.gz (battle-record.ts, 07-auto-battle.md#ghi-trận);
// --record=<dir> puts the files elsewhere, --no-record keeps none. The header of each file names the commit and the goal.
const commit = (() => { try { return execFileSync('git', ['rev-parse', '--short', 'HEAD'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim(); } catch { return undefined; } })();
const record = process.argv.includes('--no-record') ? undefined : { dir: arg('record') ?? 'captures/battles', tags: { bot: 'ts', commit, goal } };
// --stats=auto, --stats=than or --stats=cuong:3,than:1 spends the potential points (c2s/10) by those weights.
const stats = arg('stats') === undefined ? undefined : statPlan(arg('stats')!);
const bot = new QuestBot({ maxFights: Number(arg('fights') ?? 3), minHpRatio: Number(arg('min-hp') ?? 0), grind: arg('grind'), skill, skills, potionCost, strategy: STRATEGIES[goal],
  timedMoveMs: Number(arg('move-ms') ?? 1000), restMs: Number(arg('rest-ms') ?? 3000), farm: arg('farm'),
  // --alias="Lão Thỏ Tinh=Thỏ Tím;A=B": the map's name for the mob of a quest step.
  alias: arg('alias') === undefined ? undefined : Object.fromEntries(arg('alias')!.split(';').map(x => x.split('=').map(v => v.trim()) as [string, string])),
  maxLosses: Number(arg('max-losses') ?? 1), atlas: arg('atlas') ?? 'data/maps.json', once: process.argv.includes('--once'),
  surrenderAfter: arg('surrender-after') === undefined ? undefined : Number(arg('surrender-after')), stats, items: Items.load(), pickup: !process.argv.includes('--no-pickup'), record, log: show,
  // The gaps of the game 1.1.1 (human.ts): the map reloaded after each battle, the battle and NPC answers not instant.
  human: humanPace() });
const result = await runClient({
  ...connection, mode: 'world', session: bot, hexBytes: trace ? 65536 : 128,
  log: e => {
    trace?.write(JSON.stringify(e) + '\n');
    const name = String(e.event);
    if (e.event === 'failed' || e.event === 'world_initialization_received' || (/^[cs]2c\//.test(name) && !quiet.has(name))) show({ ...e, payloadHex: undefined });
  },
});
show({ kind: 'summary', event: 'quest_run_result', ok: result.ok, state: result.state, diagnostic: result.diagnostic, fights: bot.fights, wins: bot.wins, losses: bot.losses, picked: bot.picked });
trace?.end();
if (!result.ok) process.exitCode = 1;
