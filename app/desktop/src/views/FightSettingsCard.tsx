import { useEffect, useId, useRef, useState, type ReactNode } from "react";
import { api } from "@/api";
import { Button } from "@/components/Button";
import { Card } from "@/components/Card";
import { Icon } from "@/components/Icon";
import { CheckRow } from "@/components/CheckRow";
import { Hint } from "@/components/Hint";
import { SETTING_FACT, SETTING_FACT_BAD, SettingRow } from "@/components/SettingRow";
import { Stepper } from "@/components/Stepper";
import { FilterChip } from "@/components/FilterChip";
import { cn } from "@/utils/cn";
import { num } from "@/utils/format";
import { useStore } from "@/store";
import { useRememberedToggle } from "@/hooks/useRememberedToggle";
import { GENDER_ICON, GENDER_WORD, misfit } from "@/game/gender";
import { ELEMENTS } from "@/game/potentials";
import { stoneCounts } from "@/game/shops";
import type { Account, FightSettings, Item } from "@/api/types";

/** Item id of the Búa Sửa Chữa. */
const HAMMER = 2;

/**
 * Cài đặt tab: what the bot does on its own around the battles it plays (FightSettings of cllt-core), per account. A
 * change is saved to accounts.json and reaches a session at once; it shows as chosen while it saves. Beside Tự sửa đồ,
 * once in the game: the hammers of the bag and the worn items that are broken, with Mua búa when none is left (the bot
 * never buys one itself). Tự nhặt đồ is on unless turned off, and so are Nhặt cả đồ người khác (what others left, once
 * anyone may have it) and Nhặt cả đồ khác giới tính under it; Chỉ nhặt trang bị đúng hệ is off unless turned on, and
 * Phẩm chất trang bị nhặt has its four boxes ticked unless unticked. Dùng bình trong trận holds Bình máu and Bình mana
 * under its ▾, both off unless ticked, each with Tối đa/trận and Giữ lại (1 and 30, 2 and 30), and Mua bình once the bag
 * holds no more than it keeps (the bot never buys one). Tự gộp đá khi túi đầy is off unless turned on, with Gộp tới (Đá
 * cấp 2–12, Max by default) and the minutes between two trips (5) under its ▾. Thời gian chờ holds the waits of the bot
 * under its ▾, every one off unless ticked: Chờ giữa các trận, Chờ trước mỗi lượt đi and Chờ giữa các bước nhiệm vụ with
 * their seconds (1 each), Nghỉ giải lao (2 minutes after 30 battles) and Thời gian ngẫu nhiên. Lưu dữ liệu trận is not
 * here: it is the same for every account, in the Cài đặt of the app (SettingsDialog).
 */
/** Whether the settings under Tự nhặt đồ are shown, the same for every account; kept in localStorage. */
const PICKUP_OPEN = "pickupOptionsOpen";

/** The boxes of Phẩm chất trang bị nhặt, Thường to Sử Thi (items::QUALITY_NAMES of cllt-core: field4 of the item record
 * 0–3), each name in the colour the phone gives it where it is known (Hiếm green, Sử Thi purple, as in Chợ trời). */
const QUALITIES = [
  { key: "pickupCommon", name: "Thường", className: "" },
  { key: "pickupRare", name: "Hiếm", className: "text-good" },
  { key: "pickupPrecious", name: "Quý", className: "" },
  { key: "pickupEpic", name: "Sử Thi", className: "text-piece-yinyang" },
] as const;

/** The boxes of Nhặt loại đồ (items::DropKind of cllt-core): Xu, đá, trang bị and the rest. */
const KINDS = [
  { key: "pickupCoins", name: "Xu" },
  { key: "pickupStones", name: "Đá" },
  { key: "pickupGear", name: "Trang bị" },
  { key: "pickupMisc", name: "Đồ khác" },
] as const;

/** The boxes of Nhặt nhanh: Xu or đá. */
const FAST_KINDS = [
  { key: "fastPickCoins", name: "Xu" },
  { key: "fastPickStones", name: "Đá" },
] as const;
/** The most times Nhặt nhanh sends the pickup of one drop (FAST_PICK_MAX of cllt-core). */
const FAST_PICK_MAX = 10;

/** Whether the potions under Dùng bình trong trận are shown, the same for every account; kept in localStorage. */
const POTIONS_OPEN = "potionOptionsOpen";
/** Likewise the numbers under Tự gộp đá khi túi đầy. */
const MERGE_OPEN = "mergeOptionsOpen";
/** Gộp tới at its Max: Đá cấp 12, the highest stone. */
const MERGE_MAX = 12;
/** The most of Mỗi lần sang cách nhau ít nhất, in minutes (MERGE_EVERY_MAX of cllt-core). */
const MERGE_EVERY_MAX = 120;
/** The most potions a battle (POTION_MAX of cllt-core). */
const POTION_MAX = 10;

/** Whether the waits under Thời gian chờ are shown, the same for every account; kept in localStorage. */
const PACE_OPEN = "paceOptionsOpen";
/** The most of each number of Thời gian chờ (MOB_DELAY_MAX, TURN_DELAY_MAX, STEP_DELAY_MAX, BREAK_EVERY_MAX and
 * BREAK_MINUTES_MAX of cllt-core): a turn has 30 s, so twice the most of Chờ trước mỗi lượt đi still leaves 10. */
const MOB_DELAY_MAX = 60;
const TURN_DELAY_MAX = 10;
const STEP_DELAY_MAX = 30;
const BREAK_EVERY_MAX = 1000;
const BREAK_MINUTES_MAX = 120;
/** The three waits of Thời gian chờ in seconds (bot/pace.rs, runner_v3.rs of cllt-core): its box and number, the least
 * seconds and the step of − and + (half seconds for Chờ trước mỗi lượt đi), the most seconds, its icon, its name, its word on the folded row, and when it waits. */
