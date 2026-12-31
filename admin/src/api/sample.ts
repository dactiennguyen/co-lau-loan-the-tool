// Dữ liệu mẫu cho `npm run sample`: xem giao diện khi không có game-server. Tên đều là tên giả.

import type {
  ActionGroup,
  ActionLog,
  ActionStats,
  HistoryLabels,
  JournalLog,
  LoginLog,
  SharedDevices,
  SharedIps,
  LoginDevice,
  ApplyResult,
  GiftBatch,
  GiftCode,
  MapDef,
  MobStats,
  NpcDef,
  PortalDef,
  QuestDef,
  SpawnDef,
  AuditRow,
  BattleLog,
  Boss,
  BossBoard,
  BossSession,
  BossSessionDetail,
  GoldBarExchange,
  CurveRow,
  DropStats,
  GroupStats,
  ItemLog,
  AdminAccountRow,
  MapBossDef,
  MapBossesStatus,
  ConfigChange,
  ConfigInfo,
  ConfigKey,
  ConfigVersionRow,
  DropBand,
  ItemGroup,
  Events,
  ExchangeRules,
  CraftDef,
  DailyRules,
  ItemQty,
  LuckyRules,
  SpendRules,
  SpendStats,
  TopupRules,
  SmithRules,
  WelfareRules,
  WorldBossDef,
  OpenDef,
  GearTuning,
  LevelMail,
  LevelExpRow,
  MarketRules,
  Expect,
  MobDrop,
  MobDrops,
  MobDropsMap,
  QualityBand,
  ShopDef,
  ShopNpc,
  Item,
  ItemDef,
  Listing,
  MapRow,
  MobDef,
  OpsMetrics,
  Page,
  PetStats,
  ExpPotion,
  PlayerDetail,
  PlayerRow,
  PvpReq,
  PvpSideReq,
  SimResult,
  Status,
  StuckRow,
} from "@/types";
import { dropsOf, isMoney, noneOf } from "@/lib/mobDrops";
import { gemDefault } from "@/lib/gems";
import { sampleStatsFetch } from "./sampleStats";
import { samplePvp, sampleStats, type SampleFighter } from "./samplePvp";
import { ALERT_RULES_DEFAULT, sampleAlertsFetch } from "./sampleAlerts";
import { REFERRAL_DEFAULT, sampleReferralFetch } from "./sampleReferral";
import { samplePackageHitsFetch } from "./samplePackageGuard";
import { sampleClanWarLive, sampleClanWarMails, sampleClanWarWeeks } from "./sampleClanWar";
import { DONATE_DEFAULT, DONATE_SAMPLE, sampleDonateFetch } from "./sampleDonate";
import { sampleEmailFetch } from "./sampleEmail";
import { sampleEmailVerifyFetch } from "./sampleEmailVerify";
import { sampleRegisterGuardFetch } from "./sampleRegisterGuard";
import { snowSample, snowStatsSample } from "./sampleSnow";
import { TRIALS_DEFAULT, trialStatsSample } from "./sampleTrials";
import {
  ACTIVITY_DEFAULT,
  ARENA_DEFAULT,
  AUTO_DEFAULT,
  BATTLE_DEFAULT,
  CAMP_DEFAULT,
  CHARACTER_DEFAULT,
  CLAN_RULES_DEFAULT,
  COSTUME_DEFAULT,
  ELEMENTS_DEFAULT,
  GOLD_BAR_DEFAULT,
  PIN_LOCK_DEFAULT,
  ITEM_GROUPS_DEFAULT,
  MOB_AI_DEFAULT,
  GROUND_DEFAULT,
  RAID_DEFAULT,
  SIEGE_DEFAULT,
  CLAN_WAR_DEFAULT,
  WING_DEFAULT,
} from "./sampleRules";
import { rulesProblems } from "@/lib/donate";
import { pinLockProblems } from "@/lib/pinLock";
import { LOGIN_NOTICE_DEFAULT, loginNoticeProblems } from "@/lib/loginNotice";
import { PACKAGE_GUARD_DEFAULT, packageGuardProblems } from "@/lib/packageGuard";
import { PROFILE_DEFAULT, profileProblems } from "@/lib/profile";
import { SITE_DEFAULT, siteProblems } from "@/lib/site";
import { referralProblems } from "@/lib/referral";
import { goldBarProblems, periodStart } from "@/lib/goldBar";
import { activityItemsProblems } from "@/lib/activityItems";
import { CLAN_CORE_DEFAULT, clanCoreProblems } from "@/lib/clanCore";
import { PETS_DEFAULT, petsProblems } from "@/lib/pets";
import { EXP_POTIONS_DEFAULT, expPotionsProblems } from "@/lib/expPotions";
import { wingItemProblems } from "@/lib/wings";
import { mobAiProblems, sampleSmartness, sampleWeights } from "@/lib/mobAi";
import { elementsProblems } from "@/lib/elements";
import { itemGroupUses, itemGroupsProblems } from "@/lib/itemGroups";
import { gearOfLevel, rollPool, type GearInfo } from "@/lib/dropGroups";
import type { ActivityRules, AiWeights, BattleRules, CharacterRules, ClanCore, ClanRules, ElementDef, GoldBarRules, GroundRules, LoginNoticeRules, LuyenNgucRules, MobAiRules, PackageGuardRules, PinLockRules, ProfileRules } from "@/types/rules";
import type { DonateRules } from "@/types/donate";
import type { ReferralRules } from "@/types/referral";
import type { SiteRules } from "@/types/site";
import type { EmailSettings } from "@/types/email";
import { sampleCheck } from "./sampleAccess";
import { sampleView } from "./sampleRole";
import { ApiError } from "@/lib/apiError";
import { GROUPS, ROLES, SPECIAL, effective, roleOf } from "@/lib/perms";
import { fold, startsWithFolded } from "@/lib/text";
import { gear as gameGear } from "virtual:game-items";
import type { ClanDetail } from "@/types/clans";

const now = Date.now();
const H = 3_600_000;
/** 00:00 hôm nay theo giờ Việt Nam. */
const VN_TODAY = Math.floor((now + 7 * H) / 86_400_000) * 86_400_000 - 7 * H;

const maps: MapRow[] = [
  { id: 1, name: "Làng Khởi Đầu", width: 1600, height: 800, players: [] },
  { id: 2, name: "Rừng Tre", width: 2400, height: 800, players: [] },
  { id: 3, name: "Bờ Sông", width: 2000, height: 900, players: [] },
  { id: 5, name: "Thung Lũng Gió", width: 2600, height: 900, players: [] },
  { id: 12, name: "Tam Khê", width: 3000, height: 1000, players: [] },
  { id: 32, name: "Chiến Trường Tranh Bá", width: 2048, height: 704, players: [] },
];

const names = ["Thử Một", "Thử Hai", "Kiếm Khách", "Lam Vũ", "Bạch Vân", "Hắc Long", "Mộc Lan", "Tiểu Hổ", "Thanh Y", "Hoàng Sa"];

/** Dòng mẫu có nhân vật (mã chắc chắn có). */
type SampleRow = PlayerRow & { id: number; gameId: number };

const rows: SampleRow[] = names.map((name, i) => ({
  id: 101 + i,
  gameId: 100_000_101 + i,
  name,
  level: 5 + i * 9,
  map: maps[i % maps.length].id,
  mapName: maps[i % maps.length].name,
  username: `nguoichoi${String(i + 1).padStart(2, "0")}`,
  online: i % 3 !== 2,
  element: [1, 2, 4][i % 3],
  xu: 12_000 * (i + 1) ** 2,
  kim: i * 45,
  goldBar: i % 4 === 1 ? i * 2 : 0,
  locked: i === 6,
  clone: i === 4,
  clanId: null,
  clanName: null,
  platform: ["android", "ios", "windows", "unknown"][i % 4],
}));

/** Tài khoản mẫu chưa tạo nhân vật (chỉ hiện khi lọc `character` là `without` hay `any`). */
const bareRows: PlayerRow[] = ["moidangky01", "moidangky02"].map((username, i) => ({
  id: null,
  gameId: null,
  name: "",
  level: 0,
  map: 0,
  mapName: "",
  username,
  online: false,
  element: 0,
  xu: 0,
  kim: 0,
  goldBar: 0,
  locked: false,
  clone: i === 1,
  clanId: null,
  clanName: null,
  platform: "unknown",
}));

for (const r of rows.filter((r) => r.online)) {
  maps.find((m) => m.id === r.map)!.players.push({
    id: r.id,
    name: r.name,
    level: r.level,
    x: 200 + r.id * 7,
    y: 400,
    battle: r.id % 4 === 0,
  });
}

const status: Status = {
  protocol: 1,
  uptimeSecs: 3 * 3600 + 17 * 60,
  online: rows.filter((r) => r.online).length,
  store: "PostgreSQL",
  maps: 13,
  npcs: 41,
  quests: 58,
  items: 312,
  mobs: 96,
  sessions: 1,
  now,
};

function item(slot: number, itemId: number, name: string, extra: Partial<Item> = {}): Item {
  return {
    slot,
    itemId,
    name,
    qty: 1,
    durability: 0,
    maxDurability: 0,
    locked: true,
    plus: 0,
    element: 0,
    elementName: "",
    quality: 0,
    qualityName: "Thường",
    roll: 0,
    lines: [],
    kind: extra.equipSlot != null ? "Trang bị" : "Khác",
    equipSlot: null,
    level: 0,
    gender: null,
    spiritLevel: null,
    elementMatch: false,
    matchPercent: 0,
    setActive: false,
    ...extra,
  };
}

/** Nhân vật mẫu cho chỉ số: hệ theo mã, điểm mỗi cấp chia cho chỉ số chính của hệ, Thân Pháp, Thể Lực. */
const sampleFighter = (r: SampleRow): SampleFighter => {
  const element = [1, 2, 4][r.id % 3];
  const pts = (r.level - 1) * 4;
  const main = element === 1 ? 0 : element === 2 ? 1 : 2;
  const alloc = [0, 0, 0, 0];
  alloc[main] += Math.floor(pts / 2);
  alloc[main === 1 ? 0 : 1] += Math.floor(pts / 4);
  alloc[3] += pts - Math.floor(pts / 2) - Math.floor(pts / 4);
  return { name: r.name, characterId: r.id, level: r.level, element, alloc };
};

const detail = (id: number): PlayerDetail => {
  const r = rows.find((x) => x.id === id) ?? rows[0];
  const f = sampleFighter(r);
  const st = sampleStats(f, current("character") as CharacterRules);
  return {
    character: {
      id: r.id,
      gameId: r.gameId,
      name: r.name,
      element: f.element,
      elementName: st.elementName,
      level: r.level,
      exp: 12_340,
      expToNext: 100 * r.level * r.level,
      hp: 2_150,
      xu: 1_250_000,
      kim: 120,
      map: r.map,
      mapName: r.mapName,
      x: 420,
      y: 512,
      points: 3,
      skillPoints: 1,
      expX2Until: 0,
      expLockUntil: 0,
      fame: 1_234,
      goldBar: 4_180 + (r.id % 7) * 815,
      title: 726,
      titleName: "Dũng Sĩ Lôi Đài",
      titleUntil: Date.now() + 12 * 86_400_000,
      titles: [
        { title: 723, name: "Đấu Trường Vô Song", until: Date.now() + 3 * 86_400_000 + 5 * 3_600_000, worn: false, expired: false },
        { title: 725, name: "Đấu Trường Quý Quân", until: Date.now() - 3_600_000, worn: false, expired: true },
        { title: 726, name: "Dũng Sĩ Lôi Đài", until: Date.now() + 12 * 86_400_000, worn: true, expired: false },
      ],
      now: Date.now(),
    },
    online: r.online,
    live: r.online ? { id: r.id, name: r.name, level: r.level, x: 431, y: 512, battle: false } : null,
    stats: {
      potentials: st.potentials,
      potentialNames: ["Cường Lực", "Thân Pháp", "Nội Lực", "Thể Lực"],
      alloc: f.alloc,
      attack: st.attack,
      defense: st.defense,
      accuracy: st.accuracy,
      evasion: st.evasion,
      crit: st.crit,
      maxHp: st.maxHp,
    },
    bag: [
      item(0, 2, "Bình nội lực nhỏ", { qty: 37, locked: false, kind: "Dùng được" }),
      item(1, 41, "Đá Lam cấp 3", { qty: 12, kind: "Đá" }),
      item(2, 305, "Kiếm Băng", {
        durability: 48,
        maxDurability: 60,
        plus: 4,
        quality: 2,
        qualityName: "Quý",
        element: 4,
        elementName: "Thủy",
        roll: 917_331,
        equipSlot: 0,
        level: 30,
        lines: [
          { stat: "Tấn công", base: 64, plus: 22 },
          { stat: "Chính xác", base: 18, plus: 6 },
        ],
      }),
      item(3, 312, "Mũ Lửa Thiêng", {
        durability: 40,
        maxDurability: 40,
        plus: 2,
        quality: 3,
        qualityName: "Sử Thi",
        element: 1,
        elementName: "Hỏa",
        roll: 50_112,
        equipSlot: 2,
        level: 28,
        elementMatch: true,
        matchPercent: 5,
        lines: [
          { stat: "Phòng thủ", base: 30, plus: 8 },
          { stat: "Sinh lực", base: 120, plus: 30 },
        ],
      }),
      item(4, 336, "Váy Lụa Hồng", {
        durability: 50,
        maxDurability: 50,
        equipSlot: 1,
        level: 20,
        gender: 1,
        lines: [{ stat: "Phòng thủ", base: 26, plus: 0 }],
      }),
      item(5, 90, "Bùa +5", { qty: 3, kind: "Bùa" }),
      item(6, 904, "Bảo Thạch Tấn Công", { qty: 2, plus: 2, kind: "Khác" }),
    ],
    trial: trialReset.has(id) ? null : { started: now - 2 * H, level: 60, cleared: 2, gates: 3, end: "lost" },
    pinLock: pinUnlocked.has(id) ? null : { autoMinutes: 30, openUntil: 0, fails: 2, blockedUntil: 0 },
    stash: [item(0, 90, "Bùa +5", { qty: 12, kind: "Bùa", locked: true })],
    equipment: [
      item(0, 301, "Kiếm Đồng", {
        durability: 60,
        maxDurability: 60,
        plus: 6,
        quality: 2,
        qualityName: "Quý",
        element: 1,
        elementName: "Hỏa",
        equipSlot: 0,
        level: 25,
        elementMatch: true,
        matchPercent: 5,
        setActive: true,
        // Bảo thạch: 3 lỗ (khảm 2), 2 sao (+2%); phần đá + sao nằm ở `gem` của dòng.
        holes: 3,
        stars: 2,
        gems: [
          { hole: 0, kind: 5, kindName: "Bảo Thạch Tấn Công", level: 3, stat: "Tấn công", value: 6 },
          { hole: 1, kind: 1, kindName: "Bảo Thạch Cường Lực", level: 2, stat: "Cường lực", value: 2 },
        ],
        lines: [
          { stat: "Tấn công", base: 40, plus: 19, gem: 7 },
          { stat: "Cường lực", base: 6, plus: 3, gem: 2 },
        ],
      }),
      item(1, 331, "Giáp Da", {
        durability: 0,
        maxDurability: 50,
        equipSlot: 1,
        level: 10,
        lines: [{ stat: "Phòng thủ", base: 22, plus: 0 }],
      }),
      item(3, 341, "Giày Gió", {
        durability: 9,
        maxDurability: 45,
        plus: 3,
        quality: 1,
        qualityName: "Hiếm",
        element: 2,
        elementName: "Lôi",
        equipSlot: 3,
        level: 22,
        lines: [
          { stat: "Né tránh", base: 14, plus: 5 },
          { stat: "Thân pháp", base: 4, plus: 1 },
        ],
      }),
      item(6, 425, "Slime", {
        plus: 3,
        equipSlot: 6,
        level: 1,
        spiritLevel: 3,
        roll: 0x121,
        lines: [
          { stat: "Kinh nghiệm", base: 5, plus: 0, pct: true },
          { stat: "Sinh lực", base: 3, plus: 0, pct: true },
          { stat: "Sức tấn công", base: 6, plus: 0, pct: true, spirit: true },
          { stat: "Phòng thủ", base: 3, plus: 0, pct: true, spirit: true },
        ],
      }),
    ],
    skills: [
      { id: 1, name: "Hỏa Kiếm", level: 3 },
      { id: 4, name: "Hồi Xuân", level: 1 },
    ],
    quests: [
      { id: 19, name: "Đến Cửu Phong", step: 2, steps: 4, stepText: "Tiêu diệt 20 Sói Xám", progress: 13, need: 20, done: false },
      { id: 3, name: "Lời chào của trưởng làng", step: 3, steps: 3, stepText: "", progress: 0, need: 0, done: true },
    ],
    daily: { day: "2026-11-30", taken: 2, quest: { questId: 501, level: r.level, progress: 4, target: 10 } },
    welfare: {
      month: 202611,
      daysChecked: 17,
      monthClaimed: [1, 2],
      levelClaimed: [10, 20],
      onlineDay: "2026-11-30",
      onlineSecs: 5_400,
      onlineClaimed: [1],
    },
    unreadMail: 2,
    account: {
      username: r.username,
      fullName: "Nguyễn Văn Mẫu",
      birthDate: "2000-01-15",
      email: "ng*********@gmail.com",
      emailVerifiedAt: null,
      lockedUntil: r.id === 103 ? now + 20 * H : null,
      lockReason: r.id === 103 ? "Dùng phần mềm thứ ba" : null,
      locked: r.id === 103,
      clone: r.clone,
    },

    leveling: {
      expToNext: Array.from({ length: 251 }, (_, i) => 100 * (i + 1) * (i + 1)),
      pointsPerLevel: 4,
      skillPointsPerLevel: 1,
    },
    device: sampleDevice(r.id),
    devices: sampleAccountDevices(r.id),
    devicesDays: 30,
  };
};

/** Thiết bị mẫu: 105 có Frida trên máy root, 104 máy sạch, 101 chưa gửi (bản cũ). */
/** Máy mẫu (mã máy đã băm giả) của lịch sử đăng nhập và ô Thiết bị. */
const SAMPLE_DEVICES: LoginDevice[] = [
  { platform: "android", platformName: "Android", model: "Xiaomi Redmi Note 12", os: "Android OS 13 / API-33", id: "3f9a0c7e51b24d68a1e0c4b79d2f6a15" },
  { platform: "android", platformName: "Android", model: "Samsung Galaxy A54", os: "Android OS 14 / API-34", id: "8c21d4e0f7a94b3c9e6d1a2b5f0c7e48" },
  { platform: "ios", platformName: "iOS", model: "iPhone14,5", os: "iOS 17.5.1", id: "b07e6f19c3d54a28e9f1047d6c2b8a93" },
  { platform: "windows", platformName: "Windows", model: "System Product Name (ASUS)", os: "Windows 11 (10.0.22631) 64bit", id: "" },
];

/** Các máy mẫu của một tài khoản: 105 dùng hai máy (một máy chung với nick khác, một máy chỉ có lần sai mật khẩu), 101 chưa có. */
function sampleAccountDevices(id: number): PlayerDetail["devices"] {
  if (id === 101) return [];
  const H = 3_600_000;
  const at = (h: number) => Date.now() - h * H;
  const one = (d: LoginDevice, count: number, fails: number, first: number, last: number, others: number) => ({
    id: d.id, platform: d.platform, platformName: d.platformName, model: d.model, os: d.os,
    count, fails, firstAt: at(first), lastAt: at(last), others,
  });
  if (id === 105)
    return [one(SAMPLE_DEVICES[0], 14, 1, 26 * 24, 0.05, 2), one(SAMPLE_DEVICES[2], 0, 6, 30, 29, 0)];
  return [one(SAMPLE_DEVICES[1], 9, 0, 50, 0.5, 0)];
}

function sampleDevice(id: number): PlayerDetail["device"] {
  const flag = (code: string, name: string) => ({ code, name });
  const checked = [
    flag("root", "Root"),
    flag("emulator", "Giả lập"),
    flag("frida", "Frida"),
    flag("hook", "Hook"),
    flag("debugger", "Debugger"),
    flag("system_debuggable", "Hệ điều hành bản debug"),
  ];
  if (id === 105)
    return {
      platform: "android", platformName: "Android", appVersion: "0.1.118", model: "Xiaomi Redmi Note 12",
      os: "Android OS 13 / API-33", deviceId: SAMPLE_DEVICES[0].id,
      flags: [flag("root", "Root"), flag("frida", "Frida"), flag("hook", "Hook")], checked,
      evidence: ["su:/sbin/su", "maps:frida-agent-64.so", "thread:gum-js-loop", "port:27042", "libc:open trampoline"],
      firstAt: Date.now() - 26 * 3_600_000, at: Date.now() - 2 * 60_000, reports: 7,
    };
  if (id === 101) return null;
  return {
    platform: "android", platformName: "Android", appVersion: "0.1.118", model: "Samsung Galaxy A54",
    os: "Android OS 14 / API-34", deviceId: SAMPLE_DEVICES[1].id,
    flags: [], checked, evidence: [], firstAt: Date.now() - 50 * 3_600_000, at: Date.now() - 30 * 60_000, reports: 1,
  };
}

/** Nhân vật đã gỡ khoá đồ trong lần chạy này. */
const pinUnlocked = new Set<number>();

/** Nhân vật đã được cho leo lại Thập Nhị Ải trong lần chạy này. */
const trialReset = new Set<number>();

const stuck: StuckRow[] = [
  { questId: 19, name: "Đến Cửu Phong", step: 2, stepText: "Tiêu diệt 20 Sói Xám", players: 41 },
  { questId: 12, name: "Thư gửi Thanh Tâm", step: 0, stepText: "Gặp Thanh Tâm ở Bờ Sông", players: 17 },
  { questId: 25, name: "Bí mật hang đá", step: 4, stepText: "Xong các bước, chờ nhận thưởng", players: 6 },
];

const audit: AuditRow[] = Array.from({ length: 12 }, (_, i) => ({
  id: 120 - i,
  at: now - i * 17 * 60_000,
  actor: i % 2 ? "token" : "session:3fa9c2d1",
  action: ["mail.send", "player.kick", "account.lock", "player.edit", "server.announce", "events.set"][i % 6],
  target: i % 6 === 4 ? null : `character:${101 + (i % 10)}`,
  request: i % 6 === 0 ? { to: [101], title: "Quà bảo trì", xu: 500, dedupKey: "bao-tri" } : {},
  result: i % 5 === 3 ? { status: 409, error: "Người chơi đang online" } : { ok: true },
  ok: i % 5 !== 3,
}));

