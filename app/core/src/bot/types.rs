//! What the bot shows and sends out: its outputs (Out, LogKind, BattleRecord), its options and Cài đặt đánh, and the
//! Snapshot of the account for the UI.
use super::*;

#[derive(Debug, Clone, PartialEq)]
pub enum Out {
    Send(i32, Vec<u8>),
    Log(LogKind, String),
    /// A battle that ended, for the history of the account (BattleRecord).
    Battle(Box<BattleRecord>),
    /// An item Tự nhặt đồ picked up, for the history of the account (PickupRecord).
    Pickup(Box<PickupRecord>),
    /// Lưu dữ liệu trận: the packets of a battle with what both sides were (battle_record.rs), for cllt.db.
    BattleData(Box<BattleData>),
    /// For the battle window: the battle opened, a turn started, a result, the end (battle_view.rs).
    BattleEvent(Box<crate::battle_view::BattleEvent>),
    /// Xác nhận người chơi: the captcha window of the app (captcha.rs).
    Captcha(CaptchaUi),
}

/// A captcha of the server for the user to touch: its id, the PNG (640 × 400) with the request drawn in it, the seconds
/// and the tries it allows.
#[derive(Debug, Clone, PartialEq)]
pub struct CaptchaPrompt {
    pub id: i32,
    pub png: Vec<u8>,
    pub seconds: u16,
    pub tries: u8,
}

/// What the captcha window of the app does: show a challenge, take a verdict, or close (its time over).
#[derive(Debug, Clone, PartialEq)]
pub enum CaptchaUi {
    Show(Box<CaptchaPrompt>),
    Verdict { passed: bool, text: String },
    Close,
}

/// What a log line is about, for the filters of the Nhật ký card. docs/integration/rust/features.md#nhật-ký-và-thống-kê
/// lists every kind with examples: a new kind, or a new kind of line, goes in that table too.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum LogKind {
    /// Login, logout, proxy, the connection lost or refused.
    Connection,
    /// Challenges, battle results, surrender, the fight job.
    Battle,
    /// Quests and their steps, NPC lines, the quest run.
    Quest,
    /// Portals, zones, maps.
    Travel,
    /// Level, potential points, skills.
    Character,
    /// Gear, bag, items used, money.
    Item,
    /// What the server says (s2c/1256; s2c/0 and s2c/5 while playing).
    Server,
}
impl LogKind {
    pub const ALL: [LogKind; 7] = [
        LogKind::Connection,
        LogKind::Battle,
        LogKind::Quest,
        LogKind::Travel,
        LogKind::Character,
        LogKind::Item,
        LogKind::Server,
    ];
    /// The key in cllt.db and in the UI.
    pub fn key(self) -> &'static str {
        match self {
            LogKind::Connection => "connection",
            LogKind::Battle => "battle",
            LogKind::Quest => "quest",
            LogKind::Travel => "travel",
            LogKind::Character => "character",
            LogKind::Item => "item",
            LogKind::Server => "server",
        }
    }
    pub fn from_key(key: &str) -> Option<Self> {
        Self::ALL.into_iter().find(|k| k.key() == key)
    }
    /// The name the Nhật ký filters show.
    pub fn label(self) -> &'static str {
        match self {
            LogKind::Connection => "Kết nối",
            LogKind::Battle => "Trận",
            LogKind::Quest => "Nhiệm vụ",
            LogKind::Travel => "Di chuyển",
            LogKind::Character => "Nhân vật",
            LogKind::Item => "Vật phẩm",
            LogKind::Server => "Server",
        }
    }
}

/// What the battle was played for: the fight job, the quest run, or neither (a challenge of a job since replaced or
/// stopped, played out because a battle cannot be left).
#[derive(Debug, Clone, Copy, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum BattleSource {
    Fight,
    Quest,
    Other,
}
impl BattleSource {
    pub fn key(self) -> &'static str {
        match self {
            BattleSource::Fight => "fight",
            BattleSource::Quest => "quest",
            BattleSource::Other => "other",
        }
    }
    pub fn from_key(key: &str) -> Option<Self> {
        [Self::Fight, Self::Quest, Self::Other]
            .into_iter()
            .find(|s| s.key() == key)
    }
}

/// How a battle ended: won, lost, or left (Đầu hàng, s2c/1214 or s2c/36 after c2s/40).
#[derive(Debug, Clone, Copy, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum BattleResult {
    Won,
    Lost,
    Left,
}
impl BattleResult {
    pub fn key(self) -> &'static str {
        match self {
            BattleResult::Won => "won",
            BattleResult::Lost => "lost",
            BattleResult::Left => "left",
        }
    }
    pub fn from_key(key: &str) -> Option<Self> {
        [Self::Won, Self::Lost, Self::Left]
            .into_iter()
            .find(|r| r.key() == key)
    }
}

/// One battle for the history of the account (the Thống kê modal): who, where, against what, and what it brought.
#[derive(Debug, Clone, PartialEq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct BattleRecord {
    pub character: String,
    /// The character's level when the battle ended.
    pub level: i32,
    /// When s2c/22 opened it and when it ended, in ms since 1970.
    pub started_at: u64,
    pub ended_at: u64,
    pub map_id: String,
    pub map_name: String,
    pub zone: i32,
    pub mob_id: String,
    pub mob_name: String,
    /// 0 when the mob was not in the zone list (a boss that changed tiles).
    pub mob_level: i32,
    pub boss: bool,
    pub source: BattleSource,
    pub result: BattleResult,
    /// The player's own moves.
    pub turns: u32,
    /// Damage dealt to the mob.
    pub damage: i32,
    /// HP when it opened and when it ended, of `max_hp`.
    pub hp_before: i32,
    pub hp_after: i32,
    pub max_hp: i32,
    pub exp: i32,
    pub coin: i32,
}

/// An item Tự nhặt đồ picked up (the server said "Bạn vừa nhận được …"), for the Thống kê modal: what, how many, and the
/// battle it fell from.
#[derive(Debug, Clone, PartialEq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct PickupRecord {
    pub character: String,
    /// When the server said it, in ms since 1970.
    pub at: u64,
    /// `ended_at` of the battle (BattleRecord) it fell from.
    pub battle_at: u64,
    pub map_name: String,
    pub mob_name: String,
    pub source: BattleSource,
    #[serde(flatten)]
    pub item: Picked,
}

/// Some of an item picked up: its id in the item table (items.rs), its name there, and how many (the Xu khóa of a pile;
/// 1 for gear); for the UI, its icon there (data/icons/i<icon>.webp).
#[derive(Debug, Clone, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct Picked {
    pub item_id: i32,
    pub name: String,
    pub quantity: i64,
    pub icon: Option<i32>,
}
impl Picked {
    /// `quantity` of the item `item_id`, named and drawn as the item table has it ("#9999" for one it lacks).
    pub fn of(item_id: i32, quantity: i64) -> Self {
        let def = crate::items::book().get(item_id);
        Self {
            item_id,
            name: def.map_or_else(|| format!("#{item_id}"), |d| d.name.clone()),
            quantity,
            icon: def.map(|d| d.icon).filter(|&n| n >= 0),
        }
    }

    /// "Xu khóa ×236", "Đá cấp 2".
    pub fn label(&self) -> String {
        match self.quantity {
            q if q > 1 => format!("{} ×{q}", self.name),
            _ => self.name.clone(),
        }
    }
}

/// Adds `item` to some items picked up (of a run, of a battle's log line), to its own entry when they have one.
pub fn add_picked(list: &mut Vec<Picked>, item: &Picked) {
    match list.iter_mut().find(|p| p.item_id == item.item_id) {
        Some(p) => p.quantity += item.quantity,
        None => list.push(item.clone()),
    }
}

