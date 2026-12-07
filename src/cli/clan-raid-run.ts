// Đánh phỉ của sứ quân (Doanh Trại M26, docs/app/events/23-danh-phi.md): a live session driven by hand. It logs in
// (CLLT_USERNAME / CLLT_PASSWORD from the shell or .env), writes every c2s and s2c packet in full to
// <dir>/packets-<time>.jsonl, prints what it can read of each to stdout, then runs the commands appended to <dir>/cmd.txt
// one line at a time. Nothing happens on its own except what the game does by itself: the map and mobs asked after a map
// change, a battle that opens is played (BattleRunner, the v3 bestAction with the learnt skills and the bag's potions),
// own drops picked up after a won battle, and with `auto` the next mob challenged after the map reload.
//
//   CLLT_RAID_DIR=captures/clan-raid-2026-12-07 node --experimental-strip-types src/cli/clan-raid-run.ts
//
// Commands (cmd.txt):
//   q <hex>            c2s/1265 with these bytes (q 00 = sứ quân của mình, q 17 Hoạt động, q 1a Binh pháp …)
//   raw <op> <hex>     any packet
//   npc <id>           c2s/13 (map stood in, id): an NPC's menu, or a portal
//   opt <n>            c2s/57 (n, map, last NPC): a line of the last menu
//   mobs               c2s/43 for the map stood in
//   reload             c2s/11 (map, zone, index) then c2s/43, as after a battle
//   fight <mobId>      challenge one mob (c2s/1178 for a boss of s2c/1177, else c2s/15)
//   auto <n>           challenge up to n mobs of the map one after the other; stops on a loss
//   stop               stops auto after the battle in progress
//   use <slot>         c2s/84: use the item of a bag slot outside battle
//   mail               c2s/1215: the mailbox (read only)
//   open <mailId>      c2s/1216: read one mail
//   take <mailId>      c2s/1217: take the gift of one mail, only a "Thưởng Tiễu phỉ" from "Hệ Thống" that was opened in
//                      this session (DP2). There is no command for Xóa or Xóa hết (c2s/1219, c2s/1221).
//   status             HP, map, mobs, potions, money
//   quit               closes the session
// The login password is never written: c2s/4 is redacted by the client.
import { appendFileSync, existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { runClient, type SessionApi } from '../net/client.ts';
import { envConnection } from '../net/env.ts';
import { humanPace, HUMAN } from '../net/human.ts';
import { buildRequest } from '../protocol/events.ts';
import { Reader, Writer, characterPrefix, characterProfile, characterSkills } from '../protocol/protocol.ts';
import { mapData, mapEntities, mapBoss, mapChange, MapLoads, npcMenu, notice, characterStats, skillTable, inventory, bagAfter, slotLeft,
  characterExtra, currencies, groundDrop, type Mob, type Skill } from '../protocol/world.ts';
import { battleSetup, mobBlock, STRATEGIES } from '../battle/battle.ts';
import { BattleRunner, type BattleEnd } from '../battle/battle-runner.ts';
import { learntSkills, POTIONS } from '../battle/battle-actions.ts';
import { BattleRecorder } from '../bot/battle-record.ts';
import { Items } from '../protocol/items.ts';
import { mailList, mailBody, mailAck, newMail } from '../protocol/mail.ts';

const dir = process.env.CLLT_RAID_DIR ?? 'captures/clan-raid-2026-12-07';
mkdirSync(dir, { recursive: true });
const stamp = new Date().toISOString().replace(/[-:]/g, '').slice(0, 15);
const packetsFile = join(dir, `packets-${stamp}.jsonl`), cmdFile = join(dir, 'cmd.txt');
if (!existsSync(cmdFile)) writeFileSync(cmdFile, '');
const cmdStart = readFileSync(cmdFile, 'utf8').split('\n').length - 1;

const human = humanPace();
const items = (() => { try { return Items.load(); } catch { return undefined; } })();
const show = (event: string, fields: Record<string, unknown> = {}) => console.log(JSON.stringify({ t: new Date().toISOString().slice(11, 23), event, ...fields }));
const i64 = (r: Reader) => Number(r.take(8).readBigInt64BE());
const i16 = (r: Reader) => r.take(2).readInt16BE();
const left = (r: Reader) => r.data.length - r.offset;
// Printed only as a count: heartbeats, positions, other players moving.
const QUIET = new Set([1, 1262, 1253, 1167, 1170, 1169, 1263, 1212, 18, 19, 20, 21, 24, 14, 44]);

/** s2c/1265 (22-su-quan.md#s2c1265-trả-lời): head, and the bodies this probe needs to read live. */
function faction(payload: Buffer) {
  const r = new Reader(payload), cmd = r.u8(), result = r.u8(), message = r.string(), out: Record<string, unknown> = { cmd, cmdHex: cmd.toString(16), result, message };
  if (result !== 0) return out;
  try {
    if ([0, 3, 4, 5, 10, 14, 15, 16, 17, 18, 19, 20, 21, 101].includes(cmd)) {
      const b = r.u8(); out.has = b;
      if (b === 1) Object.assign(out, { id: r.i32(), name: r.string(), flag: r.u8(), level: r.u8(), i: r.u8(), prestige: i64(r), prestigeNext: i64(r),
        grain: i64(r), grainNext: i64(r), members: r.u8(), maxMembers: r.u8(), p: r.u8(), q: r.u8(), upkeep: r.i32(), short: r.u8(), disbanding: r.u8(),
        u: i64(r), notice: r.string(), accept: r.u8(), minLevel: i16(r), leaderId: r.i32(), leader: r.string(), rank: r.u8(), joined: i64(r),
        meritWeek: r.i32(), meritTotal: i64(r), donated: r.u8(), donateMax: r.u8(), G: i16(r) });
    } else if (cmd === 23 || cmd === 24) {
      // In sqg the round has no bool of its own: e is it (DP1, 23-danh-phi.md#khởi-binh).
      const a = [r.u8(), r.u8(), r.u8(), r.u8()], e = r.u8();
      out.abcd = a; out.round = e ? roundBody(r) : null;
      out.goals = Array.from({ length: r.u8() }, () => ({ id: r.u8(), progress: i64(r), target: i64(r), mine: i64(r) }));
    } else if (cmd === 25 || cmd === 103) out.round = round(r);
  } catch (error) { out.decodeError = (error as Error).message; }
  out.unread = left(r);
  return out;
}
/** sqz: the round in progress (lệnh 25, 103): bool, then the body. */
function round(r: Reader) {
  const e = r.u8();
  return e ? { active: e, ...roundBody(r) } : { active: 0 };
}
/** kind 0 Tiễu phỉ / 1 Phỉ tướng, the pass (ải), mobs left and of the pass, when the round ends (ms), own battles and
 * the most a player may fight in one round, who started it (23-danh-phi.md#sqz-lượt-đang-diễn-ra). */
function roundBody(r: Reader) {
  return { kind: r.u8(), pass: r.u8(), mobsLeft: r.i32(), mobs: r.i32(), endsAt: new Date(i64(r)).toISOString(), battles: r.u8(), maxBattles: r.u8(), by: r.string() };
}
/** s2c/1266: the clan channel. */
function clanChat(payload: Buffer) {
  const r = new Reader(payload), a = r.u8(), lines = [];
  for (let n = r.u8(); n > 0; n--) lines.push({ at: new Date(i64(r)).toISOString(), id: r.i32(), name: r.string(), rank: r.u8(), text: r.string() });
  return { a, lines };
}

class Probe {
  api?: SessionApi;
  mapId = ''; zone = 0; mobs: Mob[] = []; bosses = new Set<string>(); places: { id: number; name: string; type: number }[] = [];
  hp = 0; maxHp = 0; level = 0; attack?: number;
  skills: Skill[] = []; skillLevels = new Map<number, number>();
  bag: { slot: number; itemId: number; quantity: number }[] = [];
  money?: { xu: number; xuKhoa: number; luong: number };
  maps = new MapLoads();
  lastNpc?: number; entering = false;
  battle?: BattleRunner; target?: Mob; memory = new Map<string, [number, number]>();
  auto = 0; wins = 0; losses = 0;
  /** Mails opened in this session (s2c/1216): only these may be taken, and only the raid reward. */
  opened = new Map<number, { title: string; sender: string; taken: boolean }>();
  private drops: { uuid: string; name: string; at: number }[] = []; private lootUntil = 0;
  private recorder = new BattleRecorder(join(dir, 'battles'), r => show('battle_record', r as Record<string, unknown>));
  private timer?: ReturnType<typeof setTimeout>;

  send(op: number, payload: Uint8Array) { this.api?.send(op, payload); this.recorder.packet('c2s', op, payload); }
  after(ms: number, then: () => void) { clearTimeout(this.timer); this.timer = setTimeout(then, ms); }

  onPacket(op: number, payload: Buffer) {
    this.maps.on(op, payload);
    if (op !== 22) this.recorder.packet('s2c', op, payload);
    try { this.handle(op, payload); } catch (error) { show('parse_error', { op, reason: (error as Error).message, hex: payload.subarray(0, 200).toString('hex') }); }
  }

  private handle(op: number, payload: Buffer) {
    if (this.battle?.onPacket(op, payload)) return;
    switch (op) {
      case 9: {
        const c = characterPrefix(payload); this.hp = c.hp; this.maxHp = c.maxHp; this.level = c.level;
        try {
          const p = characterProfile(payload); this.attack = p.combat[0];
          this.skillLevels = new Map(characterSkills(payload).map(k => [k.id, k.level]));
          show('character', { name: c.name, level: c.level, hp: `${c.hp}/${c.maxHp}`, exp: p.exp, levelExp: p.levelExp, coin: p.coin, combat: p.combat, statPoints: p.statPoints, skillPoints: p.skillPoints });
        } catch (error) { show('character', { name: c.name, level: c.level, hp: `${c.hp}/${c.maxHp}`, profileError: (error as Error).message }); }
        return;
      }
      case 30: this.skills = skillTable(payload).skills; show('skill_table', { skills: this.skills.map(k => `${k.id} ${k.name} ${this.skillLevels.get(k.id) ?? 0}`) }); return;
      case 42: try { this.bag = characterExtra(payload).items.map(i => ({ slot: i.slot, itemId: i.itemId, quantity: i.quantity })); show('bag', { count: this.bag.length, potions: this.potions() }); } catch (error) { show('bag_error', { reason: (error as Error).message }); } return;
      case 1187: {
        const b = inventory(payload);
        this.bag = bagAfter(this.bag, { ...b, items: b.items.map(i => ({ slot: i.slot, itemId: i.itemId, quantity: i.quantity })) });
        show('inventory', { kind: b.kind, left: b.left, items: b.kind === 4 || b.items.length < 6 ? b.items.map(i => items?.describe(i) ?? `#${i.itemId} ×${i.quantity}`) : `${b.items.length} món` });
        return;
      }
      case 83: { const r = new Reader(payload); this.bag = slotLeft(this.bag, { slot: r.i32(), quantity: r.i32() }); show('bag_slot', { potions: this.potions() }); return; }
      case 46: { const m = currencies(payload); this.money = { xu: m.xu, xuKhoa: m.xuKhoa, luong: m.luong }; show('money', { label: m.label, ...this.money }); return; }
      case 10: {
        const s = characterStats(new Reader(payload));
        if (s.hp !== undefined) { this.hp = s.hp; this.maxHp = s.maxHp!; }
        if (s.level !== undefined) this.level = s.level;
        show('stats', { kind: s.kind, ...(s.hp !== undefined ? { hp: `${s.hp}/${s.maxHp}`, exp: s.exp, levelExp: s.levelExp, coin: s.coin, extra: s.extra } : {}), ...(s.level !== undefined ? { level: s.level } : {}) });
        return;
      }
      case 13: {
        const c = mapChange(payload); show('map_change', c as Record<string, unknown>);
        this.entering = true;
        this.after(human.ms(HUMAN.mapAfterPortal), () => this.send(11, buildRequest(11, this.maps.request(c.mapId, c.zone))));
        return;
      }
      case 11: {
        if (payload[0] !== 1) { show('map_other', { len: payload.length }); return; }
        const d = mapData(payload); this.mapId = d.mapId; this.zone = d.area; this.places = d.places;
        const file = join(dir, `${d.mapId}.bin`); if (!existsSync(file)) writeFileSync(file, payload);
        show('map', { mapId: d.mapId, name: d.name, zone: d.area, at: [d.x, d.y], size: [d.dimension1, d.dimension2], bytes: payload.length, head: d.head, tail: d.tail,
          places: d.places.map(p => `${p.type === 2 ? 'npc' : p.type === 0 ? 'portal' : `t${p.type}`} ${p.id} ${p.name} (${p.x},${p.y} ${p.w}x${p.h} f${p.flag} ${p.p} ${p.q})`) });
        if (this.entering) { this.entering = false; this.after(human.ms(HUMAN.entitiesAfterMap), () => this.send(43, buildRequest(43, { mapId: d.mapId }))); }
        return;
      }
      case 43: {
        const d = mapEntities(payload); this.mobs = d.mobs;
        show('mobs', { mapId: d.mapId, field: d.field, mobs: d.mobs.map(m => `${m.id} ${m.name} cấp ${m.level}`), raw: d.mobs.slice(0, 3) });
        if (this.auto > 0 && !this.battle) this.after(human.ms(HUMAN.challengeAfterEntities), () => this.next());
        return;
      }
      case 1177: {
        const b = mapBoss(payload);
        if ('gone' in b) { show('boss_gone', { id: b.gone }); this.mobs = this.mobs.filter(m => m.id !== b.gone); return; }
        this.bosses.add(b.mob.id); if (!this.mobs.some(m => m.id === b.mob.id)) this.mobs.push(b.mob);
        show('boss', { id: b.mob.id, name: b.mob.name, level: b.mob.level, tile: b.tile, state: b.state, raw: b.mob });
        return;
      }
      case 57: { const m = npcMenu(payload); show('npc_menu', { npc: m.npc, text: m.text, options: m.options.map(o => `${o.option} ${o.label}`) }); return; }
      case 0: { const r = new Reader(payload); show('server_message', { flag: r.u8(), text: r.string() }); return; }
      case 1256: show('notice', notice(payload)); return;
      case 1265: show('faction', { ...faction(payload), bytes: payload.length, hex: payload.subarray(0, 400).toString('hex') }); return;
      case 1266: try { show('clan_chat', clanChat(payload)); } catch { show('clan_chat_hex', { hex: payload.toString('hex') }); } return;
      case 1182: {
        const g = groundDrop(payload), now = Date.now(), drop = { uuid: g.uuid, name: items?.describe(g) ?? `#${g.itemId} ×${g.quantity}`, at: now };
        this.drops = [...this.drops.filter(d => now - d.at < 2000), drop];
        show('drop', { item: drop.name, mapId: g.mapId });
        if (now < this.lootUntil) this.pick(drop);
        return;
      }
      case 1283: {
        const kind = payload[0];
        if (kind === 0) {
          const r = new Reader(payload); r.u8(); const id = r.i32(), seconds = i16(r), tries = r.u8(), png = r.bytes();
          const file = join(dir, `captcha-${stamp}-${id >>> 0}.png`); writeFileSync(file, png);
          show('captcha', { id, seconds, tries, file });
        } else show('captcha_packet', { kind, hex: payload.subarray(0, 120).toString('hex') });
        return;
      }
      case 1215: { const m = mailList(payload); show('mailbox', { count: m.mails.length, mails: m.mails.map(x => `${x.id} "${x.title}" ${x.sender} đọc ${+x.read} quà ${+x.gift} nhận ${+x.taken}`) }); return; }
      case 1222: show('mail_new', newMail(payload) as unknown as Record<string, unknown>); return;
      case 1216: {
        const b = mailBody(payload); this.opened.set(b.id, { title: b.title, sender: b.sender, taken: b.taken });
        show('mail_body', { id: b.id, title: b.title, body: b.body, sender: b.sender, taken: b.taken,
          items: b.items.map(i => ({ itemId: i.itemId, quantity: i.quantity, name: items?.describe(i) ?? `#${i.itemId}`, raw: i })) });
        return;
      }
      case 1217: show('mail_taken', mailAck(payload, 1217)); return;
      case 22: this.onSetup(payload); return;
      case 36: if (this.battle) { show('battle_cancelled', { hex: payload.toString('hex') }); this.recorder.end({ cancelled: true }); this.battle = undefined; } return;
      case 1214: return;
      default:
        if (!QUIET.has(op)) show(`s2c/${op}`, { bytes: payload.length, hex: payload.subarray(0, 160).toString('hex') });
    }
  }

  potions() { return this.bag.filter(i => POTIONS[i.itemId] && i.quantity > 0).map(p => `${POTIONS[p.itemId].name} ×${p.quantity} (ô ${p.slot})`); }

  private onSetup(payload: Buffer) {
    clearTimeout(this.timer);
    const s = battleSetup(payload), mobId = this.mobs.find(m => payload.includes(new Writer().string(m.id).build()))?.id ?? this.target?.id ?? '?';
    const mob = mobBlock(payload, mobId);
    this.hp = s.hp; this.maxHp = s.maxHp;
    const skills = learntSkills(this.skills, this.skillLevels), potions = this.bag.filter(i => POTIONS[i.itemId] && i.quantity > 0);
    show('battle_setup', { uuid: s.uuid, mobId, me: s.me, hp: `${s.hp}/${s.maxHp}`, mob: mob && `${mob.name} cấp ${mob.level} ${mob.hp}/${mob.maxHp}`, skills: skills.map(k => `${k.id} ${k.name}`), potions: this.potions() });
    this.recorder.start(`${s.me} ${mob?.name ?? mobId}`, { bot: 'ts', probe: 'clan-raid', character: s.me, level: this.level, hp: s.hp, maxHp: s.maxHp, map: this.mapId, zone: this.zone, mob });
    this.recorder.packet('s2c', 22, payload);
    this.battle = new BattleRunner(s, mobId, {
      send: (o, p) => this.send(o, p),
      log: (event, fields) => { if (event !== 'move' && event !== 'choice') show(`battle_${event}`, fields ?? {}); },
      note: (event, fields) => this.recorder.note(event, fields),
      onEnd: end => this.onEnd(end),
      strategy: STRATEGIES.win, mob, memory: this.memory, skills, potions, potionCost: 300,
      stats: this.attack === undefined ? undefined : { attack: this.attack, level: this.level }, human,
    });
    this.battle.start();
  }

  private onEnd(end: BattleEnd) {
    if (end.won) this.wins++; else this.losses++;
    this.hp = end.hp;
    show('battle_end', { ...end, wins: this.wins, losses: this.losses });
    this.recorder.end({ ...end });
    this.battle = undefined;
    if (end.won) { const now = Date.now(); this.lootUntil = now + 300; for (const d of this.drops) if (now - d.at <= 300) this.pick(d); }
    if (!end.won && this.auto) { show('auto_stopped', { reason: 'thua trận' }); this.auto = 0; }
    // The game reloads the map after every battle (05-battle.md#sau-trận).
    this.after(human.ms(HUMAN.reloadAfterBattle), () => this.reload());
  }

  reload() {
    this.entering = true;
    this.send(11, buildRequest(11, this.maps.request(this.mapId, this.zone)));
  }

  private pick(drop: { uuid: string; name: string }) {
    show('pickup', { item: drop.name });
    setTimeout(() => this.send(1188, buildRequest(1188, { uuid: drop.uuid })), 200 + Math.random() * 300);
  }

  fight(mobId: string) {
    const mob = this.mobs.find(m => m.id === mobId);
    if (!mob) return show('no_such_mob', { mobId, mobs: this.mobs.map(m => m.id) });
    this.target = mob;
    const opcode = this.bosses.has(mob.id) ? 1178 : 15;
    show('challenge', { opcode, mobId: mob.id, name: mob.name, level: mob.level, hp: `${this.hp}/${this.maxHp}` });
    this.send(opcode, buildRequest(opcode, { mobId: mob.id }));
  }

  /** auto: the next mob of the map, while some are left. */
  next() {
    if (!this.auto || this.battle) return;
    const mob = this.mobs[0];
    if (!mob) { show('auto_stopped', { reason: 'hết quái trong map' }); this.auto = 0; return; }
    this.auto--;
    this.fight(mob.id);
  }

  run(line: string) {
    const [cmd, ...args] = line.trim().split(/\s+/);
    if (!cmd || cmd.startsWith('#')) return;
    show('command', { line });
    const hex = (s = '') => Buffer.from(s.replace(/[^0-9a-f]/gi, ''), 'hex');
    switch (cmd) {
      case 'q': return this.send(1265, hex(args.join('')));
      case 'raw': return this.send(Number(args[0]), hex(args.slice(1).join('')));
      case 'npc': this.lastNpc = Number(args[0]); return this.send(13, buildRequest(13, { mapId: this.mapId, npcId: this.lastNpc }));
      case 'opt': return this.send(57, buildRequest(57, { option: Number(args[0]), mapId: this.mapId, npcId: Number(args[1] ?? this.lastNpc) }));
      case 'mobs': return this.send(43, buildRequest(43, { mapId: this.mapId }));
      case 'reload': return this.reload();
      case 'fight': return this.fight(args[0]);
      case 'auto': this.auto = Number(args[0] ?? 1); return this.next();
      case 'stop': this.auto = 0; return show('auto_stopped', { reason: 'lệnh stop' });
      case 'use': return this.send(84, buildRequest(84, { slot: Number(args[0]) }));
      case 'mail': return this.send(1215, buildRequest(1215));
      case 'open': return this.send(1216, buildRequest(1216, { mailId: Number(args[0]) }));
      case 'take': {
        const id = Number(args[0]), m = this.opened.get(id);
        if (!m || m.title !== 'Thưởng Tiễu phỉ' || m.sender !== 'Hệ Thống' || m.taken) return show('take_refused', { id, mail: m });
        return this.send(1217, buildRequest(1217, { mailId: id }));
      }
      case 'bag': return show('bag_now', { capacity: this.bag.length, items: this.bag.map(i => `${i.slot}: ${items?.describe(i) ?? `#${i.itemId}`} ×${i.quantity}`) });
      case 'status': return show('status', { mapId: this.mapId, zone: this.zone, hp: `${this.hp}/${this.maxHp}`, level: this.level, battle: !!this.battle, auto: this.auto,
        mobs: this.mobs.map(m => `${m.id} ${m.name} ${m.level}`), potions: this.potions(), money: this.money, bag: this.bag.length });
      case 'quit': show('quit'); setTimeout(() => this.api?.close(), 500); return;
      default: show('unknown_command', { line });
    }
  }
}

const probe = new Probe();
let done = 0;
function poll() {
  const lines = readFileSync(cmdFile, 'utf8').split('\n');
  for (let i = cmdStart + done; i < lines.length - 1; i++, done++) probe.run(lines[i]);
}

const result = await runClient({
  ...envConnection(), mode: 'world', hexBytes: 1 << 22, human,
  log: e => {
    if (e.kind === 'send' || e.kind === 'receive') {
      appendFileSync(packetsFile, JSON.stringify({ t: Date.now(), dir: e.direction, op: e.opcode, len: e.payloadBytes, ...(e.redacted ? { redacted: true } : { hex: e.payloadHex }) }) + '\n');
      return;
    }
    if (e.event === 'failed' || e.event === 'server_message' || e.event === 'world_initialization_received' || e.event === 'schema_warning')
      show(`client_${e.event}`, { ...e, payloadHex: undefined });
  },
  session: {
    onPacket: (op, payload) => probe.onPacket(op, payload),
    onReady(api) {
      probe.api = api; probe.mapId = api.user.location?.mapId ?? api.user.map?.mapId ?? probe.mapId;
      show('ready', { packets: packetsFile, commands: cmdFile, mapId: probe.mapId, hp: `${probe.hp}/${probe.maxHp}` });
      setInterval(poll, 400);
    },
    onClose() { show('closed'); },
  },
});
show('summary', { ok: result.ok, state: result.state, diagnostic: result.diagnostic, wins: probe.wins, losses: probe.losses });
process.exit(result.ok ? 0 : 1);