const itemDefs: ItemDef[] = [
  { id: 1, name: "Bình máu nhỏ", kind: "Dùng được", stack: 999, level: 0, rollable: false, sell: 20 },
  { id: 2, name: "Bình nội lực nhỏ", kind: "Dùng được", stack: 999, level: 0, rollable: false, sell: 20 },
  { id: 40, name: "Xu", kind: "Tiền", stack: 1, level: 0, rollable: false, sell: 0 },
  { id: 52, name: "Đá Lam cấp 1", kind: "Đá", stack: 999, level: 0, rollable: false, sell: 50 },
  { id: 90, name: "Bùa +5", kind: "Bùa", stack: 99, level: 0, rollable: false, sell: 500 },
  { id: 120, name: "Hoàn Linh Dược", kind: "Dùng được", stack: 999, level: 0, rollable: false, sell: 100 },
  { id: 301, name: "Kiếm Đồng", kind: "Trang bị", stack: 1, level: 10, rollable: true, sell: 300 },
  { id: 305, name: "Kiếm Băng", kind: "Trang bị", stack: 1, level: 30, rollable: true, sell: 1_200 },
  { id: 331, name: "Giáp Da", kind: "Trang bị", stack: 1, level: 5, rollable: true, sell: 250 },
  { id: 42, name: "Kim", kind: "Tiền", stack: 1, level: 0, rollable: false, sell: 0 },
  { id: 0, name: "Hoàn Linh Dược", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 7, name: "Tăng Kinh Nghiệm", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 9, name: "Kim Thạch", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 10, name: "Huyết Thạch", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 13, name: "Lông Vũ", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 14, name: "Vuốt Quỷ", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 16, name: "Bình Huyết Linh (Rỗng)", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 21, name: "Băng Tâm", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 35, name: "Bùa bảo vệ sơ cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 36, name: "Bùa bảo vệ trung cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 37, name: "Bùa bảo vệ cao cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 38, name: "Bùa bảo vệ siêu cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 816, name: "Bùa bảo vệ thần cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 39, name: "Vé may mắn", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 292, name: "Băng Kiếm", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 393, name: "Cánh Tiên", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 396, name: "Cánh Quỷ", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 734, name: "Cánh Phượng Hoàng", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 735, name: "Cánh Thanh Long", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 736, name: "Cánh Tinh Hà", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 841, name: "Cánh Liên Hoa", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 842, name: "Cánh Điệp Vương", kind: "Trang bị", stack: 1, level: 0, rollable: false },
  { id: 415, name: "Đá cấp 5", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 416, name: "Đá cấp 6", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 417, name: "Đá cấp 7", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 419, name: "Đá cấp 9", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 592, name: "Da Bậc 1", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 593, name: "Da Bậc 2", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 716, name: "Lệnh bài Lôi Đài", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 594, name: "Da Bậc 3", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 598, name: "Quặng Bậc 1", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 599, name: "Quặng Bậc 2", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 600, name: "Quặng Bậc 3", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 604, name: "Gỗ Bậc 1", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 605, name: "Gỗ Bậc 2", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 606, name: "Gỗ Bậc 3", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 610, name: "Linh Thạch Bậc 1", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 611, name: "Linh Thạch Bậc 2", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 612, name: "Linh Thạch Bậc 3", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 616, name: "Chuyển hoá trang bị sơ cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 617, name: "Chuyển hoá trang bị trung cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 618, name: "Chuyển hoá trang bị cao cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 830, name: "Chuyển hoá trang bị siêu cấp", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 10001, name: "Kim Đan Dược", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 10002, name: "Búa Sửa Chữa", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 10003, name: "Trứng Gà", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 10004, name: "Trứng Linh Điểu", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 730, name: "Rương Đá Nâng Cấp", kind: "Khác", stack: 99, level: 0, rollable: false },
  { id: 720, name: "Lam Thiết Bảo Rương", kind: "Khác", stack: 99, level: 51, rollable: false },
  { id: 744, name: "Rương Thú Cưng", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 745, name: "Rương Thần Thú", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 746, name: "Rương Phi Vũ", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 747, name: "Rương Thiên Dực", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 802, name: "Rương Cải Trang", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 803, name: "Rương Thiên Diện", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 825, name: "Ngân Phượng Bảo Rương", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 826, name: "Hoàng Kim Bảo Rương", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 827, name: "Huyền Lôi Bảo Rương", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 828, name: "Thiên Long Bảo Rương", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 837, name: "Hộp Như Ý +14", kind: "Khác", stack: 99, level: 101, rollable: false },
  { id: 838, name: "Hộp Như Ý +16", kind: "Khác", stack: 99, level: 101, rollable: false },
  { id: 839, name: "Hộp Như Ý +18", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 840, name: "Hộp Như Ý +20", kind: "Khác", stack: 99, level: 151, rollable: false },
  { id: 915, name: "Hộp Như Ý Thú Cưng", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 916, name: "Hộp Như Ý Thần Thú", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 917, name: "Hộp Như Ý Phi Vũ", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 918, name: "Hộp Như Ý Thiên Dực", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 919, name: "Bình Kinh Nghiệm Nhỏ", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 920, name: "Bình Kinh Nghiệm Lớn", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 717, name: "Khai Linh Đan", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 817, name: "Người Tuyết Đỏ", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 818, name: "Nón Giáng Sinh", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 819, name: "Khăn Choàng", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 820, name: "Người Tuyết Xanh", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 821, name: "Hoa Tuyết", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 822, name: "Khối Tuyết", kind: "Nguyên liệu", stack: 999, level: 0, rollable: false },
  { id: 823, name: "Hộp Quà Tuyết Đỏ", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 824, name: "Hộp Quà Tuyết Xanh", kind: "Khác", stack: 999, level: 0, rollable: false },
  { id: 423, name: "Thú cưng Slime", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 424, name: "Thú cưng Chồn nhỏ", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 425, name: "Thú cưng Dơi nhỏ", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 627, name: "Thú cưng Linh Điểu", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 630, name: "Thú cưng Thần Long", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 733, name: "Thú cưng Kim Thiềm", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 798, name: "Thú cưng Hồ Ly", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 833, name: "Thú cưng Thỏ Ngọc", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 834, name: "Thú cưng Kỳ Lân", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 835, name: "Thú cưng Mèo Mây", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 836, name: "Thú cưng Gấu Trúc", kind: "Trang bị", stack: 1, level: 1, rollable: false, sell: 0 },
  { id: 413, name: "Đá cấp 3", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 414, name: "Đá cấp 4", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 418, name: "Đá cấp 8", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 60, name: "Vòng Cốt Hổ", kind: "Trang bị", stack: 1, level: 51, rollable: true, sell: 0 },
  { id: 63, name: "Nón Đại Tướng", kind: "Trang bị", stack: 1, level: 51, rollable: true, sell: 0, gender: 0 },
  { id: 277, name: "Thanh Lam Đao", kind: "Trang bị", stack: 1, level: 51, rollable: true, sell: 0 },
  { id: 84, name: "Tiên Mão", kind: "Trang bị", stack: 1, level: 101, rollable: true, sell: 0, gender: 1 },
];

/**
 * Thêm món cho ô chọn món (`GET /items/all`): mọi trang bị của bảng món gốc (`virtual:game-items`, có icon thật: tên, ô
 * mặc, cấp, giới tính như game), đá, bùa.
 */
const extraItems: ItemDef[] = [
  // Cải trang (799–801, loại 6): bốc dòng như cánh, không bán (game-server/docs/rules/items.md#cải-trang).
  ...gameGear.map(([id, name, slot, level, gender]) => ({ id, name, kind: "Trang bị", stack: 1, level, rollable: true, sell: slot === "costume" ? 0 : level * 30, gender, slot })),
  ...[1, 2, 3, 4, 5, 6, 7, 8, 9].map((lv) => ({ id: 1200 + lv, name: `Đá Đỏ cấp ${lv}`, kind: "Đá", stack: 999, level: 0, rollable: false, sell: 50 * lv })),
  ...[1, 2, 3, 4, 5].map((n) => ({ id: 1220 + n, name: `Bùa Đập +${n + 5}`, kind: "Bùa", stack: 99, level: 0, rollable: false, sell: 500 * n })),
];

/** Ô mặc của trang bị mẫu (server: `EquipSlot`): theo bảng gốc khi có mã, không thì đoán theo tên. */
const gearSlot = new Map(gameGear.map(([id, , slot]) => [id, slot]));
function sampleSlot(d: ItemDef): string | null {
  if (d.kind !== "Trang bị") return null;
  const known = gearSlot.get(d.id);
  if (known) return known;
  const n = d.name.toLowerCase();
  const guess: [RegExp, string][] = [[/nón|mũ|mão/, "hat"], [/áo|giáp/, "armor"], [/nhẫn/, "ring"], [/giày|hài/, "shoes"], [/vòng|dây chuyền/, "necklace"], [/cánh/, "wing"], [/thú|linh/, "pet"]];
  return guess.find(([re]) => re.test(n))?.[1] ?? "weapon";
}

/** Cả bảng món như `GET /items/all` (tiền trước khi xếp): hai loại tiền, rồi cả bảng theo mã; loại chỉ có Trang bị, Đá, Bùa,
 * Dùng được, Khác, Tiền. Kỳ vọng rơi của mẫu dùng bảng này để mở rộng dòng `gear_level` như server. */
let allCache: (ItemDef & GearInfo)[] | null = null;
function allItems(): (ItemDef & GearInfo)[] {
  if (allCache) return allCache;
  const kinds = new Set(["Trang bị", "Đá", "Bùa", "Dùng được", "Tiền"]);
  allCache = [...itemDefs, ...extraItems]
    .filter((d, i, a) => a.findIndex((x) => x.id === d.id) === i && d.id !== 0)
    .map((d) => {
      // Trang bị có trong bảng gốc: cấp, giới tính như game.
      const g = gameGear.find(([id]) => id === d.id);
      const gear = g && d.kind === "Trang bị" ? { level: g[3], gender: g[4] } : {};
      return { ...d, kind: kinds.has(d.kind) ? d.kind : "Khác", gender: d.gender ?? null, ...gear, slot: d.slot ?? sampleSlot(d) };
    });
  return allCache;
}

const mobs: MobDef[] = [
  { id: 1, name: "Thỏ Rừng", level: 1, element: 0, hp: 60, boss: false },
  { id: 7, name: "Sói Xám", level: 18, element: 2, hp: 820, boss: false },
  { id: 14, name: "Hổ Vằn", level: 42, element: 1, hp: 3_900, boss: false },
  { id: 259, name: "Ma Binh Nhất Cấp", level: 30, element: 1, hp: 627, boss: false },
  { id: 800, name: "Bạch Hổ", level: 60, element: 4, hp: 1_000_000, boss: true },
  { id: 950, name: "Hổ Tinh", level: 45, element: 1, hp: 60_000, boss: true },
];

/** Quái rớt đúng một món theo trọng số `chance` (world.toml `drop_one`, boss lang thang). */
const DROP_ONE = new Set([950]);

const listings: Listing[] = itemDefs.slice(0, 6).map((d, i) => ({
  id: 900 + i,
  item: item(0, d.id, d.name, { qty: d.stack > 1 ? 10 * (i + 1) : 1, locked: false, plus: d.rollable ? i : 0 }),
  // Tin thứ 3 bán bằng Kim (khác game gốc, chủ game chọn 13/12).
  price: i === 2 ? 200 : 25_000 * (i + 1),
  currency: i === 2 ? "kim" : "xu",
  sellerId: rows[i].id,
  seller: rows[i].name,
  listedAt: now - (i + 1) * 3 * H,
  expiresAt: now + (21 - i * 4) * H,
  expired: i === 5,
}));

/** Bảng sát thương mẫu: Bạch Hổ đang mở có người ở bậc 2, 3; boss khác chưa ai đánh. */
function bossBoard(spawn: number): BossBoard {
  const b = bosses.find((x) => x.spawn === spawn) ?? bosses[0];
  const names = ["NguoiChoiA", "NguoiChoiB", "NguoiChoiC", "NguoiChoiD", "NguoiChoiE", "NguoiChoiF", "NguoiChoiG"];
  const rows = (tier: number, base: number, n: number) =>
    b.spawn !== 6
      ? []
      : names.slice(0, n).map((name, i) => ({
          rank: i + 1,
          id: 1000 + tier * 100 + i,
          name: `${name}${tier}`,
          level: [40, 75, 130, 160][tier - 1],
          damage: Math.round(base / (i + 1.3)),
        }));
  const tiers: BossBoard["tiers"] = [
    { tier: 1, minLevel: 30, maxLevel: 50, threshold: 3_000, count: 0, rows: [] },
    { tier: 2, minLevel: 51, maxLevel: 100, threshold: 12_000, count: 0, rows: rows(2, 40_000, 5) },
    { tier: 3, minLevel: 101, maxLevel: 150, threshold: 30_000, count: 0, rows: rows(3, 210_000, 7) },
    { tier: 4, minLevel: 151, maxLevel: 0, threshold: 30_000, count: 0, rows: [] },
  ].map((t) => ({
    ...t,
    count: t.rows.length,
    reached: t.rows.filter((r) => r.damage >= t.threshold).length,
    totalDamage: t.rows.reduce((s, r) => s + r.damage, 0),
  }));
  return { spawn: b.spawn, phase: b.phase, session: b.session, started: b.started, hp: b.hp, maxHp: b.maxHp, killer: null, tiers };
}

const bosses: Boss[] = [
  {
    spawn: 6,
    name: "Bạch Hổ",
    map: 24,
    mapName: "Hang Bạch Hổ",
    phase: "open",
    session: 12,
    hp: 612_400,
    maxHp: 1_000_000,
    fighting: 9,
    players: 23,
    started: now - 18 * 60_000,
    endsAt: now + 42 * 60_000,
    nextOpen: now - 18 * 60_000,
    daily: "21:00",
    openMins: 60,
  },
  {
    spawn: 7,
    name: "Hỏa Kỳ Lân",
    map: 18,
    mapName: "Núi Lửa",
    phase: "killed",
    session: 4,
    hp: 0,
    maxHp: 600_000,
    fighting: 0,
    players: 0,
    started: now - 26 * H,
    endsAt: null,
    nextOpen: now + 3 * H,
    daily: "12:00",
    openMins: 30,
  },
];

// ---- Lịch sử boss thế giới (GET /bosses/history, /bosses/history/{id}): phiên đã xong, tên giả ----
const bossHistory: BossSessionDetail[] = (() => {
  const tiersDef = [
    { tier: 1, minLevel: 30, maxLevel: 50, threshold: 3_000, level: 42 },
    { tier: 2, minLevel: 51, maxLevel: 100, threshold: 12_000, level: 78 },
    { tier: 3, minLevel: 101, maxLevel: 150, threshold: 30_000, level: 128 },
    { tier: 4, minLevel: 151, maxLevel: 0, threshold: 30_000, level: 156 },
  ];
  const first = ["Kiếm", "Phong", "Long", "Hổ", "Vân", "Tuyết", "Lôi", "Nguyệt", "Thiên", "Hắc", "Bạch", "Ngọc"];
  const last = ["Khách", "Vũ", "Ảnh", "Tử", "Hiệp", "Sát", "Nhi", "Vương", "Phi", "Dạ", "Lang"];
  const rand = (seed: number) => {
    const x = Math.sin(seed * 12.9898) * 43758.5453;
    return x - Math.floor(x);
  };
  // [spawn, giờ trước, bị hạ?, số người mỗi bậc, phần máu mất khi tẩu thoát, người vào mà không gây sát thương]
  const plan: [number, number, boolean, number[], number, number][] = [
    [6, 24, true, [3, 9, 22, 6], 1, 4],
    [7, 33, true, [0, 4, 12, 3], 1, 1],
    [6, 48, false, [2, 5, 14, 0], 0.72, 3],
    [6, 72, true, [4, 11, 19, 7], 1, 6],
    [7, 81, false, [0, 2, 6, 1], 0.38, 0],
    [6, 96, true, [1, 8, 21, 5], 1, 2],
    [6, 120, false, [0, 0, 3, 0], 0.09, 2],
    [7, 129, true, [2, 6, 10, 2], 1, 1],
    [6, 144, true, [5, 10, 18, 4], 1, 5],
    [6, 168, false, [0, 0, 0, 0], 0, 3],
    [6, 192, true, [3, 7, 20, 6], 1, 4],
    [7, 201, false, [1, 3, 8, 0], 0.55, 2],
    [6, 216, true, [2, 9, 17, 3], 1, 3],
    [6, 240, true, [4, 12, 22, 8], 1, 7],
    [6, 264, false, [1, 4, 9, 2], 0.81, 1],
    [7, 273, true, [0, 5, 11, 4], 1, 2],
    [6, 288, true, [2, 8, 16, 5], 1, 3],
    [6, 312, true, [3, 10, 19, 6], 1, 4],
    [7, 321, false, [0, 1, 4, 0], 0.27, 1],
    [6, 336, true, [2, 7, 15, 3], 1, 2],
    [6, 360, true, [4, 11, 21, 7], 1, 5],
    [6, 384, false, [1, 2, 7, 1], 0.64, 0],
  ];
  const sessionNo: Record<number, number> = { 6: 12, 7: 4 };
  return plan.map(([spawn, hoursAgo, killed, counts, lost, idle], i) => {
    const boss = bosses.find((b) => b.spawn === spawn)!;
    const maxHp = boss.maxHp;
    const started = now - hoursAgo * H;
    const ended = started + (killed ? 18 + Math.round(rand(i + 1) * 30) : spawn === 6 ? 60 : 30) * 60_000;
    const target = Math.round(maxHp * lost);
    // Trọng số từng người, chia lại cho đủ phần máu boss mất.
    const raw = tiersDef.map((t) =>
      Array.from({ length: counts[t.tier - 1] }, (_, k) => ({ k, w: (t.tier + 1) * (0.2 + rand(i * 97 + t.tier * 13 + k)) ** 2 })),
    );
    const sum = raw.flat().reduce((a, r) => a + r.w, 0) || 1;
    const tiers = tiersDef
      .map((t, ti) => {
        const rows = raw[ti]
          .map(({ k, w }) => ({
            id: 2000 + t.tier * 100 + ((k * 7 + i * 3) % 60),
            name: `${first[(k + i + ti) % first.length]}${last[(k * 3 + ti + i * 2) % last.length]}${t.tier}${k}`,
            level: Math.max(t.minLevel, t.level + Math.round((rand(i * 31 + k + ti) - 0.5) * 16)),
            damage: Math.max(1, Math.round((w / sum) * target)),
          }))
          .sort((a, b) => b.damage - a.damage)
          .map((r, rank) => ({ rank: rank + 1, ...r, reached: r.damage >= t.threshold }));
        return {
          tier: t.tier,
          minLevel: t.minLevel,
          maxLevel: t.maxLevel,
          threshold: t.threshold,
          count: rows.length,
          reached: rows.filter((r) => r.reached).length,
          totalDamage: rows.reduce((a, r) => a + r.damage, 0),
          rows,
        };
      })
      .filter((t) => t.count > 0);
    const dealt = tiers.reduce((a, t) => a + t.totalDamage, 0);
    // Người kết liễu: một người bất kỳ của bậc đông nhất (không phải lúc nào cũng là hạng 1).
    const big = tiers.reduce<(typeof tiers)[number] | undefined>((a, t) => (!a || t.count > a.count ? t : a), undefined);
    const hit = killed && big ? big.rows[Math.floor(rand(i + 7) * big.rows.length)] : undefined;
    sessionNo[spawn] -= 1;
    return {
      id: 140 - i,
      spawn,
      bossName: boss.name,
      mapName: boss.mapName,
      session: Math.max(1, sessionNo[spawn]),
      started,
      ended,
      outcome: killed ? "killed" : "escaped",
      hp: killed ? 0 : Math.max(1, maxHp - dealt),
      maxHp,
      participants: tiers.reduce((a, t) => a + t.count, 0) + idle,
      killer: hit && big ? { id: hit.id, name: hit.name, tier: big.tier, damage: hit.damage } : null,
      leaders: tiers.map((t) => ({
        tier: t.tier,
        minLevel: t.minLevel,
        maxLevel: t.maxLevel,
        id: t.rows[0].id,
        name: t.rows[0].name,
        level: t.rows[0].level,
        damage: t.rows[0].damage,
      })),
      tiers,
    };
  });
})();

// ---- Thanh vàng: lịch sử đổi (GET /gold-bar/history) theo luật mặc định, tên giả ----
const goldBarHistory: GoldBarExchange[] = (() => {
  const { cap, period, first, next } = GOLD_BAR_DEFAULT;
  const COUNT = 64;
  const taken = new Set<string>();
  const out: GoldBarExchange[] = [];
  // Cũ trước, rải trong khoảng 5 tuần: lần đầu của tài khoản trong kỳ là `first`, các lần sau là `next`.
  for (let i = 0; i < COUNT; i++) {
    const at = now - (COUNT - i) * 13 * H - (i % 5) * 7 * 60_000;
    const who = rows[i % 3 === 0 ? 0 : (i * 7) % rows.length];
    const start = periodStart(period, at);
    const key = `${who.username}|${start}`;
    const tier = taken.has(key) ? "next" : "first";
    taken.add(key);
    const before = cap + ((i * 37) % 60) * 2;
    out.push({
      id: 5000 + i,
      at,
      username: who.username,
      characterId: who.id,
      // Một nhân vật đã bị xoá: server trả tên rỗng.
      name: i === 20 ? "" : who.name,
      periodStart: start,
      tier,
      ...(tier === "first" ? first : next),
      cap,
      before,
      after: before - cap,
    });
  }
  return out.reverse();
})();

/** Bộ lọc của GET /gold-bar/history: mã nhân vật, tiền tố tên nhân vật, tiền tố tài khoản, `from` ≤ lúc đổi < `to`. */
function goldBarMatch(r: GoldBarExchange, q: URLSearchParams): boolean {
  const n = (k: string) => (q.get(k) ? Number(q.get(k)) : undefined);
  const [name, username] = [q.get("name") ?? "", q.get("username") ?? ""];
  return (
    (n("characterId") == null || r.characterId === n("characterId")) &&
    (!name || startsWithFolded(r.name, name)) &&
    (!username || r.username.toLowerCase().startsWith(username.trim().toLowerCase())) &&
    (n("from") == null || r.at >= (n("from") ?? 0)) &&
    (n("to") == null || r.at < (n("to") ?? 0))
  );
}

// ---- Sự kiện: mức gốc và lịch, như GET /events ----
let eventsVersion = 3;
const schedule: Omit<Events["schedule"][number], "status" | "summary">[] = [
  { id: 1, name: "Cuối tuần x2 Xu", startMs: now - 5 * H, endMs: now + 43 * H, xuPercent: 200, expPercent: null, dropPercent: null },
  { id: 2, name: "Mừng máy chủ mới", startMs: now + 50 * H, endMs: now + 74 * H, xuPercent: null, expPercent: 150, dropPercent: 120 },
  { id: 3, name: "Bảo trì đền bù", startMs: now - 80 * H, endMs: now - 70 * H, xuPercent: 300, expPercent: null, dropPercent: null },
];
let base = { xuPercent: 100, expPercent: 100, dropPercent: 100 };

function factor(p: number) {
  return `×${(p / 100).toLocaleString("vi-VN", { maximumFractionDigits: 2 })}`;
}

function events(): Events {
  const t = Date.now();
  const rows = [...schedule]
    .sort((a, b) => a.startMs - b.startMs)
    .map((s) => ({
      ...s,
      status: (t < s.startMs ? "upcoming" : t >= s.endMs ? "past" : "active") as Events["schedule"][number]["status"],
      summary: [
        s.xuPercent != null ? `Xu ${factor(s.xuPercent)}` : "",
        s.expPercent != null ? `EXP ${factor(s.expPercent)}` : "",
        s.dropPercent != null ? `Tỉ lệ rơi ${factor(s.dropPercent)}` : "",
      ]
        .filter(Boolean)
        .join(", "),
    }));
  const effective = { ...base };
  for (const s of rows.filter((r) => r.status === "active")) {
    effective.xuPercent = Math.max(effective.xuPercent, s.xuPercent ?? 0);
    effective.expPercent = Math.max(effective.expPercent, s.expPercent ?? 0);
    effective.dropPercent = Math.max(effective.dropPercent, s.dropPercent ?? 0);
  }
  return { base, effective, schedule: rows, xuDefault: 100, min: 1, max: 1000, version: eventsVersion, now: t };
}

// ---- Cấu hình sửa lúc chạy: mặc định "world.toml" và bản sửa, như /config/{key} ----
const npcs: ShopNpc[] = [
  { id: 101, name: "Trưởng Làng", map: 1, mapName: "Làng Khởi Đầu", shops: 0 },
  { id: 106, name: "Lái Buôn", map: 1, mapName: "Làng Khởi Đầu", shops: 2 },
  { id: 120, name: "Thợ Rèn", map: 3, mapName: "Bờ Sông", shops: 1 },
  { id: 131, name: "Đổi Kim", map: 12, mapName: "Tam Khê", shops: 0 },
  { id: 169, name: "Thương nhân Lôi Đài", map: 29, mapName: "Lôi Đài", shops: 1 },
];

/** `[luyen_nguc]` mặc định của world.toml (`LuyenNgucRules::default`). */
const LUYEN_NGUC_DEFAULT: LuyenNgucRules = {
  floors: [[18, 1], [19, 2], [20, 3], [21, 4]],
  exp_percent: 200,
  xu_percent: 100,
  band_drop_percent: 100,
  // Như `[[luyen_nguc.drop_bands]]` của world.toml: mỗi tầng một nhóm cấp, Rương đồ + Rương tiền.
  drop_bands: [{"min_level": 1, "max_level": 59, "chests": [{"name": "Rương đồ", "chance": 0.85, "groups": [{"name": "Đá", "weight": 20, "items": [413, 413, 414], "min": 1, "max": 1, "quality": 1}, {"name": "Trang bị cấp 21", "weight": 5, "gear_level": 21, "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Nguyên liệu Bậc 1", "weight": 60, "item_group": "nguyen_lieu_1", "min": 3, "max": 8, "items": [], "quality": 1}, {"name": "Linh Châu", "weight": 4, "item_group": "linh_chau", "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Bùa bảo vệ", "weight": 3, "items": [35], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Gà", "weight": 3, "items": [10003], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Linh Điểu", "weight": 0.5, "items": [10004], "min": 1, "max": 1, "quality": 1}, {"name": "Bình Huyết Linh", "weight": 2, "items": [16], "min": 1, "max": 1, "quality": 1}]}, {"name": "Rương tiền", "chance": 0.5, "groups": [{"name": "Xu", "weight": 50, "items": [40], "min": 550, "max": 850, "quality": 1}]}], "rolls": []}, {"min_level": 60, "max_level": 89, "chests": [{"name": "Rương đồ", "chance": 0.85, "groups": [{"name": "Đá", "weight": 20, "items": [414, 414, 415], "min": 1, "max": 1, "quality": 1}, {"name": "Trang bị cấp 51", "weight": 3, "gear_level": 51, "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Nguyên liệu Bậc 2", "weight": 60, "item_group": "nguyen_lieu_2", "min": 3, "max": 8, "items": [], "quality": 1}, {"name": "Linh Châu", "weight": 5, "item_group": "linh_chau", "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Bùa bảo vệ", "weight": 3, "items": [35, 36], "min": 1, "max": 1, "quality": 1}, {"name": "Chuyển hoá trang bị", "weight": 2, "items": [616], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Gà", "weight": 3, "items": [10003], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Linh Điểu", "weight": 0.6, "items": [10004], "min": 1, "max": 1, "quality": 1}, {"name": "Bình Huyết Linh", "weight": 2, "items": [16], "min": 1, "max": 1, "quality": 1}]}, {"name": "Rương tiền", "chance": 0.5, "groups": [{"name": "Xu", "weight": 50, "items": [40], "min": 1000, "max": 1300, "quality": 1}]}], "rolls": []}, {"min_level": 90, "max_level": 119, "chests": [{"name": "Rương đồ", "chance": 0.85, "groups": [{"name": "Đá", "weight": 20, "items": [415, 415, 416], "min": 1, "max": 1, "quality": 1}, {"name": "Trang bị cấp 51", "weight": 3, "gear_level": 51, "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Nguyên liệu Bậc 3", "weight": 60, "item_group": "nguyen_lieu_3", "min": 3, "max": 8, "items": [], "quality": 1}, {"name": "Linh Châu", "weight": 6, "item_group": "linh_chau", "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Bùa bảo vệ", "weight": 3, "items": [36, 37], "min": 1, "max": 1, "quality": 1}, {"name": "Chuyển hoá trang bị", "weight": 2, "items": [616, 617], "min": 1, "max": 1, "quality": 1}, {"name": "Bảo rương", "weight": 1, "items": [720], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Gà", "weight": 3, "items": [10003], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Linh Điểu", "weight": 0.8, "items": [10004], "min": 1, "max": 1, "quality": 1}, {"name": "Bình Huyết Linh", "weight": 2, "items": [16], "min": 1, "max": 1, "quality": 1}]}, {"name": "Rương tiền", "chance": 0.5, "groups": [{"name": "Xu", "weight": 50, "items": [40], "min": 1400, "max": 1800, "quality": 1}]}], "rolls": []}, {"min_level": 120, "max_level": 250, "chests": [{"name": "Rương đồ", "chance": 0.85, "groups": [{"name": "Đá", "weight": 20, "items": [416, 416, 417], "min": 1, "max": 1, "quality": 1}, {"name": "Trang bị cấp 101", "weight": 1.5, "gear_level": 101, "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Nguyên liệu Bậc 3", "weight": 60, "item_group": "nguyen_lieu_3", "min": 3, "max": 8, "items": [], "quality": 1}, {"name": "Linh Châu", "weight": 6, "item_group": "linh_chau", "items": [], "min": 1, "max": 1, "quality": 1}, {"name": "Bùa bảo vệ", "weight": 3, "items": [37, 38], "min": 1, "max": 1, "quality": 1}, {"name": "Chuyển hoá trang bị", "weight": 2, "items": [617, 618], "min": 1, "max": 1, "quality": 1}, {"name": "Bảo rương", "weight": 1.5, "items": [720, 721], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Gà", "weight": 3, "items": [10003], "min": 1, "max": 1, "quality": 1}, {"name": "Trứng Linh Điểu", "weight": 1, "items": [10004], "min": 1, "max": 1, "quality": 1}, {"name": "Bình Huyết Linh", "weight": 2, "items": [16], "min": 1, "max": 1, "quality": 1}]}, {"name": "Rương tiền", "chance": 0.5, "groups": [{"name": "Xu", "weight": 50, "items": [40], "min": 1800, "max": 2400, "quality": 1}]}], "rolls": []}] as DropBand[],
};

const span = (from: number, to: number) => Array.from({ length: to - from + 1 }, (_, i) => from + i);
/** Món của Hộp Như Ý theo cấp, như world.toml (thiếu nón 90: mã đó trong mẫu là Bùa +5). */
const chooserGear = {
  101: [84, 87, 93, 135, 138, 141, 144, 183, 186, 189, 192, 234, 237, 240, 243, 282, 288, 294, 297, 300, 303, 381, 384, 387, 390, ...span(692, 699), ...span(712, 715)],
  151: [...span(738, 743), ...span(750, 797)],
};

const defaults: Record<ConfigKey, unknown> = {
  drop_bands: [
    {
      min_level: 1,
      max_level: 30,
      rolls: [
        { chance: 1, items: [40], min: 80, max: 160, quality: 1 },
        { chance: 0.08, items: [52], min: 1, max: 1, quality: 1, unlocked: 0.1 },
        { chance: 0.02, items: [301, 331], min: 1, max: 1, quality: 1 },
      ],
    },
    {
      min_level: 31,
      max_level: 60,
      rolls: [
        { chance: 1, items: [40], min: 300, max: 600, quality: 1 },
        { chance: 0.05, items: [305], min: 1, max: 1, quality: 2 },
        // Đá chia phần (mã lặp = nhiều phần) và một dòng trang bị cấp 21 như world.toml: trang Bảng rơi hiện "67% / 33%" và
        // "Trang bị cấp 21 (30 món)".
        { chance: 0.21, items: [1203, 1203, 1204], min: 1, max: 1, quality: 1 },
        { chance: 0.039, items: [50, 59, 68, 104, 110, 119, 149, 200, 247, 248, 257, 267, 270, 285, 315, 333, 342, 519, 526, 536, 541, 676, 677, 678, 679, 680, 681, 703, 704, 705], min: 1, max: 1, quality: 1 },
        // Dòng tự cập nhật: server lấy mọi trang bị thường cấp 51 (`gear_level`), trang hiện "Trang bị cấp 51 (tự cập nhật, N món)".
        { chance: 0.02, items: [], gear_level: 51, min: 1, max: 1, quality: 1 },
      ],
    },
    // Kiểu rương (như world.toml): Rương đồ (Đá, Nguyên liệu theo nhóm vật phẩm, trang bị cấp 51) và Rương tiền.
    {
      min_level: 61,
      max_level: 100,
      rolls: [],
      chests: [
        {
          name: "Rương đồ",
          chance: 0.77,
          groups: [
            { name: "Đá", weight: 20, items: [1203, 1203, 1204], min: 1, max: 1, quality: 1 },
            { name: "Nguyên liệu Bậc 2", weight: 70, items: [], item_group: "nguyen_lieu_2", min: 2, max: 6, quality: 1 },
            { name: "Trang bị cấp 51", weight: 1.6, items: [], gear_level: 51, min: 1, max: 1, quality: 1 },
          ],
        },
        { name: "Rương tiền", chance: 0.4, groups: [{ name: "Xu", weight: 40, items: [40], min: 642, max: 785, quality: 1 }] },
      ],
    },
  ] satisfies DropBand[],
  mob_drops: {
    "800": [{ item: 90, qty: 1, chance: 0.3, unlocked: 0.5 }],
    "950": {
      drops: [
        { item: 415, qty: 1, chance: 0.4 },
        { item: 416, qty: 1, chance: 0.24 },
        { item: 40, qty: 30_000, chance: 0.12 },
        { item: 305, qty: 1, chance: 0.04, unlocked: 0.25 },
      ],
      none: 0.2,
    },
  } satisfies MobDropsMap,
  drop_quality: [
    { level: 1, weights: [70, 25, 5, 0] },
    { level: 40, weights: [55, 32, 11, 2] },
  ] satisfies QualityBand[],
  shops: [
    { id: 5, npc: 106, name: "Vũ khí", currency: 0, rows: [{ slot: 1, item: 301, price: 1_500 }, { slot: 2, item: 331, price: 1_200 }] },
    {
      id: 6,
      npc: 106,
      name: "Dược phẩm",
      currency: 0,
      rows: [
        { slot: 1, item: 1, price: 50 },
        { slot: 2, item: 2, price: 60, lock_rate: 3_000 },
      ],
    },
    { id: 9, npc: 120, name: "Bùa", currency: 2, rows: [{ slot: 1, item: 90, price: 20 }, { slot: 2, item: 52, price: 300, currency: 0 }] },
    // Trả bằng vật phẩm 716 (Lệnh bài Lôi Đài), giới hạn mỗi tuần như world.toml.
    {
      id: 14,
      npc: 169,
      name: "Cửa hàng Lôi Đài",
      currency: 0,
      pay_item: 716,
      rows: [
        { slot: 1000000003, item: 415, price: 3, week: 3 },
        { slot: 1000000012, item: 416, price: 10, week: 3 },
        { slot: 1000000004, item: 21, price: 10, week: 10 },
        { slot: 1000000005, item: 16, price: 500, week: 3, currency: 2, lock_rate: 0 },
      ],
    },
  ] satisfies ShopDef[],
  kim_exchange: { npc: 131, kim: 1, xu: 10_000 } satisfies ExchangeRules,
  map_bosses: [
    { spawn: 34, enabled: true, hp: null, zones: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], count: 0, respawn_secs: null },
    { spawn: 67, enabled: true, hp: null, zones: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], count: 0, respawn_secs: null },
    { spawn: 99, enabled: true, hp: null, zones: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], count: 0, respawn_secs: null },
    { spawn: 130, enabled: true, hp: null, zones: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], count: 0, respawn_secs: null },
    { spawn: 193, enabled: true, hp: null, zones: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], count: 0, respawn_secs: null },
    // Boss lang thang: cùng `roam` là một con của cả server.
    ...[622, 623, 624, 625].map((spawn) => ({ spawn, enabled: true, hp: 4_000_000, zones: Array.from({ length: 100 }, (_, z) => z), count: 0, respawn_secs: 1800, roam: "Chằn Tinh", prizes: [
      { count: 18, picks: [{ item: 606, qty: 2, weight: 7_000, locked: true }, { item: 40, qty: 50_000, weight: 3_000, locked: true }] },
      { count: 2, picks: [{ item: 748, qty: 1, weight: 10_000, locked: false }] },
    ], last_hit: [{ item: 42, qty: 50, weight: 8_000, locked: true }, { item: 748, qty: 1, weight: 2_000, locked: true }] })),
    ...[626, 627].map((spawn) => ({ spawn, enabled: true, hp: 10_000_000, zones: Array.from({ length: 100 }, (_, z) => z), count: 0, respawn_secs: 1800, roam: "Hà Bá Tướng", fight: "timed" as const, remind_secs: 300 })),
  ] satisfies MapBossDef[],
  maps: maps.map(({ id, name, width, height }) => ({ id, name, width, height })) satisfies MapDef[],
  npcs: [
    { id: 101, name: "Trưởng Làng", map: 1, x: 420, y: 560, shop: [] },
    { id: 106, name: "Lái Buôn", map: 1, x: 760, y: 560, shop: [] },
    { id: 120, name: "Thợ Rèn", map: 3, x: 900, y: 640, shop: [] },
    { id: 131, name: "Đổi Kim", map: 12, x: 1500, y: 700, shop: [] },
    { id: 169, name: "Thương nhân Lôi Đài", map: 29, x: 1568, y: 544, shop: [] },
    { id: 102, name: "Già Làng Trần Bá", map: 1, x: 336, y: 576, shop: [], menu: [{ label: "Nhiệm vụ hàng ngày" }, { label: "Điểm năng động" }, { label: "Đổi Kim" }, { label: "Mã quà tặng" }] },
    { id: 103, name: "Thợ May Bà Tư", map: 1, x: 700, y: 608, shop: [], menu: [{ label: "Nón Nam\n[Xu]" }, { label: "Nón Nữ\n[Xu]" }, { label: "Giáp Nam\n[Xu]" }, { label: "Giáp Nữ\n[Xu]" }, { label: "Trang sức\n[Xu]" }] },
    { id: 104, name: "Chủ Chợ Ngọc Nga", map: 1, x: 915, y: 512, shop: [], menu: [{ label: "Chợ trời" }, { label: "Bán\nvật phẩm" }, { label: "Đang bán" }, { label: "Kho đồ" }] },
    { id: 111, name: "Đội Trưởng Lê Dũng", map: 1, x: 1167, y: 672, shop: [], menu: [{ label: "Vào doanh trại" }, { label: "Vào Đấu Trường" }, { label: "Vào Tranh Bá" }, { label: "Đóng" }] },
    {
      id: 161, name: "Thợ Rèn Lão Thiết", map: 1, x: 712, y: 512, shop: [], menu: [
        { label: "Nâng cấp [Thường]" }, { label: "Nâng cấp [Cẩn thận]" }, { label: "Luyện đá" },
        { label: "Chế tạo", menu: [
          { label: "Chế tạo trang bị", menu: ["Nón", "Áo", "Vũ khí", "Nhẫn", "Giày", "Dây chuyền"].map((label) => ({ label })) },
          { label: "Chế tạo cánh" }, { label: "Chế Băng Kiếm" }, { label: "Ghép Nhẫn Luyện Ngục" }, { label: "Ghép bùa" },
        ] },
        { label: "Trang bị", menu: ["Nâng sao", "Chuyển hoá trang bị", "Đổi hệ trang bị", "Tách đá"].map((label) => ({ label })) },
        { label: "Bảo thạch", menu: ["Đục lỗ", "Khảm bảo thạch", "Gỡ bảo thạch", "Chế Tạo Bảo Thạch", "Dung hợp bảo thạch"].map((label) => ({ label })) },
        { label: "Linh thú & cánh", menu: ["Khai Linh", "Tẩy Linh", "Phóng sinh", "Tẩy cánh, cải trang"].map((label) => ({ label })) },
      ],
    },
  ] satisfies NpcDef[],
  portals: [
    { id: 1, name: "Rừng Tre", map: 1, x: 1560, y: 560, to_map: 2, to_x: 60, to_y: 560, min_level: 0 },
    { id: 2, name: "Làng Khởi Đầu", map: 2, x: 40, y: 560, to_map: 1, to_x: 1500, to_y: 560, min_level: 0 },
    { id: 3, name: "Bờ Sông", map: 2, x: 2360, y: 560, to_map: 3, to_x: 80, to_y: 640, min_level: 10 },
  ] satisfies PortalDef[],
  mobs: [
    { id: 1, name: "Thỏ Rừng", level: 1, element: 0, hp: 60, attack: 8, defense: 0, accuracy: 250, evasion: -250, crit: 0, heart: 5, yin: 2.5, peach: 4.5, boss: false, exp: null, xu: 5, skills: null },
    { id: 7, name: "Sói Xám", level: 18, element: 2, hp: 820, attack: 64, defense: 12, accuracy: 250, evasion: -250, crit: 3, heart: 5, yin: 2.5, peach: 4.5, boss: false, exp: null, xu: 40, skills: null },
    { id: 14, name: "Hổ Vằn", level: 42, element: 1, hp: 3_900, attack: 210, defense: 60, accuracy: 250, evasion: -250, crit: 5, heart: 5, yin: 2.5, peach: 4.5, boss: false, exp: 1_200, xu: 150, skills: [] },
    { id: 259, name: "Ma Binh Nhất Cấp", level: 30, element: 1, hp: 627, attack: 80, defense: 25, accuracy: 250, evasion: -250, crit: 4, heart: 5, yin: 2.5, peach: 4.5, boss: false, exp: null, xu: 90, skills: null },
    { id: 800, name: "Bạch Hổ", level: 60, element: 4, hp: 1_000_000, attack: 900, defense: 300, accuracy: 400, evasion: -100, crit: 10, heart: 8, yin: 3, peach: 6, boss: true, exp: 50_000, xu: 20_000, skills: [21, 22] },
    { id: 950, name: "Hổ Tinh", level: 45, element: 1, hp: 60_000, attack: 420, defense: 120, accuracy: 300, evasion: -150, crit: 8, heart: 6, yin: 3, peach: 5, boss: true, exp: 9_000, xu: 2_000, skills: null },
  ] satisfies MobStats[],
  spawns: [
    { id: 1, mob: 1, map: 1, x: 300, y: 600, respawn_secs: 10 },
    { id: 2, mob: 1, map: 1, x: 1100, y: 600, respawn_secs: 10 },
    { id: 3, mob: 7, map: 2, x: 900, y: 600, respawn_secs: 15 },
    { id: 4, mob: 14, map: 5, x: 1300, y: 700, respawn_secs: 30 },
    { id: 34, mob: 800, map: 12, x: 2000, y: 760, respawn_secs: 60 },
    { id: 500, mob: 259, map: 18, x: 800, y: 600, respawn_secs: 20 },
  ] satisfies SpawnDef[],
  quests: [
    {
      id: 1,
      name: "Chào làng",
      description: "Làm quen với Trưởng Làng.",
      giver: 101,
      requires: { level: 1 },
      steps: [{ kind: "talk", npc: 101, text: "Nói chuyện với Trưởng Làng", say: "Chào mừng tân thủ!" }],
      reward: { exp: 100, xu: 500, items: [[1, 5]], one_of: [] },
    },
    {
      id: 2,
      name: "Diệt thỏ phá hoại",
      description: "Thỏ rừng phá ruộng của dân làng.",
      giver: 101,
      requires: { level: 2, quest: 1 },
      steps: [
        { kind: "kill", mob: 1, count: 5, text: "Đánh 5 Thỏ Rừng" },
        { kind: "talk", npc: 101, text: "Báo lại với Trưởng Làng" },
      ],
      reward: { exp: 400, xu: 1_000, items: [[301, 1]], female: [[331, 1]], one_of: [] },
    },
  ] satisfies QuestDef[],
  gift_codes: [
    { code: "TANTHU", title: "Quà tân thủ", body: "Chúc bạn chơi vui!", xu: 10_000, kim: 0, items: [[1, 10], [415, 2, false]], min_level: 0 },
    { code: "ALPHA1", title: "Quà Alpha Test Ngày 1", body: "", xu: 50_000, kim: 20, items: [], until: "2026-11-30", min_level: 5 },
    { code: "NGUOIDAU", title: "Quà 100 người đầu", body: "", xu: 20_000, kim: 0, items: [[1, 5]], min_level: 0, max_uses: 100 },
    { code: "TET2027", title: "Lì xì Tết", body: "", xu: 0, kim: 50, items: [], min_level: 0, from: "2027-01-28 20:00", until: "2027-02-05 22:30" },
  ] satisfies GiftCode[],
  lucky_flip: {
    ticket: 39,
    batch: 10,
    daily_max: 0,
    prizes: [
      { weight: 300, item: 40, min: 1_000, max: 3_000, locked: true },
      { weight: 150, item: 0, min: 3, max: 5, locked: true },
      { weight: 150, item: 10001, min: 3, max: 5, locked: true },
      { weight: 100, item: 10002, min: 2, max: 3, locked: true },
      { weight: 120, item: 415, min: 1, max: 2, locked: true },
      { weight: 60, item: 416, min: 1, max: 1, locked: true, lock_rate: 3_000 },
      { weight: 20, item: 417, min: 1, max: 1, locked: true },
      { weight: 40, item: 7, min: 1, max: 1, locked: false },
      { weight: 30, item: 35, min: 1, max: 1, locked: true },
      { weight: 30, item: 39, min: 1, max: 1, locked: true },
    ],
    // Đợt 7 ngày bắt đầu từ 00:00 (giờ Việt Nam) hai ngày trước: trang hiện "Đang diễn ra".
    event_start: VN_TODAY - 2 * 86_400_000,
    event_end: VN_TODAY + 5 * 86_400_000,
    milestones: [
      { id: 1, need: 20, items: [{ item: 40, qty: 20_000, locked: true }, { item: 415, qty: 2, locked: true }] },
      { id: 2, need: 50, items: [{ item: 416, qty: 2, locked: true }, { item: 35, qty: 1, locked: true }] },
      { id: 3, need: 100, items: [{ item: 42, qty: 20, locked: true }, { item: 417, qty: 1, locked: false }] },
    ],
  } satisfies LuckyRules,
  smith: {
    npc: 120,
    steps: (
      [
        [6, 80, 10, 8, 30, 5], [9, 75, 23, 18, 70, 5], [50, 70, 83, 50, 205, 5], [256, 65, 395, 210, 975, 5],
        [320, 60, 500, 290, 1_350, 5], [512, 55, 800, 405, 2_100, 10], [1_024, 50, 1_625, 1_300, 4_300, 15],
        [5_120, 45, 3_856, 3_085, 10_204, 20], [10_240, 40, 8_608, 6_885, 22_776, 25], [20_480, 35, 17_215, 13_770, 45_553, 30],
        [40_960, 30, 30_988, 24_785, 81_996, 35], [81_920, 25, 51_646, 41_308, 136_660, 40], [163_840, 20, 82_633, 66_092, 218_656, 45],
        [327_680, 15, 123_950, 99_138, 327_984, 50], [655_360, 10, 172_152, 137_692, 455_533, 55], [1_310_720, 10, 258_228, 206_539, 683_300, 60],
        [2_621_440, 8, 387_300, 309_800, 1_025_000, 65], [5_242_880, 6, 581_000, 464_700, 1_537_000, 70],
        [10_485_760, 5, 871_500, 697_000, 2_306_000, 75], [20_971_520, 4, 1_307_300, 1_045_600, 3_459_000, 80],
      ] as const
    ).map(([need, cap, fee_ring, fee_armor, fee_weapon, kim], i) => ({
      need,
      typed: i >= 6,
      need_armor: [0, 0, 0, 132, 180][i] ?? 0,
      need_weapon: [0, 0, 0, 640, 864, 1_344][i] ?? 0,
      cap,
      fee_ring,
      fee_armor,
      fee_weapon,
      kim,
    })),
    typed_weapon: [11, 4],
    typed_armor: [16, 25],
    careful: [3, 2],
    upgrade_stones: 18,
    fuse_min: 2,
    fuse_max: 24,
    fuse_min_rate: 40,
    plus_cap: [
      { max_level: 20, plus: 4 },
      { max_level: 50, plus: 8 },
      { max_level: 100, plus: 12 },
      { max_level: 150, plus: 16 },
      { max_level: 65535, plus: 20 },
    ],
    weapon_plus_cap: [
      { max_level: 20, plus: 4 },
      { max_level: 50, plus: 8 },
      { max_level: 100, plus: 12 },
      { max_level: 150, plus: 16 },
      { max_level: 65535, plus: 20 },
    ],
    split: {
      ring: [3, 10, 35, 163, 323, 579, 1_091],
      armor: [2, 6, 23, 89, 177, 305, 633],
      weapon: [9, 30, 96, 409, 841, 1_521, 2_929],
    },
    reelement: [
      { min_level: 0, stones: 1 },
      { min_level: 51, stones: 3 },
      { min_level: 101, stones: 10 },
    ],
    linh_chau: [
      { item: 18, element: 1 },
      { item: 19, element: 2 },
      { item: 20, element: 4 },
    ],
    ring_tiers: [375, 402, 405, 408],
    ring_rate: 50,
    charm_steps: [
      { from: 35, to: 36, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 36, to: 37, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 37, to: 38, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 38, to: 816, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 616, to: 617, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 617, to: 618, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
      { from: 618, to: 830, open: true, rates: [40, 60, 80, 100], fee: 0, keep: 1 },
    ],
    spirit: {
      pill: 717,
      wash: 718,
      keep: 719,
      cost: 1,
      max_level: 8,
      line_max: 4,
      step: 3,
      pool: [
        { stat: "defense_pct", weight: 1 },
        { stat: "attack_pct", weight: 1 },
        { stat: "exp_pct", weight: 1 },
        { stat: "normal_vs_mob", weight: 1 },
        { stat: "skill_vs_mob", weight: 1 },
        { stat: "hp_pct", weight: 1 },
        { stat: "pierce", weight: 1, pets: [423, 425] },
      ],
      release_refund: 1,
    },
    gear_wash: { wing: { item: 831, cost: 1 }, costume: { item: 832, cost: 1 } },
    gem: gemDefault(),
  } satisfies SmithRules,
  crafts: [
    ...(
      [
        ["Nón", 1, "hat", 592, 610, [1_710, 18_900, 64_300]],
        ["Áo", 4, "armor", 592, 604, [1_890, 20_800, 70_700]],
        ["Vũ khí", 7, "weapon", 598, 604, [2_400, 26_500, 90_000]],
        ["Nhẫn", 10, "ring", 598, 610, [2_140, 23_700, 80_400]],
        ["Giày", 17, "shoes", 592, 604, [1_890, 20_800, 70_700]],
        ["Dây chuyền", 20, "necklace", 598, 610, [2_140, 23_700, 80_400]],
      ] as const
    ).flatMap(([name, first, slot, a, b, fees]) =>
      ([21, 51, 101] as const).map((level, t) => ({
        id: first + t,
        group: 0,
        name: `${name} Bậc ${"I".repeat(t + 1)}`,
        inputs: [[a + t, 24], [b + t, 24]] as ItemQty[],
        xu: fees[t],
        level,
        // Vũ khí Bậc I có tỉ lệ riêng để màn mẫu hiện thẻ "riêng" (Chế tạo theo bậc).
        rate: first === 7 && t === 0 ? 90 : 100,
        output: {
          item: 0,
          slot,
          level,
          qty: 1,
          // Vũ khí Bậc I chọn riêng 3 món ra (Cổ Kiếm 50%, Chiến Đao 30%, Lam Dù 20%) cho màn mẫu.
          ...(first === 7 && t === 0 ? { items: [[285, 5000], [247, 3000], [270, 2000]] as [number, number][] } : {}),
        },
        fail_lose: [],
        quality: 2,
        epic_rate: 0,
        quality_weights: first === 7 && t === 0 ? [0, 0, 80, 20] : [0, 0, 90, 10],
        locked: false,
        lock_from: [],
      })),
    ),
    // Bậc IV (world.toml [[craft]] 23–28, project đặt): mọi loại, cấp 151, 48 + 48 nguyên liệu Bậc 4 cùng họ, 300.000 Xu.
    ...(
      [
        [24, "Nón", "hat", 595, 613],
        [25, "Áo", "armor", 595, 607],
        [23, "Vũ khí", "weapon", 601, 607],
        [26, "Nhẫn", "ring", 601, 613],
        [27, "Giày", "shoes", 595, 607],
        [28, "Dây chuyền", "necklace", 601, 613],
      ] as const
    ).map(([id, name, slot, a, b]) => ({
      id,
      group: 0,
      name: `${name} Bậc IV`,
      inputs: [[a, 48], [b, 48]] as ItemQty[],
      xu: 300_000,
      level: 151,
      rate: 100,
      output: { item: 0, slot, level: 151, qty: 1 },
      fail_lose: [],
      quality: 2,
      epic_rate: 0,
      quality_weights: [0, 0, 90, 10],
      locked: false,
      lock_from: [],
    })),
    { id: 13, group: 1, name: "Cánh Tiên", inputs: [[13, 1], [9, 100], [10, 100]], xu: 0, level: 0, rate: 50, output: { item: 393, slot: null, level: 0, qty: 1 }, fail_lose: [[13, 1], [9, 50], [10, 50]], quality: 0, epic_rate: 0, quality_weights: [0, 0, 0, 0], locked: false, lock_from: [9, 10] },
    { id: 14, group: 1, name: "Cánh Quỷ", inputs: [[14, 1], [9, 100], [10, 100]], xu: 0, level: 0, rate: 50, output: { item: 396, slot: null, level: 0, qty: 1 }, fail_lose: [[14, 1], [9, 50], [10, 50]], quality: 0, epic_rate: 0, quality_weights: [0, 0, 0, 0], locked: false, lock_from: [9, 10] },
    {
      id: 15, group: 2, name: "Băng Kiếm", inputs: [[21, 50], [9, 50], [10, 50]], xu: 0, level: 0, rate: 100,
      output: {
        item: 292, slot: null, level: 0, qty: 1, roll: true, own_element: true,
        slots: [
          { kind: "fixed", stat: "attack", value: 32 },
          {
            kind: "element",
            lines: [
              { element: 1, stat: "power", value: 22 },
              { element: 2, stat: "agility", value: 22 },
              { element: 4, stat: "inner", value: 22 },
            ],
          },
          { kind: "random", pool: (["power", "agility", "inner", "vitality", "defense"] as const).map((stat) => ({ stat, min: 22, max: 22 })) },
        ],
      },
      fail_lose: [], quality: 2, epic_rate: 0, quality_weights: [0, 0, 0, 100], locked: false, lock_from: [9, 10],
    },
  ] satisfies CraftDef[],
  welfare: {
    day: [
      { xu: 1_500, items: [] },
      { xu: 3_000, items: [] },
      { xu: 0, items: [[0, 5]] },
      { xu: 0, items: [[10001, 5]] },
      { xu: 0, items: [[10002, 5]] },
      { xu: 0, items: [[415, 2]] },
      { xu: 0, items: [[416, 1]] },
      { xu: 0, items: [[417, 1]] },
      { xu: 0, items: [[39, 1]] },
      { xu: 0, items: [[7, 1]] },
    ],
    month: [
      { id: 299, need: 7, gift: { xu: 0, items: [[39, 1]] } },
      { id: 300, need: 14, gift: { xu: 0, items: [[417, 1]] } },
      { id: 301, need: 21, gift: { xu: 0, items: [[35, 1]] } },
      { id: 302, need: 28, gift: { xu: 0, items: [[7, 1], [39, 1]] } },
    ],
    level: [
      { id: 303, need: 10, gift: { xu: 25_000, items: [] } },
      { id: 304, need: 21, gift: { xu: 0, items: [[7, 1]] } },
      { id: 305, need: 30, gift: { xu: 0, items: [[0, 10], [10001, 10]] } },
      { id: 306, need: 40, gift: { xu: 0, items: [[7, 1]] } },
      { id: 307, need: 51, gift: { xu: 0, items: [[617, 1]] } },
      { id: 308, need: 75, gift: { xu: 0, items: [[419, 3]] } },
      { id: 309, need: 101, gift: { xu: 0, items: [[36, 1]] } },
    ],
    online: [
      { id: 47, need: 30, gift: { xu: 5_000, items: [] } },
      { id: 48, need: 60, gift: { xu: 0, items: [[415, 1]] } },
      { id: 49, need: 120, gift: { xu: 10_000, items: [] } },
      { id: 50, need: 180, gift: { xu: 0, items: [[416, 1]] } },
    ],
  } satisfies WelfareRules,
  daily: {
    npc: 101,
    per_day: 3,
    reward_step: 10,
    rewards: [
      { level: 30, exp: 727, xu: 590 },
      { level: 40, exp: 993, xu: 700 },
      { level: 80, exp: 1_740, xu: 1_010 },
    ],
    quest: [
      { id: 113, name: "Nhặt xu", text: "Thu thập %d xu từ đánh quái", kind: "xu", count: 500, per_level: 50, enabled: true },
      { id: 116, name: "Sử dụng vật phẩm", text: "Sử dụng %d vật phẩm trong trận đấu", kind: "use_item", count: 3, per_level: 0, enabled: true },
      { id: 114, name: "Tiêu diệt Boss", text: "Tiêu diệt %d Boss", kind: "boss", count: 1, per_level: 0, enabled: true },
      { id: 115, name: "Nâng cấp trang bị", text: "Nâng cấp thành công trang bị %d lần", kind: "upgrade", count: 1, per_level: 0, enabled: true },
    ],
  } satisfies DailyRules,
  world_bosses: [6, 7].map((spawn) => ({
    spawn,
    hp: spawn === 6 ? 5_400_000 : 600_000,
    daily: spawn === 6 ? "21:00" : "12:00",
    open_mins: 60,
    top: 5,
    tier: (
      [
        [30, 50, 3_000, 250],
        [51, 100, 12_000, 550],
        [101, 150, 30_000, 1_200],
        [151, 65535, 30_000, 2_000],
      ] as const
    ).map(([min_level, max_level, threshold, attack]) => ({ min_level, max_level, threshold, reward: { xu: 5_000, items: [[415, 1]] as ItemQty[] }, attack, defense: 100, vial_damage: threshold })),
    top_reward: {
      xu: 0,
      items: [],
      // Spawn 7 có sẵn một ô ngẫu nhiên để xem giao diện (spawn 6 đang mở phiên, không sửa được).
      ...(spawn === 7 && {
        random: [
          {
            picks: [
              { item: 40, min: 10_000, max: 30_000, weight: 6000, locked: true },
              { item: 417, min: 1, max: 2, weight: 3000, locked: false },
              { item: 415, min: 3, max: 3, weight: 1000, locked: true, lock_rate: 5000 },
            ],
          },
        ],
      }),
    },
    killer_reward: { xu: 0, items: [] },
    vial_max: 3,
  })) satisfies WorldBossDef[],
  open: [
    {
      item: 10003, fee: 500, currency: 0, level: 0,
      gifts: [
        { weight: 634, item: 40, min: 250, max: 400 },
        { weight: 166, item: 10002, min: 1, max: 1 },
        { weight: 59, item: 10001, min: 1, max: 1 },
        { weight: 51, item: 0, min: 1, max: 1 },
        { weight: 46, item: 413, min: 1, max: 1, lock_rate: 7_000 },
        { weight: 20, item: 9, min: 1, max: 1, lock_rate: 0 },
        { weight: 9, item: 10, min: 1, max: 1 },
        { weight: 8, item: 21, min: 1, max: 1 },
        { weight: 7, item: 10004, min: 1, max: 1 },
      ],
    },
    {
      item: 10004, fee: 2_000, currency: 0, level: 0,
      gifts: [
        { weight: 562, item: 40, min: 1_302, max: 2_195 },
        { weight: 107, item: 10002, min: 4, max: 4 },
        { weight: 116, item: 0, min: 2, max: 3 },
        { weight: 66, item: 10001, min: 2, max: 3 },
        { weight: 33, item: 414, min: 1, max: 1 },
        { weight: 25, item: 9, min: 1, max: 2 },
        { weight: 8, item: 21, min: 1, max: 1 },
      ],
    },
    {
      item: 730, fee: 0, currency: 0, level: 0,
      gifts: [
        { weight: 70, item: 416, min: 1, max: 1 },
        { weight: 25, item: 417, min: 1, max: 1 },
        { weight: 5, item: 418, min: 1, max: 1 },
      ],
    },
    {
      item: 720, fee: 0, currency: 0, level: 51,
      gifts: [{ weight: 1, min: 1, max: 1, gear: { plus: 12, quality: 1, pools: [{ min_level: 51, items: [60, 63, 277] }, { min_level: 101, items: [84] }] } }],
    },
    // Rương thú cưng (project đặt 11/12): mặc định Thú cưng Slime 100%.
    { item: 744, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 423, min: 1, max: 1 }] },
    { item: 745, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 423, min: 1, max: 1 }] },
    // Rương cánh (project đặt 11/12).
    { item: 746, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 393, min: 1, max: 1 }, { weight: 1, item: 396, min: 1, max: 1 }] },
    { item: 747, fee: 0, currency: 0, level: 0, gifts: [{ weight: 1, item: 734, min: 1, max: 1 }, { weight: 1, item: 735, min: 1, max: 1 }, { weight: 1, item: 736, min: 1, max: 1 }] },
    // Rương Cải Trang, Rương Thiên Diện (project đặt 16/12).
    { item: 802, fee: 0, currency: 0, level: 0, gifts: [[6, 7], [3, 30], [1, 0]].flatMap(([weight, days]) => [799, 800, 801].map((item) => ({ weight, item, min: 1, max: 1, ...(days ? { days } : {}) }))) },
    { item: 803, fee: 0, currency: 0, level: 0, gifts: [799, 800, 801].map((item) => ({ weight: 1, item, min: 1, max: 1 })) },
    // Bảo rương đồ cấp 151 +17 … +20 (project đặt 18/12).
    ...[17, 18, 19, 20].map((plus, i) => ({
      item: 825 + i, fee: 0, currency: 0, level: 151,
      gifts: [{ weight: 1, min: 1, max: 1, gear: { plus, quality: 1, pools: [{ min_level: 151, items: [738, 739, 740, 741, 742, 743, 750, 751, 752, 753] }] } }],
    })),
    // Hộp Như Ý: người chơi chọn loại đồ.
    ...([[14, 101], [16, 101], [18, 151], [20, 151]] as const).map(([plus, level], i) => ({
      item: 837 + i, fee: 0, currency: 0, level, choose: true,
      gifts: [{ weight: 1, min: 1, max: 1, gear: { plus, quality: 1, pools: [{ min_level: level, items: chooserGear[level] }] } }],
    })),
    // Hộp Như Ý chọn món (project đặt 27/12): người chơi chọn đúng con, đúng cánh.
    ...([[915, [423, 424, 425]], [916, [627, 630, 733, 798, 833, 834, 835, 836]], [917, [393, 396]], [918, [734, 735, 736, 841, 842]]] as const).map(([item, ids]) => ({
      item, fee: 0, currency: 0, level: 0, pick: true,
      gifts: ids.map((id) => ({ weight: 1, item: id, min: 1, max: 1 })),
    })),
  ] satisfies OpenDef[],
  gear: {
    quality_percent: [100, 100, 115, 130],
    shop_quality: 1,
    element_match_percent: [0, 0, 5, 5],
    sets: [
      { need: 4, attack_percent: 8, hp_percent: 8, min_quality: 2 },
      { need: 6, attack_percent: 4, hp_percent: 4, min_quality: 2 },
    ],
    plus: [
      { tier: 1, stat: "attack", add: [1, 3, 6, 10] },
      { tier: 1, stat: "defense", add: [1, 3, 5, 8] },
      { tier: 51, stat: "attack", add: [4, 9, 15, 22, 30, 40, 52, 66] },
      { tier: 51, stat: "hp", add: [40, 90, 150, 220, 300, 400, 520, 660] },
    ],
    kinds: [
      {
        slot: "weapon", tier: 1, main: { stat: "attack", min: 7, max: 11, weight: 1, always: false }, subs: 1,
        pool: [
          { stat: "power", min: 6, max: 10, weight: 17, always: false },
          { stat: "inner", min: 6, max: 10, weight: 10, always: false },
          { stat: "crit", min: 2, max: 2, weight: 2, always: false },
        ],
      },
      {
        slot: "hat", tier: 1, main: { stat: "defense", min: 3, max: 5, weight: 1, always: false }, subs: 1,
        pool: [
          { stat: "vitality", min: 4, max: 8, weight: 8, always: false },
          { stat: "hp", min: 47, max: 75, weight: 22, always: false },
        ],
      },
      {
        slot: "ring", tier: 51, main: { stat: "hp", min: 300, max: 420, weight: 1, always: false }, subs: 2,
        pool: [
          { stat: "accuracy", min: 20, max: 30, weight: 1, always: true },
          { stat: "evasion", min: 15, max: 25, weight: 3, always: false },
          { stat: "crit", min: 2, max: 3, weight: 1, always: false },
        ],
      },
    ],
    wing: WING_DEFAULT,
    costume: COSTUME_DEFAULT,
  } satisfies GearTuning,
  level_mail: (
    [
      [20, 4_350, [[7, 1], [415, 1]]],
      [40, 8_700, [[7, 1], [415, 2]]],
      [60, 13_050, [[7, 1], [416, 1]]],
      [80, 17_400, [[7, 1], [416, 2]]],
      [100, 21_750, [[7, 2], [417, 1]]],
    ] as [number, number, ItemQty[]][]
  ).map(([level, xu, items]) => ({ level, gift: { xu, items } })) satisfies LevelMail[],
  // 50 → 100 → 150 → 200 → 250 rồi tăng dần như bảng của game gốc (rút gọn 60 cấp).
  level_exp: Array.from({ length: 60 }, (_, i) => ({
    level: i + 1,
    exp: i < 5 ? 50 * (i + 1) : Math.round(250 * 1.12 ** (i - 4)),
  })) satisfies LevelExpRow[],
  market: {
    list_fee: 1_000,
    list_hours: 24,
    fee_percent: 5,
    price_min: 1_000,
    price_max: 100_000_000,
    listings_max: 20,
    kim_enabled: true,
    kim_price_min: 1,
    kim_price_max: 100_000,
    kim_fee_percent: 5,
  } satisfies MarketRules,
  alerts: ALERT_RULES_DEFAULT,
  donate: DONATE_DEFAULT,
  battle: BATTLE_DEFAULT,
  character: CHARACTER_DEFAULT,
  auto: AUTO_DEFAULT,
  activity: ACTIVITY_DEFAULT,
  arena: ARENA_DEFAULT,
  clan_camp: CAMP_DEFAULT,
  clan_raid: RAID_DEFAULT,
  clan_siege: SIEGE_DEFAULT,
  ground: GROUND_DEFAULT,
  luyen_nguc: LUYEN_NGUC_DEFAULT,
  clan_rules: CLAN_RULES_DEFAULT,
  gold_bar: GOLD_BAR_DEFAULT,
  pin_lock: PIN_LOCK_DEFAULT,
  referral: REFERRAL_DEFAULT,
  clan_war: CLAN_WAR_DEFAULT,
  trials: TRIALS_DEFAULT,
  profile: PROFILE_DEFAULT,
  site: SITE_DEFAULT,
  login_notice: LOGIN_NOTICE_DEFAULT,
  package_guard: PACKAGE_GUARD_DEFAULT,
  npc_menu: { off: [{ npc: 161, label: "Ghép bùa" }] },
  mob_ai: MOB_AI_DEFAULT,
  elements: ELEMENTS_DEFAULT,
  item_groups: ITEM_GROUPS_DEFAULT,
  clan_core: CLAN_CORE_DEFAULT,
  pets: PETS_DEFAULT,
  exp_potions: EXP_POTIONS_DEFAULT,
  spend_event: {
    event_start: VN_TODAY - 3 * 86_400_000,
    event_end: VN_TODAY + 7 * 86_400_000,
    milestone_seq: 8,
    shop: true,
    smith: true,
    open: true,
    craft: true,
    exchange: true,
    snow: true,
    milestones: [
      { id: 1, need: 40, items: [{ item: 40, qty: 10_000, locked: true }] },
      { id: 2, need: 120, items: [{ item: 40, qty: 35_000, locked: true }, { item: 417, qty: 3, locked: true }] },
      { id: 3, need: 400, items: [{ item: 40, qty: 125_000, locked: true }, { item: 418, qty: 3, locked: true }] },
      { id: 4, need: 2_000, items: [{ item: 40, qty: 700_000, locked: true }, { item: 419, qty: 3, locked: true }] },
    ],
  } satisfies SpendRules,
  topup_event: {
    event_start: VN_TODAY + 2 * 86_400_000,
    event_end: VN_TODAY + 9 * 86_400_000,
    milestone_seq: 3,
    milestones: [
      { id: 1, need: 100_000, items: [{ item: 40, qty: 20_000, locked: true }] },
      { id: 2, need: 500_000, items: [{ item: 40, qty: 120_000, locked: true }, { item: 417, qty: 3, locked: true }] },
      { id: 3, need: 1_000_000, items: [{ item: 40, qty: 300_000, locked: true }, { item: 418, qty: 3, locked: true }] },
    ],
  } satisfies TopupRules,
  snow_event: snowSample(VN_TODAY),
};
const giftBatches: GiftBatch[] = [
  {
    id: 2, name: "Phát ở fanpage tháng 12", prefix: "FANPAGE-", perCharacter: true, disabled: false, createdBy: "quantri",
    createdAt: Date.now() - 2 * 86_400_000, total: 120, used: 40,
    template: { title: "Quà fanpage", body: "Cảm ơn bạn đã theo dõi fanpage", xu: 30_000, kim: 0, items: [[1, 3]], min_level: 10, from: "2026-12-12 08:00", until: "2026-12-31" },
  },
  {
    id: 1, name: "Bồi thường bảo trì 28/11", prefix: "BT-", perCharacter: true, disabled: true, createdBy: "quantri",
    createdAt: Date.now() - 6 * 86_400_000, total: 500, used: 312,
    template: { title: "Quà bồi thường", body: "", xu: 10_000, kim: 5, items: [], min_level: 0 },
  },
];
const LABELS: Record<ConfigKey, string> = {
  drop_bands: "Đồ rơi theo cấp quái",
  mob_drops: "Đồ rơi riêng của quái",
  drop_quality: "Phẩm chất đồ rơi",
  shops: "Cửa hàng NPC",
  kim_exchange: "Đổi Kim",
  map_bosses: "Boss bản đồ",
  maps: "Tên bản đồ",
  npcs: "NPC",
  portals: "Cổng",
  mobs: "Chỉ số quái",
  spawns: "Chỗ quái đứng",
  quests: "Nhiệm vụ",
  gift_codes: "Mã quà tặng",
  lucky_flip: "Lật hình may mắn",
  smith: "Pháp sư",
  crafts: "Chế tạo",
  welfare: "Phúc lợi",
  daily: "Nhiệm vụ hằng ngày",
  world_bosses: "Boss thế giới",
  open: "Mở hộp",
  gear: "Trang bị",
  level_mail: "Quà lên cấp",
  level_exp: "Bảng EXP lên cấp",
  market: "Chợ trời",
  alerts: "Cảnh báo bất thường",
  donate: "Nạp Kim",
  battle: "Luật trận",
  character: "Chỉ số nhân vật",
  auto: "Giờ tự động",
  activity: "Điểm năng động",
  arena: "Đấu Trường",
  clan_camp: "Doanh Trại sứ quân",
  clan_raid: "Tiễu phỉ",
  clan_siege: "12 châu",
  ground: "Đồ rơi trên đất",
  luyen_nguc: "Luyện Ngục",
  clan_rules: "Từ cấm, thưởng Bạch Hổ sứ quân",
  gold_bar: "Thanh vàng",
  pin_lock: "Khoá đồ",
  referral: "Mã giới thiệu",
  clan_war: "Tranh Bá Sứ Quân",
  trials: "Vượt Tháp",
  profile: "Đổi tên, ngoại hình",
  site: "Trang web",
  login_notice: "Thông báo lúc vào game",
  package_guard: "App nguy hiểm",
  npc_menu: "Menu NPC",
  mob_ai: "Độ khôn quái",
  elements: "Hệ số theo hệ",
  item_groups: "Nhóm vật phẩm",
  clan_core: "Luật chung sứ quân",
  pets: "Thú cưng",
  exp_potions: "Bình kinh nghiệm",
  spend_event: "Mốc tiêu",
  topup_event: "Mốc nạp",
  snow_event: "Sự kiện Noel",
};
const saved: Record<string, ConfigVersionRow[]> = {
  drop_bands: [
    { id: 4, at: now - 2 * H, actor: "session:3fa9c2d1", note: "Sự kiện cuối tuần", reset: false, value: null },
    { id: 2, at: now - 30 * H, actor: "token", note: null, reset: false, value: null },
  ],
};
saved.drop_bands[1].value = defaults.drop_bands;
saved.drop_bands[0].value = structuredClone(defaults.drop_bands) as DropBand[];
(saved.drop_bands[0].value as DropBand[])[0].rolls[1].chance = 0.12;
// Cửa hàng: bản sửa làm trên world.toml cũ (world.toml đổi giá Dược phẩm sau đó) → "world.toml đã đổi".
saved.shops = [{ id: 6, at: now - 50 * H, actor: "quantri", note: "Giảm giá vũ khí", reset: false, value: null }];
saved.shops[0].value = structuredClone(defaults.shops) as ShopDef[];
(saved.shops[0].value as ShopDef[])[0].rows[0].price = 1_200;
(saved.shops[0].value as ShopDef[])[1].rows[0].price = 45;
// Pháp sư: bản sửa lưu trước khi có dấu world.toml → "không rõ gốc".
saved.smith = [{ id: 3, at: now - 80 * H, actor: "token", note: "Tăng đá tối đa", reset: false, value: null }];
saved.smith[0].value = { ...(defaults.smith as SmithRules), upgrade_stones: 12 };
// Nhiệm vụ hằng ngày: bản sửa lỗi lúc khởi động, đang chạy mặc định.
saved.daily = [{ id: 5, at: now - 60 * H, actor: "quantri", note: null, reset: false, value: defaults.daily }];
// Nạp Kim: chủ game đã mở và điền ngân hàng ở trang quản trị.
saved.donate = [{ id: 7, at: now - 20 * H, actor: "quantri", note: "Mở Nạp Kim, tài khoản MB", reset: false, value: DONATE_SAMPLE }];
const invalidKeys: Partial<Record<ConfigKey, string[]>> = { daily: ["daily: món 912 không có trong [[item]]"] };
/** Dấu world.toml của từng dòng (`base_hash` trên server): "now" world.toml đang nạp, "old" world.toml cũ, null không có. */
const bases: Record<number, "now" | "old" | null> = { 2: "now", 4: "now", 5: "now", 6: "old", 3: null, 7: "now" };
let versionSeq = 10;