#[derive(Debug, Clone)]
pub struct BotOptions {
    /// The battle algorithm: v3 (runner_v3.rs) in the app; v1 (runner.rs, as the app played before v3) only for
    /// comparison, `cllt fight --algo=v1`.
    pub algorithm: Algorithm,
    /// The account's skill (accounts.json): v1 casts it as soon as nội lực pays for it; v3 with the skill tree casts no
    /// other learnt skill, without the tree it casts it when cast_skill says so (v2).
    pub skill: Option<Skill>,
    /// The move search of v1 (Q20 `kill`). v3 plays Strategy::win(): the mob as it really plays and a look past an
    /// extra turn (07-auto-battle.md#thuật-toán-v2).
    pub strategy: Strategy,
    /// v3: what a potion without its own cost share costs in HP for best_action; None (the default) never uses one. The
    /// potions Dùng bình máu and Dùng bình mana give a battle all carry a cost share (Bot::battle_potions), so this is
    /// for tests only.
    pub potion_cost: Option<f64>,
    pub timed_move: Duration,
    pub rest: Duration,
    /// How potential points are spent on their own (Bot::set_stats).
    pub stats: Option<StatPlan>,
    /// Cài đặt đánh (Bot::set_fight).
    pub fight: FightSettings,
    /// Lưu dữ liệu trận, of the app's Cài đặt, the same for every account: every battle goes out as Out::BattleData
    /// (battle_record.rs, Bot::set_record).
    pub record: bool,
    /// Mã quà tặng: codes refused in a row and the server's lock, shared by the sessions of the account so a new login
    /// does not forget them (Manager keeps one per username).
    pub gift: Arc<Mutex<GiftMemory>>,
    /// The gaps of the game 1.1.1 (human.rs): the session's Human::new(); Off by default, as the tests build it (no wait,
    /// no reload of the map after a battle, the bot as before 22/11).
    pub human: crate::human::Human,
}
impl Default for BotOptions {
    fn default() -> Self {
        Self {
            algorithm: Algorithm::default(),
            skill: None,
            strategy: Strategy::kill(),
            potion_cost: None,
            timed_move: Duration::from_millis(1000),
            rest: Duration::from_secs(3),
            stats: None,
            fight: FightSettings::default(),
            record: true,
            gift: Arc::default(),
            human: crate::human::Human::Off,
        }
    }
}

/// Cài đặt đánh of an account (accounts.json): what the bot does on its own around the battles it plays, and the numbers
/// last chosen in the Đánh quái and Nhiệm vụ tabs, which the tabs offer again.
#[derive(Debug, Clone, Copy, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct FightSettings {
    /// Tự sửa đồ: a worn item at durability 0 is repaired with a Búa Sửa Chữa of the bag before the next battle of a
    /// fight job or quest run (Bot::auto_repair). Hammers are never bought for it.
    #[serde(default)]
    pub repair: bool,
    /// Tự nhặt đồ, on unless turned off: the own drops of every won battle are picked up (Bot::loot).
    #[serde(default = "on")]
    pub pickup: bool,
    /// Nhặt cả đồ khác giới tính, off unless turned on (the user's choice of 22/11/2026, on before): Tự nhặt đồ also
    /// picks up gear the character cannot wear, to sell it; off, it leaves such gear on the ground (Bot::pick).
    #[serde(default)]
    pub pickup_other_gender: bool,
    /// Nhặt cả đồ người khác, on unless turned off: after each won battle Tự nhặt đồ also picks up what others left on
    /// the ground of the zone, once the server lets anyone have it (OTHERS_AGE after it fell, 13-drops-items.md#k3), a
    /// few at a time and only while the bag has room for them (Bot::loot_others).
    #[serde(default = "on")]
    pub pickup_others: bool,
    /// Chỉ nhặt trang bị đúng hệ, on unless turned off (the user's choice of 22/11/2026, off before): gear of another
    /// element than the character's stays on the ground, said once; items that are not gear are picked up as before
    /// (Bot::pick).
    #[serde(default = "on")]
    pub pickup_own_element: bool,
    /// Phẩm chất trang bị nhặt, all four ticked unless unticked: Tự nhặt đồ picks up gear of the qualities ticked,
    /// Thường, Hiếm, Quý, Sử Thi (items::QUALITY_NAMES); gear of another stays on the ground, said once. Items that are
    /// not gear are picked up as before (Bot::pick).
    #[serde(default = "on")]
    pub pickup_common: bool,
    #[serde(default = "on")]
    pub pickup_rare: bool,
    #[serde(default = "on")]
    pub pickup_precious: bool,
    #[serde(default = "on")]
    pub pickup_epic: bool,
    /// Nhặt loại đồ, all four ticked unless unticked: Tự nhặt đồ picks up Xu (Xu, Xu khóa, Lượng), đá (Đá cấp 1–12),
    /// trang bị (then as the settings above say) and đồ khác (materials, eggs, potions…) as ticked; a kind unticked stays
    /// on the ground, said once (Bot::pick, items::drop_kind). Its own drops and those of others alike.
    #[serde(default = "on")]
    pub pickup_coins: bool,
    #[serde(default = "on")]
    pub pickup_stones: bool,
    #[serde(default = "on")]
    pub pickup_gear: bool,
    #[serde(default = "on")]
    pub pickup_misc: bool,
    /// Nhặt nhanh, off unless turned on (29/11/2026, the user's ask): after a won battle, each drop Tự nhặt đồ takes that
    /// is Xu (fast_pick_coins) or đá (fast_pick_stones), its own and others' alike, gets its c2s/1188 fast_pick_count
    /// times back to back in the same tick (no gap, not PICK_GAP), at once, without waiting for the map reload of Nhịp
    /// như người chơi (Bot::fast_send). Other kinds go as before. Does nothing while Tự nhặt đồ is off.
    #[serde(default)]
    pub fast_pick: bool,
    #[serde(default = "on")]
    pub fast_pick_coins: bool,
    #[serde(default = "on")]
    pub fast_pick_stones: bool,
    #[serde(default = "five")]
    pub fast_pick_count: u32,
    /// Dùng bình máu, off unless turned on: a v3 battle may drink Hoàn Linh Dược of the bag, at most hp_potion_max a
    /// battle and never so many that fewer than hp_potion_keep are left; best_action drinks one when the mob's answer
    /// could otherwise end the battle (HP_POTION_SHARE). None is ever bought (Bot::battle_potions).
    #[serde(default)]
    pub hp_potion: bool,
    #[serde(default = "one")]
    pub hp_potion_max: u32,
    #[serde(default = "thirty")]
    pub hp_potion_keep: u32,
    /// Dùng bình mana, likewise for Kim Đan Dược (+25 nội lực), at most mp_potion_max a battle, keeping mp_potion_keep:
    /// drunk whenever nội lực is below mp_potion_pct % of the bar, unless a swap or skill may end the battle or a Hoàn
    /// Linh Dược comes first (battle_actions::choose, 06/12); above it, only when best_action finds it worth its cost.
    #[serde(default)]
    pub mp_potion: bool,
    #[serde(default = "two")]
    pub mp_potion_max: u32,
    #[serde(default = "thirty")]
    pub mp_potion_keep: u32,
    #[serde(default = "thirty")]
    pub mp_potion_pct: u32,
    /// Chưởng ưu tiên (06/12): the skill id cast as soon as the nội lực pays for it (a heal only once that much HP is lost,
    /// battle_actions::preferred_now); for a damage skill, from half its cost the nội lực is saved for it (no other skill
    /// is cast unless it may end the battle); a heal, buff or sap saves nothing (battle_actions::saves_for, 07/12). None
    /// weighs every learnt skill (best_action).
    #[serde(default)]
    pub preferred_skill: Option<i32>,
    /// Tự gộp đá khi túi đầy, off unless turned on: when a fight job finds the bag full before its next battle, the bot
    /// goes to Pháp sư (M1), merges the locked stones up to Đá cấp merge_up_to (12, Max, by default) with Xu khóa only,
    /// as much as the Xu khóa on hand pays for, and comes back to the map and zone it left; never sooner than
    /// merge_every minutes after it came back from the last one (Bot::auto_merge).
    #[serde(default)]
    pub auto_merge: bool,
    #[serde(default = "twelve")]
    pub merge_up_to: u32,
    #[serde(default = "five")]
    pub merge_every: u32,
    /// Thời gian chờ (Bot::rest_after_battle, Bot::take_break, Bot::step_hold, RunnerOptions::turn_delay of
    /// runner_v3.rs): every one on in the app from 1.1.14 (with_waits), off in Default. Chờ giữa các trận: mob_delay_secs (1–MOB_DELAY_MAX) from the end of
    /// a battle of a fight job or quest run to the next challenge, instead of BotOptions::rest (3 s).
    #[serde(default)]
    pub mob_delay: bool,
    #[serde(default = "one")]
    pub mob_delay_secs: u32,
    /// Chờ trước mỗi lượt đi: every own action of a battle (swap, skill, potion) waits turn_delay_secs
    /// (0.5–TURN_DELAY_MAX, steps of 0.5) after the turn came; in a timed battle the longer of it and BotOptions::timed_move.
    #[serde(default)]
    pub turn_delay: bool,
    /// In steps of 0.5 s from TURN_DELAY_MIN; written as seconds (1, 0.5) in accounts.json.
    #[serde(default = "Tenths::one_second")]
    pub turn_delay_secs: Tenths,
    /// Chờ giữa các bước nhiệm vụ: step_delay_secs (1–STEP_DELAY_MAX) before each thing a quest run does that is not a
    /// battle: a portal, a zone, a talk to an NPC, a stat or skill point.
    #[serde(default)]
    pub step_delay: bool,
    #[serde(default = "one")]
    pub step_delay_secs: u32,
    /// Nghỉ giải lao: after break_every battles (1–BREAK_EVERY_MAX) of the fight job or quest run on, it waits
    /// break_minutes (1–BREAK_MINUTES_MAX) before going on.
    #[serde(default)]
    pub rest_break: bool,
    #[serde(default = "thirty")]
    pub break_every: u32,
    #[serde(default = "two")]
    pub break_minutes: u32,
    /// Thời gian ngẫu nhiên: each of the four waits above that is on lasts from its time to twice it (delay::Jitter).
    #[serde(default)]
    pub delay_random: bool,
    /// Nhịp như người chơi, off unless turned on (the user's choice of 22/11/2026): the gaps of the game 1.1.1
    /// (human.rs) at login, in battles, before a challenge, around NPCs and portals, and the map asked again after each
    /// battle. Off, the bot plays at its old pace (Human::Off); the heartbeat, c2s/15 flag 1 and the map index of
    /// c2s/11 stay as the game's either way. Bạch Hổ never takes it.
    #[serde(default)]
    pub human_pace: bool,
    /// Đi lại như người chơi, off unless turned on (23/11/2026, bot/wander.rs): the fall to the ground after each map
    /// load as the game makes it, and a few steps on the platform stood on before most challenges, as c2s/1169. Never
    /// in Bạch Hổ.
    #[serde(default)]
    pub wander: bool,
    /// Whether Thời gian chờ got its defaults: every wait on, from 1.1.14 (the user's choice of 20/11/2026). An account
    /// without it (saved before 1.1.14, or made in code) gets them once when the desktop app takes it in (with_waits,
    /// App::add), then keeps whatever is set. Default leaves every wait off and this false: the tests and cllt play
    /// at the old pace.
    #[serde(default)]
    pub waits_set: bool,
    /// Số trận and Thua tối đa of the Đánh quái tab. The job gets its own numbers with Command::Fight; these only fill the
    /// tab again.
    #[serde(default = "five")]
    pub fight_count: u32,
    #[serde(default = "one")]
    pub fight_losses: u32,
    /// Thua tối đa of the Nhiệm vụ tab, likewise.
    #[serde(default = "one")]
    pub quest_losses: u32,
    /// Tự cộng kỹ năng, off unless turned on (the Kỹ năng modal): skill points go one level at a time to the skill the
    /// battle casts most of those that can take one now (stats.rs auto_rank), between battles and with nothing running
    /// (Bot::auto_skill).
    #[serde(default)]
    pub auto_skills: bool,
    /// Tự điểm danh và nhận quà: Điểm danh once a day, Quà online when its minutes are there and Quà thăng cấp on a level
    /// that reaches one, with or without a job running (bot/welfare.rs). Gifts go straight into the bag. Always on in the
    /// desktop app (with_waits, App::set_fight; no box to tick), off in Default: the tests and cllt send no Phúc lợi.
    #[serde(default)]
    pub auto_welfare: bool,
    /// Vào khu ít người (23/11/2026, the user's ask): before the first battle of a fight job on a map, the zones are
    /// asked (c2s/1172) and the character goes to the one of zones `quiet_zone_from` to `quiet_zone_to` with the fewest
    /// players, a tie drawn at random, unless it already stands in one of those (Bot::job_zone). On for the accounts of
    /// the desktop app (an account saved before has it on, a new one gets it from with_waits); off in Default, so the
    /// tests and cllt fight where they stand.
    #[serde(default = "on")]
    pub quiet_zone: bool,
    #[serde(default = "ten")]
    pub quiet_zone_from: u32,
    #[serde(default = "twelve")]
    pub quiet_zone_to: u32,
}
fn on() -> bool {
    true
}
fn one() -> u32 {
    1
}
fn two() -> u32 {
    2
}
/// The most potions of a kind Dùng bình máu or Dùng bình mana lets a battle drink (the Tối đa mỗi trận of the UI).
pub const POTION_MAX: u32 = 10;
fn ten() -> u32 {
    10
}
fn twelve() -> u32 {
    12
}
/// The most times Nhặt nhanh sends the c2s/1188 of one drop (Số lần gửi mỗi món of the UI).
pub const FAST_PICK_MAX: u32 = 10;
/// The most minutes Tự gộp đá khi túi đầy may wait between two trips (Mỗi lần sang cách nhau ít nhất of the UI).
pub const MERGE_EVERY_MAX: u32 = 120;
fn thirty() -> u32 {
    30
}
fn five() -> u32 {
    5
}
/// The most seconds of Chờ giữa các trận.
pub const MOB_DELAY_MAX: u32 = 60;
/// The most seconds of Chờ trước mỗi lượt đi: twice it (Thời gian ngẫu nhiên) still leaves 10 s of the 30 s of a turn
/// (05-battle.md).
pub const TURN_DELAY_MAX: u32 = 10;
/// The least of Chờ trước mỗi lượt đi, and its step: half a second.
pub const TURN_DELAY_MIN: Tenths = Tenths(5);

