// Quest bot over a live world session (docs/app/events/10-quests.md). It reads the current main quest from s2c/39,
// fights the named mob with BattleRunner, talks to quest NPCs with c2s/13, and walks through portals (c2s/13 with the
// portal id) when the NPC or mob of a step is in another map. What it sees of each map goes to the atlas (atlas.ts), which
// also tells it the way to maps seen in earlier runs.
import { Reader, Writer, characterPrefix, characterProfile, characterLocation, characterSkills } from '../protocol/protocol.ts';
import { battleSetup, mobBlock, type Strategy } from '../battle/battle.ts';
import { BattleRunner, type BattleEnd } from '../battle/battle-runner.ts';
import { learntSkills, POTIONS } from '../battle/battle-actions.ts';
import { buildRequest } from '../protocol/events.ts';
import type { SessionApi, WorldSession } from '../net/client.ts';
import { HUMAN, OFF, type Human } from '../net/human.ts';
import { ITEM_ELEMENTS, type Items } from '../protocol/items.ts';
import { skillTree } from '../protocol/skills.ts';
import { MapLoads, mapData, mapChange, mapEntities, mapBoss, notice, groundDrop, characterStats, ZonePlayers, questData, questProgress, questComplete, npcMenu, duelInvite, skillTable, inventory, BAG_ADD, bagAfter, slotLeft, characterExtra, characterGear, characterTail, currencies, gearDurability, POTENTIALS, MAIN_STAT, type Mob, type Place, type Quest, type QuestStep, type Skill } from '../protocol/world.ts';
import { BattleRecorder } from './battle-record.ts';
import { DAILY_DONE, DAILY_PROGRESS, dailyQuest, dailyText } from '../protocol/mail.ts';
import { type Atlas, type MapRecord, loadAtlas, atlasJson, saveAtlas, recordMap, recordMobs, recordBoss, recordPortal, recordRefusal, recordSprite, destination, portalsOf, route } from './atlas.ts';

/** What a quest step asks for (10-quests.md#s2c-39). The fields of s2c/39 decide first: a step with an npcId is played at
 * that NPC, whatever its words ("Nói chuyện với", "Báo cáo với", "Tỷ thí với", "Đánh bại Tiên phong Hồng Giang" of quest
 * 17, Q17); its c2s/13 is answered by s2c/34, or by a dialog whose Đồng ý opens a duel (s2c/1180). Only the steps without
 * one are read from their text. */
export type StepAction =
  | { kind: 'kill'; mob: string }                   // "Tiêu diệt Heo Mọi", "Tiêu diệt 1 Sói Xám", "Đánh bại Kẻ Gây Rối": each won battle counts 1
  | { kind: 'damage'; mob: string; amount: number } // "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc": damage to a boss of s2c/1177, won or lost
  | { kind: 'level'; level: number }                // "Đạt cấp độ 8"
  | { kind: 'stat' }                                // "Nâng điểm tiềm năng"
  | { kind: 'skill' }                               // "Sử dụng điểm kỹ năng": a level of a skill (c2s/1191)
  | { kind: 'visit'; place: string; mapId: string } // "Trinh sát Thành Hồng Giang" (param 3), "Đến Cửu Phong" (param 9): walk into map M{param + 1} (N5, wangpt Q19)
  | { kind: 'talk'; npcId: number }                 // any step with an npcId: talk, report, or fight the NPC through its dialog
  | { kind: 'unknown' };

export function stepAction(step: Pick<QuestStep, 'text' | 'npcId' | 'param'>): StepAction {
  if (step.npcId >= 0) return { kind: 'talk', npcId: step.npcId };
  let m: RegExpExecArray | null;
  // Numbers have a dot between thousands: "Gây 1.000 sát thương lên Tướng Thiết Hổ" (wangpt, 02/11).
  if ((m = /^(?:Tiêu diệt|Đánh bại) (?:(?:\d{1,3}(?:\.\d{3})+|\d+) )?(.+)$/.exec(step.text))) return { kind: 'kill', mob: m[1] };
  if ((m = /^Gây (\d{1,3}(?:\.\d{3})+|\d+) sát thương lên (.+)$/.exec(step.text))) return { kind: 'damage', mob: m[2], amount: Number(m[1].replaceAll('.', '')) };
  if ((m = /^Đạt cấp độ (\d+)$/.exec(step.text))) return { kind: 'level', level: Number(m[1]) };
  if (/^Nâng điểm tiềm năng/.test(step.text)) return { kind: 'stat' };
  if (/^Sử dụng điểm kỹ năng/.test(step.text)) return { kind: 'skill' };
  if ((m = /^Trinh sát (?:Thành )?(.+)$/.exec(step.text)) && step.param >= 0) return { kind: 'visit', place: m[1], mapId: `M${step.param + 1}` };
  // "Đến Cửu Phong" of quest 19 has param 9, and M10 is Cửu Phong: the same kind as Trinh sát. "Đến vùng đất Lạc Cốc"
  // (quest 23) is taken as one too; visit() checks the name of the map against the place first.
  if ((m = /^Đến (?:vùng đất )?(.+)$/.exec(step.text)) && step.param >= 0) return { kind: 'visit', place: m[1], mapId: `M${step.param + 1}` };
  return { kind: 'unknown' };
}

/** A step as s2c/39 has it, for the reason of a stop: the words and the three numbers that decide what it is. */
export const rawStep = (s: QuestStep) => ({ step: s.text, param: s.param, required: s.required, npcId: s.npcId });

/** --stats: "auto", or stat keys of POTENTIALS with an optional weight, "than" or "cuong:3,than:1"; the weights come out
 * by c2s/10 index. */
export function statPlan(spec: string): number[] | 'auto' {
  if (spec === 'auto') return 'auto';
  const weights = POTENTIALS.map(() => 0);
  for (const part of spec.split(',')) {
    const [key, weight = '1'] = part.split(':'), i = POTENTIALS.findIndex(p => p.key === key.trim()), n = Number(weight);
    if (i < 0 || !Number.isInteger(n) || n < 1) throw new Error(`--stats: "${part}" is not auto or one of ${POTENTIALS.map(p => p.key).join(', ')} with an optional :weight`);
    weights[i] += n;
  }
  return weights;
}
export interface QuestBotOptions {
  maxFights: number; minHpRatio?: number; log: (event: Record<string, unknown>) => void;
  /** Mob name to fight while a "Đạt cấp độ N" step waits for the level; default: the strongest kind not above own level. */
  grind?: string;
  /** Own skill to cast in battle, see BattleIo.skill. With the skill table it limits `skills` to this one. */
  skill?: { id: number; cost: number };
  /** Skills bestAction may cast (battle-actions.ts): every learnt skill ('auto', the default), none ('none', swaps only),
   * or these ids. */
  skills?: 'auto' | 'none' | number[];
  /** What one potion of the bag costs in HP for bestAction (BattleIo.potionCost); default Infinity: none is used. */
  potionCost?: number;
  /** Move search of every battle, see STRATEGIES in battle.ts. */
  strategy?: Strategy;
  /** Pause between own swaps in a timed battle, and before the next challenge (defaults 1000 and 3000 ms). */
  timedMoveMs?: number; restMs?: number;
  /** Mob name to fight on every step instead of the quest, for speed experiments. */
  farm?: string;
  /** Mob names of quest steps → the name the map gives that mob: quest 61 "Tiêu diệt Lão Thỏ Tinh" (param 50) counts the
   * kills of "Thỏ Tím" of M3 (type 51; the param of a kill step is the type − 1, as Tiểu Mã Diện 43/44 of quest 60). */
  alias?: Record<string, string>;
  /** Lost battles allowed before the bot stops (default 1). A loss costs EXP (36 at level 19) but refills HP (Q17, Q18). */
  maxLosses?: number;
  /** Atlas file read at start and written when the bot learns something (quest-run: data/maps.json); none keeps it in memory. */
  atlas?: string;
  /** Plays only the step current at onReady (the app's ▶ on a step), and stops once the quest moves past it. */
  once?: boolean;
  /** Surrenders the first battle once own swaps reach this (surrender()), then stops when that battle is over, left or
   * played out: to try leaving live. It costs EXP ("Rời trận, mất 29 kinh nghiệm" in B3). */
  surrenderAfter?: number;
  /** Spends the potential points (c2s/10) by these weights per c2s/10 index (Cường Lực, Nội Lực, Thân Pháp, Thể Lực), or
   * by 'auto': the main stat of the element (MAIN_STAT). See statPlan and allot(). The "Nâng điểm tiềm năng" step takes
   * its point the same way. Without it that step raises Cường Lực and the other points are left alone. */
  stats?: number[] | 'auto';
  /** Item names for the bag log (s2c/1187); quest-run loads data/items.json. Without it items show as #id. */
  items?: Items;
  /** Picks up the own drops of a won battle with c2s/1188 (pick()); default true. */
  pickup?: boolean;
  /** Keeps each battle as a file in `dir` (battle-record.ts); `tags` go into the header of every file (quest-run: the
   * commit and the --goal). */
  record?: { dir: string; tags?: Record<string, unknown> };
  /** The gaps of the game 1.1.1 (human.ts; quest-run: humanPace()): c2s/11 0.3–0.4 s after s2c/13 and c2s/43 0.4–1.2 s
   * after s2c/11 on entering a map, 2–4 s in a map before its next portal, the map reloaded after every battle
   * (c2s/11 2.4–4.7 s after its end, c2s/43 0.3–0.8 s after s2c/11, then the pickups and the next challenge), c2s/57
   * 1.5–4 s after an NPC's dialog, and the battle gaps of BattleIo.human. Default OFF: none of these, no reload. */
  human?: Human;
}