const latest = (key: ConfigKey) => saved[key]?.[0];
const current = (key: ConfigKey) => {
  const l = latest(key);
  return l && !l.reset && !invalidKeys[key] ? l.value : defaults[key];
};
const info = (key: ConfigKey): ConfigInfo => {
  const l = latest(key);
  const running = !!l && !l.reset && !invalidKeys[key];
  return {
    key,
    label: LABELS[key],
    overridden: running && JSON.stringify(l.value) !== JSON.stringify(defaults[key]),
    version: l?.id ?? 0,
    at: l?.at ?? null,
    actor: l?.actor ?? null,
    note: l?.note ?? null,
    invalid: invalidKeys[key] ?? null,
    defaultChanged: running && bases[l.id] === "old",
    baseUnknown: running && bases[l.id] === null,
  };
};

/** Khác biệt từng ô lá, đường dẫn kiểu `[0].rolls[1].chance` (server so mảng theo mã; mẫu so theo chỉ số). */
function diff(before: unknown, after: unknown, path = "", out: ConfigChange[] = []): ConfigChange[] {
  if (JSON.stringify(before) === JSON.stringify(after)) return out;
  const obj = (v: unknown) => v != null && typeof v === "object";
  if (obj(before) && obj(after) && Array.isArray(before) === Array.isArray(after)) {
    const b = before as Record<string, unknown>;
    const a = after as Record<string, unknown>;
    for (const k of new Set([...Object.keys(b), ...Object.keys(a)])) {
      diff(b[k], a[k], Array.isArray(after) ? `${path}[${k}]` : path ? `${path}.${k}` : k, out);
    }
    return out;
  }
  out.push({ path: path || "(cả mục)", before, after });
  return out;
}