/// A time in tenths of a second, so that the settings holding it stay Eq; read and written as a number of seconds
/// (1, 0.5, 2.5), whole seconds without a point, so accounts.json of before reads the same.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Default)]
pub struct Tenths(pub u32);
impl Tenths {
    pub const fn secs(s: u32) -> Self {
        Tenths(s * 10)
    }
    fn one_second() -> Self {
        Tenths(10)
    }
    pub fn duration(self) -> Duration {
        Duration::from_millis(u64::from(self.0) * 100)
    }
    /// "1", "0,5", "2,5": seconds as the log writes them.
    pub fn text(self) -> String {
        match self.0 % 10 {
            0 => (self.0 / 10).to_string(),
            d => format!("{},{d}", self.0 / 10),
        }
    }
}
impl serde::Serialize for Tenths {
    fn serialize<S: serde::Serializer>(&self, s: S) -> Result<S::Ok, S::Error> {
        match self.0 % 10 {
            0 => s.serialize_u32(self.0 / 10),
            _ => s.serialize_f64(f64::from(self.0) / 10.0),
        }
    }
}
impl<'de> serde::Deserialize<'de> for Tenths {
    /// Any number of seconds, to the nearest tenth; less than 0 (or not a number) reads as 0, kept in bounds by its user.
    fn deserialize<D: serde::Deserializer<'de>>(d: D) -> Result<Self, D::Error> {
        let secs = f64::deserialize(d)?;
        let tenths = if secs.is_finite() {
            (secs * 10.0).round().clamp(0.0, f64::from(u32::MAX))
        } else {
            0.0
        };
        Ok(Tenths(tenths as u32))
    }
}
/// The most seconds of Chờ giữa các bước nhiệm vụ.
pub const STEP_DELAY_MAX: u32 = 30;
/// The most battles of Nghỉ giải lao between two breaks, and the most minutes of a break.
pub const BREAK_EVERY_MAX: u32 = 1000;
pub const BREAK_MINUTES_MAX: u32 = 120;
impl Default for FightSettings {
    fn default() -> Self {
        Self {
            repair: false,
            pickup: true,
            pickup_other_gender: false,
            pickup_others: true,
            pickup_own_element: true,
            pickup_common: true,
            pickup_rare: true,
            pickup_precious: true,
            pickup_epic: true,
            pickup_coins: true,
            pickup_stones: true,
            pickup_gear: true,
            pickup_misc: true,
            fast_pick: false,
            fast_pick_coins: true,
            fast_pick_stones: true,
            fast_pick_count: five(),
            hp_potion: false,
            hp_potion_max: one(),
            hp_potion_keep: thirty(),
            mp_potion: false,
            mp_potion_max: two(),
            mp_potion_keep: thirty(),
            mp_potion_pct: thirty(),
            preferred_skill: None,
            auto_merge: false,
            merge_up_to: twelve(),
            merge_every: five(),
            mob_delay: false,
            mob_delay_secs: one(),
            turn_delay: false,
            turn_delay_secs: Tenths::one_second(),
            step_delay: false,
            step_delay_secs: one(),
            rest_break: false,
            break_every: thirty(),
            break_minutes: two(),
            delay_random: false,
            human_pace: false,
            wander: false,
            waits_set: false,
            fight_count: five(),
            fight_losses: one(),
            quest_losses: one(),
            auto_skills: false,
            auto_welfare: false,
            quiet_zone: false,
            quiet_zone_from: ten(),
            quiet_zone_to: twelve(),
        }
    }
}
impl FightSettings {
    /// These settings as the desktop app runs them: Thời gian chờ at its defaults (every wait on, at the times already
    /// set) unless they had them before (waits_set: the once of an account saved before 1.1.14, or a new one), and Tự
    /// điểm danh và nhận quà always on (the user's choice of 21/11: no box to tick).
    pub fn with_waits(mut self) -> Self {
        self.auto_welfare = true;
        if !self.waits_set {
            self.mob_delay = true;
            self.turn_delay = true;
            self.step_delay = true;
            self.rest_break = true;
            self.delay_random = true;
            // A new account (an account saved before has it from serde's default).
            self.quiet_zone = true;
            self.waits_set = true;
        }
        self
    }
    pub fn is_default(&self) -> bool {
        *self == Self::default()
    }
    /// The boxes of Phẩm chất trang bị nhặt, Thường to Sử Thi, as items::QUALITY_NAMES.
    pub fn qualities(&self) -> [bool; 4] {
        [
            self.pickup_common,
            self.pickup_rare,
            self.pickup_precious,
            self.pickup_epic,
        ]
    }
    /// Dùng bình máu or Dùng bình mana for the potion `item_id` (Hoàn Linh Dược 0, Kim Đan Dược 1): (at most a battle,
    /// up to POTION_MAX, kept in the bag) when it is on; 0 a battle (a file edited by hand) is off.
    pub fn potion_rule(&self, item_id: i32) -> Option<(u32, u32)> {
        let (on, max, keep) = match item_id {
            0 => (self.hp_potion, self.hp_potion_max, self.hp_potion_keep),
            1 => (self.mp_potion, self.mp_potion_max, self.mp_potion_keep),
            _ => return None,
        };
        (on && max > 0).then_some((max.min(POTION_MAX), keep))
    }
    /// Gộp tới of Tự gộp đá khi túi đầy, Đá cấp 2–12 whatever the file says.
    pub fn merge_level(&self) -> i32 {
        self.merge_up_to.clamp(2, 12) as i32
    }
    /// Gộp tới as the log says it: "Đá cấp 12 (Max)" or "Đá cấp N".
    pub fn merge_level_text(&self) -> String {
        match self.merge_level() {
            12 => "Đá cấp 12 (Max)".into(),
            l => format!("Đá cấp {l}"),
        }
    }
    /// Mỗi lần sang cách nhau ít nhất of Tự gộp đá khi túi đầy, 1 to MERGE_EVERY_MAX minutes whatever the file says: 0
    /// would send a bag that the trip cannot free back to Pháp sư before every battle.
    pub fn merge_minutes(&self) -> u32 {
        self.merge_every.clamp(1, MERGE_EVERY_MAX)
    }
    /// Chờ giữa các trận in seconds, 1 to MOB_DELAY_MAX whatever the file says.
    pub fn mob_delay_seconds(&self) -> u32 {
        self.mob_delay_secs.clamp(1, MOB_DELAY_MAX)
    }
    /// Chờ trước mỗi lượt đi, TURN_DELAY_MIN (0.5 s) to TURN_DELAY_MAX seconds, in steps of 0.5 s.
    pub fn turn_delay_seconds(&self) -> Tenths {
        let half = TURN_DELAY_MIN.0;
        let t = self.turn_delay_secs.0.clamp(half, TURN_DELAY_MAX * 10);
        Tenths((t + half / 2) / half * half)
    }
    /// Chờ trước mỗi lượt đi as a battle takes it: zero while off.
    pub fn turn_pause(&self) -> Duration {
        match self.turn_delay {
            true => self.turn_delay_seconds().duration(),
            false => Duration::ZERO,
        }
    }
    /// Chờ giữa các bước nhiệm vụ in seconds, 1 to STEP_DELAY_MAX.
    pub fn step_delay_seconds(&self) -> u32 {
        self.step_delay_secs.clamp(1, STEP_DELAY_MAX)
    }
    /// Nghỉ giải lao: the battles between two breaks (1 to BREAK_EVERY_MAX) and the minutes of a break (1 to
    /// BREAK_MINUTES_MAX).
    pub fn break_battles(&self) -> u32 {
        self.break_every.clamp(1, BREAK_EVERY_MAX)
    }
    pub fn break_mins(&self) -> u32 {
        self.break_minutes.clamp(1, BREAK_MINUTES_MAX)
    }
    /// Whether Tự nhặt đồ takes gear of quality `quality` (field4 of the item record): its box; a quality past the four
    /// is taken.
    /// Whether Nhặt loại đồ has the kind `kind` ticked.
    pub fn picks_kind(&self, kind: crate::items::DropKind) -> bool {
        use crate::items::DropKind;
        match kind {
            DropKind::Coin => self.pickup_coins,
            DropKind::Stone => self.pickup_stones,
            DropKind::Gear => self.pickup_gear,
            DropKind::Other => self.pickup_misc,
        }
    }
    /// Whether Nhặt nhanh takes a drop of kind `kind`: on, and Xu or Đá ticked for it.
    pub fn fast_picks(&self, kind: crate::items::DropKind) -> bool {
        use crate::items::DropKind;
        self.fast_pick
            && match kind {
                DropKind::Coin => self.fast_pick_coins,
                DropKind::Stone => self.fast_pick_stones,
                _ => false,
            }
    }
    /// Số lần gửi mỗi món of Nhặt nhanh, 1 to FAST_PICK_MAX whatever the file says.
    pub fn fast_pick_most(&self) -> u32 {
        self.fast_pick_count.clamp(1, FAST_PICK_MAX)
    }
    pub fn picks_quality(&self, quality: u8) -> bool {
        self.qualities()
            .get(quality as usize)
            .copied()
            .unwrap_or(true)
    }
}