/** Plays the steps of the current main quest that stepAction knows; stops on any other step, after maxLosses losses, or after maxFights. */
export class QuestBot implements WorldSession {
  api?: SessionApi; quest?: Quest; mapId = ''; zone = 0; mobs: Mob[] = []; places: Place[] = []; battle?: BattleRunner; target?: Mob;
  /** What the battles of this session taught about each side (BattleIo.memory). */
  battleMemory = new Map<string, [number, number]>();
  /** Ids of the bosses of s2c/1177 (challenged with c2s/1178). */
  bosses = new Set<string>();
  /** Maps seen in this run and in earlier ones. */
  atlas: Atlas; private saved = '';
  /** Set from c2s/13 through a portal until s2c/43 of the new map; hops counts portals taken for the current step;
   * refused holds the portals the server refused in this run. */
  travelling?: Pick<Place, 'id' | 'name'>; hops = 0; refused = new Set<number>();
  /** Waits for a moving boss before the current challenge. */
  waits = 0;
  fights = 0; wins = 0; losses = 0; hp = 0; maxHp = 0; level = 0; statPoints?: number; challenged = 0; battleStart = 0;
  /** Battles opened in this session, and how the last one ended: the `before` of the next battle file. */
  battlesStarted = 0; lastBattle?: { endedAt: number; won: boolean; hp: number; maxHp: number; mobId: string };
  /** Tấn công (combat[0] of s2c/9) and the bag (s2c/42 at login, s2c/1187 after a change, s2c/83 for one slot). */
  attack?: number; bag: { slot: number; itemId: number; quantity: number }[] = [];
  /** Tấn công, phòng thủ, chính xác, né tránh, chí mạng (combat of s2c/9, then extra[1..5] of s2c/10 kind 4), and the 8
   * gear slots of s2c/9 with the durability of the last s2c/36: for the header of the battle files. */
  combat: number[] = []; gear: ReturnType<typeof characterGear> = [];
  private recorder?: BattleRecorder;
  /** Other players of the zone (s2c/1263, 1167, 1170, 1253). */
  readonly nearby = new ZonePlayers();
  /** A talk or stat-point step is answered by s2c/34 alone. */
  awaitingReply = false;
  /** Duels taken for the current talk step (Đồng ý in its s2c/57); a step still there after 3 stops the bot. */
  duels = 0;
  /** Nói chuyện chosen in the dialog of this c2s/13 (a menu before the step's own, 20/11); a second menu without Đồng ý
   * after it stops the bot. */
  talked = false;
  /** The skill tree of s2c/30, the level of each skill (s2c/9 tail, then s2c/10 kind 32) and the skill points left (s2c/9,
   * then s2c/1191). upgrading is the skill of the c2s/1191 waiting for its answer. */
  skills: Skill[] = []; skillLevels = new Map<number, number>(); skillPoints?: number; upgrading?: { id: number; name: string };
  /** Element (field01 of s2c/9) and potential stats in s2c/9 order (POTENTIALS slot). allotted counts the points --stats
   * gave each stat in this run, spent those since the last summary; allotting is set while a c2s/10 waits for s2c/10. */
  element?: number; potentials: number[] = []; allotted = POTENTIALS.map(() => 0); spent = 0; allotting = false;
  private planWarned = false;
  /** With `once`: the quest id and step index played, and the step's text. */
  playing?: { id: number; at: number; text: string };
  /** After surrender(): 8 s for the server to end the battle; and s2c/11 of the map asked with c2s/40 still to answer
   * with c2s/43, as the game does. */
  private leaving?: ReturnType<typeof setTimeout>;
  private reloadMap = false;
  /** --surrender-after tries once in a run, even when the server ignores it. */
  private surrenderTried = false;
  /** Items fallen in the map in the last 2 s (s2c/1182); lootUntil keeps picking those that come just after a won battle;
   * toPick waits for its turn, picking holds what c2s/1188 asked for (and when) until s2c/1183 takes it off the ground. */
  private drops: { uuid: string; name: string; at: number }[] = [];
  private lootUntil = 0; private toPick: { uuid: string; name: string }[] = []; private pickTimer?: ReturnType<typeof setTimeout>;
  private picking = new Map<string, { name: string; at: number }>(); private pickedAt = 0;
  /** Items picked up in this run. */
  picked = 0;
  private wait?: ReturnType<typeof setTimeout>;
  /** With options.human, no challenge before this (ms): the walk to the mob after its s2c/43 (HUMAN.challengeAfterEntities). */
  private walkUntil = 0;
  /** The maps loaded in this session and their index, for c2s/11 (MapLoads). */
  private maps = new MapLoads();
  private human: Human;
  /** A c2s/11 or c2s/43 waiting for its human gap (entering a map, the reload after a battle). */
  private entryWait?: ReturnType<typeof setTimeout>;
  /** The reload of the map after a battle (options.human): 'wait' for its c2s/11, 'map' for s2c/11, 'mobs' for its c2s/43;
   * `ended` is when the battle ended. Pickups and the next challenge wait for it. */
  private reload?: { stage: 'wait' | 'map' | 'mobs'; ended: number };
  private reloadWait?: ReturnType<typeof setTimeout>;
  options: QuestBotOptions;
  constructor(options: QuestBotOptions) {
    this.options = options; this.human = options.human ?? OFF; this.atlas = loadAtlas(options.atlas); this.saved = atlasJson(this.atlas);
    if (options.record) this.recorder = new BattleRecorder(options.record.dir, r => this.log('error' in r ? 'battle_record_error' : 'battle_recorded', r));
  }
  private log(event: string, fields: Record<string, unknown> = {}) { this.options.log({ kind: 'quest', event, at: Date.now(), ...fields }); }

  /** The connection is over (02/12: tiheo1 taken over by a login elsewhere 28 s in, and the bot went on logging
   * challenge_no_answer for 15 minutes, though client.ts sent nothing more): no timer goes on. */
  private closed = false;
  onClose() {
    this.closed = true;
    for (const t of [this.wait, this.entryWait, this.reloadWait, this.pickTimer, this.leaving]) clearTimeout(t);
  }