function shopWarnings(next: ShopDef[]): string[] {
  const out: string[] = [];
  for (const s of next) {
    const def = (defaults.shops as ShopDef[]).find((d) => d.id === s.id);
    for (const r of s.rows) {
      const was = def?.rows.find((d) => d.slot === r.slot && d.item === r.item)?.price;
      if (was && (r.price < was / 2 || r.price > was * 2))
        out.push(`cửa hàng ${s.id}, ô ${r.slot}: giá ${r.price} lệch xa giá mặc định ${was}`);
    }
  }
  return out;
}

function applyConfig(
  key: ConfigKey,
  next: unknown,
  dryRun: boolean,
  note: string | null,
  reset = false,
  base: "now" | "old" | null = "now",
): ApplyResult {
  const r: ApplyResult = {
    key,
    applied: !dryRun,
    version: latest(key)?.id ?? 0,
    problems: [],
    warnings: key === "shops" ? shopWarnings(next as ShopDef[]) : [],
    changes: diff(current(key), next),
  };
  if (key === "shops" && (next as ShopDef[]).some((s) => !s.name.trim() || !s.rows.length))
    r.problems.push("cửa hàng: tên phải có, có ít nhất một dòng hàng");
  if (key === "donate") r.problems.push(...rulesProblems(next as DonateRules).map((p) => `donate: ${p}`));
  if (key === "ground") r.problems.push(...groundProblems(next as GroundRules));
  if (key === "luyen_nguc") r.problems.push(...luyenNgucProblems(next as LuyenNgucRules));
  if (key === "clan_rules") r.problems.push(...clanRulesProblems(next as ClanRules));
  if (key === "clan_core") r.problems.push(...clanCoreProblems(next as ClanCore, (current("level_exp") as unknown[]).length));
  if (key === "gear") r.problems.push(...wingItemProblems((next as GearTuning).wing ?? WING_DEFAULT), ...wingItemProblems((next as GearTuning).costume ?? COSTUME_DEFAULT, "costume", "cải trang"));
  if (key === "pets") r.problems.push(...petsProblems(next as PetStats[], PETS_DEFAULT));
  if (key === "exp_potions") r.problems.push(...expPotionsProblems(next as ExpPotion[], EXP_POTIONS_DEFAULT));
  if (key === "gold_bar") r.problems.push(...goldBarProblems(next as GoldBarRules));
  if (key === "referral") r.problems.push(...referralProblems(next as ReferralRules));
  if (key === "pin_lock") r.problems.push(...pinLockProblems(next as PinLockRules));
  if (key === "profile") r.problems.push(...profileProblems(next as ProfileRules));
  if (key === "site") r.problems.push(...siteProblems(next as SiteRules));
  if (key === "login_notice") r.problems.push(...loginNoticeProblems(next as LoginNoticeRules));
  if (key === "package_guard") r.problems.push(...packageGuardProblems(next as PackageGuardRules));
  if (key === "activity") {
    const a = next as ActivityRules;
    r.problems.push(...activityItemsProblems(a.items ?? [], a.need, (id) => allItems().find((i) => i.id === id)?.stack));
  }
  if (key === "mob_ai") r.problems.push(...mobAiProblems(next as MobAiRules));
  if (key === "elements") r.problems.push(...elementsProblems(next as ElementDef[], ELEMENTS_DEFAULT));
  if (key === "item_groups") {
    // Bảng rơi trỏ tới nhóm bản mới không có (cả khi về mặc định): câu như `AdminError::ItemGroupInUse`.
    const uses = itemGroupUses([
      { name: "drop_band", bands: current("drop_bands") as DropBand[] },
      { name: "luyen_nguc.drop_bands", bands: (current("luyen_nguc") as LuyenNgucRules).drop_bands ?? [] },
    ]);
    const known = (id: number) => isMoney(id) || allItems().some((i) => i.id === id);
    r.problems.push(...itemGroupsProblems(next as ItemGroup[], known, uses));
  }
  if (key === "drop_bands") r.problems.push(...gearLevelProblems(next as DropBand[]));
  if (key === "world_bosses") {
    // Bạch Hổ (spawn 6) đang mở phiên trong dữ liệu mẫu: server từ chối đổi boss đó.
    const was = (current(key) as WorldBossDef[]).find((b) => b.spawn === 6);
    const now6 = (next as WorldBossDef[]).find((b) => b.spawn === 6);
    if (JSON.stringify(was) !== JSON.stringify(now6)) r.problems.push("6: Boss đang mở phiên, chờ phiên kết thúc rồi sửa");
  }
  if (dryRun || r.problems.length) return { ...r, applied: false };
  versionSeq += 1;
  (saved[key] ??= []).unshift({ id: versionSeq, at: Date.now(), actor: "session:3fa9c2d1", note, reset, value: reset ? null : next });
  bases[versionSeq] = reset ? null : base;
  delete invalidKeys[key];
  return { ...r, version: versionSeq };
}