/// A mob kind of the current map, as offered in the target list.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct Target {
    pub name: String,
    pub level: i32,
    pub boss: bool,
    /// Seen in the current zone right now (a boss changing tiles is not).
    pub here: bool,
    /// 1 Hỏa, 2 Lôi, 4 Thủy (Mob::element); unknown for a boss only the atlas names.
    pub element: Option<i32>,
    /// More than NO_EXP_GAP levels below the character: the battle gives no EXP, Xu or drops.
    pub no_exp: bool,
}

#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct Job {
    pub target: String,
    pub count: u32,
    pub max_losses: u32,
    pub fights: u32,
    pub wins: u32,
    pub losses: u32,
    pub damage: i64,
    pub exp: i64,
    pub coin: i64,
    /// What Tự nhặt đồ picked up after the job's battles, by item, first picked first. The drops of the last battle
    /// come just after the job ended.
    pub picked: Vec<Picked>,
    /// Why the job ended; None while it runs.
    pub done: Option<String>,
    /// When it started and ended, in ms since 1970: the UI shows the time it took, live while it runs.
    pub started_at: u64,
    pub ended_at: Option<u64>,
}

/// "Tự làm nhiệm vụ", or ▶ on one step: the quest run and what it has done so far.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct QuestRun {
    /// Number of the job or run in this session, so the UI tells a new run from the one before.
    pub id: u32,
    /// The step played alone (▶ on it), as its index in the quest; None for the whole quest.
    pub step: Option<i32>,
    /// The step played alone was done: the run ended because the quest moved past it.
    pub step_done: bool,
    pub max_losses: u32,
    pub fights: u32,
    pub wins: u32,
    pub losses: u32,
    pub exp: i64,
    pub coin: i64,
    /// Quests handed in during the run (s2c/35).
    pub completed: u32,
    /// What Tự nhặt đồ picked up after the run's battles, as for Job.
    pub picked: Vec<Picked>,
    /// What the bot does for the current step.
    pub doing: String,
    /// Why the run ended; None while it runs.
    pub done: Option<String>,
    /// When it started and ended, in ms since 1970, as for Job.
    pub started_at: u64,
    pub ended_at: Option<u64>,
}