const WAIT_ROWS = [
  {
    on: "mobDelay",
    secs: "mobDelaySecs",
    min: 1,
    step: 1,
    max: MOB_DELAY_MAX,
    icon: "sword",
    name: "Chờ giữa các trận",
    word: "Giữa trận",
    when: "sau mỗi trận, thay cho 3 giây",
  },
  {
    on: "turnDelay",
    secs: "turnDelaySecs",
    // Half a second at least, in half seconds (TURN_DELAY_MIN of cllt-core).
    min: 0.5,
    step: 0.5,
    max: TURN_DELAY_MAX,
    icon: "swap",
    name: "Chờ trước mỗi lượt đi",
    word: "Mỗi lượt",
    when: "trước mỗi nước đi, kỹ năng hay bình",
  },
  {
    on: "stepDelay",
    secs: "stepDelaySecs",
    min: 1,
    step: 1,
    max: STEP_DELAY_MAX,
    icon: "scroll",
    name: "Chờ giữa các bước nhiệm vụ",
    word: "Bước nhiệm vụ",
    when: "trước khi qua cổng, nói chuyện với NPC",
  },
] as const;

/** The two potions of Dùng bình trong trận (Bot::battle_potions of cllt-core): the item id and name, its three settings,
 * its word, icon and colour (máu red as the HP bar, mana blue as the drop piece; `factTone` over the grey icons of
 * SETTING_FACT), and when the bot drinks it. */
const POTION_ROWS = [
  {
    item: 0,
    on: "hpPotion",
    max: "hpPotionMax",
    keep: "hpPotionKeep",
    icon: "heart",
    word: "Máu",
    tone: "text-hp",
    factTone: "text-hp!",
    name: "Hoàn Linh Dược",
    when: "khi sắp chết",
  },
  {
    item: 1,
    on: "mpPotion",
    max: "mpPotionMax",
    keep: "mpPotionKeep",
    icon: "drop",
    word: "Mana",
    tone: "text-piece-drop",
    factTone: "text-piece-drop!",
    name: "Kim Đan Dược",
    when: "khi nội lực dưới mức đặt",
  },
] as const;

/** How long after the last change a number of the potion rows is saved (as useFightSetting): a typed number changes on
 * every key, and each save is a line of the log. */
const QUIET = 500;

/** The numbers set_fight of src-tauri keeps within bounds. The copy shown while saving is bounded the same way, or a
 * number out of range in accounts.json (a hand-edited or imported file) would never match the account that comes back,
 * and the card would keep its copy. */
const BOUNDS = [
  ["hpPotionMax", 1, POTION_MAX],
  ["mpPotionMax", 1, POTION_MAX],
  ["mpPotionPct", 1, 100],
  ["mergeUpTo", 2, MERGE_MAX],
  ["mergeEvery", 1, MERGE_EVERY_MAX],
  ["fastPickCount", 1, FAST_PICK_MAX],
  ["mobDelaySecs", 1, MOB_DELAY_MAX],
  ["turnDelaySecs", 0.5, TURN_DELAY_MAX],
  ["stepDelaySecs", 1, STEP_DELAY_MAX],
  ["breakEvery", 1, BREAK_EVERY_MAX],
  ["breakMinutes", 1, BREAK_MINUTES_MAX],
] as const;
const bounded = (s: FightSettings): FightSettings => {
  const next = { ...s };
  for (const [key, min, max] of BOUNDS) next[key] = Math.min(max, Math.max(min, next[key]));
  return next;
};