const mobDrops = (): MobDrops[] =>
  mobs.map((m) => {
    const map = current("mob_drops") as MobDropsMap;
    const defEntry = (defaults.mob_drops as MobDropsMap)[m.id];
    const def = dropsOf(defEntry) ?? [];
    const named = (d: MobDrop) => ({ ...d, unlocked: d.unlocked ?? 0, name: itemDefs.find((i) => i.id === d.item)?.name ?? `#${d.item}` });
    const band = bandsOf(m.id, current("drop_bands") as DropBand[], current("luyen_nguc") as LuyenNgucRules).find((b) => m.level >= b.min_level && m.level <= b.max_level);
    return {
      id: m.id,
      name: m.name,
      level: m.level,
      boss: m.boss,
      drops: (dropsOf(map[m.id]) ?? def).map(named),
      defaultDrops: def.map(named),
      overridden: m.id in map,
      dropOne: DROP_ONE.has(m.id),
      none: m.id in map ? noneOf(map[m.id]) : noneOf(defEntry),
      defaultNone: noneOf(defEntry),
      band: band ? [band.min_level, band.max_level] : null,
    };
  });

/** Như `luyen_nguc::problems` và `floors` khoá theo world.toml (`tuning::locked`). */
function luyenNgucProblems(r: LuyenNgucRules): string[] {
  const out: string[] = [];
  if (!(r.exp_percent >= 1 && r.exp_percent <= 10_000)) out.push("luyen_nguc: exp_percent cần 1–10000");
  if (!(r.xu_percent >= 0 && r.xu_percent <= 10_000)) out.push("luyen_nguc: xu_percent cần 0–10000");
  if (!(r.band_drop_percent >= 0 && r.band_drop_percent <= 10_000)) out.push("luyen_nguc: band_drop_percent cần 0–10000");
  if (JSON.stringify(r.floors) !== JSON.stringify(LUYEN_NGUC_DEFAULT.floors))
    out.push(`luyen_nguc: floors chỉ sửa được trong world.toml (world.toml: ${JSON.stringify(LUYEN_NGUC_DEFAULT.floors)})`);
  out.push(...gearLevelProblems(r.drop_bands ?? [], "luyen_nguc.drop_bands"));
  return out;
}

/** Quái Luyện Ngục chỉ bốc bảng riêng (rỗng thì bảng của world.toml), quái ngoài bốc bảng chung (`ground::band_of`). */
function bandsOf(mobId: number, bands: DropBand[], ln: LuyenNgucRules): DropBand[] {
  const floors = new Set(ln.floors.map(([m]) => m));
  const here = (current("spawns") as SpawnDef[]).some((s) => s.mob === mobId && floors.has(s.map));
  if (!here) return bands;
  return ln.drop_bands?.length ? ln.drop_bands : (LUYEN_NGUC_DEFAULT.drop_bands ?? []);
}

/** Như `clan::rules::problems` (`[clan_rules]`): số từ, độ dài, từ trùng, số thưởng tối đa. */
function clanRulesProblems(r: ClanRules): string[] {
  const out: string[] = [];
  const w = r.filter.words;
  if (w.length > 500) out.push("clan_rules.filter: tối đa 500 từ cấm");
  const seen = new Set<string>();
  for (const x of w) {
    const norm = x.toLowerCase().split(/[^\p{L}\p{N}]+/u).filter(Boolean).join(" ");
    if (!norm || [...x].length > 30) out.push(`clan_rules.filter: từ cấm "${x}" phải có chữ cái hay chữ số, tối đa 30 ký tự`);
    else if (seen.has(norm)) out.push(`clan_rules.filter: từ cấm "${x}" bị trùng`);
    seen.add(norm);
  }
  const b = r.boss;
  for (const [k, v] of Object.entries({ prestige: b.prestige, prestige_max: b.prestige_max, fund: b.fund, fund_max: b.fund_max, lead_prestige: b.lead_prestige }))
    if (v > 1_000_000_000_000) out.push(`clan_rules.boss: ${k} tối đa 1000000000000`);
  if (b.merit > 1_000_000) out.push("clan_rules.boss: merit tối đa 1000000");
  return out;
}

/** Như `ground::problems` (phần `[ground]`) và ô `xu_percent` khoá theo world.toml (`tuning::locked`). */
function groundProblems(g: GroundRules): string[] {
  const out: string[] = [];
  if (!(g.expire_secs >= 1 && g.expire_secs <= 86_400) || g.protect_secs > g.expire_secs)
    out.push("ground: expire_secs phải từ 1 tới 86400, protect_secs không quá expire_secs");
  if (!(g.max_per_map >= 1 && g.max_per_map <= 1000) || g.spacing > 1000) out.push("ground: max_per_map phải từ 1 tới 1000, spacing tối đa 1000");
  if (g.xu_percent !== GROUND_DEFAULT.xu_percent)
    out.push(`ground: xu_percent chỉ sửa được trong world.toml (world.toml: ${GROUND_DEFAULT.xu_percent})`);
  return out;
}

/** Dòng và nhóm trong rương `gear_level` của mẫu: không kèm `items`, cấp phải có trang bị thường (như `ground::problems`). */
function gearLevelProblems(bands: DropBand[], name = "drop_band"): string[] {
  const out: string[] = [];
  for (const b of bands)
    for (const r of [...b.rolls, ...(b.chests ?? []).flatMap((c) => c.groups)]) {
      if (r.gear_level == null) continue;
      const at = `${name} ${b.min_level}–${b.max_level}`;
      if (r.items.length) out.push(`${at}: items và gear_level không dùng cùng lúc (gear_level ${r.gear_level})`);
      if (!gearOfLevel(allItems(), r.gear_level).length) out.push(`${at}: gear_level ${r.gear_level}: không có trang bị thường nào cấp ${r.gear_level}`);
    }
  return out;
}

/** Nhóm vật phẩm đang chạy của dữ liệu mẫu (`GET /items/groups` = khoá `item_groups`). */
function itemGroupsNow(): ItemGroup[] {
  return current("item_groups") as ItemGroup[];
}

/** Dòng kỳ vọng của các rương: mỗi nhóm một dòng, nhóm `entries` mỗi món một dòng (phần, số lượng, không khóa riêng). */
function chestRows(band: DropBand | undefined) {
  return (band?.chests ?? []).flatMap((c, ci) => {
    const total = c.groups.reduce((a, g) => a + Math.max(0, g.weight), 0);
    if (!(total > 0)) return [];
    return c.groups.flatMap((g) => {
      const chance = (c.chance * Math.max(0, g.weight)) / total;
      if (g.entries?.length) {
        const sum = g.entries.reduce((a, e) => a + Math.max(0, e.weight), 0);
        return sum > 0 ? g.entries.filter((e) => e.weight > 0).map((e) => ({ chance: (chance * e.weight) / sum, pool: [e.item], min: e.min, max: e.max, unlocked: e.unlocked ?? 0, g, ci })) : [];
      }
      const pool = g.item_group ? itemGroupsNow().find((x) => x.key === g.item_group)?.items ?? [] : rollPool(g, allItems());
      return [{ chance, pool, min: g.min, max: g.max, unlocked: g.unlocked ?? 0, g, ci }];
    });
  });
}

/** Kỳ vọng mỗi trận thắng (mẫu: tính thô từ bảng, không như core `ground::expect`). */
function expect(mobId: number, bands: DropBand[], map: MobDropsMap): Expect {
  const m = mobs.find((x) => x.id === mobId) ?? mobs[0];
  const band = bands.find((b) => m.level >= b.min_level && m.level <= b.max_level);
  const named = (ids: number[]) => ids.map((id) => ({ id, name: allItems().find((i) => i.id === id)?.name ?? `#${id}` }));
  const entry = map[m.id] ?? (defaults.mob_drops as MobDropsMap)[m.id];
  const one = DROP_ONE.has(m.id);
  const own = dropsOf(entry) ?? [];
  const none = one ? noneOf(entry) : 0;
  const total = one ? own.reduce((a, d) => a + d.chance, 0) + none : 1;
  const rows = [
    ...own.map((d) => ({ source: "mob" as const, chance: one ? d.chance / total : d.chance, items: named([d.item]), min: d.qty, max: d.qty, avgQty: d.qty, quality: 1, unlocked: d.unlocked ?? 0 })),
    ...(one ? [] : band?.rolls ?? []).map((r) => ({ source: "band" as const, chance: r.chance, items: named(rollPool(r, allItems())), gearLevel: r.gear_level, min: r.min, max: r.max, avgQty: (r.min + r.max) / 2, quality: r.quality, unlocked: r.unlocked ?? 0 })),
    ...(one ? [] : chestRows(band)).map(({ chance, pool, min, max, unlocked, g, ci }) => ({ source: "band" as const, chance, items: named(pool), gearLevel: g.gear_level, min, max, avgQty: (min + max) / 2, quality: g.quality, unlocked, chest: ci })),
  ];
  const isXu = (r: (typeof rows)[number]) => r.items.length === 1 && r.items[0].id === 40;
  const xu = rows.filter(isXu).reduce((a, r) => a + r.chance * r.avgQty, 0) * (events().effective.xuPercent / 100);
  const others = rows.filter((r) => !r.items.every((i) => isMoney(i.id)));
  const items = others.reduce((a, r) => a + r.chance, 0);
  const gear = others.filter((r) => r.items.some((i) => i.id >= 300)).reduce((a, r) => a + r.chance, 0);
  return {
    band: band ? [band.min_level, band.max_level] : null,
    rows,
    xu,
    items,
    anyItem: one ? items : 1 - others.reduce((a, r) => a * (1 - r.chance), 1),
    nothing: one ? (total > 0 ? none / total : 1) : rows.reduce((a, r) => a * (1 - r.chance), 1),
    none: one && total > 0 ? none / total : 0,
    unlockedItems: others.reduce((a, r) => a + r.chance * r.avgQty * r.unlocked, 0),
    gearByQuality: [gear * 0.7, gear * 0.25, gear * 0.05, 0],
  };
}

function page<T>(all: T[], q: URLSearchParams): Page<T> {
  const limit = Number(q.get("limit") ?? 20) || 20;
  const offset = Number(q.get("offset") ?? 0) || 0;
  return { items: all.slice(offset, offset + limit), total: all.length, limit, offset };
}

const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));

// Sứ quân mẫu (/clans).
const ROLE_NAMES = ["Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái"];
const SAMPLE_TACTICS: [number, string, number][] = [[1, "Luyện binh", 5], [2, "Lương thảo", 5], [3, "Trận pháp", 5], [4, "Tiếp tế", 3], [5, "Hậu cần", 3]];
function sampleClan(id: number, name: string, level: number, prestige: number, fund: number, at: number, picks: number[], disbandAt = 0): ClanDetail {
  const roster = picks.map((r, i) => {
    const p = rows[r % rows.length];
    const role = i === 0 ? 4 : i === 1 ? 3 : i < 3 ? 2 : i < 5 ? 1 : 0;
    return { id: p.id, name: p.name, level: p.level, role, roleName: ROLE_NAMES[role], joinedAt: at + i * 3_600_000, meritWeek: 900 - i * 120, meritTotal: 12_000 - i * 1_500, winsWeek: 140 - i * 17, activityWeek: 260 - i * 30, meritLeft: 4_000 - i * 500, raidWeek: i < 3 ? 1 : 0, online: p.online };
  });
  return {
    id, name, flag: id % 8, level, prestige, fund, members: roster.length, capacity: 20 + (level - 1) * 5, leaderId: roster[0].id, leaderName: roster[0].name,
    applications: id === 3 ? 1 : 0, createdAt: at, disbandAt, notice: id === 3 ? "Tối nay 21h đánh Bạch Hổ, ai rảnh vào nhé" : "", admission: id % 3, minLevel: 30,
    levelAt: at, prestigeNext: level < 10 ? level * 2_000 : 0, upgradeCost: level < 10 ? level * 5_000_000 : 0, upkeep: level * 200_000, unpaidWeeks: id === 9 ? 1 : 0,
    rank: 0, winsWeek: roster.reduce((n, r) => n + r.winsWeek, 0), goalDone: level > 2, activityWeek: roster.reduce((n, r) => n + r.activityWeek, 0), activityDone: level > 3,
    roster, pending: id === 3 ? [{ id: rows[7].id, name: rows[7].name, level: rows[7].level, at: Date.now() - 3_600_000 }] : [],
    logs: [
      { at: Date.now() - 2 * 3_600_000, text: `${roster[roster.length - 1].name} vào sứ quân` },
      { at, text: `${roster[0].name} lập sứ quân ${name}` },
    ],
    tactics: SAMPLE_TACTICS.map(([tid, tname, max], k) => {
      const lv = Math.max(0, Math.min(max, level - 1 - k));
      return { id: tid, name: tname, level: lv, max, effect: lv ? `Cấp ${lv}: +${lv * 5}%` : "" };
    }),
    raid: {
      started: id === 3 ? 1 : 0, left: id === 3 ? 1 : 2, total: 2, cleared: 0, unpaid: 0,
      warlordStarted: id === 1 ? 1 : 0, warlordLeft: 0, warlordTotal: 1,
      current: id === 3 ? { kind: 0, stage: 2, stages: 3, left: 17, total: 30, startedAt: Date.now() - 20 * 60_000, endsAt: Date.now() + 40 * 60_000, starter: roster[0].name, fighters: 4 } : null,
    },
    chat: [
      { at: Date.now() - 50 * 60_000, from: 0, name: "", text: `${roster[roster.length - 1].name} đã gia nhập sứ quân` },
      { at: Date.now() - 30 * 60_000, from: roster[0].id, name: roster[0].name, text: "Tối nay đánh phỉ nhé" },
    ],
  };
}
const sampleClans: ClanDetail[] = [
  sampleClan(3, "Long Hổ", 4, 6_420, 18_500_000, Date.now() - 20 * 86_400_000, [0, 2, 4, 6, 8]),
  sampleClan(1, "Bạch Việt", 3, 4_100, 7_200_000, Date.now() - 30 * 86_400_000, [1, 3, 5]),
  sampleClan(9, "Thiên Môn", 1, 380, 900_000, Date.now() - 2 * 86_400_000, [9], Date.now() + 20 * 3_600_000),
].map((c, i) => ({ ...c, rank: c.disbandAt ? 0 : i + 1 }));

// Lịch sử và thống kê (mẫu cố định, không theo người chơi).
const RESULTS: BattleLog["result"][] = ["won", "won", "won", "lost", "won", "fled"];
const battles: BattleLog[] = Array.from({ length: 64 }, (_, i) => {
  const m = mobs[i % 3];
  const result = RESULTS[i % RESULTS.length];
  const won = result === "won";
  return {
    id: 5000 - i,
    at: now - i * 7 * 60_000,
    mob: m.id,
    mobName: m.name,
    mobLevel: m.level,
    spawn: 10 + (i % 3),
    map: maps[i % 3].id,
    mapName: maps[i % 3].name,
    level: 20 + Math.floor(i / 20),
    result,
    turns: 4 + (i % 9),
    ms: 18_000 + (i % 7) * 4_100,
    exp: won ? 140 + i * 3 : result === "lost" ? -60 : 0,
    xu: won ? 12 + (i % 5) : 0,
    drops: won ? [{ item: 40, name: "Xu", qty: 120 + (i % 4) * 15, quality: 0, locked: false }, ...(i % 4 === 0 ? [{ item: itemDefs[3].id, name: itemDefs[3].name, qty: 1, quality: i % 8 === 0 ? 2 : 1, locked: i % 8 !== 0 }] : [])] : [],
    rolled: won,
    dropPercent: i < 12 ? 150 : 100,
    xuPercent: 100,
  };
});

const SOURCES = ["battle", "pickup", "shop", "sell", "smith", "mail", "market", "quest", "admin"];
const itemLog: ItemLog[] = Array.from({ length: 90 }, (_, i) => {
  const source = SOURCES[i % SOURCES.length];
  const money = source === "shop" || source === "sell" || source === "admin" || source === "pickup" ? 40 : 0;
  const def = itemDefs[i % itemDefs.length];
  const qty = source === "shop" ? -400 : source === "sell" ? 150 : source === "smith" ? -1 : money ? 130 : 1;
  return {
    id: 9000 - i,
    at: now - i * 4 * 60_000,
    item: money || def.id,
    name: money === 40 ? "Xu" : def.name,
    qty,
    source,
    roll: 0,
    quality: money ? 0 : i % 4,
    plus: source === "smith" ? 4 : 0,
    // Dòng cũ (trước migration 0046) không có hệ, cờ khoá.
    element: i > 60 ? null : money ? 0 : i % 3 === 0 ? 2 : 0,
    locked: i > 60 ? null : !money && i % 2 === 0,
    balanceAfter: money ? 125_000 - i * 37 : 1 + (i % 3),
    restored: i === 5 && qty < 0 ? { at: now - 2 * H, actor: "quantri", reason: "Lỗi server lúc nâng cấp", mailId: 4321 } : null,
  };
});