/// What Tiện ích asks of Pháp sư or Hương Lão (Bot::smith, 16-upgrade.md#tính-năng). Each press of Bắt đầu
/// costs money or items; the UI asks before sending any but `Upgrade` with `quote`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum SmithTask {
    /// Gộp đá: every set of 4 stones of a level at 100%, again on the stones made, up to Đá cấp `up_to`; unlocked
    /// stones too with `unlocked` (in Luyện đá [Xu], paid in Xu).
    Merge(MergeOptions),
    /// Nâng cấp the item of bag slot `slot` up to +`to_level` (its cap at most: npc::item_cap), each level with the
    /// cheapest stones that bring the odds to `rate` %, or as far as they go; [Cẩn thận] with `careful`. With `quote` only
    /// the price and odds of the next level are asked: nothing is pressed or spent. With `worn`, `slot` is a gear slot:
    /// the game's window takes items of the bag only (J1), so the item is taken off first (c2s/1186) and worn again once
    /// the task ends, however it ends. With `charm`, every press a failure would lose levels on (+5–+7, +9–+11, +13, +15)
    /// takes the lowest Bùa bảo vệ that protects it, and the task ends before it without one; without `charm` such a
    /// failure drops the item to +4, +8, +12 or +14 and ends the task.
    ///
    /// `stones` not empty: the stones the player picked (Tự chọn đá, as the 18 slots of the game's window), one bag slot
    /// per stone (a stack's slot once per stone of it). Exactly those go in, in that order, whatever the odds; `rate` and
    /// `unlocked` count for nothing, and one level is tried with one press at most (Hỏi giá with `quote`).
    Upgrade {
        slot: u8,
        careful: bool,
        rate: i32,
        to_level: i32,
        unlocked: bool,
        quote: bool,
        worn: bool,
        charm: bool,
        stones: Vec<i32>,
    },
    /// Luyện tự chọn: the stones the player picked, of any levels, one bag slot per stone (a stack's slot once per stone of
    /// it), in Luyện đá with one press, whatever the server aims at as long as it is what npc::fuse_quote says (the level
    /// and the odds, checked before Bắt đầu) and above 40%. All unlocked: [Xu] (paid in Xu, the stone made unlocked);
    /// else [Xu khóa]. A failure is not measured: the stones left after it are said in the log.
    Fuse { stones: Vec<i32> },
    /// Luyện liên tục (24/11/2026, the user's ask): Luyện tự chọn again and again, the stones of each press picked from
    /// the bag as it is then (FuseLoop), until `times` presses, `wins` successes, the stones or the money run out, or
    /// Dừng. Each press is checked and pressed as Fuse is; a failure is said in the log (what it took) and the loop goes on.
    FuseLoop(FuseLoop),
    /// Tách đá of the item of bag slot `slot`.
    Separate { slot: u8 },
    /// Chuyển hoá from bag slot `source` to bag slot `target`, with the cheapest Chuyển hoá item of the bag.
    Transmute { source: u8, target: u8 },
    /// Đổi lượng: `times` × 50 Lượng for 50.000 Xu (option 0) or 55.000 Xu khóa (option 1).
    Exchange { option: u8, times: u32 },
    /// Chế tạo trang bị, reading only: the recipes of item kind `kind` (0 Nón, 1 Áo, 2 Vũ khí, 3 Nhẫn) to
    /// Snapshot.recipes. Nothing is put or pressed.
    Recipes { kind: u8 },
    /// Chế tạo trang bị: tier `tier` of item kind `kind`, the materials of its recipe in, Bắt đầu (the Xu of the recipe);
    /// `times` items one after another, the menu read and checked again before each, ending early on the first one that
    /// lacks something.
    Craft { kind: u8, tier: i32, times: u32 },
    /// Đổi Băng Tâm lấy bình rỗng: line `option` of its menu, 0 one bottle, 1 five, 2 all (8 Băng Tâm each).
    Ice { option: u8 },
    /// Điểm năng động of Hương Lão, reading only: the points of the week and the exchange limit to Snapshot.points, with
    /// Cách tính điểm (s2c/0) when `rules`. Đổi Xu is not measured: never picked.
    Points { rules: bool },
    /// Nhiệm vụ hàng ngày of Hương Lão (line 2 of his menu): read how many were taken today, or Nhận, Hủy or Hoàn thành,
    /// each checked against the menu and the quest held first (Snapshot.daily).
    Daily { action: DailyAction },
}

/// Luyện liên tục: the recipe of every press and when the loop ends.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct FuseLoop {
    pub recipe: FuseRecipe,
    /// Presses at most; 0 for no such end.
    pub times: u32,
    /// Ends once this many presses made their stone; 0 for no such end.
    pub wins: u32,
    /// Unlocked stones only: Luyện đá [Xu], paid in Xu, the stone made unlocked. Else locked stones first (they can never
    /// be traded), in [Xu khóa].
    pub unlocked_only: bool,
}

/// How Luyện liên tục picks the stones of a press.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum FuseRecipe {
    /// Theo mục tiêu: few stones held that make Đá cấp `level` at `rate` % at least, as Gợi ý picks (npc::fuse_suggest);
    /// the stones made, of that level, are never put back in.
    Target { level: i32, rate: i32 },
    /// Công thức cố định: `counts[l]` stones of level l (index 1–12) every press, as long as the bag has them.
    Fixed { counts: Vec<i64> },
}

/// What SmithTask::Daily does at Hương Lão's menu of daily quests.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum DailyAction {
    /// Read only: how many were taken today.
    Show,
    /// Nhận nhiệm vụ: none held, fewer than 3 taken today.
    Accept,
    /// Hủy nhiệm vụ hiện tại: it still counts as one of the 3 of the day; not for a quest done.
    Cancel,
    /// Hoàn thành nhiệm vụ: the quest held is done; the rewards come (s2c/1195 kind 2).
    Complete,
}

/// Nhiệm vụ hàng ngày: the quest held as s2c/1195 says it, how many were taken today as Hương Lão's menu said last, and
/// the last one done.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct DailyState {
    /// The server said which quest is held (s2c/1195 comes at login): false until then.
    pub known: bool,
    pub quest: Option<crate::mail::DailyQuest>,
    /// "Hôm nay con đã nhận 1/3": 1 and 3, and when it was read.
    pub taken: Option<i32>,
    pub max: Option<i32>,
    pub read_at: Option<u64>,
    pub done: Option<DailyDone>,
}
/// A daily quest done with Hoàn thành nhiệm vụ (s2c/1195 kind 2).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct DailyDone {
    pub name: String,
    /// "727 kinh nghiệm", "590 xu khóa".
    pub rewards: Vec<String>,
    pub at: u64,
}

/// The recipes of an item kind of Chế tạo trang bị as its menu said them last (SmithTask::Recipes, Craft).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct CraftRecipes {
    pub kind: u8,
    /// "Nhẫn".
    pub name: &'static str,
    pub recipes: Vec<npc::Recipe>,
    pub read_at: u64,
}

/// Điểm năng động as Hương Lão said it last (SmithTask::Points): the numbers, his words, and Cách tính điểm if asked.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct PointsRead {
    #[serde(flatten)]
    pub points: npc::ActivityPoints,
    pub text: String,
    pub rules: Option<String>,
    pub read_at: u64,
}