/** The settings this card changes: the box shows the one being saved until the account comes back with it. */
const KEYS = [
  "repair",
  "pickup",
  "pickupOthers",
  "pickupOtherGender",
  "pickupOwnElement",
  ...QUALITIES.map((q) => q.key),
  ...KINDS.map((k) => k.key),
  "fastPick",
  ...FAST_KINDS.map((k) => k.key),
  "fastPickCount",
  ...POTION_ROWS.flatMap((r) => [r.on, r.max, r.keep]),
  "mpPotionPct",
  "preferredSkill",
  "autoMerge",
  "mergeUpTo",
  "mergeEvery",
  ...WAIT_ROWS.flatMap((r) => [r.on, r.secs]),
  "restBreak",
  "breakEvery",
  "breakMinutes",
  "delayRandom",
  "humanPace",
  "wander",
  "quietZone",
  "quietZoneFrom",
  "quietZoneTo",
] as const;
export function FightSettingsCard({ account }: { account: Account }) {
  const c = account.character;
  const saved = account.fightSettings;
  const open = useStore((s) => s.open);
  const id = useId();
  const [saving, setSaving] = useState<FightSettings | null>(null);
  const [error, setError] = useState<string | null>(null);
  // The settings of Tự nhặt đồ fold under it, closed until opened once.
  const [pickupOpen, togglePickup] = useRememberedToggle(PICKUP_OPEN);
  // Likewise the numbers of Tự gộp đá khi túi đầy, the two potions under Dùng bình trong trận, the waits of Thời gian chờ.
  const [mergeOpen, toggleMerge] = useRememberedToggle(MERGE_OPEN);
  const [potionsOpen, togglePotions] = useRememberedToggle(POTIONS_OPEN);
  const [paceOpen, togglePace] = useRememberedToggle(PACE_OPEN);
  // Kept until the account comes back with it, so the box does not flick back between the answer and the update. The
  // other boxes stay usable meanwhile: a save sends only what changed (with the numbers still waiting), src-tauri lays it
  // over the settings as they are then, one save after another, so none is lost, and nothing on the card dims at each
  // click.
  useEffect(() => {
    if (saving && KEYS.every((k) => saving[k] === saved[k])) {
      setSaving(null);
    }
  }, [saving, saved]);
  const settings = saving ?? saved;
  // A number is saved QUIET ms after its last change (`quiet`), a box at once with any number still waiting, and a
  // number still waiting when the card closes.
  const pending = useRef<{ id: number; patch: Partial<FightSettings> } | null>(null);
  const timer = useRef<number | undefined>(undefined);
  const send = (patch: Partial<FightSettings>) => {
    window.clearTimeout(timer.current);
    pending.current = null;
    api.setFight(account.id, patch).catch((err) => {
      setSaving(null);
      setError(String(err?.message ?? err));
    });
  };
  useEffect(
    () => () => {
      window.clearTimeout(timer.current);
      const p = pending.current;
      if (p) api.setFight(p.id, p.patch).catch(() => {});
    },
    [account.id],
  );
  const save = (raw: FightSettings, quiet = false) => {
    const next = bounded(raw);
    // What this click or number changed against the card as shown, with the numbers still waiting to go.
    const patch: Partial<FightSettings> = { ...(pending.current?.id === account.id ? pending.current.patch : {}) };
    for (const k of KEYS) if (next[k] !== settings[k]) Object.assign(patch, { [k]: next[k] });
    setSaving(next);
    setError(null);
    if (!quiet) return send(patch);
    pending.current = { id: account.id, patch };
    window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => send(patch), QUIET);
  };
  const hammers = c?.bag?.items.filter((i) => i.id === HAMMER).reduce((n, i) => n + Math.max(1, i.quantity), 0) ?? 0;
  const broken = (c?.gear ?? []).filter((g): g is Item & { durability: [number, number] } => g?.durability?.[0] === 0);
  const unwearable = c?.bag?.items.filter((i) => misfit(i, c.gender)).length ?? 0;
  const element = c?.element != null ? ELEMENTS[c.element] : undefined;
  const offElement = c?.bag?.items.filter((i) => i.element != null && i.element !== c.element).length ?? 0;
  const ticked = QUALITIES.filter((q) => settings[q.key]).length;
  const kinds = KINDS.filter((k) => settings[k.key]).length;
  const learnt = (c?.skills ?? []).filter((k) => k.level >= 1);
  const preferred = learnt.find((k) => k.id === settings.preferredSkill);
  const held = (item: number) => c?.bag?.items.filter((i) => i.id === item).reduce((n, i) => n + i.quantity, 0);
  const bag = c?.bag;
  const bagFull = !!bag && bag.items.length >= bag.capacity;
  const lockedStones = bag ? stoneCounts(bag.items).reduce((n, [locked]) => n + locked, 0) : 0;
  // Folded, what Thời gian chờ has on, one fact each so a narrow card wraps them: "Giữa trận 1 s", "Nghỉ 2 phút/30 trận",
  // "Ngẫu nhiên"; "Tắt hết" when none is.
  const paceOn = WAIT_ROWS.some((r) => settings[r.on]) || settings.restBreak;
  const paceFacts: { key: string; icon: PaceIconName; text: ReactNode }[] = [
    ...WAIT_ROWS.filter((r) => settings[r.on]).map((r) => ({
      key: r.on,
      icon: r.icon,
      text: (
        <>
          {r.word} <b className="px">{String(settings[r.secs]).replace(".", ",")}</b> s
        </>
      ),
    })),
    ...(settings.restBreak
      ? [
          {
            key: "break",
            icon: "flag" as const,
            text: (
              <>
                Nghỉ <b className="px">{settings.breakMinutes}</b> phút/<b className="px">{settings.breakEvery}</b> trận
              </>
            ),
          },
        ]
      : []),
    ...(paceOn && settings.delayRandom ? [{ key: "random", icon: "refresh" as const, text: "Ngẫu nhiên" }] : []),
  ];
  return (
    // At most as tall as its five rows folded (less in a short window), as the Đánh quái card: an open fold scrolls inside
    // the card instead of pushing the log down to its least height.
    <Card
      title="Cài đặt đánh"
      icon="settings"
      tone="var(--primary)"
      subtitle="Bot làm theo khi tự đánh quái và tự làm nhiệm vụ"
      // A phone shows the card as a screen of its own (AccountPage): no cap, the screen scrolls.
      className="max-h-[min(340px,42vh)] phone:max-h-none"
      bodyClassName="scroll pr-1 gap-1.5"
    >
      <SettingRow
        id={`${id}repair`}
        on={settings.repair}
        onChange={(repair) => save({ ...settings, repair })}
        icon="hammer"
        title="Tự sửa đồ"
        hint="Trước mỗi trận, món đang mặc bị hỏng (độ bền 0) được sửa bằng Búa Sửa Chữa trong túi, mỗi lần 1 búa. Hết búa thì vẫn đánh tiếp, bot không tự mua búa."
      >
        {c && (
          <>
            <span className={SETTING_FACT}>
              <Icon name="hammer" size={12} />
              Búa trong túi <b className="px">{num(hammers)}</b>
            </span>
            <span className={cn(SETTING_FACT, broken.length > 0 && SETTING_FACT_BAD)}>
              <Icon name={broken.length ? "close" : "check"} size={12} />
              {broken.length ? `Đang hỏng: ${broken.map((g) => `${g.name} 0/${g.durability[1]}`).join(", ")}` : "Không có món nào hỏng"}
            </span>
            {hammers === 0 && (
              <Button kind="outline" small icon="cart" onClick={() => open({ kind: "shop", id: account.id, item: HAMMER })}>
                Mua búa
              </Button>
            )}
          </>
        )}
      </SettingRow>
      {/* Both potions under one row: its box-less head lights while either is on; folded, what each does. */}
      <SettingRow
        id={`${id}potions`}
        on={POTION_ROWS.some((r) => settings[r.on])}
        icon="heart"
        title="Dùng bình trong trận"
        hint="Bot tự uống bình trong túi khi đánh (mỗi bình mất một lượt), không tự mua. Bình máu (Hoàn Linh Dược, hồi 25% máu tối đa): uống khi sắp chết, lúc nước tiếp của quái có thể kết thúc trận, thường khi còn khoảng 15–20% máu. Bình mana (Kim Đan Dược, +25 nội lực): uống ngay khi nội lực dưới mức % đặt, trừ lượt có nước hay kỹ năng có thể hạ được quái và lúc phải uống bình máu. Mỗi loại có số bình tối đa mỗi trận và số bình giữ lại trong túi: túi chỉ còn bằng số giữ lại thì không uống loại đó nữa. Trận tính giờ không dùng bình. Mặc định tắt cả hai; bấm ▾ để chọn."
        expand={{ open: potionsOpen, onToggle: togglePotions, controls: `${id}potions-options` }}
      >
        {!potionsOpen &&
          POTION_ROWS.map((r) => {
            const have = held(r.item);
            const out = settings[r.on] && have !== undefined && have <= settings[r.keep];
            return (
              <span key={r.item} className={cn(SETTING_FACT, out && SETTING_FACT_BAD, out && "[&_b]:text-danger")}>
                <Icon name={r.icon} size={12} className={cn(settings[r.on] && !out && r.factTone)} />
                {r.word}
                {settings[r.on] ? (
                  <>
                    {" "}
                    <b className="px">{settings[r.max]}</b>/trận · giữ <b className="px">{num(settings[r.keep])}</b>
                    {r.item === 1 && (
                      <>
                        {" "}
                        · dưới <b className="px">{settings.mpPotionPct}</b>%
                      </>
                    )}
                    {out && " · hết bình để dùng"}
                  </>
                ) : (
                  " tắt"
                )}
              </span>
            );
          })}
      </SettingRow>
      {/* One block per potion, indented under it, folded until its ▾ opens them: its box and what the bag holds, then its
          two numbers. The numbers can be set while it is off. */}
      <div id={`${id}potions-options`} className="ml-6 grid gap-1" hidden={!potionsOpen} role="group" aria-labelledby={`${id}potions-title`}>
        {POTION_ROWS.map((r) => {
          const on = settings[r.on];
          const have = held(r.item);
          // On, and the bag holds no more than it keeps: the bot drinks none of it until more are bought.
          const out = on && have !== undefined && have <= settings[r.keep];
          return (
            <div key={r.item} className={cn("@container grid gap-1.5 px-3 py-2 bg-ink", on && "shadow-[inset_3px_0_0_var(--good)]")}>
              {/* Its box, icon, name and when it is drunk; at the right, what the bag holds of it. */}
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
                <CheckRow checked={on} onChange={(v) => save({ ...settings, [r.on]: v })} className="gap-2.5">
                  <span className={cn("grid place-items-center size-[22px] bg-card", r.tone)} aria-hidden="true">
                    <Icon name={r.icon} size={13} />
                  </span>
                  <span className="text-13 font-extrabold text-fg">Bình {r.word.toLowerCase()}</span>
                  <span className="text-[11.5px] text-fg-3">{r.when}</span>
                </CheckRow>
                {have !== undefined && (
                  <span className="ml-auto flex flex-wrap items-center justify-end gap-x-2.5 gap-y-1 text-[11.5px]">
                    <span className={cn(SETTING_FACT, out && SETTING_FACT_BAD, out && "[&_b]:text-danger")}>
                      {r.name} trong túi <b className="px">{num(have)}</b>
                      {out && " · đã tới số giữ lại"}
                    </span>
                    {out && (
                      <Button kind="outline" small icon="cart" onClick={() => open({ kind: "shop", id: account.id, item: r.item })}>
                        Mua bình
                      </Button>
                    )}
                  </span>
                )}
              </div>
              {/* Its two numbers under its name, side by side; one above the other, in one column, when the card is narrow. */}
              <div className="grid grid-cols-[repeat(2,auto_auto)] justify-start items-center gap-x-2 gap-y-1.5 pl-[58px] text-12 text-fg-2 [@container(max-width:520px)]:grid-cols-[auto_auto]">
                <span>Tối đa mỗi trận</span>
                <Stepper value={settings[r.max]} min={1} max={POTION_MAX} label={`số ${r.name} tối đa mỗi trận`} onChange={(v) => save({ ...settings, [r.max]: v }, true)} />
                <span className="pl-5 [@container(max-width:520px)]:pl-0">Giữ lại trong túi</span>
                <Stepper value={settings[r.keep]} min={0} max={9999} label={`số ${r.name} giữ lại trong túi`} onChange={(v) => save({ ...settings, [r.keep]: v }, true)} />
                {r.item === 1 && (
                  <>
                    <span>Uống khi nội lực dưới</span>
                    <span className="flex items-center gap-1.5">
                      <Stepper value={settings.mpPotionPct} min={1} max={100} label="uống Kim Đan Dược khi nội lực dưới bao nhiêu phần trăm" onChange={(v) => save({ ...settings, mpPotionPct: v }, true)} />
                      %
                    </span>
                  </>
                )}
              </div>
            </div>
          );
        })}
      </div>
      {/* Chưởng ưu tiên: one chip per learnt skill of the Kỹ năng tab and "Tự chọn"; a chip again turns it off. */}
      <SettingRow
        id={`${id}skill`}
        on={settings.preferredSkill != null}
        icon="bolt"
        title="Chưởng ưu tiên"
        hint="Chọn một kỹ năng đã học: đủ nội lực là bot dùng ngay kỹ năng đó. Kỹ năng gây sát thương mà nội lực đã được nửa giá thì để dành cho nó, không dùng kỹ năng khác (trừ khi kỹ năng khác hạ được quái ngay); chưa được nửa giá thì bot vẫn dùng kỹ năng khác. Kỹ năng hồi máu chỉ dùng khi đã mất ít nhất lượng máu nó hồi. Kỹ năng hồi máu, tăng chỉ số hay triệt năng lượng thì không để dành, chưa đủ nội lực bot vẫn dùng kỹ năng khác. Tự chọn: bot tự cân mọi kỹ năng đã học, thường dùng kỹ năng rẻ nhất vì lợi nhất trên mỗi nội lực. Chọn lại kỹ năng đang chọn để bỏ."
      >
        <span className={SETTING_FACT}>
          <Icon name="bolt" size={12} />
          {preferred ? (
            <>
              <b className="px">{preferred.name}</b>
              {preferred.current && (
                <>
                  {" "}
                  · <b className="px">{preferred.current.mana}</b> nội lực
                </>
              )}
            </>
          ) : settings.preferredSkill != null ? (
            "kỹ năng chưa học, bot tự chọn"
          ) : (
            "Tự chọn"
          )}
        </span>
      </SettingRow>
      <div className="ml-6 flex flex-wrap gap-1.5" role="group" aria-labelledby={`${id}skill-title`}>
        <FilterChip on={settings.preferredSkill == null} onClick={() => save({ ...settings, preferredSkill: null })}>
          Tự chọn
        </FilterChip>
        {learnt.map((k) => (
          <FilterChip
            key={k.id}
            on={settings.preferredSkill === k.id}
            onClick={() => save({ ...settings, preferredSkill: settings.preferredSkill === k.id ? null : k.id })}
          >
            {k.current ? `${k.name} · ${k.current.mana}` : k.name}
          </FilterChip>
        ))}
        {learnt.length === 0 && <span className="text-[11.5px] text-fg-3">{c ? "Chưa học kỹ năng nào." : "Đăng nhập để thấy kỹ năng đã học."}</span>}
      </div>
      <SettingRow
        id={`${id}pickup`}
        on={settings.pickup}
        onChange={(pickup) => save({ ...settings, pickup })}
        icon="gem"
        title="Tự nhặt đồ"
        hint="Sau mỗi trận thắng, bot nhặt ngay đồ của mình vừa rơi (Xu khóa, đá, trang bị…) từ chỗ đang đứng, không cần đi tới hòm. Đồ nhặt được ghi ở Nhật ký, loại Vật phẩm. Bấm ▾ cạnh tên để xem các tuỳ chọn của nó."
        expand={{ open: pickupOpen, onToggle: togglePickup, controls: `${id}pickup-options` }}
      >
        {/* Folded, how many of its three settings are on, and how many qualities are ticked. */}
        {!pickupOpen && (
          <span className={SETTING_FACT}>
            <Icon name="list" size={12} />
            <b className="px">{[settings.pickupOthers, settings.pickupOtherGender, settings.pickupOwnElement].filter(Boolean).length}</b>/3 tuỳ chọn bật ·
            loại <b className="px">{kinds}</b>/4 · phẩm chất <b className="px">{ticked}</b>/4
          </span>
        )}
      </SettingRow>
      {/* Part of Tự nhặt đồ: indented under it, greyed while it is off, folded until its ▾ opens it. */}
      <div id={`${id}pickup-options`} className="ml-6" hidden={!pickupOpen}>
        <SettingRow
          id={`${id}others`}
          on={settings.pickupOthers}
          disabled={!settings.pickup}
          onChange={(pickupOthers) => save({ ...settings, pickupOthers })}
          icon="users"
          title="Nhặt cả đồ người khác"
          hint="Server giữ đồ rơi cho người làm rơi khoảng 16–17 giây, sau đó ai cũng nhặt được. Bật: sau mỗi trận thắng, nhặt xong đồ của mình thì bot nhặt thêm đồ người khác bỏ lại trong khu đang đứng, món nằm từ 18 giây trở lên, cũ trước, tối đa 8 món mỗi trận. Xu khóa luôn nhặt; món khác chỉ khi túi còn ô trống. Nhật ký ghi Nhặt được đồ người khác bỏ lại; các món này không tính vào đồ rơi của quái ở Thống kê."
        />
        <SettingRow
          id={`${id}gender`}
          on={settings.pickupOtherGender}
          disabled={!settings.pickup}
          onChange={(pickupOtherGender) => save({ ...settings, pickupOtherGender })}
          icon={c?.gender != null && GENDER_ICON[c.gender] ? GENDER_ICON[1 - c.gender] : "swap"}
          title="Nhặt cả đồ khác giới tính"
          hint="Nhiều trang bị có hai bản cùng tên, một cho nhân vật nam, một cho nữ; đồ rơi có thể là bản kia, nhân vật không mặc được (game báo Trang bị không phù hợp). Bật: vẫn nhặt để bán ở Chợ trời. Tắt: bỏ lại dưới đất, Nhật ký ghi Bỏ qua. Vũ khí, nhẫn và đồ không phải trang bị luôn được nhặt. Mặc định tắt."
        >
          {c?.gender != null && GENDER_WORD[c.gender] && (
            <span className={SETTING_FACT}>
              <Icon name={GENDER_ICON[c.gender]} size={12} />
              Nhân vật {GENDER_WORD[c.gender]}
              {unwearable > 0 && (
                <>
                  {" "}
                  · trong túi <b className="px">{num(unwearable)}</b> món không mặc được
                </>
              )}
            </span>
          )}
        </SettingRow>
        <SettingRow
          id={`${id}element`}
          on={settings.pickupOwnElement}
          disabled={!settings.pickup}
          onChange={(pickupOwnElement) => save({ ...settings, pickupOwnElement })}
          icon="yinyang"
          title="Chỉ nhặt trang bị đúng hệ"
          hint="Trang bị rơi có hệ Hỏa, Lôi hoặc Thủy, cùng một món có thể ra nhiều hệ; đúng hệ nhân vật thì thêm chỉ số. Bật: trang bị khác hệ để lại dưới đất, Nhật ký ghi Bỏ qua. Tắt: nhặt trang bị mọi hệ (để bán ở Chợ trời). Đồ không phải trang bị (Xu khóa, đá, nguyên liệu…) luôn được nhặt. Mặc định bật."
        >
          {element && (
            <span className={SETTING_FACT}>
              <Icon name="yinyang" size={12} />
              Nhân vật hệ {element}
              {offElement > 0 && (
                <>
                  {" "}
                  · trong túi <b className="px">{num(offElement)}</b> trang bị khác hệ
                </>
              )}
            </span>
          )}
        </SettingRow>
        {/* Nhặt loại đồ: four boxes on one row like Phẩm chất trang bị nhặt below, green while any is ticked. */}
        <div className={cn("@container grid bg-ink", kinds > 0 && "shadow-[inset_3px_0_0_var(--good)]")}>
          <div className="flex flex-wrap items-center gap-x-1.5 gap-y-1 px-3 py-1.5">
            <span className="flex items-center gap-2.5 py-1">
              <span className={cn("grid place-items-center size-[26px] text-fg-2 bg-card", kinds > 0 && "text-ink bg-good bevel-sm")} aria-hidden="true">
                <Icon name="gem" size={14} />
              </span>
              <span id={`${id}kinds`} className="text-13 font-extrabold text-fg">
                Nhặt loại đồ
              </span>
            </span>
            <Hint label="Nhặt loại đồ là gì?" id={`${id}kinds-hint`}>
              Chọn loại đồ rơi bot nhặt: Xu (Xu, Xu khóa, Lượng), Đá (Đá cấp 1–12), Trang bị (rồi theo các tuỳ chọn và phẩm chất ở đây) và Đồ khác (nguyên liệu, trứng, bình, thú cưng…). Mặc định tích cả bốn. Chỉ tích Xu thì chỉ nhặt Xu, túi đầy chậm hơn hẳn. Loại không tích để lại dưới đất; đồ của mình thì Nhật ký ghi Bỏ qua, đồ người khác thì bỏ qua không ghi.
            </Hint>
            <span
              role="group"
              aria-labelledby={`${id}kinds`}
              aria-describedby={`${id}kinds-hint`}
              className="flex-1 flex flex-wrap items-center justify-end gap-x-4 gap-y-1 py-1"
            >
              {KINDS.map((k) => (
                <CheckRow key={k.key} checked={settings[k.key]} disabled={!settings.pickup} onChange={(on) => save({ ...settings, [k.key]: on })}>
                  <span className="font-bold">{k.name}</span>
                </CheckRow>
              ))}
            </span>
          </div>
        </div>
        {/* Four boxes on one row, not Bật/Tắt, its icon at the left edge (no box of its own): green while any is ticked. */}
        <div className={cn("@container grid bg-ink", ticked > 0 && "shadow-[inset_3px_0_0_var(--good)]")}>
          <div className="flex flex-wrap items-center gap-x-1.5 gap-y-1 px-3 py-1.5">
            <span className="flex items-center gap-2.5 py-1">
              <span className={cn("grid place-items-center size-[26px] text-fg-2 bg-card", ticked > 0 && "text-ink bg-good bevel-sm")} aria-hidden="true">
                <Icon name="star" size={14} />
              </span>
              <span id={`${id}quality`} className="text-13 font-extrabold text-fg">
                Phẩm chất trang bị nhặt
              </span>
            </span>
            <Hint label="Phẩm chất trang bị nhặt là gì?" id={`${id}quality-hint`}>
              Trang bị rơi có một trong bốn phẩm chất: Thường, Hiếm, Quý, Sử Thi (chạm vào hòm trong game sẽ thấy). Bot chỉ nhặt trang bị có phẩm chất được tích, mặc định tích cả bốn. Bỏ tích một phẩm chất thì trang bị phẩm chất đó để lại dưới đất, Nhật ký ghi Bỏ qua. Đồ không phải trang bị (Xu khóa, đá, nguyên liệu…) luôn được nhặt.
            </Hint>
            <span
              role="group"
              aria-labelledby={`${id}quality`}
              aria-describedby={`${id}quality-hint`}
              className="flex-1 flex flex-wrap items-center justify-end gap-x-4 gap-y-1 py-1"
            >
              {QUALITIES.map((q) => (
                <CheckRow key={q.key} checked={settings[q.key]} disabled={!settings.pickup} onChange={(on) => save({ ...settings, [q.key]: on })}>
                  <span className={cn("font-bold", q.className)}>{q.name}</span>
                </CheckRow>
              ))}
            </span>
          </div>
        </div>
      </div>
      <SettingRow
        id={`${id}fast`}
        on={settings.fastPick}
        disabled={!settings.pickup}
        onChange={(fastPick) => save({ ...settings, fastPick })}
        icon="bolt"
        title="Nhặt nhanh"
        hint="Sau mỗi trận thắng, mỗi món Xu hoặc đá được gửi lệnh nhặt nhiều lần riêng (mặc định 5 lần), gửi liền nhau không chờ, ngay lúc hết trận, không chờ xin lại bản đồ của Nhịp như người chơi. Server vẫn mất khoảng 0,03–0,06 giây mới trả lời. Đã đo: nhặt lại một món đã nhặt thì server trả Không thể thực hiện, nên thường chỉ lần đầu được; các câu từ chối của lần gửi lặp không ghi vào Nhật ký, còn nếu lần lặp cũng nhận được đồ thì Nhật ký ghi Nhặt nhanh, lần gửi lặp. Chọn Xu, đá hoặc cả hai; loại khác nhặt như thường. Cần bật Tự nhặt đồ và tích loại đó ở Nhặt loại đồ. Người chơi thật không nhặt nhanh như vậy được, nên dễ bị nhận ra là dùng phần mềm. Mặc định tắt."
      >
        <span className={SETTING_FACT}>
          <Icon name="bolt" size={12} />
          {settings.fastPick ? (
            <>
              {FAST_KINDS.filter((k) => settings[k.key]).map((k) => k.name).join(", ") || "(chưa chọn loại)"} · <b className="px">{settings.fastPickCount}</b> lần mỗi món, gửi liền
            </>
          ) : (
            "Nhặt như thường"
          )}
        </span>
      </SettingRow>
      {/* Its boxes and number, indented under it; they can be set while it is off. */}
      <div className="ml-6">
        <div className={cn("flex flex-wrap items-center gap-x-4 gap-y-1.5 px-3 py-2 bg-ink text-12 text-fg-2", settings.fastPick && settings.pickup && "shadow-[inset_3px_0_0_var(--good)]")}>
          <span className="flex items-center gap-x-4" role="group" aria-label="loại đồ nhặt nhanh">
            {FAST_KINDS.map((k) => (
              <CheckRow key={k.key} checked={settings[k.key]} disabled={!settings.pickup} onChange={(on) => save({ ...settings, [k.key]: on })}>
                <span className="font-bold">{k.name}</span>
              </CheckRow>
            ))}
          </span>
          <span className="flex items-center gap-2 whitespace-nowrap">
            Số lần gửi mỗi món
            <Stepper value={settings.fastPickCount} min={1} max={FAST_PICK_MAX} label="số lần gửi lệnh nhặt mỗi món" onChange={(v) => save({ ...settings, fastPickCount: v }, true)} />
          </span>
        </div>
      </div>
      <SettingRow
        id={`${id}merge`}
        on={settings.autoMerge}
        onChange={(autoMerge) => save({ ...settings, autoMerge })}
        icon="grid"
        title="Tự gộp đá khi túi đầy"
        hint="Khi đang Tự đánh quái mà túi đầy hẳn (không còn ô trống), trước trận kế tiếp bot sang Làng Thanh Khê nhờ Pháp sư gộp đá: mỗi 4 viên đá khoá cùng cấp thành 1 viên cấp trên (tỉ lệ 100%, giữ nguyên giá trị khi nâng cấp), túi trống thêm 3 ô; đá vừa ra được gộp tiếp tới cấp đã chọn. Bot tính phí trước và chỉ trả bằng Xu khóa, không bao giờ dùng Xu: Xu khóa không đủ cho bộ nào thì không sang, đủ một phần thì gộp các bộ rẻ (cấp thấp) trước. Đá chưa khoá (mua bằng Lượng, bán được) giữ nguyên. Gộp xong bot quay về đúng map và khu cũ đánh tiếp. Hai lần sang cách nhau ít nhất số phút đã chọn; trong lúc đó túi đầy thì bot vẫn đánh, đồ rơi (trừ Xu khóa) để lại dưới đất. Mặc định tắt; bấm ▾ để chọn cấp và số phút."
        expand={{ open: mergeOpen, onToggle: toggleMerge, controls: `${id}merge-options` }}
      >
        {bag && (
          <span className={cn(SETTING_FACT, bagFull && SETTING_FACT_BAD, bagFull && "[&_b]:text-danger")}>
            <Icon name="gem" size={12} />
            Túi <b className="px">{bag.items.length}</b>/{bag.capacity} · <b className="px">{num(lockedStones)}</b> đá khoá
          </span>
        )}
        {!mergeOpen && (
          <span className={SETTING_FACT}>
            <Icon name="list" size={12} />
            tới Đá <b className="px">{Math.min(settings.mergeUpTo, MERGE_MAX)}</b>
            {settings.mergeUpTo >= MERGE_MAX && " (Max)"} · <b className="px">{settings.mergeEvery}</b> phút
          </span>
        )}
      </SettingRow>
      {/* Its two numbers, indented under it, folded until its ▾ opens them; they can be set while it is off. */}
      <div id={`${id}merge-options`} className="ml-6" hidden={!mergeOpen}>
        <div className={cn("grid grid-cols-[auto_auto_auto] justify-start items-center gap-x-2 gap-y-1.5 px-3 py-2 bg-ink text-12 text-fg-2", settings.autoMerge && "shadow-[inset_3px_0_0_var(--good)]")}>
          <span>Gộp tới Đá cấp</span>
          <Stepper value={settings.mergeUpTo} min={2} max={MERGE_MAX} label="cấp đá cao nhất được gộp ra" onChange={(v) => save({ ...settings, mergeUpTo: v }, true)} />
          <FilterChip on={settings.mergeUpTo >= MERGE_MAX} onClick={() => save({ ...settings, mergeUpTo: MERGE_MAX })}>
            Max
          </FilterChip>
          <span>Mỗi lần sang cách nhau ít nhất</span>
          <Stepper value={settings.mergeEvery} min={1} max={MERGE_EVERY_MAX} label="số phút giữa hai lần sang gộp đá" onChange={(v) => save({ ...settings, mergeEvery: v }, true)} />
          <span>phút</span>
        </div>
      </div>
      <SettingRow
        id={`${id}human`}
        on={settings.humanPace}
        onChange={(humanPace) => save({ ...settings, humanPace })}
        icon="user"
        title="Nhịp như người chơi"
        hint="Bot chờ như người chơi game thật (đo trên game 1.1.1): đăng nhập, qua cổng và trả lời NPC có khoảng nghỉ; đi tới quái 1,5–4 giây rồi mới thách đấu; vào trận sau 1,1–1,6 giây; mỗi nước đi 1,2–2,6 giây; hết trận thì xin lại bản đồ và quái như game rồi mới nhặt đồ, đánh tiếp. Mỗi trận chậm hơn khoảng 5–8 giây nhưng giống người hơn. Tắt thì đánh nhanh như trước. Bạch Hổ luôn giữ nhịp riêng. Cộng thêm vào Thời gian chờ nếu có bật. Đổi khi đang chạy thì có hiệu lực từ trận sau (đăng nhập lại mới áp cho lúc đăng nhập). Mặc định tắt."
      >
        <span className={SETTING_FACT}>
          <Icon name="clock" size={12} />
          {settings.humanPace ? "Chậm hơn khoảng 5–8 giây mỗi trận" : "Đánh nhanh như trước"}
        </span>
      </SettingRow>
      <SettingRow
        id={`${id}wander`}
        on={settings.wander}
        onChange={(wander) => save({ ...settings, wander })}
        icon="boot"
        title="Đi lại như người chơi"
        hint="Nhân vật gửi gói di chuyển như game thật (đo trên game 1.1.1): vào map thì rơi xuống mặt đất như game, thay vì đứng lơ lửng ở chỗ server lưu; giữa các trận, trước phần lớn các lần thách đấu (7 trên 10), thì chạy vài bước qua lại trên cái bục đang đứng, đúng tốc độ chạy của game, không ra khỏi mép bục, rồi mới thách đấu. Bục hẹp dưới 3 ô hay chỗ dốc thì đứng yên. Không đi lúc đang đánh, lúc qua cổng hay đổi khu, và không bao giờ ở Bạch Hổ. Mỗi trận chậm thêm khoảng 1–2 giây khi có đi. Chưa đi sang bục khác hay tới gần quái. Mặc định tắt."
      >
        <span className={SETTING_FACT}>
          <Icon name="boot" size={12} />
          {settings.wander ? "Đi vài bước trước khi thách đấu" : "Đứng yên như trước"}
        </span>
      </SettingRow>
      <SettingRow
        id={`${id}quiet-zone`}
        on={settings.quietZone}
        onChange={(quietZone) => save({ ...settings, quietZone })}
        icon="pin"
        title="Vào khu ít người"
        hint="Khi bấm Bắt đầu đánh quái (và mỗi lần job sang map khác), bot xem số người của từng khu rồi sang khu ít người nhất trong khoảng khu đã chọn (mặc định khu 10 tới 12); nhiều khu bằng nhau thì chọn ngẫu nhiên một khu. Đang ở một trong các khu ít người nhất thì đứng yên. Khu đầy hay không có trong khoảng thì đánh ở khu đang đứng. Không đổi khu khi đánh boss (boss chỉ ở một khu). Mặc định bật."
      >
        <span className={SETTING_FACT}>
          <Icon name="pin" size={12} />
          {settings.quietZone ? (
            <>
              Khu <b className="px">{Math.min(settings.quietZoneFrom, settings.quietZoneTo)}</b>–
              <b className="px">{Math.max(settings.quietZoneFrom, settings.quietZoneTo)}</b>, ít người nhất
            </>
          ) : (
            "Đánh ở khu đang đứng"
          )}
        </span>
      </SettingRow>
      {/* Its two numbers, indented under it; they can be set while it is off. */}
      <div className="ml-6">
        <div className={cn("grid grid-cols-[auto_auto_auto_auto] justify-start items-center gap-x-2 gap-y-1.5 px-3 py-2 bg-ink text-12 text-fg-2", settings.quietZone && "shadow-[inset_3px_0_0_var(--good)]")}>
          <span>Từ khu</span>
          <Stepper value={settings.quietZoneFrom} min={0} max={99} label="khu đầu của khoảng khu ít người" onChange={(v) => save({ ...settings, quietZoneFrom: v }, true)} />
          <span>tới khu</span>
          <Stepper value={settings.quietZoneTo} min={0} max={99} label="khu cuối của khoảng khu ít người" onChange={(v) => save({ ...settings, quietZoneTo: v }, true)} />
        </div>
      </div>
      {/* The waits under one row without a box of its own, lit while any wait is on; folded, what is on. */}
      <SettingRow
        id={`${id}pace`}
        on={paceOn}
        icon="clock"
        title="Thời gian chờ"
        hint="Chỉnh nhịp của bot, cho giống người chơi hay chậm lại để xem Cửa sổ trận. Chờ giữa các trận: số giây từ lúc trận kết thúc tới lúc thách đấu con tiếp, thay cho 3 giây bot vẫn nghỉ (tắt thì vẫn 3 giây); còn đồ người khác đang nhặt dở thì nhặt xong mới đánh, không quá 3 giây. Chờ trước mỗi lượt đi: tới lượt thì đợi rồi mới đổi viên, dùng kỹ năng hay uống bình; mỗi lượt có 30 giây nên tối đa 10 giây; trận tính giờ thì quái vẫn đánh theo giờ trong lúc chờ. Chờ giữa các bước nhiệm vụ: khi tự làm nhiệm vụ, đợi trước mỗi việc không phải trận (qua cổng, nói chuyện với NPC, cộng điểm). Nghỉ giải lao: đánh đủ số trận thì nghỉ số phút đã chọn rồi chạy tiếp; bấm Bắt đầu lại thì đếm lại từ đầu. Thời gian ngẫu nhiên: mỗi lần chờ đang bật kéo dài ngẫu nhiên từ số đã đặt tới gấp đôi. Đổi khi đang chạy thì có hiệu lực ngay. Mặc định bật hết (nick có từ trước bản 1.1.14 cũng được bật một lần); bỏ tích mục nào không cần, bấm ▾ để chỉnh số."
        expand={{ open: paceOpen, onToggle: togglePace, controls: `${id}pace-options` }}
      >
        {!paceOpen && paceFacts.length === 0 && (
          <span className={SETTING_FACT}>
            <Icon name="list" size={12} />
            Tắt hết
          </span>
        )}
        {!paceOpen &&
          paceFacts.map((f) => (
            <span key={f.key} className={SETTING_FACT}>
              <Icon name={f.icon} size={12} />
              {f.text}
            </span>
          ))}
      </SettingRow>
      {/* One block per wait, indented under it, folded until its ▾ opens them: its box, name and when it waits, then its
          number at the right (one row under the other when the card is narrow). The numbers can be set while it is off. */}
      <div id={`${id}pace-options`} className="ml-6 grid gap-1" hidden={!paceOpen} role="group" aria-labelledby={`${id}pace-title`}>
        {WAIT_ROWS.map((r) => (
          <div key={r.on} className={cn(PACE_BLOCK, settings[r.on] && "shadow-[inset_3px_0_0_var(--good)]")}>
            <CheckRow checked={settings[r.on]} onChange={(v) => save({ ...settings, [r.on]: v })} className="gap-2.5">
              <PaceIcon icon={r.icon} />
              <PaceName name={r.name} when={r.when} />
            </CheckRow>
            <span className={PACE_NUMBERS}>
              <Stepper value={settings[r.secs]} min={r.min} step={r.step} max={r.max} label={`số giây ${r.name.toLowerCase()}`} onChange={(v) => save({ ...settings, [r.secs]: v }, true)} />
              <span>giây</span>
            </span>
          </div>
        ))}
        <div className={cn(PACE_BLOCK, settings.restBreak && "shadow-[inset_3px_0_0_var(--good)]")}>
          <CheckRow checked={settings.restBreak} onChange={(restBreak) => save({ ...settings, restBreak })} className="gap-2.5">
            <PaceIcon icon="flag" />
            <PaceName name="Nghỉ giải lao" when="đánh đủ số trận thì nghỉ" />
          </CheckRow>
          <span className={PACE_NUMBERS}>
            <span className="flex items-center gap-2 whitespace-nowrap">
              Sau
              <Stepper value={settings.breakEvery} min={1} max={BREAK_EVERY_MAX} label="số trận giữa hai lần nghỉ giải lao" onChange={(v) => save({ ...settings, breakEvery: v }, true)} />
              trận
            </span>
            <span className="flex items-center gap-2 whitespace-nowrap">
              nghỉ
              <Stepper value={settings.breakMinutes} min={1} max={BREAK_MINUTES_MAX} label="số phút mỗi lần nghỉ giải lao" onChange={(v) => save({ ...settings, breakMinutes: v }, true)} />
              phút
            </span>
          </span>
        </div>
        <div className={cn(PACE_BLOCK, settings.delayRandom && "shadow-[inset_3px_0_0_var(--good)]")}>
          <CheckRow checked={settings.delayRandom} onChange={(delayRandom) => save({ ...settings, delayRandom })} className="gap-2.5">
            <PaceIcon icon="refresh" />
            <PaceName name="Thời gian ngẫu nhiên" when="mỗi lần chờ từ số đã đặt tới gấp đôi (1 giây thành 1–2 giây)" />
          </CheckRow>
        </div>
      </div>
      {error && (
        <p className="text-[11.5px] text-danger select-text" role="alert">
          Chưa lưu được: {error}
        </p>
      )}
    </Card>
  );
}

/** A block of Thời gian chờ: its box and words at the left, its numbers at the right, wrapping under when narrow. */
const PACE_BLOCK = "flex flex-wrap items-center gap-x-3 gap-y-1.5 px-3 py-2 bg-ink";
const PACE_NUMBERS = "ml-auto flex flex-wrap items-center justify-end gap-x-2 gap-y-1 text-12 text-fg-2";

/** The name of a wait on one line, and when it waits after it, or under it when the card is narrow. */
function PaceName({ name, when }: { name: string; when: string }) {
  return (
    <span className="flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
      <span className="text-13 font-extrabold text-fg whitespace-nowrap">{name}</span>
      <span className="text-[11.5px] text-fg-3">{when}</span>
    </span>
  );
}

/** The icon of a wait, in a small square as the potions have theirs. */
type PaceIconName = "sword" | "swap" | "scroll" | "flag" | "refresh";
function PaceIcon({ icon }: { icon: PaceIconName }) {
  return (
    <span className="grid place-items-center size-[22px] bg-card text-fg-2" aria-hidden="true">
      <Icon name={icon} size={13} />
    </span>
  );
}