// Thưởng đổi Thanh vàng vào ví với nguồn `gold_bar`: lần đầu trong kỳ (Kim) rồi một lần sau (Xu).
itemLog.unshift(
  { id: 9002, at: now - 30_000, item: 40, name: "Xu", qty: 10_000, source: "gold_bar", roll: 0, quality: 0, plus: 0, element: 0, locked: false, balanceAfter: 135_000, restored: null },
  { id: 9001, at: now - 30_000, item: 42, name: "Kim", qty: 10, source: "gold_bar", roll: 0, quality: 0, plus: 0, element: 0, locked: false, balanceAfter: 120, restored: null },
  // Đổi điểm năng động lấy 5 Đá cấp 5 (khoá) ở Hương Lão: nguồn `activity`.
  { id: 9003, at: now - 90_000, item: 415, name: "Đá cấp 5", qty: 5, source: "activity", roll: 0, quality: 0, plus: 0, element: 0, locked: true, balanceAfter: 5, restored: null },
);

// Lịch sử đập, mở, đăng nhập, nhật ký (mẫu cố định).
const LABELS_HISTORY: HistoryLabels = {
  actionKinds: [
    ["upgrade", "Nâng cấp"],
    ["fuse", "Luyện đá"],
    ["split", "Tách đá"],
    ["transmute", "Chuyển hoá"],
    ["reelement", "Đổi hệ"],
    ["ring_merge", "Ghép Nhẫn Luyện Ngục"],
    ["charm_merge", "Ghép bùa"],
    ["spirit_open", "Khai Linh"],
    ["spirit_wash", "Tẩy Linh"],
    ["spirit_release", "Phóng sinh"],
    ["gear_wash", "Tẩy cánh, cải trang"],
    ["open", "Đập, mở"],
    ["craft", "Chế tạo"],
    ["lucky", "Lật hình"],
    ["drill", "Đục lỗ"],
    ["star_up", "Nâng sao"],
    ["inlay", "Khảm bảo thạch"],
    ["unsocket", "Tháo bảo thạch"],
    ["gem_craft", "Chế Tạo Bảo Thạch"],
    ["gem_fuse", "Dung hợp bảo thạch"],
  ].map(([code, name]) => ({ code, name })),
  actionResults: [
    { code: "success", name: "Thành công" },
    { code: "fail", name: "Thất bại" },
    { code: "downgrade", name: "Thất bại, tụt cấp" },
  ],
  loginResults: [
    ["ok", "Thành công"],
    ["token", "Thành công (máy đã ghi nhớ)"],
    ["bad_token", "Mã ghi nhớ máy sai hay hết hạn"],
    ["register", "Đăng ký (vào luôn)"],
    ["empty", "Thiếu tên hay mật khẩu"],
    ["wrong", "Sai tên hay mật khẩu"],
    ["locked", "Tài khoản đang khoá"],
    ["server_error", "Lỗi máy chủ"],
    ["unverified", "Chưa xác minh Gmail"],
    ["captcha", "Thiếu hay sai mã xác nhận"],
    ["too_many_fails", "Sai quá nhiều lần, tạm chặn"],
    ["old_client", "Bản game cũ"],
    ["bad_protocol", "Giao thức lạ"],
    ["app_blocked", "Máy có app bị chặn"],
  ].map(([code, name]) => ({ code, name })),
  loginChannels: [
    { code: "game", name: "Game" },
    { code: "web", name: "Web" },
  ],
  sessionEnds: [
    ["quit", "Thoát"],
    ["disconnected", "Mất kết nối"],
    ["timeout", "Client không đọc"],
    ["idle", "Không hoạt động quá lâu"],
    ["refused", "Server từ chối"],
    ["kicked", "Bị đẩy ra"],
    ["relogin", "Đăng nhập lại"],
  ].map(([code, name]) => ({ code, name })),
  journalKinds: [
    ["level", "Đổi cấp"],
    ["exp", "EXP ngoài trận"],
    ["quest_accept", "Nhận nhiệm vụ"],
    ["quest_done", "Xong nhiệm vụ"],
    ["quest_remove", "Bỏ nhiệm vụ"],
    ["daily_accept", "Nhận nhiệm vụ ngày"],
    ["daily_done", "Xong nhiệm vụ ngày"],
    ["daily_cancel", "Huỷ nhiệm vụ ngày"],
    ["points", "Cộng điểm tiềm năng"],
    ["points_reset", "Tẩy điểm tiềm năng"],
    ["skill", "Học kỹ năng"],
    ["skill_reset", "Tẩy điểm kỹ năng"],
    ["move_reject", "Bước đi bị chặn"],
    ["clan_war_fight", "Tranh Bá: trận Tàn Sát"],
    ["clan_war_prize", "Tranh Bá: thư quà"],
    ["rename", "Đổi tên"],
    ["look", "Đổi ngoại hình"],
    ["trial", "Vượt Tháp: hết lượt leo"],
  ].map(([code, name]) => ({ code, name })),
};
const label = (list: { code: string; name: string }[], code: string) => list.find((l) => l.code === code)?.name ?? code;
const stone = (k: number) => ({ item: 410 + k, name: `Đá cấp ${k}`, qty: 1, plus: 0, quality: 0 });

const actionLog: ActionLog[] = Array.from({ length: 80 }, (_, i) => {
  const who = rows[i % 4];
  const kind = (["upgrade", "upgrade", "upgrade", "open", "fuse", "craft", "lucky", "split"] as const)[i % 8];
  const base: ActionLog = {
    id: 7000 - i,
    at: now - i * 11 * 60_000,
    characterId: who.id,
    characterName: who.name,
    kind,
    kindName: label(LABELS_HISTORY.actionKinds, kind),
    result: "success",
    resultName: "Thành công",
    item: 306,
    itemName: "Nhẫn Trơn",
    slot: i % 30,
    quality: 0,
    elementBefore: 1,
    elementAfter: 1,
    plusBefore: 0,
    plusAfter: 0,
    rate: null,
    roll: null,
    xu: 0,
    kim: 0,
    materials: [],
    received: [],
    recipe: null,
    recipeName: null,
    restored: null,
  };
  if (kind === "upgrade") {
    const from = 6 + (i % 7);
    const rate = Math.max(5, 60 - from * 4);
    const roll = (i * 37) % 100;
    const ok = roll < rate;
    const after = ok ? from + 1 : from > 8 && i % 3 ? 8 : from;
    const result = ok ? "success" : after < from ? "downgrade" : "fail";
    return {
      ...base,
      item: 333,
      itemName: "Nhẫn Thái Cực",
      quality: 2,
      plusBefore: from,
      plusAfter: after,
      result,
      resultName: label(LABELS_HISTORY.actionResults, result),
      rate,
      roll,
      xu: 1_200 + from * 300,
      materials: [{ ...stone(6), qty: 2 }, ...(after === from && !ok ? [{ item: 35, name: "Bùa bảo vệ sơ cấp", qty: 1, plus: 0, quality: 0 }] : [])],
    };
  }
  if (kind === "open")
    return {
      ...base,
      item: 10003,
      itemName: "Trứng Gà",
      xu: 500,
      materials: [{ item: 10003, name: "Trứng Gà", qty: 1, plus: 0, quality: 0 }],
      received: [i % 16 === 3 ? { item: 4, name: "Áo vải", qty: 1, plus: 0, quality: 2 } : { item: 40, name: "Xu", qty: 800, plus: 0, quality: 0 }],
    };
  if (kind === "fuse") {
    const ok = i % 3 !== 0;
    return {
      ...base,
      item: 416,
      itemName: "Đá cấp 6",
      slot: null,
      rate: 62,
      roll: ok ? 20 : 80,
      result: ok ? "success" : "fail",
      resultName: ok ? "Thành công" : "Thất bại",
      xu: 1_639,
      materials: ok ? [{ ...stone(5), qty: 4 }] : [{ ...stone(5), qty: 3 }],
      received: ok ? [stone(6)] : [],
    };
  }
  if (kind === "craft")
    return {
      ...base,
      item: 393,
      itemName: "Cánh Tiên",
      slot: null,
      rate: 50,
      roll: 31,
      recipe: 13,
      recipeName: "Cánh Tiên",
      materials: [
        { item: 13, name: "Lông Vũ", qty: 1, plus: 0, quality: 0 },
        { item: 9, name: "Kim Thạch", qty: 100, plus: 0, quality: 0 },
      ],
      received: [{ item: 393, name: "Cánh Tiên", qty: 1, plus: 0, quality: 0 }],
    };
  if (kind === "lucky")
    return {
      ...base,
      item: 39,
      itemName: "Vé may mắn",
      slot: null,
      materials: [{ item: 39, name: "Vé may mắn", qty: 10, plus: 0, quality: 0 }],
      received: [stone(5), { ...stone(6), qty: 2 }],
    };
  return {
    ...base,
    plusBefore: 7,
    plusAfter: 0,
    rate: 100,
    received: [{ ...stone(4), qty: 6 }],
  };
});

function actionStats(days: number): ActionStats {
  const k = days / 7;
  const up = (plus: number, n: number, rate: number, actual: number): ActionGroup => {
    const count = Math.round(n * k);
    const half = (1.96 * Math.sqrt(count * (rate / 100) * (1 - rate / 100))) / count * 100;
    const success = Math.round((count * actual) / 100);
    return {
      kind: "upgrade",
      kindName: "Nâng cấp",
      plus,
      count,
      success,
      downgraded: plus > 8 ? Math.round((count - success) * 0.7) : 0,
      actual,
      rated: count,
      ratedActual: actual,
      configured: rate,
      low: Math.max(0, rate - half),
      high: Math.min(100, rate + half),
      ok: Math.abs(actual - rate) <= half,
      xu: count * (900 + plus * 300),
      kim: plus > 10 ? count * 5 : 0,
    };
  };
  const groups: ActionGroup[] = [
    up(1, 8_400, 100, 100),
    up(5, 3_100, 45, 44.6),
    up(9, 1_250, 20, 19.2),
    up(10, 640, 16, 15.9),
    up(11, 210, 12, 18.6),
    up(13, 22, 6, 9.1),
    {
      kind: "fuse",
      kindName: "Luyện đá",
      plus: null,
      count: Math.round(2_400 * k),
      success: Math.round(1_510 * k),
      downgraded: 0,
      actual: 62.9,
      rated: Math.round(2_400 * k),
      ratedActual: 62.9,
      configured: 63.4,
      low: 61.5,
      high: 65.3,
      ok: true,
      xu: Math.round(3_900_000 * k),
      kim: 0,
    },
    {
      kind: "open",
      kindName: "Đập, mở",
      plus: null,
      count: Math.round(5_200 * k),
      success: Math.round(5_200 * k),
      downgraded: 0,
      actual: 100,
      rated: 0,
      ratedActual: null,
      configured: null,
      low: null,
      high: null,
      ok: true,
      xu: Math.round(2_600_000 * k),
      kim: 0,
    },
  ];
  return { days, since: now - days * 24 * H, total: groups.reduce((a, g) => a + g.count, 0), groups, recorder: dropStats(7).recorder };
}

const IPS = ["113.161.4.20", "14.232.10.8", "171.247.1.99", "113.161.4.20"];
const loginLog: LoginLog[] = Array.from({ length: 60 }, (_, i) => {
  const who = rows[i % 5];
  const result = (["ok", "ok", "wrong", "ok", "register", "ok", "locked", "old_client"] as const)[i % 8];
  const ok = result === "ok" || result === "register";
  const ended = ok && i > 1 ? now - i * 23 * 60_000 + 40 * 60_000 : null;
  const reason = ended == null ? null : (["quit", "disconnected", "kicked", "idle"] as const)[i % 4];
  return {
    id: 3000 - i,
    at: now - i * 23 * 60_000,
    username: result === "old_client" ? "" : who.username,
    channel: i % 9 === 4 ? "web" : "game",
    channelName: i % 9 === 4 ? "Web" : "Game",
    result,
    resultName: label(LABELS_HISTORY.loginResults, result),
    ip: IPS[i % IPS.length],
    protocol: result === "old_client" ? 4 : 5,
    characterId: ok ? who.id : null,
    characterName: ok ? who.name : null,
    enteredAt: ok ? now - i * 23 * 60_000 + 3_000 : null,
    endedAt: i % 9 === 4 ? null : ended,
    durationMs: i % 9 === 4 || ended == null ? null : ended - (now - i * 23 * 60_000),
    endReason: i % 9 === 4 ? null : reason,
    endReasonName: i % 9 === 4 || reason == null ? null : label(LABELS_HISTORY.sessionEnds, reason),
    endNote: reason === "kicked" ? "Tài khoản đăng nhập ở nơi khác" : null,
    // Tài khoản 1 và 2 dùng chung máy đầu (nhiều nick một máy). Bản game mới gửi máy trong Hello nên cả lần sai mật khẩu cũng có
    // máy; bản game cũ, web: không có máy.
    device: result !== "old_client" && i % 9 !== 4 && i % 7 !== 6 ? SAMPLE_DEVICES[i % 5 === 1 ? 0 : (i % 5) % SAMPLE_DEVICES.length] : null,
  };
});

function sharedDevices(username: string, days: number): SharedDevices {
  const recent = loginLog.filter((r) => r.username && r.device?.id && r.at >= now - days * 24 * H);
  const mine = new Set(recent.filter((r) => r.username === username).map((r) => r.device!.id));
  const devices = [...mine].map((id) => {
    const rowsOf = recent.filter((x) => x.device!.id === id);
    const by = new Map<string, { username: string; count: number; fails: number; lastAt: number }>();
    for (const r of rowsOf) {
      const a = by.get(r.username) ?? { username: r.username, count: 0, fails: 0, lastAt: 0 };
      if (r.result === "ok" || r.result === "token" || r.result === "register") a.count += 1;
      else a.fails += 1;
      a.lastAt = Math.max(a.lastAt, r.at);
      by.set(r.username, a);
    }
    const accounts = [...by.values()].sort((a, b) => b.lastAt - a.lastAt);
    const last = rowsOf.reduce((a, b) => (b.at > a.at ? b : a)).device!;
    return { id, model: last.model, os: last.os, others: accounts.filter((a) => a.username !== username).length, accounts };
  });
  devices.sort((a, b) => b.others - a.others);
  return { username, days, since: now - days * 24 * H, devices };
}

const journalLog: JournalLog[] = [
  { kind: "level", detail: { from: 41, to: 42 }, source: "quest" },
  { kind: "exp", detail: { exp: 12_400, level: 42, expAfter: 3_100 }, source: "quest" },
  { kind: "quest_done", detail: { quest: 55, questName: "Diệt Cam Xà" }, source: "quest" },
  { kind: "quest_accept", detail: { quest: 56, questName: "Tìm Lão Trượng" }, source: "quest" },
  { kind: "points", detail: { added: [5, 0, 0, 0], left: 0 }, source: "skill" },
  { kind: "skill", detail: { skill: 12, skillName: "Hỏa Kiếm", from: 2, to: 3, left: 1 }, source: "skill" },
  { kind: "daily_accept", detail: { quest: 115, questName: "Nâng cấp một lần" }, source: "daily" },
  { kind: "daily_done", detail: { quest: 115, questName: "Nâng cấp một lần" }, source: "smith" },
  { kind: "points_reset", detail: { before: [20, 5, 0, 10], after: [0, 0, 0, 0], left: 35 }, source: "use" },
  { kind: "skill_reset", detail: { skills: [{ skill: 12, skillName: "Hỏa Kiếm", from: 3, to: 0 }], left: 6 }, source: "use" },
  { kind: "clan_war_fight", detail: { week: 2920, foe: 12, foeName: "Bot Hai", won: true, points: 19, streak: 7, void: null }, source: "clan_war" },
  { kind: "clan_war_prize", detail: { week: 2919, board: 1, rank: 2, clan: 3, clanName: "Long Môn" }, source: "clan_war" },
  { kind: "rename", detail: { from: "TieuLong", to: "LongVuong", price: 100, currency: 2 }, source: "profile" },
  { kind: "look", detail: { from: [0, 1, 0, 0, 0, 1], to: [0, 3, 0, 0, 5, 1], price: 50, currency: 2 }, source: "profile" },
  { kind: "trial", detail: { day: "2026-12-30", level: 60, cleared: 2, gates: 3, end: "lost", cards: [[3, 2], [5, 1]], guarded: 6, partial: 2, countered: 4, hit: 1, replays: 0, kim: 20 }, source: "battle" },
  { kind: "move_reject", detail: { map: 3, mapName: "Rừng Trúc", count: 20, outside: 0, jump: 1, physics: 4, speed: 15, lag: 12, clock: 1, clockPercent: 198 }, source: "other" },
  { kind: "level", detail: { from: 42, to: 50 }, source: "admin" },
  { kind: "quest_remove", detail: { quest: 56, questName: "Tìm Lão Trượng" }, source: "admin" },
].map((r, i) => ({
  id: 900 - i,
  at: now - i * 37 * 60_000,
  kind: r.kind as JournalLog["kind"],
  kindName: label(LABELS_HISTORY.journalKinds, r.kind),
  source: r.source,
  detail: r.detail,
}));

function actionMatch(r: ActionLog, q: URLSearchParams): boolean {
  const n = (k: string) => (q.get(k) ? Number(q.get(k)) : undefined);
  const name = q.get("name") ?? "";
  return (
    (!q.get("kind") || r.kind === q.get("kind")) &&
    (!q.get("result") || r.result === q.get("result")) &&
    (!name || startsWithFolded(r.characterName, name)) &&
    (n("characterId") == null || r.characterId === n("characterId")) &&
    (n("item") == null || r.item === n("item")) &&
    (n("minPlus") == null || r.plusAfter >= (n("minPlus") ?? 0)) &&
    (n("from") == null || r.at >= (n("from") ?? 0)) &&
    (n("to") == null || r.at < (n("to") ?? 0))
  );
}

function loginMatch(r: LoginLog, q: URLSearchParams): boolean {
  const s = q.get("q") ?? "";
  return (
    (!s || startsWithFolded(r.username, s) || startsWithFolded(r.characterName ?? "", s)) &&
    (!q.get("username") || r.username === q.get("username")) &&
    (!q.get("ip") || r.ip === q.get("ip")) &&
    (!q.get("device") || r.device?.id === q.get("device")?.toLowerCase()) &&
    (!q.get("result") || r.result === q.get("result")) &&
    (!q.get("channel") || r.channel === q.get("channel"))
  );
}

function sharedIps(username: string, days: number): SharedIps {
  const recent = loginLog.filter((r) => r.username && r.at >= now - days * 24 * H);
  const mine = new Set(recent.filter((r) => r.username === username).map((r) => r.ip));
  const ips = [...mine].map((ip) => {
    const by = new Map<string, { username: string; count: number; lastAt: number }>();
    for (const r of recent.filter((x) => x.ip === ip)) {
      const a = by.get(r.username) ?? { username: r.username, count: 0, lastAt: 0 };
      a.count += 1;
      a.lastAt = Math.max(a.lastAt, r.at);
      by.set(r.username, a);
    }
    const accounts = [...by.values()].sort((a, b) => b.lastAt - a.lastAt);
    return { ip, others: accounts.filter((a) => a.username !== username).length, accounts };
  });
  ips.sort((a, b) => b.others - a.others);
  return { username, days, since: now - days * 24 * H, ips };
}

function compare(item: number, name: string, expected: number, actual: number, n: number, hits: number) {
  const half = 1.96 * Math.sqrt(Math.max(actual * 0.6, 0.0001) / n);
  const low = Math.max(0, actual - half);
  const high = actual + half;
  return { item, name, actual, low, high, expected, hits, ok: n < 30 || (expected >= low && expected <= high) };
}

function group(levels: [number, number], mob: number | null, name: string, n: number, skew: number): GroupStats {
  return {
    levels,
    mob,
    name,
    battles: n,
    items: [
      compare(40, "Xu", 137, 137 * (1 + skew * 0.02), n, n),
      compare(itemDefs[3].id, itemDefs[3].name, 0.08, 0.08 * (1 + skew), n, Math.round(n * 0.08 * (1 + skew))),
      compare(itemDefs[5].id, itemDefs[5].name, 0.02, 0.021, n, Math.round(n * 0.021)),
    ],
  };
}

function dropStats(days: number): DropStats {
  const k = days / 7;
  return {
    days,
    since: now - days * 24 * H,
    battles: Math.round(48_210 * k),
    byBand: [
      group([1, 15], null, "Cấp 1–15", Math.round(30_100 * k), 0),
      group([16, 30], null, "Cấp 16–30", Math.round(14_800 * k), 0.4),
      group([31, 50], null, "Cấp 31–50", Math.round(3_310 * k), 0.05),
    ],
    byMob: mobs
      .filter((m) => !m.boss)
      .map((m, i) => group([m.level, m.level], m.id, m.name, Math.round([30_100, 14_800, 3_310][i] * k), i === 1 ? 0.4 : 0)),
    recorder: { written: 1_284_402, dropped: 0, queued: 3, keepDays: 60 },
  };
}

function curve(draft: boolean): CurveRow[] {
  return Array.from({ length: 24 }, (_, i) => {
    const level = 1 + i * 3;
    const xu = 120 + level * 14;
    const items = 0.04 + level * 0.004;
    return {
      mob: 100 + i,
      name: `Quái mẫu ${i + 1}`,
      level,
      current: { xu, items },
      draft: draft ? { xu: level >= 16 && level <= 30 ? xu * 1.5 : xu, items } : null,
    };
  });
}

/** Boss bản đồ mẫu: tên, bản đồ, máu và thời gian ra của quái/spawn; trạng thái sống giả theo cấu hình đang chạy. */
const MAP_BOSS_INFO: Record<number, { name: string; level: number; map: number; mapName: string; hp: number; respawn: number }> = {
  34: { name: "Thủ Lĩnh Sơn Tặc", level: 12, map: 1, mapName: "Làng Thanh Khê", hp: 4_800, respawn: 60 },
  67: { name: "Hào Trưởng phía Bắc", level: 24, map: 3, mapName: "Bờ Sông", hp: 12_500, respawn: 60 },
  99: { name: "Tướng Xích Vũ", level: 38, map: 5, mapName: "Rừng Trúc", hp: 26_000, respawn: 60 },
  130: { name: "Tướng Thiết Hổ", level: 52, map: 8, mapName: "Hẻm Núi", hp: 48_000, respawn: 60 },
  193: { name: "Tướng Thiết Kích", level: 75, map: 12, mapName: "Tam Khê", hp: 96_000, respawn: 60 },
  622: { name: "Chằn Tinh", level: 75, map: 8, mapName: "Bạch Nham", hp: 94_609, respawn: 1800 },
  623: { name: "Chằn Tinh", level: 75, map: 9, mapName: "Phong Nguyên", hp: 94_609, respawn: 1800 },
  624: { name: "Chằn Tinh", level: 75, map: 10, mapName: "Tiên Cốc", hp: 94_609, respawn: 1800 },
  625: { name: "Chằn Tinh", level: 75, map: 12, mapName: "Tam Khê", hp: 94_609, respawn: 1800 },
  626: { name: "Hà Bá Tướng", level: 110, map: 13, mapName: "Nguyệt Đàm", hp: 149_586, respawn: 1800 },
  627: { name: "Hà Bá Tướng", level: 110, map: 14, mapName: "Tân Trạch", hp: 149_586, respawn: 1800 },
};
/** Boss lang thang: con đang sống của mỗi nhóm (spawn, khu), hay lúc con kế tiếp ra. */
const roamAlive: Record<string, { spawn: number; zone: number } | null> = { "Chằn Tinh": { spawn: 625, zone: 52 }, "Hà Bá Tướng": null };
const roamNext: Record<string, number> = { "Hà Bá Tướng": now + 12 * 60_000 };
/** Con đã chết đang chờ: spawn → số con và lúc ra. */
const mapBossPending: Record<number, { n: number; at: number }> = { 99: { n: 2, at: now + 3 * 60_000 } };