/// The work of Pháp sư or Hương Lão under way or last done, for Tiện ích.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct SmithRun {
    /// Number of the run in this session, so the UI tells a new one from the one before.
    pub id: u32,
    /// "merge", "fuse", "upgrade", "quote", "separate", "transmute", "exchange", "recipes", "craft", "ice", "points" or
    /// "daily".
    pub kind: &'static str,
    /// "Gộp đá tới Đá cấp 6", "Nâng cấp Nhẫn Trơn tới +4".
    pub title: String,
    /// What it does now, or did last.
    pub doing: String,
    /// Presses of Bắt đầu (exchanges for Đổi lượng), and how many went well or failed.
    pub steps: u32,
    pub ok: u32,
    pub failed: u32,
    /// The price and odds the window said last (s2c/90, s2c/92).
    pub quote: Option<Quote>,
    /// Nâng cấp: the odds the window said after each stone put in, in order (a stone that raised nothing is wasted, as
    /// the server takes every stone put in).
    pub rates: Vec<i32>,
    /// Nâng cấp: the item one level up (s2c/1258), and the item as it is now.
    pub preview: Option<ItemRecord>,
    pub item: Option<ItemRecord>,
    /// Nâng cấp of a worn item: it is taken off for the task and worn again after, so while it runs it is in the bag.
    pub worn: bool,
    /// What the presses cost in all.
    pub spent_xu: i64,
    pub spent_xu_khoa: i64,
    pub spent_luong: i64,
    /// Why it ended; None while it runs.
    pub done: Option<String>,
    pub started_at: u64,
    pub ended_at: Option<u64>,
}

/// Phúc lợi as the server said it last (bot/welfare.rs), for the Phúc lợi window: Điểm danh, Quà online and Quà thăng
/// cấp with their milestones, whether something is due, the run under way and what the last one did.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct WelfareState {
    /// The progress of an event came (c2s/1239): false until the first run of the session.
    pub known: bool,
    /// s2c/1279 at login and after a claim: a bit per tab of Phúc lợi with a gift to take (bit 0 Online, 3 Điểm danh).
    pub dots: Option<i32>,
    /// Something to take: today not checked or a milestone reached; before any run, the red dots of s2c/1279.
    pub due: bool,
    /// Điểm danh: today checked, today's day and the days of the month, the days checked; the gift today when the bot
    /// checked in this session ("1 Đá cấp 6"), and the ten gifts of the day it is drawn from.
    pub checked_today: Option<bool>,
    pub day: Option<u8>,
    pub days_in_month: Option<u8>,
    pub days: Option<Vec<u32>>,
    pub today_gift: Option<String>,
    pub daily: Vec<String>,
    /// The three events: Điểm danh tháng (progress: days checked; milestones 7/14/21/28 days), Online mỗi ngày (minutes
    /// online today; 30/60/120/180), Quà thăng cấp (the level; 10/21/30/40/51/75/101).
    pub checkin: Option<WelfareEvent>,
    pub online: Option<WelfareEvent>,
    pub level: Option<WelfareEvent>,
    /// "Đang nhận Quà online…" while a run goes; None otherwise.
    pub doing: Option<String>,
    /// What the last run did ("Điểm danh ngày 20: nhận 1 Đá cấp 6; Quà online: Đã nhận 4 phần thưởng (…)"), or why Nhận
    /// ngay did not go, and when (ms since 1970).
    pub last: Option<String>,
    pub last_at: Option<u64>,
}
/// An event of Phúc lợi: its title, period ("2026-11", "2026-11-20", "-"), progress, milestones.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct WelfareEvent {
    pub title: String,
    pub period: String,
    pub progress: i32,
    pub milestones: Vec<WelfareMilestone>,
}
/// A milestone: what it needs (days, minutes, level), its state (0 not reached, 1 to take, 2 taken), its gifts in words.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct WelfareMilestone {
    pub id: i64,
    pub need: i32,
    pub state: u8,
    pub gifts: String,
}

/// Đập hết under way (Bot::break_all), for the Túi đồ tab: the stack, the eggs broken of how many, the fee spent and
/// what came out, in the order first seen.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct EggRun {
    pub slot: u8,
    pub name: String,
    pub total: usize,
    pub done: usize,
    pub spent: i64,
    /// What the fee is paid in: "Xu khóa" (Trứng Gà, Linh Điểu) or "Xu" (Thần Ưng and above).
    pub currency: String,
    pub got: Vec<EggGain>,
}

/// The waits of a Bạch Hổ run, set in its window apart from Cài đặt đánh (whose Chờ trước mỗi lượt đi and random
/// time are not used in the run): between two own swaps of a battle with the boss, and between a battle and the next
/// try, in ms (0 by default: a swap still waits for the server's answer to the one before, runner_v3 TimedMove).
/// Taken up to BACH_HO_WAIT_MAX_MS whatever is sent.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct BachHoPace {
    pub move_ms: u32,
    pub rejoin_ms: u32,
}

/// The longest wait of BachHoPace, in ms.
pub const BACH_HO_WAIT_MAX_MS: u32 = 10_000;

impl BachHoPace {
    pub fn move_gap(&self) -> Duration {
        Duration::from_millis(self.move_ms.min(BACH_HO_WAIT_MAX_MS).into())
    }
    pub fn rejoin(&self) -> Duration {
        Duration::from_millis(self.rejoin_ms.min(BACH_HO_WAIT_MAX_MS).into())
    }
}

/// Bạch Hổ under way or last done (Bot::bach_ho): from when to when it tries (ms since 1970), what it does now in words,
/// the tries to get into a battle with the boss, the battles fought and their damage; `done` the words it ended with.
/// Where the character stands is Snapshot::bach_ho_result.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BachHoRun {
    pub from_ms: u64,
    pub until_ms: u64,
    pub doing: String,
    pub tries: u32,
    pub battles: u32,
    pub wins: u32,
    pub damage: i64,
    pub done: Option<String>,
}

/// Kết quả Bạch Hổ (s2c/1275, 17-bach-ho.md#đọc-tĩnh-110), as sqtm.a of game 1.1.0 reads it: the state of the day's run
/// (0 under way, 1 the boss killed, 2 it got away, else none yet), the boss's HP, who finished it (id above 0, name,
/// tier, damage), the tiers (level bands of characters, each with its threshold, players and ranking), and the
/// character's own tier, rank, damage and whether it reached its tier's threshold. The HP is per mille (BH2: 0 of 1000
/// at the kill). `read_at_ms` is when the bot read it (ms since 1970), 0 from bach_ho_result.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BachHoResult {
    pub state: u8,
    pub session_at: i64,
    pub hp: i32,
    pub max_hp: i32,
    pub killer_id: i32,
    pub killer: String,
    pub killer_tier: u8,
    pub killer_damage: i32,
    pub tiers: Vec<BachHoTier>,
    pub own_tier: u8,
    pub own_rank: i32,
    pub own_damage: i32,
    pub reached: bool,
    pub read_at_ms: u64,
}
/// A tier (bậc) of Bạch Hổ: characters of levels `min_level` to `max_level` (0 for no end: tier 4 is 151–0 in BH2), the
/// least damage that counts (Ngưỡng), its players, and its ranking as the server sends it (10 rows in BH2).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BachHoTier {
    pub tier: u8,
    pub min_level: i16,
    pub max_level: i16,
    pub threshold: i32,
    pub players: i32,
    pub rows: Vec<BachHoRow>,
}
/// A row of a tier's ranking: rank, character id, name, level, damage.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BachHoRow {
    pub rank: u8,
    pub id: i32,
    pub name: String,
    pub level: i16,
    pub damage: i32,
}

/// A map and zone to go back to (Quay về chỗ cũ).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BackPoint {
    pub map_id: String,
    pub map_name: String,
    pub zone: i32,
}

/// "Bạn vừa nhận được 252 Xu khóa": name and count, added up over the eggs.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
pub struct EggGain {
    pub name: String,
    pub count: i64,
}