  onReady(api: SessionApi) {
    this.api = api;
    const q = this.quest, step = q?.steps[q.current];
    this.playing = this.options.once && q && step ? { id: q.id, at: q.current, text: step.text } : undefined;
    this.log('ready', { mapId: this.mapId, hp: `${this.hp}/${this.maxHp}`, mobs: this.mobs.length, quest: this.quest && this.describe(), once: this.playing?.text });
    this.next();
  }

  onPacket(opcode: number, payload: Buffer) {
    // s2c/22 opens the battle file in onSetup, and goes in after its header.
    if (opcode !== 22) this.recorder?.packet('s2c', opcode, payload);
    try { this.handle(opcode, payload); }
    catch (error) { this.log('parse_error', { opcode, reason: (error as Error).message, payloadHex: payload.toString('hex') }); }
  }

  private handle(opcode: number, payload: Buffer) {
    this.maps.on(opcode, payload);
    if (this.battle?.onPacket(opcode, payload)) {
      const n = this.options.surrenderAfter;
      if (n !== undefined && !this.surrenderTried && this.battle && this.battle.turns >= n) { this.surrenderTried = true; this.surrender(); }
      return;
    }
    switch (opcode) {
      case 9: {
        const c = characterPrefix(payload); this.hp = c.hp; this.maxHp = c.maxHp; this.level = c.level; this.element = c.field01;
        const p = characterProfile(payload); this.statPoints = p.statPoints; this.skillPoints = p.skillPoints; this.potentials = p.stats; this.attack = p.combat[0]; this.combat = p.combat;
        this.log('character', { level: p.level, hp: `${p.hp}/${p.maxHp}`, exp: p.exp, levelExp: p.levelExp, coin: p.coin, combat: p.combat, statPoints: p.statPoints, skillPoints: p.skillPoints });
        this.skillLevels = new Map(characterSkills(payload).map(k => [k.id, k.level]));
        try {
          const items = this.options.items, max = (id: number) => items?.get(id)?.durability;
          this.gear = characterGear(payload);
          const gear = this.gear.flatMap(g => g ? [`${g.slot}: ${items?.describe(g) ?? `#${g.itemId}`}, hệ ${ITEM_ELEMENTS[g.element] ?? g.element}, độ bền ${g.durability}${max(g.itemId) ? `/${max(g.itemId)}` : ''}`] : []);
          this.log('gear', { gear });
          // Timed effects at the end of s2c/9, such as the x2 EXP star of item 7 (12-skills-items.md#x2-exp).
          const { effects, faction } = characterTail(payload), left = (ms: number) => `${Math.floor(ms / 3_600_000)}h${String(Math.floor(ms / 60_000) % 60).padStart(2, '0')}`;
          if (effects.length || faction) this.log('effects', { effects: effects.map(e => `${e.key} x${e.rate / 100_000}, còn ${left(e.remainingMs)}`), faction });
        } catch (error) { this.log('parse_error', { opcode, part: 'gear', reason: (error as Error).message }); }
        break;
      }
      case 1263: case 1167: case 1170: case 1253:
        if (this.nearby.on(opcode, payload) && opcode === 1263) this.log('players', { count: this.nearby.players.size, players: this.nearby.list().map(p => `${p.name} ${p.level}`) });
        break;
      case 29: this.mapId = characterLocation(payload).mapId; break;
      case 30:
        this.skills = skillTable(payload).skills;
        this.log('skill_table', { skills: this.skills.map(k => `${k.id} ${k.name} ${this.skillLevels.get(k.id) ?? 0}/${k.levels.length}`) });
        break;
      // Answer to c2s/1191 after s2c/10 kind 32 (E1). The quest step moves on with s2c/34 or s2c/39 as for a stat point;
      // without either the bot stops below rather than spend another point.
      case 1191: {
        const r = new Reader(payload), statPoints = r.i32(), skillPoints = r.i32();
        this.statPoints = statPoints; this.skillPoints = skillPoints;
        this.log('skill_points', { statPoints, skillPoints, upgraded: this.upgrading && `${this.upgrading.id} ${this.upgrading.name} ${this.skillLevels.get(this.upgrading.id) ?? 0}` });
        if (this.upgrading && this.awaitingReply) {
          const skillId = this.upgrading.id;
          clearTimeout(this.wait);
          this.wait = setTimeout(() => this.stop('skill point used but the server did not advance the step', { skillId }), 8000);
        }
        break;
      }
      case 11: {
        if (payload[0] !== 1) break; // flag 0 is the world map ("M99")
        const d = mapData(payload);
        this.mapId = d.mapId; this.zone = d.area; this.places = d.places;
        recordMap(this.atlas, d); this.remember();
        this.log('map', { mapId: d.mapId, name: d.name, npcs: d.places.filter(p => p.type === 2).map(p => `${p.id} ${p.name}`), portals: d.places.filter(p => p.type === 0).map(p => `${p.id} ${p.name}`) });
        // After a surrender the map comes back for the c2s/11 sent with c2s/40; it answers that request, so it does not
        // prove the battle over (s2c/36 or s2c/1214 does).
        // With options.human that c2s/43 goes after s2c/1214 instead (left), as the game's does.
        const reload = this.reloadMap && !this.human.on; this.reloadMap = false;
        const mobs = () => this.send(43, buildRequest(43, { mapId: d.mapId }));
        if (this.travelling || reload) this.after(this.human.ms(HUMAN.entitiesAfterMap), mobs);
        // The reload after a battle: its c2s/43, then the pickups and the next challenge (reloaded).
        else if (this.reload?.stage === 'map') { this.reload.stage = 'mobs'; this.after(this.human.ms(HUMAN.entitiesAfterReload), () => { mobs(); this.reloaded(); }); }
        break;
      }
      // Through a portal: the new map; the client then asks for the map (c2s/11) and its mobs (c2s/43), B5.
      case 13: {
        const { mapId } = mapChange(payload);
        this.log('map_changed', { mapId, portal: this.travelling?.name });
        if (this.travelling) {
          clearTimeout(this.wait); recordPortal(this.atlas, this.travelling.id, { name: this.travelling.name, mapId });
          // (0xff, its index once loaded in this session, else -1): 06-map-mobs.md#c2s-11.
          const map = this.maps.request(mapId);
          this.after(this.human.ms(HUMAN.mapAfterPortal), () => this.send(11, buildRequest(11, map)));
        }
        break;
      }
      case 43: {
        const d = mapEntities(payload); this.mobs = d.mobs;
        recordMobs(this.atlas, d.mapId, this.zone, d.mobs); this.remember();
        if (this.human.on) this.walkUntil = Date.now() + this.human.ms(HUMAN.challengeAfterEntities);
        if (this.travelling) { this.log('arrived', { mapId: this.mapId, name: this.atlas.maps[this.mapId]?.name, via: this.travelling.name }); this.travelling = undefined; this.later(this.human.on ? this.human.ms(HUMAN.portalAfterArrival) : 2000); }
        break;
      }
      // A portal the character may not enter answers c2s/13 with "Bạn phải đạt cấp 40 mới vào được Lạc Cốc" (Q15) or
      // "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" (S1); travel() then leaves it out.
      // A pickup is answered by "Bạn vừa nhận được 474 Xu khóa" or "Không thể nhặt vật phẩm của người khác" (13-drops-items),
      // which may come after the next step went for a portal (--rest-ms under 1 s): it is not that portal's refusal.
      case 1256: {
        const text = notice(payload).text;
        if (Date.now() - this.pickedAt < 2000 && (!this.travelling || /nhặt|nhận được/i.test(text))) { this.log('pickup_notice', { text }); break; }
        if (!this.travelling) break;
        recordRefusal(this.atlas, this.travelling, text); this.remember(); this.refused.add(this.travelling.id);
        this.log('portal_refused', { portal: this.travelling.id, name: this.travelling.name, text });
        this.travelling = undefined; this.later(1000);
        break;
      }
      // An item fell in the map. Own drops come in the same ms as the end of a won battle (13-drops-items.md#tỉ-lệ-rơi).
      case 1182: {
        const g = groundDrop(payload), now = Date.now(), drop = { uuid: g.uuid, name: this.options.items?.describe(g) ?? `#${g.itemId} ×${g.quantity}`, at: now };
        this.drops = [...this.drops.filter(d => now - d.at < 2000), drop];
        if (now < this.lootUntil) this.pick(drop);
        break;
      }
      // An item left the ground: picked up by someone, or expired. Ours goes 25–56 ms after c2s/1188; a stranger's item the
      // server refused us may go later, when its owner picks it up.
      case 1183: {
        const r = new Reader(payload); r.string();
        const uuid = r.string(), asked = this.picking.get(uuid);
        if (!asked) break;
        this.picking.delete(uuid);
        if (Date.now() - asked.at < 1000) { this.picked++; this.log('picked', { item: asked.name, picked: this.picked }); }
        break;
      }
      case 1177: {
        const b = mapBoss(payload);
        if ('gone' in b) { this.mobs = this.mobs.filter(m => m.id !== b.gone); this.log('boss_moving', { id: b.gone }); break; }
        if (!this.mobs.some(m => m.id === b.mob.id)) this.mobs.push(b.mob);
        this.bosses.add(b.mob.id);
        recordBoss(this.atlas, b.mapId, this.zone, b.mob, b.tile); this.remember();
        this.log('boss', { id: b.mob.id, name: b.mob.name, level: b.mob.level, tile: b.tile });
        break;
      }
      case 39: {
        const before = this.quest && `${this.quest.id}/${this.quest.current}`;
        this.quest = questData(payload); this.awaitingReply = false; this.upgrading = undefined; this.duels = 0;
        this.log('quest', this.describe());
        // A new quest or step from the server gets its own 6 portals, as one advanced by the bot (advance).
        if (before !== `${this.quest.id}/${this.quest.current}`) { this.hops = 0; this.waits = 0; }
        if (this.api && !this.battle && before !== `${this.quest.id}/${this.quest.current}`) this.later(1500);
        break;
      }
      case 34: {
        const p = questProgress(payload);
        this.log('quest_progress', { questId: p.questId, text: p.text.slice(0, 120) });
        // A talk step is answered by s2c/34 alone (no new s2c/39), so the step is advanced here (L1 capture).
        if (this.awaitingReply && this.quest?.id === p.questId) { this.awaitingReply = false; this.upgrading = undefined; this.advance('server answered'); }
        // A kill or damage step can be done by s2c/34 alone, with no s2c/1201: "Đánh bại Tướng Thiết Kích" of quest 28 as
        // the boss falls (B8). Its count is set to reached, so next() moves it on once, whether s2c/1201 came or not.
        else if (this.quest?.id === p.questId) {
          const step = this.quest.steps[this.quest.current], action = step && this.act(step);
          if (action?.kind === 'kill') this.quest.progress = Math.max(this.quest.progress, step.required);
          if (action?.kind === 'damage') this.quest.progress = Math.max(this.quest.progress, action.amount);
        }
        if (this.api && !this.battle) this.later(1500);
        break;
      }
      case 57: this.dialog(payload); break;
      case 1180: this.invite(payload); break;
      // The server's count for the current step, right after each battle that counts (kills, or total boss damage).
      case 1201: { const progress = new Reader(payload).i32(); if (this.quest) this.quest.progress = progress; this.log('step_progress', { progress }); break; }
      case 35: { const c = questComplete(payload); this.log('quest_complete', { questId: c.questId, title: c.title, rewards: c.rewards }); break; }
      case 10: {
        const s = characterStats(new Reader(payload));
        if (s.level !== undefined && s.level !== this.level) { this.level = s.level; this.log('level', { level: s.level, stats: s.stats }); }
        if (s.hp !== undefined) { this.hp = s.hp; this.maxHp = s.maxHp; this.log('stats', { hp: `${this.hp}/${this.maxHp}`, exp: s.exp, levelExp: s.levelExp, coin: s.coin }); }
        // extra[1..5] of kind 4 are the combat stats of s2c/9 (user-data.md): Tấn công follows the gear worn.
        if (s.extra) { this.attack = s.extra[1]; this.combat = s.extra.slice(1, 6); }
        if (s.stats) this.potentials = s.stats;
        // Kind 8 comes last of the three that answer c2s/10 (P1): the next point of --stats.
        if (s.statPoints !== undefined) { this.statPoints = s.statPoints; if (this.allotting) { this.allotting = false; this.later(250); } }
        if (s.skills) { for (const k of s.skills) this.skillLevels.set(k.id, k.level); this.log('skills', { levels: s.skills.filter(k => k.level > 0).map(k => `${k.id} ${k.level}`) }); }
        break;
      }
      case 36:
        // Gear durability, sent after every battle end and after c2s/40; inside a battle it means the server ended it.
        this.log('durability', { payloadHex: payload.toString('hex') });
        try { for (const d of gearDurability(payload).slots) { const g = d && this.gear[d.slot]; if (g) g.durability = d.durability; } } catch { /* logged as hex above */ }
        if (this.battle?.surrendered) this.left(36);
        else if (this.battle) { this.log('battle_cancelled'); this.recorder?.end({ cancelled: true }); this.battle = undefined; this.later(2000); }
        break;
      // Empty, at the end of a battle and after c2s/40 (05-battle).
      case 1214: if (this.battle?.surrendered) this.left(1214); break;
      // The daily quest held (Hương Lão): at login, when taken or dropped; kind 3 when its progress moves, e.g. after a
      // pickup of Xu khóa (NP1, 14-npc.md#nhiệm-vụ-hàng-ngày).
      case 1195: {
        let d: ReturnType<typeof dailyQuest>;
        try { d = dailyQuest(payload); } catch { this.log('daily_quest', { payloadHex: payload.toString('hex') }); break; }
        if (d.kind === DAILY_PROGRESS) this.log('daily_quest', { progress: d.progress, target: d.target });
        else if (d.kind === DAILY_DONE) this.log('daily_quest', { done: d.done });
        else this.log('daily_quest', { quest: d.quest && { id: d.quest.id, name: d.quest.name, text: dailyText(d.quest) } });
        break;
      }
      // Xu, Xu khóa, Lượng after a change: login, a quest reward, a pickup (P3).
      case 46: {
        let money: ReturnType<typeof currencies> | undefined;
        try { money = currencies(payload); } catch { this.log('currency', { payloadHex: payload.toString('hex') }); break; }
        this.log('currency', { xu: money.xu, xuKhoa: money.xuKhoa, luong: money.luong });
        break;
      }
      case 1187: {
        // The whole bag after it changed: a quest reward, a repair, an item picked up.
        let bag: ReturnType<typeof inventory> | undefined;
        try { bag = inventory(payload); } catch { this.log('inventory', { payloadHex: payload.toString('hex') }); break; }
        // Kind 4 adds one item (Chế tạo, O1): the log says that item and how many the bag holds now. Kind 2 is what is
        // left in one slot (Đập Trứng Gà). The others are the whole bag.
        const describe = (i: (typeof bag.items)[number]) => this.options.items?.describe(i) ?? `#${i.itemId} ×${i.quantity}`;
        this.bag = bagAfter(this.bag, { ...bag, items: bag.items.map(i => ({ slot: i.slot, itemId: i.itemId, quantity: i.quantity })) });
        this.log('inventory', bag.left ? { kind: bag.kind, ...bag.left, count: this.bag.length }
          : bag.kind === BAG_ADD ? { kind: bag.kind, added: describe(bag.items[0]), slot: bag.items[0].slot, count: this.bag.length }
          : { kind: bag.kind, capacity: bag.capacity, items: bag.items.map(describe) });
        break;
      }
      case 42: try { this.bag = characterExtra(payload).items.map(i => ({ slot: i.slot, itemId: i.itemId, quantity: i.quantity })); } catch { /* the bag log of s2c/1187 covers it */ } break;
      // One bag slot after an item was used or thrown away: i32 slot; i32 quantity left (12-skills-items.md#c2s-44).
      case 83: {
        const r = new Reader(payload);
        this.bag = slotLeft(this.bag, { slot: r.i32(), quantity: r.i32() });
        break;
      }
      case 22: this.onSetup(payload); break;
      case 0: case 5: this.log('server_text', { opcode, text: payload.toString('utf8').replace(/[\x00-\x1f]/g, ' ').trim().slice(0, 160) }); break;
    }
  }

  private describe() {
    const q = this.quest!, step = q.steps[q.current];
    return { id: q.id, title: q.title, current: q.current, progress: q.progress, step: step && `${step.text} (${step.required})`, steps: q.steps.map(s => s.text) };
  }
  private send(opcode: number, payload: Uint8Array) { this.api?.send(opcode, payload); this.recorder?.packet('c2s', opcode, payload); }
  /** Writes the atlas file when something changed. */
  private remember() {
    const json = atlasJson(this.atlas);
    if (this.options.atlas && json !== this.saved) { saveAtlas(this.options.atlas, this.atlas); this.saved = json; }
  }
  private advance(reason: string) {
    const q = this.quest!; q.current++; q.progress = 0; this.hops = 0; this.duels = 0;
    this.log('step_advanced', { reason, current: q.current, step: q.steps[q.current]?.text ?? null });
  }
  private later(ms: number) { clearTimeout(this.wait); this.wait = setTimeout(() => this.next(), ms); }
  /** `then` after a human gap of `ms` (at once for 0). */
  private after(ms: number, then: () => void) {
    if (ms <= 0) return then();
    clearTimeout(this.entryWait); this.entryWait = setTimeout(then, ms);
  }
  /** Sends a talk or stat-point request; s2c/34 or s2c/39 must answer within 8 s. */
  private ask(opcode: number, payload: Uint8Array, silence: string, fields: Record<string, unknown> = {}) {
    this.awaitingReply = true;
    this.send(opcode, payload);
    this.wait = setTimeout(() => this.stop(silence, fields), 8000);
  }
  /** s2c/57 to a talk step's c2s/13: the NPC asks instead of answering with s2c/34. "Tỷ thí với Võ Quan Đinh Mộc" asks
   * "Cậu đã sẵn sàng chiến đấu chưa." with 0 Đồng ý and 1 Từ chối (N1); Đồng ý (c2s/57) is answered by s2c/1180, the mob of
   * the duel (invite). A menu with Nói chuyện and no Đồng ý gets Nói chuyện once; any other dialog without Đồng ý stops the
   * bot. */
  private dialog(payload: Buffer) {
    const menu = npcMenu(payload), q = this.quest, step = q?.steps[q.current];
    this.log('npc_menu', { npc: menu.npc, text: menu.text, options: menu.options.map(o => `${o.option} ${o.label}`) });
    if (!this.awaitingReply || !step || step.npcId < 0) return;
    const yes = menu.options.find(o => o.label === 'Đồng ý');
    // "Ngươi cần gì ở châu này?" of Tướng phe Thiết Hổ (NPC 145, step 2 of quest 22; manina2, manina3, tiheo2 on 20/11):
    // Thông tin châu, Nói chuyện. Nói chuyện is taken once per c2s/13, as the way to the step's own dialog.
    const talk = menu.options.find(o => o.label === 'Nói chuyện');
    if (!yes && talk && !this.talked) {
      clearTimeout(this.wait);
      this.talked = true;
      this.log('npc_talk', { npc: menu.npc, npcId: step.npcId, option: talk.option });
      const gap = this.reply(57, buildRequest(57, { option: talk.option, mapId: this.mapId, npcId: step.npcId }));
      this.wait = setTimeout(() => this.stop('npc did not answer after Nói chuyện', { npc: menu.npc }), 8000 + gap);
      return;
    }
    if (!yes) return this.stop('npc asked something the bot cannot answer', { npc: menu.npc, text: menu.text });
    if (this.duels >= 3) return this.stop('3 duels and the step did not move', { npc: menu.npc, step: step.text });
    // As fight() does before a challenge.
    if (this.fights >= this.options.maxFights) return this.stop('fight limit reached');
    if (this.maxHp && this.hp < this.maxHp * (this.options.minHpRatio ?? 0)) return this.stop('hp too low to fight', { hp: this.hp });
    clearTimeout(this.wait);
    this.duels++;
    this.log('duel', { npc: menu.npc, npcId: step.npcId, option: yes.option, duels: this.duels });
    const gap = this.reply(57, buildRequest(57, { option: yes.option, mapId: this.mapId, npcId: step.npcId }));
    this.wait = setTimeout(() => this.stop('no duel after Đồng ý', { npc: menu.npc }), 8000 + gap);
  }
  /** A line of an NPC's dialog, after the time a player reads it (HUMAN.npcReply with options.human); returns that time. */
  private reply(opcode: number, payload: Uint8Array) {
    const gap = this.human.ms(HUMAN.npcReply);
    if (gap <= 0) this.send(opcode, payload); else setTimeout(() => this.send(opcode, payload), gap);
    return gap;
  }

  /** s2c/1180 after Đồng ý: the mob of the duel (mob880 "Võ Quan Đinh Mộc" cấp 20, N2). Challenged at once with c2s/1181
   * (mobId, 0, npcId) as the game does (N3), and fought as the step's battle; the s2c/34 after a won one moves the step on.
   * A battle that does not open in 8 s sends the bot back to the NPC, as a challenge does. */
  private invite(payload: Buffer) {
    const d = duelInvite(payload), step = this.quest?.steps[this.quest.current];
    this.log('duel_invite', { npcId: d.npcId, mobId: d.mob.id, name: d.mob.name, level: d.mob.level });
    if (!this.awaitingReply || !step || step.npcId !== d.npcId) return;
    clearTimeout(this.wait);
    const mob = this.target = d.mob;
    this.fights++; this.challenged = Date.now();
    this.log('challenge', { reason: step.text, opcode: 1181, mobId: mob.id, name: mob.name, level: mob.level, fight: this.fights });
    this.send(1181, buildRequest(1181, { mobId: mob.id, npcId: d.npcId }));
    this.wait = setTimeout(() => { if (!this.battle) { this.log('challenge_no_answer', { mobId: mob.id }); this.next(); } }, 8000);
  }

  private stop(reason: string, fields: Record<string, unknown> = {}) {
    clearTimeout(this.wait);
    this.recorder?.end({ stopped: reason });
    this.log('stop', { reason, fights: this.fights, wins: this.wins, losses: this.losses, picked: this.picked, hp: `${this.hp}/${this.maxHp}`, quest: this.quest && this.describe(), ...fields });
    setTimeout(() => this.api?.close(), 1000);
  }

  /** Picks up an item on the ground with c2s/1188 (13-drops-items.md#c2s-1188), as the game's Nhặt button does but from
   * anywhere in the map: the server does not check the distance. One every 200 ms. */
  private pick(drop: { uuid: string; name: string }) {
    if (this.picking.has(drop.uuid) || this.toPick.some(d => d.uuid === drop.uuid)) return;
    this.toPick.push(drop);
    // After a battle the map is reloaded first (options.human): its items are picked up once c2s/43 went (reloaded).
    if (!this.pickTimer && !this.reload) this.pickNext();
  }
  private pickNext() {
    const drop = this.toPick.shift();
    this.pickTimer = undefined;
    if (!drop) return;
    this.pickedAt = Date.now(); this.picking.set(drop.uuid, { name: drop.name, at: this.pickedAt });
    this.log('pickup', { item: drop.name });
    this.send(1188, buildRequest(1188, { uuid: drop.uuid }));
    this.pickTimer = setTimeout(() => this.pickNext(), 200);
  }

  /** Leaves the battle in progress as the game's Đầu hàng does (BattleRunner.leave). s2c/1214 (every capture) or s2c/36
   * then ends it, even after the 8 s wait; without either by then the battle is played on (BattleRunner.resume). */
  surrender() {
    const b = this.battle;
    if (!b || b.leaving) return;
    this.log('surrender', { mobId: b.mobId, turns: b.turns });
    b.leave(this.maps.request(this.mapId, this.zone)); this.reloadMap = true;
    this.leaving = setTimeout(() => { if (this.battle === b && b.leaving) { this.log('surrender_no_answer', { mobId: b.mobId }); b.resume(); } }, 8000);
  }
  private left(by: number) {
    clearTimeout(this.leaving);
    this.log('battle_left', { by: `s2c/${by}`, mobId: this.battle?.mobId });
    this.recorder?.end({ left: `s2c/${by}` });
    this.battle = undefined;
    // The game asks the mobs of the map ~0.6 s after s2c/1214 (B2, game 1.1.1), before stop() closes the session in 1 s.
    if (this.human.on) this.after(this.human.ms(HUMAN.entitiesAfterSurrender), () => this.send(43, buildRequest(43, { mapId: this.mapId })));
    this.stop('surrendered');
  }

  /** Decide the next action from the current quest step. */
  next(): void {
    // The map reloaded after a battle comes first: reloaded() calls this again.
    if (!this.api || this.closed || this.battle || this.allotting || this.reload) return;
    const q = this.quest, step = q?.steps[q.current];
    if (this.options.farm) { if (!this.allot()) this.farm(this.options.farm); return; }
    // The step moves on after the NPC reply (s2c/34), a new s2c/39, or the kill count or damage reached just below. It is
    // done once the quest is past it or a new quest came after the report; a quest moving back has not been seen.
    const p = this.playing;
    if (p && (!q || q.id !== p.id || q.current !== p.at)) return this.stop(q && (q.id !== p.id || q.current > p.at) ? 'step done' : 'quest left the step', { step: p.text });
    if (!q || !step) return this.stop('no current quest step');
    const action = this.act(step);
    if ((action.kind === 'kill' && q.progress >= step.required) || (action.kind === 'damage' && q.progress >= action.amount)) {
      this.advance(action.kind === 'kill' ? 'kill count reached' : 'damage reached');
      return this.next();
    }
    if (action.kind !== 'stat' && this.allot()) return;
    if (this.elsewhere(action, step.text)) return;
    switch (action.kind) {
      // The boss of s2c/1177 ignores c2s/15; the game challenges it with c2s/1178 (B4). A kill step can name one too:
      // "Đánh bại Tướng Thiết Kích" of quest 28 (B8).
      case 'kill': return this.fight(this.mobs.filter(m => m.name === action.mob), step.text, this.isBoss(action.mob) ? 1178 : 15);
      case 'damage': return this.fight(this.mobs.filter(m => m.name === action.mob), step.text, 1178);
      case 'level':
        if (this.level < action.level) return this.fight(this.grindTargets(), `${step.text} (cấp ${this.level})`);
        this.wait = setTimeout(() => this.stop('level reached but the server did not advance the step', { level: this.level }), 8000);
        return;
      case 'stat': {
        // No point left (spent before the quest asked for one): the server ignores c2s/10 and the run would stop on its
        // silence. Battles bring a level, and the level the points.
        if (this.statPoints === 0) return this.fight(this.grindTargets(), `${step.text} (hết điểm tiềm năng, cày tới khi lên cấp)`);
        const weights = this.statWeights(), stat = weights ? this.nextStat(weights) : 0;
        if (weights) this.allotted[stat]++;
        this.log('stat_point', { step: step.text, stat: POTENTIALS[stat].name, statPoints: this.statPoints });
        return this.ask(10, buildRequest(10, { stat, amount: 1 }), 'no answer to the stat point');
      }
      case 'skill': return this.upgradeSkill(step.text);
      case 'visit': return this.visit(action, step.text);
      case 'talk':
        this.log('talk', { step: step.text, mapId: this.mapId, npcId: action.npcId });
        this.talked = false;
        return this.ask(13, buildRequest(13, { mapId: this.mapId, npcId: action.npcId }), 'npc did not answer', { npcId: action.npcId });
      default: return this.stop('step needs an action this bot does not know', rawStep(step));
    }
  }

  /** --stats: one c2s/10 (stat, 1), as the game's "Cộng +1" sends (P1); the s2c/10 kind 8 that answers it calls next()
   * for the next point, so points go out between battles only. Points for the "Nâng điểm tiềm năng" steps still ahead
   * in the quest are kept for them. True when a point was sent. */
  private allot(): boolean {
    const weights = this.statWeights();
    if (!weights) {
      if (this.options.stats && !this.planWarned) { this.planWarned = true; this.log('stat_plan_unknown_element', { element: this.element }); }
      return false;
    }
    const q = this.quest, keep = q ? q.steps.slice(q.current).filter(s => stepAction(s).kind === 'stat').length : 0;
    if ((this.statPoints ?? 0) <= keep) {
      if (this.spent) this.log('stat_points_spent', { spent: this.spent, kept: keep, statPoints: this.statPoints, stats: Object.fromEntries(POTENTIALS.map(p => [p.name, this.potentials[p.slot]])) });
      this.spent = 0;
      return false;
    }
    const stat = this.nextStat(weights);
    this.allotted[stat]++; this.spent++; this.allotting = true;
    this.log('stat_allot', { stat: POTENTIALS[stat].name, statPoints: this.statPoints });
    this.send(10, buildRequest(10, { stat, amount: 1 }));
    this.wait = setTimeout(() => this.stop('no answer to the stat point', { stat: POTENTIALS[stat].name }), 8000);
    return true;
  }
  /** The --stats weights, 'auto' read from the element; undefined without a plan or for an element of no known main stat. */
  private statWeights() {
    const plan = this.options.stats, main = this.element === undefined ? undefined : MAIN_STAT[this.element];
    if (plan !== 'auto') return plan?.some(w => w > 0) ? plan : undefined;
    return main === undefined ? undefined : POTENTIALS.map((_, i) => i === main ? 1 : 0);
  }
  /** The stat furthest behind its weight among the points given in this run; on a tie the lower c2s/10 index. */
  private nextStat(weights: number[]) {
    let best = -1;
    weights.forEach((w, i) => { if (w > 0 && (best < 0 || (this.allotted[i] + 1) / w < (this.allotted[best] + 1) / weights[best])) best = i; });
    return best;
  }

  /** "Sử dụng điểm kỹ năng": c2s/1191 (skill id, 1) for the first skill of the s2c/30 tree that can take a level now. For a
   * new character that is the root skill: Hỏa Cầu Thuật 1000, or 4000 for the element of the second account. */
  private upgradeSkill(text: string) {
    const skill = this.upgradable()[0];
    // A skill learnt before the step (Nâng cấp by hand, Tự cộng kỹ năng) already counts: the server moves past the step at
    // once and sends the next step's NPC line (20/11, tiheo1 and manina3 at level 3 with Hỏa Cầu Thuật / Xích Lôi Công 1).
    const learnt = this.skills.find(k => (this.skillLevels.get(k.id) ?? 0) > 0);
    if (!skill && learnt) {
      this.log('skill_step_learnt_before', { step: text, skillId: learnt.id, name: learnt.name, level: this.skillLevels.get(learnt.id) });
      this.advance('skill learnt before the step');
      return this.next();
    }
    if (!skill) return this.stop('no skill can take a level now', { step: text, level: this.level, skillPoints: this.skillPoints, skills: this.skills.length });
    const level = this.skillLevels.get(skill.id) ?? 0;
    this.upgrading = { id: skill.id, name: skill.name };
    this.log('skill_upgrade', { step: text, skillId: skill.id, name: skill.name, level: `${level} → ${level + 1}`, cost: skill.levels[level].cost, skillPoints: this.skillPoints });
    return this.ask(1191, buildRequest(1191, { skillId: skill.id, amount: 1 }), 'no answer to the skill upgrade', { skillId: skill.id });
  }

  /** Skills of s2c/30 whose next level the character can take now (prerequisite learned, character level and skill points
   * enough), in the order of the tree, the root first. */
  upgradable() {
    return skillTree(this.skills, this.skillLevels, { level: this.level, skillPoints: this.skillPoints ?? 0 }).filter(k => !k.blockers.length).map(k => k.skill);
  }

  private fight(targets: Mob[], reason: string, opcode: 15 | 1178 = 15) {
    if (this.fights >= this.options.maxFights) return this.stop('fight limit reached');
    if (this.maxHp && this.hp < this.maxHp * (this.options.minHpRatio ?? 0)) return this.stop('hp too low to fight', { hp: this.hp });
    this.waits = 0;
    if (!targets.length) return this.stop('target mob not in this zone', { reason });
    // The walk to the mob after the mobs of the map came (game 1.1.1: c2s/1169 then c2s/15, 4–26 s after c2s/43).
    if (this.human.on && Date.now() < this.walkUntil) return this.later(this.walkUntil - Date.now());
    const mob = this.target = targets[this.fights % targets.length];
    this.fights++; this.challenged = Date.now();
    this.log('challenge', { reason, opcode, mobId: mob.id, name: mob.name, level: mob.level, fight: this.fights });
    this.send(opcode, buildRequest(opcode, { mobId: mob.id }));
    this.wait = setTimeout(() => { if (!this.battle) { this.log('challenge_no_answer', { mobId: mob.id }); this.next(); } }, 8000);
  }

  /** stepAction with the mob renamed by options.alias. */
  private act(step: QuestStep): StepAction {
    const action = stepAction(step), mob = 'mob' in action ? this.options.alias?.[action.mob] : undefined;
    return mob ? { ...action, mob } as StepAction : action;
  }

  /** --farm: the named mob or boss on every fight, in this map only. A boss of s2c/1177 is challenged with c2s/1178 and
   * waited for (6 × 5 s) while it changes tiles, as the atlas or an earlier s2c/1177 puts it in this map. */
  private farm(name: string): void {
    const targets = this.mobs.filter(m => m.name === name);
    const boss = this.isBoss(name);
    if (!targets.length && boss && this.waits < 6) {
      this.waits++; this.log('waiting_for_mob', { mob: name, wait: this.waits });
      return this.later(5000);
    }
    return this.fight(targets, `farm ${name}`, boss ? 1178 : 15);
  }

  /** A boss of this map: one of s2c/1177 by that name, or one the atlas puts here (it may be changing tiles). */
  private isBoss(name: string) {
    return this.mobs.some(m => m.name === name && this.bosses.has(m.id)) || !!this.atlas.maps[this.mapId]?.bosses.some(b => b.name === name);
  }

  /** True when the mob or NPC of the step is not in this map and the bot waits for it or travels. */
  private elsewhere(action: StepAction, reason: string) {
    if ('mob' in action && !this.mobs.some(m => m.name === action.mob)) {
      const has = (m: MapRecord) => m.mobs.some(k => k.name === action.mob) || m.bosses.some(b => b.name === action.mob);
      // A mob the atlas puts in this map, like a boss between its s2c/1177 field 1 and field 0 (~13 s), is waited for
      // here (6 × 5 s), never searched elsewhere: then fight() stops with "target mob not in this zone".
      if (!this.atlas.maps[this.mapId] || !has(this.atlas.maps[this.mapId])) return this.travel(reason, has);
      if (this.waits >= 6) return false;
      this.waits++; this.log('waiting_for_mob', { mob: action.mob, wait: this.waits });
      this.later(5000);
      return true;
    }
    if (action.kind === 'talk' && this.places.length && !this.places.some(p => p.type === 2 && p.id === action.npcId))
      return this.travel(reason, m => m.places.some(p => p.type === 2 && p.id === action.npcId));
    return false;
  }

  /** The NPC or mob of a step is not in this map: walk through a portal of s2c/11 (c2s/13 with its id, B5). The portal
   * is the first of the shortest known way to a map that has it (`wanted`), else one the quest names ("Tìm Đến Vân Sơn")
   * towards a map not seen yet, else any towards a map not seen yet. Portals refused (level, quest) are left out. */
  private travel(reason: string, wanted: (m: MapRecord) => boolean) {
    const q = this.quest!, text = `${q.title} ${q.description} ${q.steps[q.current]?.text ?? ''}`;
    const fresh = portalsOf(this.atlas, this.mapId, this.level, this.refused).filter(p => !destination(this.atlas, p, this.mapId));
    const portal = route(this.atlas, this.mapId, wanted, this.level, this.refused) ?? fresh.find(p => text.includes(p.name)) ?? fresh[0];
    return !!portal && this.through(portal, reason);
  }

  /** c2s/13 with the id of a portal of this map; s2c/13 or the refusal s2c/1256 must answer within 8 s. At most 6 for a step. */
  private through(portal: Pick<Place, 'id' | 'name'>, reason: string) {
    if (this.hops >= 6) return false;
    this.hops++; this.travelling = { id: portal.id, name: portal.name };
    this.log('travel', { reason, from: this.mapId, portal: portal.id, name: portal.name, hop: this.hops });
    this.send(13, buildRequest(13, { mapId: this.mapId, npcId: portal.id }));
    this.wait = setTimeout(() => this.stop('portal did not answer', { portal: portal.id }), 8000);
    return true;
  }

  /** "Trinh sát Thành Hồng Giang", "Đến Cửu Phong": walks into the map of the step (M4 for param 3, M10 for 9) through
   * the portal named after it ("Hồng Giang" in M25) or one that led there before, else towards a map that has such a
   * portal. The s2c/34 that comes as that map is entered moves the step on (N5), so the last portal waits for a reply as a
   * talk does. The map of a param is known from two steps only: when the atlas names it otherwise than the step, it stops
   * rather than walk to the wrong map. */
  private visit(action: { place: string; mapId: string }, text: string) {
    const known = this.atlas.maps[action.mapId]?.name;
    if (known !== undefined && known !== action.place) return this.stop('the map of the param is not the place of the step', { step: text, mapId: action.mapId, map: known, place: action.place });
    if (this.mapId === action.mapId) return this.stop('in the map of the step but the server did not advance it', { step: text, mapId: this.mapId });
    const led = new Set(Object.entries(this.atlas.portals).filter(([, p]) => p.mapId === action.mapId).map(([id]) => Number(id)));
    const isDoor = (p: Pick<Place, 'id' | 'name' | 'type'>) => p.type === 0 && (p.name === action.place || led.has(p.id));
    const door = this.places.find(isDoor);
    if (door && this.refused.has(door.id)) return this.stop('portal refused', { step: text, portal: door.id });
    if (door ? this.through(door, text) : this.travel(text, m => m.mapId === action.mapId || m.places.some(isDoor))) {
      if (door) this.awaitingReply = true;
      return;
    }
    this.stop('no known way to the map of the step', { step: text, mapId: action.mapId });
  }

  /** Mobs to fight while waiting for a level: the named kind, or the strongest kind not above own level that is not a
   * boss (a boss ignores c2s/15). */
  private grindTargets() {
    const name = this.options.grind ?? this.mobs.filter(m => m.level <= this.level && !this.bosses.has(m.id)).sort((a, b) => b.level - a.level)[0]?.name;
    return this.mobs.filter(m => m.name === name);
  }

  private onSetup(payload: Buffer) {
    clearTimeout(this.wait);
    // The mob block of s2c/22 starts with the length-prefixed mob id; a late setup may answer an earlier challenge.
    const s = battleSetup(payload), mobId = this.mobs.find(m => payload.includes(new Writer().string(m.id).build()))?.id ?? this.target?.id ?? '?';
    const mob = mobBlock(payload, mobId);
    // The sheet of its picture, for the icons of the app (npm run mobs).
    if (mob && recordSprite(this.atlas, mob.name, mob.sprite)) this.remember();
    this.battleStart = Date.now(); this.hp = s.hp; this.maxHp = s.maxHp; this.battlesStarted++;
    this.log('battle_setup', { uuid: s.uuid, mobId, hp: `${s.hp}/${s.maxHp}`, mob: mob && `${mob.name} ${mob.hp}/${mob.maxHp}`, msAfterChallenge: this.battleStart - this.challenged });
    const skills = this.battleSkills(), potions = this.bag.filter(i => POTIONS[i.itemId] && i.quantity > 0);
    if (skills) this.log('battle_skills', { skills: skills.map(k => `${k.id} ${k.name} ${k.level}: ${k.kind}, ${k.cost} nội lực`), potions: potions.map(p => `${POTIONS[p.itemId].name} ×${p.quantity}`), potionCost: this.options.potionCost });
    if (this.recorder) { this.recorder.start(`${s.me} ${mob?.name ?? mobId}`, this.recordHeader(s, mobId, mob, skills, potions)); this.recorder.packet('s2c', 22, payload); }
    // The bot's notes go to the battle file too, except the move lines that its packets hold.
    const log = (event: string, fields?: Record<string, unknown>) => { this.log(event, fields); if (event !== 'move' && event !== 'choice') this.recorder?.note(event, fields); };
    this.battle = new BattleRunner(s, mobId, { send: (op, p) => this.send(op, p), log, note: (event, fields) => this.recorder?.note(event, fields), onEnd: end => this.onBattleEnd(end), skill: this.options.skill, strategy: this.options.strategy, timedMoveMs: this.options.timedMoveMs,
      mob, memory: this.battleMemory, skills, potions, potionCost: this.options.potionCost, stats: this.attack === undefined ? undefined : { attack: this.attack, level: this.level }, human: this.human });
    this.battle.start();
  }

  /** The first line of a battle file (battle-record.ts): both sides and the bot's settings as the battle opens. Elements
   * as codes and names (1 Hỏa, 2 Lôi, 4 Thủy): the character's from s2c/9, the mob's from its block of s2c/22. */
  private recordHeader(s: ReturnType<typeof battleSetup>, mobId: string, mob: ReturnType<typeof mobBlock>, skills: ReturnType<QuestBot['battleSkills']>,
    potions: QuestBot['bag']) {
    const element = (code?: number) => code === undefined ? undefined : ITEM_ELEMENTS[code];
    const last = this.lastBattle;
    return {
      ...this.options.record?.tags,
      character: s.me, level: this.level, element: this.element, elementName: element(this.element), hp: s.hp, maxHp: s.maxHp,
      combat: this.combat, potentials: this.potentials, skills: [...this.skillLevels].filter(([, level]) => level > 0),
      gear: this.gear.flatMap(g => g ? [{ slot: g.slot, itemId: g.itemId, plus: g.field0, element: g.element, durability: g.durability, stats: g.stats }] : []),
      potions: potions.map(p => ({ slot: p.slot, itemId: p.itemId, quantity: p.quantity })),
      mob: { id: mobId, name: mob?.name, level: mob?.level ?? this.mobs.find(m => m.id === mobId)?.level, element: mob?.element, elementName: element(mob?.element),
        hp: mob?.hp, maxHp: mob?.maxHp, boss: this.bosses.has(mobId) },
      map: this.mapId, zone: this.zone,
      play: { strategy: this.options.strategy, skills: skills?.map(k => k.id) ?? null, skill: this.options.skill, potionCost: this.options.potionCost },
      memory: Object.fromEntries(this.battleMemory),
      // What came just before: the battle's number in the session, the rest since the last one and how that one ended,
      // for learning when to rest or heal (07-auto-battle.md#ghi-trận).
      before: { session: this.battlesStarted, restMs: last ? this.battleStart - last.endedAt : null,
        last: last ? { won: last.won, hp: last.hp, maxHp: last.maxHp, mob: last.mobId } : null },
    };
  }

  /** The skills of options.skills among the learnt ones of the s2c/30 table; undefined without the table (BattleIo.skill
   * then plays as before). */
  private battleSkills() {
    const want = this.options.skills ?? 'auto';
    if (!this.skills.length || want === 'none') return want === 'none' ? [] : undefined;
    const learnt = learntSkills(this.skills, this.skillLevels), only = this.options.skill ? [this.options.skill.id] : want === 'auto' ? undefined : want;
    return only ? learnt.filter(k => only.includes(k.id)) : learnt;
  }

  private onBattleEnd(end: BattleEnd) {
    // The game reloads the map after every battle, won or lost (reloadAfter): the drops wait for it.
    if (this.human.on) this.reload = { stage: 'wait', ended: Date.now() };
    if (end.won) this.wins++; else this.losses++;
    this.hp = end.hp;
    this.lastBattle = { endedAt: Date.now(), won: end.won, hp: end.hp, maxHp: this.maxHp, mobId: end.mobId };
    this.log('battle_end', { ...end, ms: Date.now() - this.battleStart, skillsCast: this.battle?.skillsCast });
    this.recorder?.end({ ...end, ms: Date.now() - this.battleStart, skillsCast: this.battle?.skillsCast });
    this.battle = undefined;
    // Own drops land with the battle end: within 0–58 ms before it in every capture (13-drops-items.md#tỉ-lệ-rơi). A
    // stranger's item in these 600 ms (about 5% of battles, at 4.6 items a minute) is refused for its first 16 s.
    if (end.won && this.options.pickup !== false) {
      const now = Date.now(); this.lootUntil = now + 300; this.picking.clear();
      for (const d of this.drops) if (now - d.at <= 300) this.pick(d);
    }
    const q = this.quest, step = q?.steps[q.current], action = step && this.act(step);
    const counted = q && step && action && 'mob' in action && this.mobs.find(m => m.id === end.mobId)?.name === action.mob;
    // Local count; s2c/1201 replaces it with the server's a few ms later, before next() decides (and advances). A boss
    // (5000 HP for Thủ Lĩnh Sơn Tặc) is not expected to fall: its damage counts won or lost, and a loss does not stop the
    // bot, in a quest step or with --farm. A kill counts only when won.
    const boss = counted && action.kind === 'damage';
    if (!end.won && this.bosses.has(end.mobId)) this.log('boss_loss', { mobId: end.mobId, damage: end.damage });
    if (boss) { q.progress += end.damage; this.log('damage_counted', { step: step.text, progress: `${q.progress}/${action.amount}` }); }
    if (counted && action.kind === 'kill' && end.won) { q.progress++; this.log('kill_counted', { step: step.text, progress: `${q.progress}/${step.required}` }); }
    if (this.surrenderTried) return this.stop('battle over without the surrender');
    if (!end.won && !this.bosses.has(end.mobId) && this.losses >= (this.options.maxLosses ?? 1)) return this.stop('lost a battle');
    if (this.reload) return this.reloadAfter();
    this.later(this.options.restMs ?? 3000);
  }

  /** After a battle, as the game 1.1.1 does (05-battle.md#sau-trận): c2s/11 (the map, the zone stood in, its index)
   * 2.4–4.7 s after the end, c2s/43 0.3–0.8 s after its s2c/11; the drops (still on the ground for the killer) and the
   * next challenge come after it. A s2c/11 that never comes lets the bot go on after 8 s. */
  private reloadAfter() {
    const r = this.reload!;
    clearTimeout(this.wait);
    this.after(this.human.ms(HUMAN.reloadAfterBattle), () => {
      if (this.reload !== r) return;
      r.stage = 'map';
      this.log('map_reload', { mapId: this.mapId, zone: this.zone });
      this.send(11, buildRequest(11, this.maps.request(this.mapId, this.zone)));
      this.reloadWait = setTimeout(() => { if (this.reload === r) { this.log('map_reload_no_answer', { mapId: this.mapId }); this.reloaded(); } }, 8000);
    });
  }
  /** The reload is over: the drops queued meanwhile go one every 200 ms, and the next challenge after them, not before
   * restMs after the battle's end. */
  private reloaded() {
    const r = this.reload;
    if (!r) return;
    this.reload = undefined; clearTimeout(this.reloadWait);
    const picks = this.toPick.length;
    if (picks && !this.pickTimer) this.pickNext();
    this.later(Math.max((this.options.restMs ?? 3000) - (Date.now() - r.ended), picks * 200 + 100));
  }
}