function mapBossStatus(): MapBossesStatus {
  const list = current("map_bosses") as MapBossDef[];
  return {
    version: info("map_bosses").version,
    overridden: info("map_bosses").overridden,
    bosses: list.map((b, i) => {
      const m = MAP_BOSS_INFO[b.spawn];
      if (b.roam) {
        const alive = roamAlive[b.roam];
        const on = list.some((x) => x.roam === b.roam && x.enabled);
        const maxHp = b.hp ?? m.hp;
        return {
          spawn: b.spawn, name: m.name, mob: 286, level: m.level, map: m.map, mapName: m.mapName, enabled: b.enabled,
          zones: b.zones, count: b.count, hp: b.hp, respawnSecs: b.respawn_secs, defaultHp: m.hp, defaultRespawnSecs: m.respawn,
          wanted: 1,
          overridden: JSON.stringify((defaults.map_bosses as MapBossDef[]).find((d) => d.spawn === b.spawn)) !== JSON.stringify(b),
          live: alive?.spawn === b.spawn ? [{ zone: alive.zone, hp: Math.round(maxHp * 0.62), maxHp, fighters: 3, x: 1472, y: 480 }] : [],
          pending: on && !alive ? 1 : 0,
          nextSpawn: on && !alive ? (roamNext[b.roam] ?? now) : null,
        };
      }
      const wanted = b.count === 0 ? b.zones.length : Math.min(b.count, b.zones.length);
      const pend = b.enabled ? Math.min(mapBossPending[b.spawn]?.n ?? 0, wanted) : 0;
      const maxHp = b.hp ?? m.hp;
      const live = b.enabled
        ? b.zones.slice(0, wanted - pend).map((zone, k) => {
            const hurt = (zone + i) % 4 === 1;
            return { zone, hp: hurt ? Math.round(maxHp * (0.35 + 0.1 * k)) % maxHp || maxHp : maxHp, maxHp, fighters: hurt ? 1 + (k % 3) : 0, x: 1280 + 160 * k, y: 672 };
          })
        : [];
      const def = (defaults.map_bosses as MapBossDef[]).find((d) => d.spawn === b.spawn);
      return {
        spawn: b.spawn,
        name: m.name,
        mob: 800 + i,
        level: m.level,
        map: m.map,
        mapName: m.mapName,
        enabled: b.enabled,
        zones: b.zones,
        count: b.count,
        hp: b.hp,
        respawnSecs: b.respawn_secs,
        defaultHp: m.hp,
        defaultRespawnSecs: m.respawn,
        wanted,
        overridden: JSON.stringify(def) !== JSON.stringify(b),
        live,
        pending: pend,
        nextSpawn: pend ? mapBossPending[b.spawn].at : null,
      };
    }),
  };
}

/** Loại + quyền tích → các trường quyền của một dòng tài khoản quản trị (như server). */
function access(role: string, perms?: string[]): Pick<AdminAccountRow, "role" | "roleName" | "perms"> {
  const r = roleOf(role)!;
  return { role: r.id, roleName: r.name, perms: effective(r.id, perms ?? r.perms) };
}

const adminAccounts: AdminAccountRow[] = [
  { id: 1, username: "quantri", locked: false, createdAt: now - 30 * 24 * H, lastLoginAt: now - 5 * 60_000, passwordChangedAt: now - 30 * 24 * H, sessions: 1, me: true, ...access("super") },
  { id: 2, username: "gm.lan", locked: false, createdAt: now - 12 * 24 * H, lastLoginAt: now - 3 * H, passwordChangedAt: now - 12 * 24 * H, sessions: 2, me: false, ...access("admin", ["watch.view", "commands.edit", "logs.view", "gift"]) },
  { id: 4, username: "canbang.minh", locked: false, createdAt: now - 9 * 24 * H, lastLoginAt: now - 26 * H, passwordChangedAt: now - 9 * 24 * H, sessions: 1, me: false, ...access("admin", ["watch.view", "config.view", "world.edit", "economy.edit", "rewards.edit", "events.view", "logs.view"]) },
  { id: 5, username: "xem.thao", locked: false, createdAt: now - 4 * 24 * H, lastLoginAt: null, passwordChangedAt: now - 4 * 24 * H, sessions: 0, me: false, ...access("admin") },
  { id: 3, username: "vanhanh-cu", locked: true, createdAt: now - 60 * 24 * H, lastLoginAt: now - 20 * 24 * H, passwordChangedAt: now - 60 * 24 * H, sessions: 0, me: false, ...access("admin", ["watch.view", "commands.edit", "logs.view"]) },
];

/** Còn ít nhất một Super admin đang mở sau khi đổi `rows` (luật của server). */
function keepsManager(rows: AdminAccountRow[]): boolean {
  return rows.some((a) => !a.locked && a.perms.includes("accounts"));
}

const lastManager = () => new ApiError(409, "Phải còn ít nhất một Super admin đang mở", undefined, "conflict");

/** Tài khoản mẫu đang đăng nhập (`quantri`) theo bộ quyền chọn ở ô "Xem như". */
function samplePerms(): string[] {
  return sampleView().perms;
}

/** Ngày `yyyy-MM-dd` giờ Việt Nam (UTC+7, không đổi giờ). */
const vnDay = (t: number) => new Date(t + 7 * H).toISOString().slice(0, 10);

/** Số liệu vận hành mẫu: online cao nhất khoảng 21 giờ, cuối tuần đông hơn, vài giờ không có mẫu. */
function opsMetrics(days: number): OpsMetrics {
  const t = Date.now();
  const noise = (i: number) => ((Math.sin(i * 12.9898) * 43758.5453) % 1 + 1) % 1;
  const lastHour = Math.floor(t / H) * H;
  const hourly: OpsMetrics["hourly"] = [];
  for (let i = 47; i >= 0; i--) {
    const at = lastHour - i * H;
    if (i === 30 || i === 31) continue; // server khởi động lại: không có mẫu
    const hourVn = new Date(at + 7 * H).getUTCHours();
    const wave = 0.5 + 0.5 * Math.cos(((hourVn - 21) / 24) * 2 * Math.PI);
    const max = Math.round(8 + 52 * wave + 8 * noise(at / H));
    hourly.push({ at, max, avg: Math.round(max * (0.7 + 0.15 * noise(at / H + 7)) * 10) / 10 });
  }
  const daily: OpsMetrics["daily"] = [];
  const retention: OpsMetrics["retention"] = [];
  for (let i = days - 1; i >= 0; i--) {
    const at = t - i * 24 * H;
    const day = vnDay(at);
    const weekday = new Date(at + 7 * H).getUTCDay();
    const weekend = weekday === 0 || weekday === 6 ? 1.25 : 1;
    const n = noise(i + 3);
    const signups = i === 12 ? 0 : Math.round((14 + 18 * n) * weekend);
    const active = Math.round((150 + 40 * Math.sin(i / 6) + 30 * n) * weekend * (i === 0 ? 0.7 : 1));
    daily.push({ day, active, signups, peakOnline: i > 40 ? null : Math.round(active * (0.32 + 0.06 * noise(i + 11))) });
    const keep = (k: number, rate: number) => (i <= k ? null : Math.round(signups * rate * (0.8 + 0.4 * noise(i * k))));
    retention.push({ day, size: signups, d1: keep(1, 0.45), d7: keep(7, 0.22), d30: keep(30, 0.1) });
  }
  const today = daily[daily.length - 1];
  if (today) today.peakOnline = Math.max(today.peakOnline ?? 0, status.online);
  return { now: t, online: status.online, hourly, daily, retention };
}