/// Mã quà tặng under way or last done (Bot::redeem), for Tiện ích.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct GiftRun {
    /// Number of the run in this session, so the UI tells a new one from the one before.
    pub id: u32,
    /// The codes as they go out (trimmed, upper case, each once), in order.
    pub codes: Vec<GiftCode>,
    /// The code (index in `codes`) waiting for the server's answer, if one is.
    pub sending: Option<usize>,
    /// What it does now, or did last.
    pub doing: String,
    /// Why it ended; None while it runs.
    pub done: Option<String>,
    pub started_at: u64,
    pub ended_at: Option<u64>,
}
/// The server's lock on gift codes as the app knows it, kept across the sessions of an account (Manager keeps one per
/// username, BotOptions::gift): codes refused in a row (0 again after a good code, or Đếm lại từ 0), and until when the
/// server blocks every code (the instant, and the same in ms since 1970).
#[derive(Debug, Clone, Copy, Default, PartialEq)]
pub struct GiftMemory {
    pub wrong: u32,
    pub locked: Option<(Instant, u64)>,
}
/// GiftMemory for the UI (Snapshot::gift_limits, filled by snapshot()): codes refused in a row, how many the bot allows
/// (GIFT_MAX_WRONG), and until when the server blocks every code (ms since 1970), None once that is past.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct GiftLimits {
    pub wrong: u32,
    pub max_wrong: u32,
    pub locked_until: Option<u64>,
}
impl Default for GiftLimits {
    fn default() -> Self {
        Self {
            wrong: 0,
            max_wrong: super::gift::GIFT_MAX_WRONG,
            locked_until: None,
        }
    }
}
/// One code of a GiftRun: `ok` None until s2c/1223 answers it, then the server's words, and the title of the mail a
/// good code brings (s2c/1222).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct GiftCode {
    pub code: String,
    pub ok: Option<bool>,
    pub text: String,
    pub mail: Option<String>,
}

/// What the Hòm thư tab asks (Bot::mail). Each is one packet but Xóa, which sends one c2s/1219 per mail. There is no Xóa
/// hết: c2s/1221 deletes the gifts not taken too (mail::DELETE_ALL).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum MailTask {
    /// c2s/1215: the list.
    List,
    /// c2s/1216: what a mail says and holds. The server marks it read.
    Open(i64),
    /// c2s/1217: the gift of one mail, once the bag has the room for it (opened first when it was not yet).
    Claim(i64),
    /// c2s/1218: every gift that fits; the server leaves out the mails it has no room for.
    ClaimAll,
    /// c2s/1219 for each of these mails, one by one: only mails whose gift is taken, or that had none.
    Delete(Vec<i64>),
    /// c2s/1280, Gửi thư (ML1): a mail to a character with up to 6 items of the bag; 1.000 Xu.
    Send(MailDraft),
    /// c2s/1281: the mails sent (Thư đã gửi).
    Sent,
}

/// A mail to send (MailTask::Send): the character it goes to, its subject and words, and the items as (bag slot, how
/// many); the uuid of each comes from the bag (mail::SendItem). The UI asks before it goes out: it costs 1.000 Xu.
#[derive(Debug, Clone, PartialEq, Eq, serde::Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct MailDraft {
    pub to: String,
    pub subject: String,
    #[serde(default)]
    pub body: String,
    #[serde(default)]
    pub items: Vec<MailDraftItem>,
}
#[derive(Debug, Clone, Copy, PartialEq, Eq, serde::Deserialize)]
pub struct MailDraftItem {
    pub slot: i32,
    pub quantity: i32,
}

/// What the Chợ trời tab asks (Bot::market). Mua, Đăng bán, Thu hồi and Gia hạn cost money or move an item; the UI asks
/// before each.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum MarketTask {
    /// c2s/116 for the tabs, then c2s/1192 for page `page` of tab `tab`: the window as the toolbar button opens it.
    Open { tab: i32, page: i32 },
    /// c2s/1192: page `page` of tab `tab` (0–8), or of Đang bán (market::MARKET_MINE_TAB).
    Page { tab: i32, page: i32 },
    /// c2s/115: the listing `uuid` of the page last read, which must still cost `price` Xu.
    Buy { uuid: String, price: i32 },
    /// c2s/112 kind 1: `quantity` of the item of bag slot `slot` (1 up to what the slot holds), at `price` Xu for them
    /// all (the packet has one price). `uuid`, when given, is the item the window showed: refused when the slot holds
    /// another by now.
    Sell {
        slot: u8,
        quantity: i32,
        price: i64,
        uuid: Option<String>,
    },
    /// Gợi ý giá: the pages of the tabs item `item_id` is listed in (market::tabs_of), read one after the other, for the
    /// lowest and highest price of one on sale by others (MarketState::prices).
    Prices { item_id: i32 },
    /// c2s/113: the listing `uuid` of Đang bán back to the bag.
    Withdraw(String),
    /// c2s/112 kind 2: 24 more hours on the listing `uuid` of Đang bán, for the fee.
    Extend(String),
}

/// Chợ trời as the app knows it (Bot::market, bot/market.rs), for the Chợ trời tab of Tiện ích.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct MarketState {
    /// s2c/116: the tabs with their listing counts, the fee, the hours on sale, the highest price; None until opened.
    pub tabs: Option<MarketTabs>,
    /// The page of a tab last read, and Đang bán as last read (also after Đăng bán and Gia hạn).
    pub page: Option<MarketPage>,
    pub mine: Option<MarketPage>,
    /// What the task under way does ("Đang mua Thú cưng Slime…"); None when none is.
    pub doing: Option<String>,
    /// The listing (uuid) or bag item (uuid) the task under way is about.
    pub busy_with: Option<String>,
    /// The task under way is Mua, Đăng bán, Thu hồi or Gia hạn, which keeps the character busy (Bot::market_changing);
    /// filled by snapshot().
    pub changing: bool,
    /// The line the last of those ended with, as in the log ("Xong mua …", "Chưa mua được …").
    pub last: Option<String>,
    /// Gợi ý giá (MarketTask::Prices): the prices of one item on sale, as far as read; None before any.
    pub prices: Option<MarketPrices>,
}

/// What the market asks for an item (Gợi ý giá of Đăng bán): the listings of others found on the pages read, how many
/// of the item they hold, the cheapest and dearest by the price of one; `done` once every page was read, `at_ms` when.
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct MarketPrices {
    pub item_id: i32,
    pub name: String,
    pub listings: u32,
    pub quantity: i64,
    pub cheapest: Option<PriceSeen>,
    pub dearest: Option<PriceSeen>,
    pub pages: u32,
    pub done: bool,
    pub at_ms: u64,
}
/// A listing as Gợi ý giá saw it: the price of one (rounded down), the price of the listing, its quantity, the seller.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct PriceSeen {
    pub unit: i64,
    pub price: i32,
    pub quantity: i32,
    pub seller: String,
}

/// The mailbox as the app knows it (Bot::mail, mailbox.rs), for the Hòm thư tab of Tiện ích.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct Mailbox {
    /// s2c/1215 as last listed, newest first, with the mails come since (s2c/1222) and those deleted taken out; None
    /// until listed in this session.
    pub mails: Option<Vec<MailHeader>>,
    /// The mails opened in this session (s2c/1216), of those still listed.
    pub opened: Vec<MailBody>,
    /// s2c/1220: whether a mail is not read yet; None until the server said.
    pub unread: Option<bool>,
    /// What the task under way does ("Đang nhận thư Quà Alpha Test"); None when none is.
    pub doing: Option<String>,
    /// The mail the task under way is about (c2s/1216, c2s/1217, c2s/1219), if one is.
    pub busy_with: Option<i64>,
    /// The task under way is Nhận, Nhận hết or Xóa, which keeps the character busy (Bot::mail_changing); filled by
    /// snapshot().
    pub changing: bool,
    /// The line the last task ended with, as in the log ("Xong nhận thư …", "Chưa nhận thư …").
    pub last: Option<String>,
    /// s2c/1281, the mails sent (Thư đã gửi), newest first; None until asked in this session, and again after a mail
    /// goes out.
    pub sent: Option<Vec<crate::mail::SentMail>>,
}

/// A map of the atlas for "Đổi map": the level the world map asks for, and how many portals away it is.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct MapChoice {
    pub map_id: String,
    pub name: String,
    /// c2s/11 "M99"; None for a map the world list does not have.
    pub level: Option<i32>,
    /// Portals on the shortest known way: 0 for the map the character is on, None when no known way leads there. With
    /// `warp`, the jump through Bản đồ thế giới counts as one.
    pub hops: Option<u32>,
    /// No known portal way from here: the way starts with a jump through Bản đồ thế giới (Bot::world_way).
    pub warp: bool,
    /// The level the character lacks to enter it (Atlas::needs_level); no way leads there then.
    pub need: Option<i32>,
    /// The kinds of mobs and the bosses the atlas saw there; empty for a map with none, such as M25 Rìa Hồng Giang. The
    /// Tự đánh list offers the nearest maps with mobs when the zone has none.
    pub mobs: Vec<MapMob>,
}