export async function sampleFetch(method: string, path: string, body?: unknown): Promise<unknown> {
  await wait(120);
  const url = new URL(path, "http://x");
  const p = url.pathname;
  const q = url.searchParams;
  sampleCheck(samplePerms(), method, p, body);
  const stats = sampleStatsFetch(method, p, q, body);
  if (stats !== undefined) return stats;
  const alerts = sampleAlertsFetch(method, p, q, body, { itemLog, actionLog });
  if (alerts !== undefined) return alerts;
  const donate = sampleDonateFetch(method, p, q, body, {
    rules: () => current("donate") as DonateRules,
    accounts: rows.map((r) => ({ username: r.username, id: r.id, name: r.name })),
  });
  if (donate !== undefined) return donate;
  const referral = sampleReferralFetch(method, p, q, {
    people: rows.map((r) => ({ id: r.id, name: r.name })),
    kimPerThousand: () => (current("donate") as DonateRules).kim_per_thousand,
  });
  if (referral !== undefined) return referral;
  const packageHits = samplePackageHitsFetch(method, p, q);
  if (packageHits !== undefined) return packageHits;
  const email = sampleEmailFetch(method, p, body);
  if (email !== undefined) return email;
  const verify = sampleEmailVerifyFetch(method, p, body, {
    emailActive: (sampleEmailFetch("GET", "/email-settings", undefined) as EmailSettings).active,
    accounts: rows.map((r) => ({ username: r.username, id: r.id, name: r.name })),
  });
  if (verify !== undefined) return verify;
  const guard = sampleRegisterGuardFetch(method, p, body);
  if (guard !== undefined) return guard;
  if (method === "POST" && p === "/auth/login") {
    const u = String((body as { username?: string } | undefined)?.username ?? "quantri").trim().toLowerCase();
    return { accessToken: "mau", tokenType: "Bearer", expiresIn: 900, expiresAt: Date.now() + 15 * 60_000, username: u };
  }
  if (method === "POST" && p === "/auth/refresh") {
    return { accessToken: "mau", tokenType: "Bearer", expiresIn: 900, expiresAt: Date.now() + 15 * 60_000, username: "quantri" };
  }
  if (method === "POST" && p === "/auth/password") {
    const b = body as { current: string; new: string };
    if (b.current === b.new) throw new Error("Mật khẩu mới phải khác mật khẩu cũ");
    return {
      closedSessions: 1,
      token: { accessToken: "mau", tokenType: "Bearer", expiresIn: 900, expiresAt: Date.now() + 15 * 60_000, username: "quantri" },
    };
  }
  if (p === "/admin-accounts/roles")
    return {
      roles: ROLES.map((r) => ({ id: r.id, name: r.name, description: r.description, perms: r.perms })),
      groups: GROUPS,
      special: SPECIAL.filter((x) => x.id !== "accounts"),
    };
  if (p === "/admin-accounts" && method === "GET") return adminAccounts;
  if (p === "/admin-accounts") {
    const b = body as { username: string; role?: string };
    if (adminAccounts.some((a) => a.username === b.username)) throw new Error(`Tên đăng nhập ${b.username} đã có`);
    const role = b.role ?? "admin";
    if (!roleOf(role)) throw new ApiError(400, `Không có loại tài khoản ${role}`, undefined, "invalid");
    const row: AdminAccountRow = { id: Math.max(...adminAccounts.map((a) => a.id)) + 1, username: b.username, locked: false, createdAt: Date.now(), lastLoginAt: null, passwordChangedAt: Date.now(), sessions: 0, me: false, ...access(role) };
    adminAccounts.push(row);
    return row;
  }
  const acc = p.match(/^\/admin-accounts\/(\d+)(\/password|\/permissions)?$/);
  if (acc) {
    const row = adminAccounts.find((a) => a.id === Number(acc[1]));
    if (!row) throw new Error("Không có tài khoản quản trị");
    if (acc[2] === "/password") {
      const closed = row.sessions;
      row.sessions = 0;
      row.passwordChangedAt = Date.now();
      return { id: row.id, closedSessions: closed };
    }
    if (acc[2] === "/permissions") {
      const b = body as { role: string; perms?: string[] | null };
      if (!roleOf(b.role)) throw new ApiError(400, `Không có loại tài khoản ${b.role}`, undefined, "invalid");
      const next = { ...row, ...access(b.role, b.perms ?? undefined) };
      if (!keepsManager(adminAccounts.map((a) => (a.id === row.id ? next : a)))) throw lastManager();
      Object.assign(row, next);
      return row;
    }
    const locked = (body as { locked: boolean }).locked;
    if (locked && row.me) throw new ApiError(400, "Không khoá được chính mình", undefined, "invalid");
    if (locked && !keepsManager(adminAccounts.map((a) => (a.id === row.id ? { ...a, locked } : a)))) throw lastManager();
    row.locked = locked;
    if (row.locked) row.sessions = 0;
    return row;
  }
  if (p === "/auth/logout") return { ok: true };
  if (p === "/auth/me") {
    const v = sampleView();
    return { actor: "quantri", username: "quantri", expiresAt: Date.now() + 15 * 60_000, role: v.role, roleName: roleOf(v.role)!.name, perms: v.perms };
  }
  if (p === "/dashboard/overview") return { ...status, now: Date.now() };
  if (p === "/maps") return maps;
  if (p === "/players") {
    const s = q.get("q") ?? "";
    const num = (k: string) => (q.get(k) ? Number(q.get(k)) : undefined);
    const [lo, hi, map, element] = [num("minLevel"), num("maxLevel"), num("map"), num("element")];
    const within = (v: number, k: string) => (num(`min${k}`) == null || v >= num(`min${k}`)!) && (num(`max${k}`) == null || v <= num(`max${k}`)!);
    const [online, locked, clone, clan, platform, ip] = ["online", "locked", "clone", "clan", "platform", "ip"].map((k) => q.get(k));
    const character = q.get("character") ?? "with";
    const withClan = rows.map((r) => {
      const c = sampleClans.find((c) => c.roster.some((m) => m.id === r.id));
      return { ...r, clanId: c?.id ?? null, clanName: c?.name ?? null };
    });
    // Ô theo nhân vật bỏ trống hết thì tài khoản chưa tạo nhân vật mới khớp (như server).
    const charFilter = ["minLevel", "maxLevel", "map", "online", "element", "minXu", "maxXu", "minKim", "maxKim", "minGoldBar", "maxGoldBar", "clan"].some((k) => q.get(k));
    const bare = bareRows.filter(
      (r) =>
        character !== "with" &&
        !charFilter &&
        startsWithFolded(r.username, s) &&
        (locked == null || String(r.locked) === locked) &&
        (clone == null || String(r.clone) === clone) &&
        (!platform || platform === "unknown") &&
        !ip,
    );
    const hits = (character === "without" ? [] : withClan).filter(
      (r) =>
        (String(r.gameId) === s.trim() || startsWithFolded(r.name, s) || startsWithFolded(r.username, s)) &&
        (lo == null || r.level >= lo) &&
        (hi == null || r.level <= hi) &&
        (map == null || r.map === map) &&
        (online == null || String(r.online) === online) &&
        (element == null || r.element === element) &&
        within(r.xu, "Xu") &&
        within(r.kim, "Kim") &&
        within(r.goldBar, "GoldBar") &&
        (locked == null || String(r.locked) === locked) &&
        (clone == null || String(r.clone) === clone) &&
        (!clan || (clan === "any" ? r.clanId != null : clan === "none" ? r.clanId == null : r.clanId === Number(clan))) &&
        (!platform || r.platform === platform) &&
        // Dữ liệu mẫu: mỗi người một IP 10.0.0.<mã>.
        (!ip || ip === `10.0.0.${r.id}`),
    );
    const sort = q.get("sort") ?? "id";
    const key = sort.replace(/^-/, "") as "id" | "level" | "xu" | "kim" | "goldBar";
    if (sort !== "id") hits.sort((a, b) => (sort.startsWith("-") ? a[key] - b[key] : b[key] - a[key]) || a.id - b.id);
    return page([...hits, ...bare], q);
  }
  let m = p.match(/^\/players\/(\d+)$/);
  if (m && method === "PATCH") return { before: { level: 50 }, after: body, kicked: false };
  if (m) return detail(Number(m[1]));
  if (/^\/players\/\d+\/battles$/.test(p)) return page(battles, q);
  if (method === "POST" && /^\/players\/\d+\/items$/.test(p)) {
    const b = body as { item: number; qty: number };
    return { slots: [{ ...detail(103).bag[0], itemId: b.item, qty: b.qty }], free: 30, kicked: false };
  }
  if (method === "POST" && /^\/players\/\d+\/items\/remove$/.test(p)) {
    const b = body as { qty?: number };
    const it = detail(103).bag[0];
    return { removed: { ...it, qty: b.qty ?? it.qty }, left: 0, kicked: false };
  }
  if (/^\/players\/\d+\/items$/.test(p)) {
    const src = q.get("source");
    const it = Number(q.get("item")) || 0;
    return page(itemLog.filter((r) => (!src || r.source === src) && (!it || r.item === it)), q);
  }
  if (p === "/history/labels") return LABELS_HISTORY;
  let hm = p.match(/^\/players\/(\d+)\/actions$/);
  if (hm) {
    const id = Number(hm[1]);
    const own = actionLog.filter((r) => r.characterId === id);
    return page((own.length ? own : actionLog).filter((r) => actionMatch(r, q)), q);
  }
  if (p === "/actions") return page(actionLog.filter((r) => actionMatch(r, q)), q);
  if (p === "/stats/actions") return actionStats(Number(q.get("days") ?? 7) || 7);
  if (p === "/logins") return page(loginLog.filter((r) => loginMatch(r, q)), q);
  hm = p.match(/^\/players\/(\d+)\/logins$/);
  if (hm) {
    const who = rows.find((r) => r.id === Number(hm?.[1])) ?? rows[0];
    return page(loginLog.filter((r) => r.username === who.username && loginMatch(r, q)), q);
  }
  if (p === "/logins/ips") {
    const u = (q.get("username") ?? "").trim().toLowerCase();
    if (!u) throw new Error("Cần tên tài khoản (username)");
    return sharedIps(u, Number(q.get("days") ?? 7) || 7);
  }
  if (p === "/logins/devices") {
    const u = (q.get("username") ?? "").trim().toLowerCase();
    if (!u) throw new Error("Cần tên tài khoản (username)");
    return sharedDevices(u, Number(q.get("days") ?? 7) || 7);
  }
  if (/^\/players\/\d+\/journal$/.test(p)) {
    const kind = q.get("kind");
    return page(journalLog.filter((r) => !kind || r.kind === kind), q);
  }
  if (p === "/history/sources")
    return { sources: [...SOURCES, "use", "craft", "open", "daily", "welfare", "giftcode", "gold_bar", "activity", "other"], recorder: dropStats(7).recorder };
  if (p === "/stats/drops") {
    const ids = (q.get("mobs") ?? "").split(",").filter(Boolean).map(Number);
    const s = dropStats(Number(q.get("days") ?? 7) || 7);
    if (ids.length) {
      s.byMob = s.byMob.filter((g) => ids.includes(g.mob ?? 0));
      s.battles = s.byMob.reduce((a, g) => a + g.battles, 0);
    }
    return s;
  }
  if (p === "/config/drops/curve") return curve(!!(body as { draft?: unknown } | undefined)?.draft);
  if (p === "/config/mob-ai/smartness") return { smart: (body as { weights: AiWeights[] }).weights.map(sampleSmartness) };
  if (p === "/config/mob-ai/weights") {
    const b = body as { base: AiWeights; smart: number };
    return sampleWeights(b.base, b.smart);
  }
  if (p === "/config/export") {
    const changed = (Object.keys(LABELS) as ConfigKey[]).filter((k) => info(k).overridden);
    const toml = changed.length
      ? changed.map((k) => `# ===== ${k}: thay mục ${k} trong world.toml =====\n# (dữ liệu mẫu)\n`).join("\n")
      : "# Không có mục nào khác world.toml.\n";
    return { toml, keys: changed };
  }
  m = p.match(/^\/players\/(\d+)\/kick$/);
  if (m) return { kicked: true };
  if (/^\/accounts\/[^/]+\/lock$/.test(p)) return { account: detail(103).account, kicked: true };
  m = method === "DELETE" ? p.match(/^\/players\/(\d+)\/pin-lock$/) : null;
  if (m) {
    pinUnlocked.add(Number(m[1]));
    return { removed: true };
  }
  m = method === "DELETE" ? p.match(/^\/players\/(\d+)\/trial$/) : null;
  if (m) {
    trialReset.add(Number(m[1]));
    return { cleared: 2 };
  }
  if (/^\/accounts\/[^/]+\/unlock$/.test(p)) return { unlocked: true };
  m = method === "PUT" ? p.match(/^\/accounts\/([^/]+)\/clone$/) : null;
  if (m) {
    const row = rows.find((r) => r.username === decodeURIComponent(m![1]));
    if (!row) throw new Error(`Không có tài khoản ${decodeURIComponent(m[1])}`);
    row.clone = Boolean((body as { clone?: boolean } | undefined)?.clone);
    return { clone: row.clone };
  }
  m = p.match(/^\/accounts\/([^/]+)\/password$/);
  if (m && method === "POST") {
    const username = decodeURIComponent(m[1]);
    if (!rows.some((r) => r.username === username)) throw new Error(`Không có tài khoản ${username}`);
    const pw = (body as { password?: string | null } | undefined)?.password || null;
    if (pw !== null && (pw.length < 6 || pw.length > 50)) throw new Error("Mật khẩu từ 6 đến 50 ký tự");
    const abc = "abcdefghjkmnpqrstuvwxyz23456789"; // như server (actions.rs GENERATED_CHARS)
    const gen = pw === null ? Array.from({ length: 10 }, () => abc[Math.floor(Math.random() * abc.length)]).join("") : null;
    return { username, password: gen, kicked: rows.find((r) => r.username === username)?.online ?? false };
  }
  if (p === "/metrics") return opsMetrics(Math.min(90, Math.max(1, Number(q.get("days") ?? 30) || 30)));
  if (p === "/quests/stuck") return stuck;
  if (p === "/logs") {
    const okq = q.get("ok");
    const [from, to] = [Number(q.get("from")) || 0, Number(q.get("to")) || Infinity];
    return page(
      audit.filter(
        (a) =>
          a.action.startsWith(q.get("action") ?? "") &&
          a.actor.startsWith(q.get("actor") ?? "") &&
          (!q.get("target") || a.target === q.get("target")) &&
          (okq == null || String(a.ok) === okq) &&
          a.at >= from &&
          a.at < to,
      ),
      q,
    );
  }
  if (p === "/items" && q.get("ids")) {
    const ids = q.get("ids")!.split(",").map(Number);
    return allItems().filter((i) => ids.includes(i.id));
  }
  if (p === "/items/groups") return itemGroupsNow();
  if (p === "/items/all") {
    const all = allItems();
    const money = all.filter((d) => d.kind === "Tiền").sort((a, b) => a.id - b.id);
    return [...money, ...all.filter((d) => d.kind !== "Tiền").sort((a, b) => a.id - b.id)];
  }
  if (p === "/items") {
    const s = fold(q.get("q") ?? "");
    return itemDefs.filter((i) => !s || fold(i.name).includes(s) || String(i.id) === s).map((d) => ({ ...d, slot: sampleSlot(d) }));
  }
  if (p === "/mobs") return mobs;
  if (p === "/mails") {
    const b = body as { to: number[] | "all"; dedupKey: string };
    const recipients = b.to === "all" ? 1_284 : b.to.length;
    return { recipients, sent: recipients, duplicate: 0, online: Math.min(recipients, 7), dedupKey: b.dedupKey };
  }
  if (p === "/announcements") return { recipients: status.online, maxChars: 120 };
  if (p === "/market/listings") {
    const num = (k: string) => (q.get(k) ? Number(q.get(k)) : undefined);
    const [item, lo, hi] = [num("item"), num("minPrice"), num("maxPrice")];
    const seller = q.get("seller") ?? "";
    const exp = q.get("expired");
    const currency = q.get("currency") || "";
    const hits = listings.filter(
      (l) =>
        (currency === "" || l.currency === currency) &&
        (item == null || l.item.itemId === item) &&
        startsWithFolded(l.seller, seller) &&
        (lo == null || l.price >= lo) &&
        (hi == null || l.price <= hi) &&
        (exp == null || String(l.expired) === exp),
    );
    // Như server: theo giá thì tin Xu trước rồi tin Kim.
    const group = (l: Listing) => (l.currency === "kim" ? 1 : 0);
    if (q.get("sort") === "price") hits.sort((a, b) => group(a) - group(b) || a.price - b.price);
    if (q.get("sort") === "-price") hits.sort((a, b) => group(a) - group(b) || b.price - a.price);
    return page(hits, q);
  }
  if (/^\/market\/listings\/\d+\/remove$/.test(p)) return { listing: listings[0], mailed: true };
  if (p === "/bosses") return bosses;
  if (p === "/bosses/history") {
    const spawn = q.get("spawn");
    const limit = Math.min(100, Number(q.get("limit") ?? 20) || 20);
    const offset = Number(q.get("offset") ?? 0) || 0;
    const all: BossSession[] = bossHistory
      .filter((s) => spawn == null || s.spawn === Number(spawn))
      .map(({ tiers: _tiers, ...s }) => s);
    return { items: all.slice(offset, offset + limit), total: all.length, limit, offset } satisfies Page<BossSession>;
  }
  {
    const m = /^\/bosses\/history\/(\d+)$/.exec(p);
    if (m) {
      const s = bossHistory.find((x) => x.id === Number(m[1]));
      if (!s) throw new ApiError(404, `Không có phiên ${m[1]}`, undefined, "not_found");
      return s;
    }
  }
  if (p === "/spend/stats")
    return {
      eventId: VN_TODAY - 3 * 86_400_000,
      players: 41,
      total: 21_370,
      milestones: [
        { id: 1, need: 40, reached: 36, claimed: 31 },
        { id: 2, need: 120, reached: 22, claimed: 19 },
        { id: 3, need: 400, reached: 11, claimed: 8 },
        { id: 4, need: 2_000, reached: 2, claimed: 1 },
      ],
      top: [
        { characterId: 1001, name: "KiemKhach", total: 4_120, claimed: 4 },
        { characterId: 1002, name: "HoaMai", total: 2_050, claimed: 3 },
        { characterId: 1003, name: "LongVan", total: 1_310, claimed: 3 },
      ],
    } satisfies SpendStats;
  if (p === "/snow/stats") return snowStatsSample(VN_TODAY);
  if (p === "/gold-bar/history") {
    const limit = Math.min(200, Number(q.get("limit") ?? 20) || 20);
    const offset = Number(q.get("offset") ?? 0) || 0;
    const all = goldBarHistory.filter((r) => goldBarMatch(r, q));
    return { items: all.slice(offset, offset + limit), total: all.length, limit, offset } satisfies Page<GoldBarExchange>;
  }
  if (/^\/bosses\/\d+\/start$/.test(p)) return { spawn: 7, queued: true };
  {
    const m = /^\/bosses\/(\d+)\/board$/.exec(p);
    if (m) return bossBoard(Number(m[1]));
  }
  if (p === "/trials/stats") return trialStatsSample(Number(q.get("days") ?? 7) || 7);
  if (p === "/clan-war/live") return sampleClanWarLive();
  if (p === "/clan-war/weeks") return sampleClanWarWeeks();
  {
    const w = /^\/clan-war\/weeks\/(\d+)\/mails$/.exec(p);
    if (w) return sampleClanWarMails(Number(w[1]));
  }
  if (p === "/map-bosses") return mapBossStatus();
  m = p.match(/^\/map-bosses\/(\d+)\/respawn$/);
  if (m) {
    const spawn = Number(m[1]);
    const row = mapBossStatus().bosses.find((b) => b.spawn === spawn);
    const roam = (current("map_bosses") as MapBossDef[]).find((b) => b.spawn === spawn)?.roam;
    if (roam && row?.pending) {
      const pool = (current("map_bosses") as MapBossDef[]).filter((b) => b.roam === roam && b.enabled);
      const pick = pool[Math.floor(Math.random() * pool.length)];
      const zone = pick.zones[Math.floor(Math.random() * pick.zones.length)];
      roamAlive[roam] = { spawn: pick.spawn, zone };
      return { spawn: pick.spawn, zones: [zone] };
    }
    const n = row?.pending ?? 0;
    if (!row || !n) throw new Error("Đủ con rồi, không con nào đang chờ ra");
    delete mapBossPending[spawn];
    const used = new Set(row.live.map((l) => l.zone));
    return { spawn, zones: row.zones.filter((z) => !used.has(z)).slice(0, n) };
  }
  if (p === "/events" && method === "GET") return events();
  if (p === "/events") {
    const b = body as Partial<Events["base"]>;
    base = {
      xuPercent: b.xuPercent ?? base.xuPercent,
      expPercent: b.expPercent ?? base.expPercent,
      dropPercent: b.dropPercent ?? base.dropPercent,
    };
    eventsVersion += 1;
    return events();
  }
  if (p === "/events/schedule" && method === "POST") {
    const b = body as (typeof schedule)[number];
    schedule.push({ ...b, id: Math.max(0, ...schedule.map((s) => s.id)) + 1 });
    eventsVersion += 1;
    return events();
  }
  m = p.match(/^\/events\/schedule\/(\d+)$/);
  if (m) {
    const i = schedule.findIndex((s) => s.id === Number(m![1]));
    if (method === "DELETE") schedule.splice(i, 1);
    else schedule[i] = { ...(body as (typeof schedule)[number]), id: schedule[i].id };
    eventsVersion += 1;
    return events();
  }
  if (p === "/config") return (Object.keys(LABELS) as ConfigKey[]).map(info);
  m = p.match(/^\/players\/(\d+)\/friends$/);
  if (m) {
    const id = Number(m[1]);
    return rows
      .filter((r) => r.id !== id)
      .slice(0, 3)
      .map((r) => ({ id: r.id, name: r.name, level: r.level, online: r.online }));
  }
  m = p.match(/^\/players\/(\d+)\/mails$/);
  if (m) {
    return {
      inbox: [
        { id: 31, title: "Quà tân thủ", body: "Chúc bạn chơi vui!", sender: "Hệ thống", sentAt: now - 3 * H, expiresAt: null, read: true, claimed: true, xu: 10_000, kim: 0, items: [item(0, 1, "Bình Máu Nhỏ", { qty: 10 })] },
        { id: 40, title: "Gửi bạn ít đồ", body: "Dùng tạm nhé", sender: rows[2].name, sentAt: now - 40 * 60_000, expiresAt: now + 6 * 24 * H, read: false, claimed: false, xu: 0, kim: 0, items: [item(0, 301, "Kiếm Gỗ", { qty: 1 })] },
        { id: 44, title: "Bảo trì lúc 22:00", body: "Server bảo trì 30 phút.", sender: "Hệ thống", sentAt: now - 10 * 60_000, expiresAt: null, read: false, claimed: false, xu: 0, kim: 0, items: [] },
      ],
      sent: [{ id: 52, to: rows[3].name, title: "Trả đồ", body: "Cảm ơn nha", sentAt: now - 2 * H, claimed: true, items: [item(0, 52, "Đá Cường Hoá", { qty: 3 })] }],
    };
  }
  if (p === "/reports") {
    const names = ["other", "spam", "insult", "scam"] as const;
    const pairs: [number, number, number, number, number][] = [
      [0, 5, 2, 3, 4],
      [1, 5, 3, 1, 25],
      [3, 5, 1, 2, 90],
      [2, 7, 0, 1, 300],
      [6, 1, 2, 4, 1_440],
      [8, 9, 1, 1, 4_000],
    ];
    const all = pairs.map(([a, b, reason, count, ago]) => ({
      reporterId: rows[a].id,
      reporter: rows[a].name,
      targetId: rows[b].id,
      target: rows[b].name,
      reason,
      reasonName: names[reason],
      count,
      at: Date.now() - ago * 60_000,
      targetOnline: rows[b].online,
    }));
    return page(all, q);
  }
  if (p === "/ranking") {
    const tab = Number(q.get("tab") ?? 0);
    const tabs = [
      { id: 0, name: "Cao thủ", column: "Cấp độ", empty: false },
      { id: 1, name: "Sứ quân", column: "Cấp", empty: false, clans: true },
      { id: 2, name: "12 châu", column: "Cấp", empty: true },
      { id: 3, name: "Cường hoá", column: "Tổng cấp", empty: false },
      { id: 4, name: "Hỏa", column: "Cấp độ", empty: false },
      { id: 5, name: "Lôi", column: "Cấp độ", empty: false },
      { id: 6, name: "Thủy", column: "Cấp độ", empty: false },
      { id: 11, name: "Danh vọng", column: "Danh vọng", empty: false },
    ];
    if (tab === 1) return { tabs, tab, rows: sampleClans.filter((c) => !c.disbandAt).map((c, i) => ({ rank: i + 1, id: c.id, name: c.name, value: c.level, at: c.createdAt, online: false })) };
    // Danh vọng (tab 11): chỉ người có danh vọng, nhiều trước; thưởng ngày +10, thưởng tuần tới +100 (docs/rules/arena.md).
    if (tab === 11) return { tabs, tab, rows: rows.slice(0, 6).map((r, i) => ({ rank: i + 1, id: r.id, name: r.name, value: [1_234, 860, 410, 410, 120, 10][i], at: now - (i + 1) * 7 * H, online: r.online })) };
    const list = tabs.find((t) => t.id === tab)?.empty ? [] : [...rows].sort((a, b) => b.level - a.level).filter((_, i) => tab < 4 || i % 3 === tab - 4);
    return { tabs, tab, rows: list.map((r, i) => ({ rank: i + 1, id: r.id, name: r.name, value: tab === 3 ? 30 - i * 2 : r.level, at: now - (i + 1) * 5 * H, online: r.online })) };
  }
  if (p === "/clans") {
    const k = (q.get("q") ?? "").trim().toLowerCase();
    return page(sampleClans.filter((c) => !k || String(c.id) === k || c.name.toLowerCase().includes(k)), q);
  }
  m = p.match(/^\/clans\/(\d+)(\/(notice|rename|disband|kick|leader|adjust|clear-chat|refund-raid|cancel-disband|tactic))?$/);
  if (m) {
    const i = sampleClans.findIndex((c) => c.id === Number(m![1]));
    if (i < 0) throw new Error(`Không có sứ quân ${m[1]}`);
    const c = sampleClans[i];
    const b = (body ?? {}) as { notice?: string; name?: string; characterId?: number; prestige?: number; fund?: number; level?: number; kind?: string; tactic?: number };
    const banned = (text: string) => {
      const words = (defaults.clan_rules as ClanRules).filter.words;
      const toks = text.toLowerCase().split(/[^\p{L}\p{N}]+/u).filter(Boolean);
      return words.find((w) => {
        const ws = w.toLowerCase().split(/[^\p{L}\p{N}]+/u).filter(Boolean);
        return ws.length > 0 && toks.some((_, i) => ws.every((x, j) => toks[i + j] === x));
      });
    };
    if (m[3] === "disband") {
      sampleClans.splice(i, 1);
      return { name: c.name, members: c.members };
    }
    if (m[3] === "refund-raid") {
      // Như game_core::clan::Book::admin_refund.
      const bandits = b.kind === "bandits";
      if (b.kind !== "bandits" && b.kind !== "warlord") throw new Error("kind phải là bandits hay warlord");
      const what = bandits ? "Tiễu phỉ" : "Phỉ tướng";
      const used = bandits ? c.raid.started : c.raid.warlordStarted;
      if (used === 0) throw new Error(`Tuần này sứ quân chưa khởi binh lượt ${what} nào`);
      if (bandits) Object.assign(c.raid, { started: used - 1, left: c.raid.left + 1 });
      else Object.assign(c.raid, { warlordStarted: used - 1, warlordLeft: c.raid.warlordLeft + 1 });
      c.logs.unshift({ at: Date.now(), text: `Quản trị trả lại một lượt ${what} tuần này` });
    }
    if (m[3] === "cancel-disband") {
      if (!c.disbandAt) throw new Error("Sứ quân không trong lúc giải tán");
      c.disbandAt = 0;
      c.logs.unshift({ at: Date.now(), text: "Quản trị huỷ giải tán sứ quân" });
    }
    if (m[3] === "tactic") {
      // Như game_core::clan::Book::admin_tactic.
      const t = c.tactics.find((x) => x.id === b.tactic);
      if (!t) throw new Error("Không có Binh pháp này");
      const level = b.level ?? 0;
      if (level < 0 || level > t.max) throw new Error(`Cấp Binh pháp từ 0 tới ${t.max}`);
      if (level === t.level) throw new Error("Không có gì thay đổi");
      c.logs.unshift({ at: Date.now(), text: `Quản trị đặt ${t.name} từ cấp ${t.level} thành cấp ${level}` });
      Object.assign(t, { level, effect: level ? `Hiệu ứng cấp ${level}` : "" });
    }
    if (m[3] === "notice") {
      const bad = banned(String(b.notice ?? ""));
      if (bad) throw new Error(`Cáo thị có từ không được dùng: ${bad}`);
      c.notice = String(b.notice ?? "").trim();
      c.logs.unshift({ at: Date.now(), text: "Quản trị sửa cáo thị" });
    }
    if (m[3] === "kick" || m[3] === "leader") {
      const who = c.roster.find((r) => r.id === b.characterId);
      if (!who) throw new Error("Người này không ở sứ quân");
      if (who.role === 4) throw new Error(m[3] === "kick" ? "Không mời Chủ soái ra được: đổi Chủ soái trước" : "Người này đang là Chủ soái");
      if (m[3] === "kick") {
        c.roster = c.roster.filter((r) => r.id !== who.id);
        c.members = c.roster.length;
        c.logs.unshift({ at: Date.now(), text: `Quản trị mời ${who.name} ra khỏi sứ quân` });
      } else {
        const old = c.roster.find((r) => r.role === 4);
        if (old) Object.assign(old, { role: 0, roleName: ROLE_NAMES[0] });
        Object.assign(who, { role: 4, roleName: ROLE_NAMES[4] });
        c.roster.sort((x, y) => y.role - x.role);
        Object.assign(c, { leaderId: who.id, leaderName: who.name });
        c.logs.unshift({ at: Date.now(), text: `Quản trị trao chức Chủ soái từ ${old?.name ?? ""} cho ${who.name}` });
      }
    }
    if (m[3] === "adjust") {
      // Như game_core::clan::Book::admin_adjust.
      const prestige = c.prestige + (b.prestige ?? 0);
      const fund = c.fund + (b.fund ?? 0);
      const level = b.level ?? c.level;
      if (prestige < 0 || fund < 0) throw new Error("Thanh thế, quân lương không được âm");
      if (level < 1 || level > 10) throw new Error("Cấp sứ quân từ 1 tới 10");
      if (c.members > 20 + (level - 1) * 5) throw new Error(`Sứ quân có ${c.members} người, cấp này không đủ chỗ`);
      if (prestige === c.prestige && fund === c.fund && level === c.level) throw new Error("Không có gì thay đổi");
      const signed = (n: number) => (n > 0 ? `+${n.toLocaleString("vi-VN")}` : n < 0 ? `−${(-n).toLocaleString("vi-VN")}` : "0");
      if (prestige !== c.prestige || fund !== c.fund) c.logs.unshift({ at: Date.now(), text: `Quản trị chỉnh Thanh thế ${signed(b.prestige ?? 0)}, quân lương ${signed(b.fund ?? 0)} Xu` });
      if (level !== c.level) {
        c.logs.unshift({ at: Date.now(), text: `Quản trị đổi cấp sứ quân từ ${c.level} thành ${level}` });
        Object.assign(c, { level, levelAt: Date.now(), capacity: 20 + (level - 1) * 5, upkeep: level * 200_000, prestigeNext: level < 10 ? level * 2_000 : 0, upgradeCost: level < 10 ? level * 5_000_000 : 0 });
      }
      Object.assign(c, { prestige, fund });
    }
    if (m[3] === "clear-chat") {
      if (!c.chat.length) throw new Error("Không có gì thay đổi");
      c.chat = [];
      c.logs.unshift({ at: Date.now(), text: "Quản trị xoá lịch sử kênh sứ quân" });
    }
    if (m[3] === "rename") {
      const name = String(b.name ?? "").trim();
      if (name.length < 4) throw new Error("Tên sứ quân phải từ 4 đến 14 chữ");
      const bad = banned(name);
      if (bad) throw new Error(`Tên sứ quân có từ không được dùng: ${bad}`);
      c.logs.unshift({ at: Date.now(), text: `Quản trị đổi tên sứ quân ${c.name} thành ${name}` });
      c.name = name;
    }
    return c;
  }
  if (p === "/gift-codes/stats") {
    const n = Number(q.get("days") ?? 30);
    const days = Array.from({ length: n }, (_, i) => {
      const d = new Date(now - (n - 1 - i) * 86_400_000);
      const k = n - 1 - i;
      return { day: d.toISOString().slice(0, 10), shared: k > 20 ? 0 : Math.round(18 + 14 * Math.sin(i / 2) + (k < 3 ? 25 : 0)), batch: k > 6 ? 0 : (k * 7) % 13 };
    });
    const g = (xu: number, kim: number, items: number) => ({ xu, kim, items });
    return {
      totals: { shared: 272, batch: 352, today: days[n - 1].shared + days[n - 1].batch, week: 214, unclaimed: 37, activeCodes: 2, given: g(17_120_000, 2_380, 1_896) },
      days,
      codes: [
        { code: "TANTHU", active: true, used: 128, maxUses: 0, unclaimed: 21, lastAt: now - 4 * 60_000, given: g(1_280_000, 0, 1_536) },
        { code: "NGUOIDAU", active: true, used: 100, maxUses: 100, unclaimed: 6, lastAt: now - 2 * 86_400_000, given: g(2_000_000, 0, 500) },
        { code: "ALPHA1", active: true, used: 41, maxUses: 0, unclaimed: 0, lastAt: now - 5 * 86_400_000, given: g(2_050_000, 820, 0) },
        { code: "THUNGHIEM", active: false, used: 3, maxUses: 0, unclaimed: 1, lastAt: null, given: g(0, 0, 0) },
      ],
      batches: [
        { id: 2, name: "Phát ở fanpage tháng 12", disabled: false, total: 120, used: 40, unclaimed: 9, lastAt: now - 3 * H, given: g(1_200_000, 0, 120) },
        { id: 1, name: "Bồi thường bảo trì 28/11", disabled: true, total: 500, used: 312, unclaimed: 0, lastAt: now - 5 * 86_400_000, given: g(3_120_000, 1_560, 0) },
      ],
    };
  }
  if (p === "/gift-codes/usage") return [{ code: "TANTHU", used: 128 }, { code: "ALPHA1", used: 41 }, { code: "NGUOIDAU", used: 100 }, { code: "THUNGHIEM", used: 3 }];
  if (p === "/gift-batches" && method === "POST") {
    const b = body as { name: string; prefix: string; count: number; perCharacter: boolean; template: GiftBatch["template"] };
    return { ...giftBatches[0], id: 3, name: b.name, prefix: b.prefix, total: b.count, used: 0, perCharacter: b.perCharacter, template: b.template };
  }
  if (p === "/gift-batches") return giftBatches;
  m = p.match(/^\/gift-batches\/(\d+)$/);
  if (m) return { ...giftBatches.find((b) => b.id === Number(m![1])), ...(body as object) };
  m = p.match(/^\/gift-batches\/(\d+)\/time$/);
  if (m) {
    const b = giftBatches.find((x) => x.id === Number(m![1]))!;
    const t = body as { from: string | null; until: string | null };
    b.template = { ...b.template, from: t.from ?? undefined, until: t.until ?? undefined };
    return b;
  }
  m = p.match(/^\/gift-batches\/(\d+)\/(codes|export)$/);
  if (m) {
    const all = Array.from({ length: 120 }, (_, i) => {
      const code = `FANPAGE-${(0x5a3c1 * (i + 7)).toString(36).toUpperCase().padStart(8, "K").slice(-8)}`;
      const usedAt = i % 3 === 0 ? now - i * 37 * 60_000 : null;
      const who = rows[i % rows.length];
      return { code, usedBy: usedAt ? who.id : null, usedName: usedAt ? who.name : null, usedAt };
    }).sort((a, b) => a.code.localeCompare(b.code));
    const used = q.get("used");
    const list = all.filter((c) => used == null || (c.usedAt != null) === (used === "true"));
    if (m[2] === "export") return { codes: list.map((c) => c.code) };
    return page(list, q);
  }
  if (p === "/gift-codes/usage") return [{ code: "TANTHU", used: 128 }, { code: "ALPHA1", used: 41 }, { code: "THUNGHIEM", used: 3 }];
  m = p.match(/^\/gift-codes\/([^/]+)\/players$/);
  if (m) {
    const items = rows.slice(0, 6).map((r) => ({ id: r.id, name: r.name, level: r.level, online: r.online }));
    return { items, total: items.length, limit: 50, offset: 0 };
  }
  if (p === "/skills")
    return [
      { id: 21, name: "Băng Tiễn", element: 4 },
      { id: 22, name: "Hàn Băng Chưởng", element: 4 },
      { id: 31, name: "Hỏa Kiếm", element: 1 },
      { id: 41, name: "Lôi Điện", element: 2 },
    ];
  if (p === "/config/drops/mobs") return mobDrops();
  if (p === "/config/drops/preview") {
    const b = body as { mob: number; draft?: { drop_bands?: DropBand[]; mob_drops?: MobDropsMap; luyen_nguc?: LuyenNgucRules } } | undefined;
    const mob = b?.mob ?? Number(q.get("mob"));
    const bands = current("drop_bands") as DropBand[];
    const ln = current("luyen_nguc") as LuyenNgucRules;
    const map = current("mob_drops") as MobDropsMap;
    const mm = mobs.find((x) => x.id === mob) ?? mobs[0];
    const e = events().effective;
    return {
      mob: mm.id,
      name: mm.name,
      level: mm.level,
      rates: { xuPercent: e.xuPercent, dropPercent: e.dropPercent },
      rewardMaxGap: 20,
      current: expect(mob, bandsOf(mob, bands, ln), map),
      draft: b?.draft ? expect(mob, bandsOf(mob, b.draft.drop_bands ?? bands, b.draft.luyen_nguc ?? ln), b.draft.mob_drops ?? map) : null,
    };
  }
  if (p === "/config/shops/npcs") {
    const shops = current("shops") as ShopDef[];
    return npcs.map((n) => ({ ...n, shops: shops.filter((s) => s.npc === n.id).length }));
  }
  m = p.match(/^\/config\/([a-z_]+)\/history$/);
  if (m) return page(saved[m[1]] ?? [], q);
  m = p.match(/^\/config\/([a-z_]+)\/restore\/(\d+)$/);
  if (m) {
    const key = m[1] as ConfigKey;
    const row = saved[key]?.find((r) => r.id === Number(m![2]));
    // Như server: bản cũ đem lại giữ dấu world.toml của nó.
    return applyConfig(
      key,
      row?.reset ? defaults[key] : row?.value,
      q.get("dryRun") === "true",
      q.get("note") || `Quay lại phiên bản ${m[2]}`,
      !!row?.reset,
      row ? (bases[row.id] ?? null) : "now",
    );
  }
  m = p.match(/^\/config\/([a-z_]+)\/keep$/);
  if (m) {
    const key = m[1] as ConfigKey;
    const b = body as { note?: string };
    const dryRun = q.get("dryRun") === "true";
    if (!info(key).version || latest(key)?.reset || invalidKeys[key])
      throw new Error(`Mục ${key} đang chạy mặc định world.toml, không có bản sửa để giữ`);
    if (!dryRun && !b.note?.trim()) throw new Error("Giữ bản sửa cần ghi chú: vì sao vẫn chạy bản sửa khi world.toml đã đổi");
    return applyConfig(key, current(key), dryRun, b.note?.trim() || null);
  }
  m = p.match(/^\/config\/([a-z_]+)$/);
  if (m && m[1] in LABELS) {
    const key = m[1] as ConfigKey;
    if (method === "GET") return { ...info(key), value: current(key), default: defaults[key] };
    if (method === "DELETE") return applyConfig(key, defaults[key], q.get("dryRun") === "true", q.get("note"), true);
    const b = body as { value: unknown; note?: string };
    return applyConfig(key, b.value, q.get("dryRun") === "true", b.note || null);
  }
  if (p === "/world/validate")
    return { path: "data/world.toml", ok: false, problems: ["quest 19: bước 2 cần quái có trên bản đồ", "drop_band 40–60: thiếu vật phẩm 912"] };
  if (p === "/sim/pvp") {
    const req = body as PvpReq;
    const resolve = (sd: PvpSideReq): SampleFighter => {
      if (sd.characterId != null) {
        const r = rows.find((x) => x.id === sd.characterId);
        if (!r) throw new Error(`Không có nhân vật ${sd.characterId}`);
        return sampleFighter(r);
      }
      if (!sd.player) throw new Error("Cần characterId hay player");
      return { name: "", characterId: null, level: sd.player.level, element: sd.player.element, alloc: sd.player.alloc ?? [0, 0, 0, 0] };
    };
    return samplePvp(req, resolve, req.character ?? (current("character") as CharacterRules), current("battle") as BattleRules, req.elements ?? (current("elements") as ElementDef[]));
  }
  if (p === "/sim/battle") {
    const r: SimResult = {
      mob: "Sói Xám",
      mobLevel: 18,
      playerLevel: 20,
      playerHp: 1_840,
      playerAttack: 142,
      policy: "greedy_skill",
      seed: 1,
      runs: 1000,
      wins: 873,
      losses: 127,
      timeouts: 2,
      winRate: 0.873,
      avgPlayerTurns: 14.2,
      avgPlayerDamage: 61.4,
      avgMobDamage: 48.9,
      critRate: 0.071,
      missRate: 0.104,
      mobMissRate: 0.12,
      avgHpLeftPercent: 38.5,
      castsPerBattle: 1.9,
      elapsedMs: 412,
    };
    return r;
  }
  throw new Error(`Mẫu chưa có ${method} ${p}`);
}