/// A kind of mob or a boss of a map of the atlas, with its level.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
pub struct MapMob {
    pub name: String,
    pub level: i32,
    pub boss: bool,
}

/// A boss of this zone and the tile (column, row) it was last seen on; `moving` between s2c/1177 field 1 and field 0.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BossTile {
    pub id: String,
    pub name: String,
    pub level: i32,
    pub col: i32,
    pub row: i32,
    pub moving: bool,
}

#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct BattleView {
    pub mob_id: String,
    pub mob_name: String,
    pub hp: f64,
    pub max_hp: f64,
    pub mob_hp: Option<f64>,
    pub mob_max_hp: Option<f64>,
    pub turns: u32,
    pub timed: bool,
    /// A surrender waits for the server (Bot::stop with `surrender`).
    pub leaving: bool,
}

/// A timed effect on the character, from the s2c/9 tail: "ef7" at rate 200000 is the x2 EXP of Tăng Kinh Nghiệm. It ends
/// at `until` (ms since 1970), offline or not.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct Boost {
    pub key: String,
    /// In 1/100000: 200000 doubles the EXP.
    pub rate: i32,
    pub until: u64,
}
impl Boost {
    /// "x2 EXP" for the effect of Tăng Kinh Nghiệm; the key for an effect not known yet.
    pub fn label(&self) -> String {
        match self.key.as_str() {
            "ef7" => format!("x{} EXP", self.rate as f64 / 100_000.0),
            key => format!("hiệu ứng {key}"),
        }
    }
}

/// Bảng xếp hạng as the server sent it last (Bot::ranking, world::ranking): the tabs, each tab read, and the tab asked
/// and not answered yet with when (ms since 1970; the server answers a tab it refuses with s2c/1256 only).
#[derive(Debug, Clone, Default, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct RankingState {
    pub tabs: Vec<crate::world::RankTab>,
    pub lists: Vec<RankList>,
    pub asked: Option<u8>,
    pub asked_at: Option<u64>,
}
/// One tab of Bảng xếp hạng: up to 100 rows, the character's own row, when it was read (ms since 1970).
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct RankList {
    pub tab: u8,
    pub rows: Vec<crate::world::RankRow>,
    pub own: crate::world::RankOwn,
    pub read_at: u64,
}

/// Everything the UI shows for one account.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct Snapshot {
    pub name: String,
    pub level: i32,
    pub hp: i32,
    pub max_hp: i32,
    /// From the tail of s2c/9 at login, then s2c/10 kind 4 after every battle or level up.
    pub exp: Option<i32>,
    pub level_exp: Option<[i32; 2]>,
    pub coin: Option<i32>,
    /// Potential stats (s2c/9, s2c/10 kind 2); [0] is Cường lực.
    pub stats: Vec<i32>,
    /// Attack, defence, then probably accuracy, dodge, critical (s2c/9, extra[1..5] of s2c/10 kind 4).
    pub combat: Option<[i32; 5]>,
    /// The element, field01 of s2c/9: 1 Hỏa, 4 Thủy (potentials::main_stat).
    pub element: Option<i32>,
    /// The gender, flag2 of s2c/9: 0 nam, 1 nữ (items::GENDER_*); gear of the other one is refused by Mặc.
    pub gender: Option<u8>,
    /// Points left to spend (s2c/9, s2c/10 kind 8).
    pub stat_points: Option<i32>,
    pub skill_points: Option<i32>,
    pub map_id: String,
    pub map_name: String,
    pub zone: i32,
    /// The zones of the map and their players (s2c/1172) as last asked; None until asked, and again after s2c/11.
    pub zones: Option<Vec<Zone>>,
    /// A zone change or a trip to another map under way, as the UI says it ("Sang khu 4", "Đi tới Rìa Hồng Giang").
    pub moving: Option<String>,
    /// Where the bot walks back to once the Cửa hàng is closed ("Hồng Giang khu 3"; Bot::go_to_shop); filled by
    /// snapshot().
    pub back_to: Option<String>,
    /// The maps of the atlas, nearest first, with the portals to take (Bot::maps); filled by snapshot().
    pub maps: Vec<MapChoice>,
    /// Where the character stands, in server units (s2c/11; tiles of 32).
    pub x: i32,
    pub y: i32,
    /// NPCs and portals of the current map.
    pub places: Vec<Place>,
    pub bosses: Vec<BossTile>,
    /// The other players of the zone, highest level first.
    pub players: Vec<Nearby>,
    /// The last s2c/1263 did not read (a player record this decoder does not know): `players` is not the whole zone.
    pub players_unread: bool,
    pub targets: Vec<Target>,
    pub job: Option<Job>,
    /// The current main quest (s2c/39), with the step and progress the bot has seen since.
    pub quest: Option<Quest>,
    pub quest_run: Option<QuestRun>,
    /// Nghỉ giải lao: when the break of the fight job or quest run on ends (ms since 1970); None when there is none.
    pub break_until: Option<u64>,
    pub battle: Option<BattleView>,
    /// The latest result of the battle on, or of the battle just over until the next one opens.
    pub turn: Option<Turn>,
    /// The 8 gear slots of s2c/9 at login, None where empty; no other packet is known to change them.
    pub gear: Vec<Option<ItemRecord>>,
    /// The bag: s2c/42 at login, then every s2c/1187.
    pub bag: Option<Bag>,
    /// Xu, Xu khoá, Lượng (s2c/46 at login and when they change).
    pub currencies: Option<Currencies>,
    /// The skill tree of the character's element (s2c/30 at login), shared by every snapshot.
    pub skills: Arc<Vec<SkillDef>>,
    /// The level of each skill by id: the s2c/9 tail, then s2c/10 kind 32 after every c2s/1191.
    pub skill_levels: BTreeMap<i32, i32>,
    /// The shop s2c/1190 last listed (open_shop, open_shop_kind; `kind` says which of npc::SHOPS), until the character
    /// leaves M1.
    pub shop: Option<ShopList>,
    /// The work of Pháp sư or Hương Lão under way or last done (Bot::smith).
    pub smith: Option<SmithRun>,
    /// Chế tạo trang bị: the recipes of each item kind read so far, in the order read.
    pub recipes: Vec<CraftRecipes>,
    /// Điểm năng động of Hương Lão as last read.
    pub points: Option<PointsRead>,
    /// Nhiệm vụ hàng ngày: the quest held and how many were taken today.
    pub daily: DailyState,
    /// Phúc lợi (bot/welfare.rs): Điểm danh, Quà online, Quà thăng cấp.
    pub welfare: WelfareState,
    /// Mã quà tặng under way or last done (Bot::redeem).
    pub gift: Option<GiftRun>,
    /// Đập hết under way (Bot::break_all); None once it ends, its end line in the log.
    pub eggs: Option<EggRun>,
    /// Bạch Hổ (bot/bachho.rs): the run under way or last done; None before any.
    pub bach_ho: Option<BachHoRun>,
    /// The last Kết quả Bạch Hổ read (s2c/1275): the boss's HP and state, the tiers and their ranking, where the character
    /// stands. Kept after the run, for the window.
    pub bach_ho_result: Option<BachHoResult>,
    /// Where the character was before Bạch Hổ took it away, for Quay về chỗ cũ (Bot::go_back); None once back.
    pub back_point: Option<BackPoint>,
    /// The codes refused in a row and the server's lock, from GiftMemory; filled by snapshot().
    pub gift_limits: GiftLimits,
    /// Hòm thư (Bot::mail).
    pub mailbox: Mailbox,
    /// Chợ trời (Bot::market).
    pub market: MarketState,
    /// Bảng xếp hạng (Bot::ranking).
    pub ranking: RankingState,
    /// Timed effects at login (the s2c/9 tail), such as x2 EXP, and those an item just used brings (s2c/84).
    pub boosts: Vec<Boost>,
}
