//! Gói Sứ quân: `s2c` 250 Clan (`u8 loại` + thân), 251 ClanTags (docs/rules/clan.md#giao-thức; như `s2c/1265`,
//! `s2c/1267` của game gốc).

use game_core::clan::{
    self, CampRules, Clan, ClanCore, ListPage, RaidStatus, RaidTurns, SiegeBoard, Supplies,
    TacticRow, Tag,
};

use crate::prelude::*;

/// Loại của gói Clan (trùng số lệnh xin dữ liệu đó, như game gốc).
pub(crate) mod kind {
    pub const MINE: u8 = 0;
    pub const LIST: u8 = 1;
    pub const APPLICATIONS: u8 = 6;
    pub const MEMBERS: u8 = 11;
    pub const LOGS: u8 = 22;
    pub const ACTIVITY: u8 = 23;
    /// Thẻ Binh pháp (lệnh 26); 27 là trả lời của Nghiên cứu, cùng thân.
    pub const TACTICS: u8 = 26;
    pub const RESEARCH: u8 = 27;
    /// Thẻ Quân nhu (lệnh 28); 29 là trả lời của Mua, cùng thân.
    pub const SUPPLIES: u8 = 28;
    pub const BUY: u8 = 29;
    pub const CONFIG: u8 = 100;
    pub const INVITE: u8 = 102;
    /// Lượt Tiễu phỉ đang diễn ra (như lệnh 103 `sqz` của game gốc).
    pub const RAID: u8 = 103;
    /// Mở bảng Hậu cần ở một thẻ (như lệnh 0x68 của game gốc).
    pub const OPEN_LOGISTICS: u8 = 104;
    // ---- 12 châu (giao thức 13) ----
    /// Bảng 12 châu (lệnh 31 `sqb` của game gốc); cũng là trả lời của Khởi binh (lệnh 30).
    pub const BOARD: u8 = 31;
}

/// Thẻ của bảng Hậu cần (`u8` của OpenLogistics; game gốc: `p == 1` là Quân nhu, khác là Binh pháp).
pub(crate) mod tab {
    pub const TACTICS: u8 = 0;
    pub const SUPPLIES: u8 = 1;
}

fn u8_of(n: usize) -> u8 {
    n.min(u8::MAX as usize) as u8
}

/// Mine khi chưa ở sứ quân: `u8 0, u64 vào lại được lúc (0 = ngay), u8 n, n × u32 mã sứ quân đang xin`.
pub(crate) fn mine_none_body(rejoin_at: u64, applied: &[u32]) -> Vec<u8> {
    let applied = &applied[..applied.len().min(u8::MAX as usize)];
    applied
        .iter()
        .fold(
            Writer::new()
                .u8(kind::MINE)
                .u8(0)
                .u64(rejoin_at)
                .u8(applied.len() as u8),
            |w, &id| w.u32(id),
        )
        .into_bytes()
}

/// Mine của thành viên `me` (docs/rules/clan.md, bảng loại 0); cấp kế, quân số, duy trì, góp tối đa theo `r` (`[clan_core]`).
pub(crate) fn mine_body(r: &ClanCore, c: &Clan, me: i64) -> Vec<u8> {
    let my = c.member(me);
    let (need, cost) = r.next_level(c.level).unwrap_or((0, 0));
    let leader = c.leader();
    Writer::new()
        .u8(kind::MINE)
        .u8(1)
        .u32(c.id)
        .str(&c.name)
        .u8(c.flag)
        .u8(c.level)
        .u64(c.prestige)
        .u64(need)
        .u64(c.fund)
        .u64(cost)
        .u8(u8_of(c.members.len()))
        .u8(u8_of(c.capacity(r)))
        .u32(r.upkeep(c.level).min(u32::MAX as u64) as u32)
        .u8(c.unpaid_weeks)
        .u64(c.disband_at)
        .str(&c.notice)
        .u8(c.admission.id())
        .u16(c.min_level)
        .u64(leader.map_or(0, |m| m.id as u64))
        .str(leader.map_or("", |m| m.name.as_str()))
        .u8(my.map_or(0, |m| m.role.id()))
        .u64(my.map_or(0, |m| m.joined_at))
        .u32(my.map_or(0, |m| m.merit_week))
        .u64(my.map_or(0, |m| m.merit_total))
        .u8(my.map_or(0, |m| m.donated_week))
        .u8(r.donate_merit_week)
        .u16(c.applications.len().min(u16::MAX as usize) as u16)
        .into_bytes()
}

pub(crate) fn list_body(p: &ListPage) -> Vec<u8> {
    let rows = &p.rows[..p.rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(
            Writer::new()
                .u8(kind::LIST)
                .u16(p.page)
                .u16(p.pages)
                .u8(rows.len() as u8),
            |w, r| {
                w.u32(r.id)
                    .str(&r.name)
                    .u8(r.flag)
                    .u8(r.level)
                    .u8(r.members)
                    .u8(r.capacity)
                    .u8(r.admission.id())
                    .u16(r.min_level)
                    .str(&r.leader)
                    .u8(r.applied as u8)
            },
        )
        .into_bytes()
}

pub(crate) fn applications_body(c: &Clan) -> Vec<u8> {
    let list = c.sorted_applications();
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(
            Writer::new().u8(kind::APPLICATIONS).u8(list.len() as u8),
            |w, a| w.u64(a.id as u64).str(&a.name).u16(a.level).u64(a.at),
        )
        .into_bytes()
}

pub(crate) fn members_body(c: &Clan, online: impl Fn(i64) -> bool) -> Vec<u8> {
    let list = c.sorted_members();
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(
            Writer::new().u8(kind::MEMBERS).u8(list.len() as u8),
            |w, m| {
                w.u64(m.id as u64)
                    .str(&m.name)
                    .u16(m.level)
                    .u8(m.role.id())
                    .u32(m.merit_week)
                    .u64(m.merit_total)
                    .u8(online(m.id) as u8)
                    .u64(m.joined_at)
            },
        )
        .into_bytes()
}

/// Nhật ký, mới nhất trước; câu dịch lúc gửi.
pub(crate) fn logs_body(c: &Clan) -> Vec<u8> {
    let list = &c.logs[..c.logs.len().min(u8::MAX as usize)];
    list.iter()
        .fold(Writer::new().u8(kind::LOGS).u8(list.len() as u8), |w, l| {
            w.u64(l.at).str(&crate::text::tr(&l.line))
        })
        .into_bytes()
}

/// Mục tiêu tuần: `(mã, tiến độ, mục tiêu, bạn góp)`.
pub(crate) fn activity_body(
    goals: &[(u8, u64, u64, u64)],
    turns: RaidTurns,
    raid: Option<&RaidStatus>,
) -> Vec<u8> {
    let goals = &goals[..goals.len().min(u8::MAX as usize)];
    let w = goals.iter().fold(
        Writer::new().u8(kind::ACTIVITY).u8(goals.len() as u8),
        |w, &(id, progress, target, mine)| w.u8(id).u64(progress).u64(target).u64(mine),
    );
    let w = w
        .u8(turns.left)
        .u8(turns.total)
        .u8(turns.warlord_left)
        .u8(turns.warlord_total);
    raid_block(w, raid).into_bytes()
}

/// Lượt đang diễn ra (`sqz`): `u8 có lượt`; có thì `u8 loại, u8 ải, u32 còn, u32 tổng, u64 hết lúc (ms), u8 mình đã đánh,
/// u8 tối đa, u8 số ải, str người khởi binh`.
fn raid_block(w: Writer, raid: Option<&RaidStatus>) -> Writer {
    match raid {
        None => w.u8(0),
        Some(r) => w
            .u8(1)
            .u8(r.kind.id())
            .u8(r.stage)
            .u32(r.left)
            .u32(r.total)
            .u64(r.ends_at)
            .u8(r.fought)
            .u8(r.max)
            .u8(r.stages)
            .str(&r.starter),
    }
}

/// Raid (loại 103): lượt Tiễu phỉ đang diễn ra của sứ quân người nhận, gửi lúc khởi binh, mỗi lần ai đó thách đấu hay hạ
/// một con, lúc vào ải và lúc kết thúc (không còn lượt) [Đo gói DP1].
pub(crate) fn raid_body(raid: Option<&RaidStatus>) -> Vec<u8> {
    raid_block(Writer::new().u8(kind::RAID), raid).into_bytes()
}

/// Số luật client cần để kiểm trước khi gửi (như `sqm`), gửi lúc vào game và khi quản trị lưu khoá `clan_core` (phí, cấp
/// lập, số góp theo `core`).
/// `war_map`: chiến trường Tranh Bá (0: không có), cũng không đổi khu được.
pub(crate) fn config_body(core: &ClanCore, camp: &CampRules, war_map: u16) -> Vec<u8> {
    let mut fixed: Vec<u16> = camp.fixed_maps.clone();
    if camp.enabled() && !fixed.contains(&camp.map) {
        fixed.insert(0, camp.map);
    }
    if war_map != 0 && !fixed.contains(&war_map) {
        fixed.push(war_map);
    }
    fixed.truncate(u8::MAX as usize);
    let w = Writer::new()
        .u8(kind::CONFIG)
        .u8(clan::FLAGS)
        .u32(core.create_fee.min(u32::MAX as u64) as u32)
        .u16(core.create_level)
        .u32(core.donate_min.min(u32::MAX as u64) as u32)
        .u32(core.xu_per_merit.min(u32::MAX as u64) as u32)
        .u8(core.donate_merit_week)
        .u8(clan::NAME_MIN as u8)
        .u8(clan::NAME_MAX as u8)
        .u16(clan::NOTICE_MAX as u16)
        .u16(clan::MIN_LEVEL_LOW)
        .u16(clan::MIN_LEVEL_HIGH)
        .u16(if camp.enabled() { camp.map } else { 0 })
        .u8(fixed.len() as u8);
    fixed.iter().fold(w, |w, &m| w.u16(m)).into_bytes()
}

/// Thẻ Binh pháp (như `sqah`): `kind` là [`kind::TACTICS`] hay [`kind::RESEARCH`]; dòng số rồi chữ (tên, mô tả, hiệu ứng
/// từng cấp) theo `[[clan_camp.tactic]]`.
pub(crate) fn tactics_body(kind: u8, rows: &[TacticRow], camp: &CampRules) -> Vec<u8> {
    let rows = &rows[..rows.len().min(u8::MAX as usize)];
    let w = rows
        .iter()
        .fold(Writer::new().u8(kind).u8(rows.len() as u8), |w, r| {
            w.u8(r.id)
                .u8(r.level)
                .u8(r.max)
                .u8(r.need)
                .u64(r.cost)
                .u8(r.active as u8)
        });
    let defs = &camp.tactics[..camp.tactics.len().min(u8::MAX as usize)];
    defs.iter()
        .fold(w.u8(defs.len() as u8), |w, t| {
            let fx = &t.effects[..t.effects.len().min(u8::MAX as usize)];
            fx.iter().fold(
                w.u8(t.id).str(&t.name).str(&t.desc).u8(fx.len() as u8),
                |w, e| w.str(e),
            )
        })
        .into_bytes()
}

/// Thẻ Quân nhu (như `sqaa`): `kind` là [`kind::SUPPLIES`] hay [`kind::BUY`]; quân công còn dùng được, các mục, số ngày ở
/// sứ quân cần để mua.
pub(crate) fn supplies_body(kind: u8, s: &Supplies, camp: &CampRules) -> Vec<u8> {
    let rows = &s.rows[..s.rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(
            Writer::new().u8(kind).u64(s.merit).u8(rows.len() as u8),
            |w, r| {
                w.u32(r.row)
                    .u32(r.item)
                    .u32(r.price)
                    .u8(r.bought)
                    .u8(r.week)
                    .u8(r.need)
                    .u8(r.open as u8)
            },
        )
        .u8(camp.stay_days.min(u8::MAX as u64) as u8)
        .into_bytes()
}

// ---- 12 châu (giao thức 13) ----

/// Bảng 12 châu (loại 31, docs/rules/clan.md#12-châu): `u8 31, u8 giai đoạn, u64 bắt đầu, u64 kết thúc, u8 n, n × {u8 mã,
/// str tên, u16 cấp, u16 bản đồ, u32 sứ quân giữ (0 = chưa có), str tên, u8 cờ, u8 số sứ quân khởi binh, u32 điểm cao
/// nhất, u8 % Xu khóa, u8 % đá, u8 lượt Tiễu phỉ, u8 lượt Phỉ tướng}, u8 châu mình khởi binh, u32 điểm sứ quân, u32 điểm
/// mình, u8 có sứ quân, u8 là Chủ soái, u32 thuế Xu, u32 thuế Xu mỗi cấp, u32 Thanh thế, u8 m, m × {u32 món, u16 số, str
/// tên} (quà Chủ soái), u8 số ngày ở sứ quân cần, u16 điểm Lính, u16 điểm Tướng`.
pub(crate) fn board_body(b: &SiegeBoard, cat: &Catalog) -> Vec<u8> {
    let r = &cat.clan_siege;
    let rows = &b.rows[..b.rows.len().min(u8::MAX as usize)];
    let pct = |v: u32| v.min(u8::MAX as u32) as u8;
    let w = rows.iter().fold(
        Writer::new()
            .u8(kind::BOARD)
            .u8(b.phase.id())
            .u64(b.start_at)
            .u64(b.end_at)
            .u8(rows.len() as u8),
        |w, row| {
            w.u8(row.id)
                .str(&row.name)
                .u16(row.level)
                .u16(row.map)
                .u32(row.holder)
                .str(&row.holder_name)
                .u8(row.holder_flag)
                .u8(row.declared)
                .u32(row.best)
                .u8(pct(row.xu_khoa_percent))
                .u8(pct(row.stone_percent))
                .u8(row.raid_turns)
                .u8(row.warlord_turns)
        },
    );
    let clamp32 = |v: u64| v.min(u32::MAX as u64) as u32;
    let gifts = &r.leader_reward[..r.leader_reward.len().min(u8::MAX as usize)];
    gifts
        .iter()
        .fold(
            w.u8(b.mine)
                .u32(b.clan_points)
                .u32(b.my_points)
                .u8(b.in_clan as u8)
                .u8(b.leader as u8)
                .u32(clamp32(r.tax_xu))
                .u32(clamp32(r.tax_xu_per_level))
                .u32(clamp32(r.tax_prestige))
                .u8(gifts.len() as u8),
            |w, &game_core::items::RewardItem { item, qty, .. }| {
                w.u32(item)
                    .u16(qty)
                    .str(cat.item(item).map_or("", |i| i.name.as_str()))
            },
        )
        .u8(r.stay_days.min(u8::MAX as u64) as u8)
        .u16(r.soldier_points.min(u16::MAX as u32) as u16)
        .u16(r.general_points.min(u16::MAX as u32) as u16)
        .into_bytes()
}

/// Mở bảng Hậu cần ở thẻ `tab` ([`tab`]); client xin Mine và thẻ đó.
pub(crate) fn open_logistics_body(tab: u8) -> Vec<u8> {
    Writer::new().u8(kind::OPEN_LOGISTICS).u8(tab).into_bytes()
}

/// Lời mời (như `sqo`): sứ quân của người mời, tên người mời, số giây còn lại; quân số theo `r`.
pub(crate) fn invite_body(r: &ClanCore, c: &Clan, inviter: &str, seconds: u16) -> Vec<u8> {
    Writer::new()
        .u8(kind::INVITE)
        .u32(c.id)
        .str(&c.name)
        .u8(c.flag)
        .u8(c.level)
        .u8(u8_of(c.members.len()))
        .u8(u8_of(c.capacity(r)))
        .str(inviter)
        .u16(seconds)
        .into_bytes()
}

/// ClanTags: `u16 n, n × {u64 mã nhân vật, u32 mã sứ quân (0 = bỏ thẻ), str tên, u8 cờ, u8 chức, u8 danh}`; `danh` = 1
/// khi Uy danh của sứ quân đang có tác dụng (giao thức 12).
pub(crate) fn tags_body(tags: &[(i64, Option<Tag>)]) -> Vec<u8> {
    let tags = &tags[..tags.len().min(u16::MAX as usize)];
    tags.iter()
        .fold(Writer::new().u16(tags.len() as u16), |w, (id, t)| {
            let w = w.u64(*id as u64);
            match t {
                Some(t) => w
                    .u32(t.clan)
                    .str(&t.name)
                    .u8(t.flag)
                    .u8(t.role.id())
                    .u8(t.renown as u8),
                None => w.u32(0).str("").u8(0).u8(0).u8(0),
            }
        })
        .into_bytes()
}

/// Lệnh c2s 250 và đọc gói s2c 250, 251 cho test (docs/rules/clan.md#giao-thức).
pub mod client {
    use super::*;

    pub const MINE: u8 = 0;
    pub const LIST: u8 = 1;
    pub const CREATE: u8 = 3;
    pub const APPLY: u8 = 4;
    pub const CANCEL: u8 = 5;
    pub const APPLICATIONS: u8 = 6;
    pub const APPROVE: u8 = 7;
    pub const REJECT: u8 = 8;
    pub const INVITE: u8 = 9;
    pub const INVITE_ANSWER: u8 = 10;
    pub const MEMBERS: u8 = 11;
    pub const KICK: u8 = 12;
    pub const SET_ROLE: u8 = 13;
    pub const TRANSFER: u8 = 14;
    pub const LEAVE: u8 = 15;
    pub const DISBAND: u8 = 16;
    pub const CANCEL_DISBAND: u8 = 17;
    pub const NOTICE: u8 = 18;
    pub const ADMISSION: u8 = 19;
    pub const DONATE: u8 = 20;
    pub const UPGRADE: u8 = 21;
    pub const LOGS: u8 = 22;
    pub const ACTIVITY: u8 = 23;
    pub const TACTICS: u8 = 26;
    pub const RESEARCH: u8 = 27;
    pub const SUPPLIES: u8 = 28;
    pub const BUY: u8 = 29;
    /// Lệnh 25 của game gốc: server từ chối "Hãy vào ải qua doanh trại." (vào ải chỉ qua Tiên Phong Trại).
    pub const RAID_ENTER: u8 = 25;
    // ---- 12 châu (giao thức 13) ----
    /// Khởi binh châu `u8` (0 = huỷ khởi binh), như lệnh 0x1e `sqc.a(i,x)` của game gốc.
    pub const SIEGE_DECLARE: u8 = 30;
    /// Xin bảng 12 châu, như lệnh 0x1f của game gốc.
    pub const SIEGE_BOARD: u8 = 31;

    pub fn siege_declare(chau: u8) -> Vec<u8> {
        Writer::new().u8(SIEGE_DECLARE).u8(chau).into_bytes()
    }

    /// Một dòng bảng 12 châu đã đọc.
    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct BoardRow {
        pub id: u8,
        pub name: String,
        pub level: u16,
        pub map: u16,
        pub holder: u32,
        pub holder_name: String,
        pub holder_flag: u8,
        pub declared: u8,
        pub best: u32,
        pub xu_khoa_percent: u8,
        pub stone_percent: u8,
        pub raid_turns: u8,
        pub warlord_turns: u8,
    }

    /// Bảng 12 châu (loại 31) đã đọc.
    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct Board {
        pub phase: u8,
        pub start_at: u64,
        pub end_at: u64,
        pub rows: Vec<BoardRow>,
        pub mine: u8,
        pub clan_points: u32,
        pub my_points: u32,
        pub in_clan: bool,
        pub leader: bool,
        pub tax_xu: u32,
        pub tax_xu_per_level: u32,
        pub tax_prestige: u32,
        pub gifts: Vec<(u32, u16, String)>,
        pub stay_days: u8,
        pub soldier_points: u16,
        pub general_points: u16,
    }

    pub fn board(payload: &[u8]) -> Option<Board> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::BOARD {
            return None;
        }
        let (phase, start_at, end_at) = (rd.u8()?, rd.u64()?, rd.u64()?);
        let rows = rd.list_u8(|r| {
            Some(BoardRow {
                id: r.u8()?,
                name: r.str()?,
                level: r.u16()?,
                map: r.u16()?,
                holder: r.u32()?,
                holder_name: r.str()?,
                holder_flag: r.u8()?,
                declared: r.u8()?,
                best: r.u32()?,
                xu_khoa_percent: r.u8()?,
                stone_percent: r.u8()?,
                raid_turns: r.u8()?,
                warlord_turns: r.u8()?,
            })
        })?;
        let b = Board {
            phase,
            start_at,
            end_at,
            rows,
            mine: rd.u8()?,
            clan_points: rd.u32()?,
            my_points: rd.u32()?,
            in_clan: rd.u8()? == 1,
            leader: rd.u8()? == 1,
            tax_xu: rd.u32()?,
            tax_xu_per_level: rd.u32()?,
            tax_prestige: rd.u32()?,
            gifts: rd.list_u8(|r| Some((r.u32()?, r.u16()?, r.str()?)))?,
            stay_days: rd.u8()?,
            soldier_points: rd.u16()?,
            general_points: rd.u16()?,
        };
        rd.done().then_some(b)
    }

    /// Nghiên cứu Binh pháp `id`.
    pub fn research(id: u8) -> Vec<u8> {
        Writer::new().u8(RESEARCH).u8(id).into_bytes()
    }

    /// Mua `qty` món của mục Quân nhu `row` (client gốc luôn gửi 1).
    pub fn buy(row: u32, qty: u8) -> Vec<u8> {
        Writer::new().u8(BUY).u32(row).u8(qty).into_bytes()
    }

    /// Thẻ Binh pháp đã đọc: `(mã, cấp, tối đa, cấp sứ quân cần, giá, đang có tác dụng)` và tên từng mục.
    #[allow(clippy::type_complexity)]
    pub fn tactics(payload: &[u8]) -> Option<(Vec<(u8, u8, u8, u8, u64, bool)>, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let k = rd.u8()?;
        if k != kind::TACTICS && k != kind::RESEARCH {
            return None;
        }
        let rows =
            rd.list_u8(|r| Some((r.u8()?, r.u8()?, r.u8()?, r.u8()?, r.u64()?, r.u8()? == 1)))?;
        let names = rd.list_u8(|r| {
            let (_, name, _) = (r.u8()?, r.str()?, r.str()?);
            r.list_u8(|r| r.str())?;
            Some(name)
        })?;
        rd.done().then_some((rows, names))
    }

    /// Thẻ Quân nhu đã đọc: quân công, `(mục, vật phẩm, giá, đã mua, mỗi tuần, cấp cần, mở)`, số ngày ở sứ quân cần.
    #[allow(clippy::type_complexity)]
    pub fn supplies(payload: &[u8]) -> Option<(u64, Vec<(u32, u32, u32, u8, u8, u8, bool)>, u8)> {
        let mut rd = Reader::new(payload);
        let k = rd.u8()?;
        if k != kind::SUPPLIES && k != kind::BUY {
            return None;
        }
        let merit = rd.u64()?;
        let rows = rd.list_u8(|r| {
            Some((
                r.u32()?,
                r.u32()?,
                r.u32()?,
                r.u8()?,
                r.u8()?,
                r.u8()?,
                r.u8()? == 1,
            ))
        })?;
        let days = rd.u8()?;
        rd.done().then_some((merit, rows, days))
    }

    /// Lệnh không có trường (Mine, Applications, Members, Leave, CancelDisband, Upgrade, Logs, Activity).
    pub fn cmd(c: u8) -> Vec<u8> {
        vec![c]
    }

    pub fn list(query: &str, page: u16) -> Vec<u8> {
        Writer::new().u8(LIST).str(query).u16(page).into_bytes()
    }

    pub fn create(name: &str, flag: u8) -> Vec<u8> {
        Writer::new().u8(CREATE).str(name).u8(flag).into_bytes()
    }

    /// Apply, Cancel: `u32 mã sứ quân`.
    pub fn with_clan(c: u8, clan: u32) -> Vec<u8> {
        Writer::new().u8(c).u32(clan).into_bytes()
    }

    /// Approve, Reject, Kick, Transfer: `u64 mã nhân vật`.
    pub fn with_character(c: u8, id: i64) -> Vec<u8> {
        Writer::new().u8(c).u64(id as u64).into_bytes()
    }

    /// Invite, Disband, Notice: `str`.
    pub fn with_text(c: u8, text: &str) -> Vec<u8> {
        Writer::new().u8(c).str(text).into_bytes()
    }

    pub fn answer(clan: u32, accept: bool) -> Vec<u8> {
        Writer::new()
            .u8(INVITE_ANSWER)
            .u32(clan)
            .u8(accept as u8)
            .into_bytes()
    }

    pub fn set_role(id: i64, role: u8) -> Vec<u8> {
        Writer::new()
            .u8(SET_ROLE)
            .u64(id as u64)
            .u8(role)
            .into_bytes()
    }

    pub fn admission(admission: u8, min_level: u16) -> Vec<u8> {
        Writer::new()
            .u8(ADMISSION)
            .u8(admission)
            .u16(min_level)
            .into_bytes()
    }

    pub fn donate(xu: u32) -> Vec<u8> {
        Writer::new().u8(DONATE).u32(xu).into_bytes()
    }

    /// Loại của một gói Clan.
    pub fn kind_of(payload: &[u8]) -> Option<u8> {
        payload.first().copied()
    }

    /// Mine đã đọc (phần test cần).
    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct Mine {
        pub joined: bool,
        pub rejoin_at: u64,
        pub applied: Vec<u32>,
        pub id: u32,
        pub name: String,
        pub flag: u8,
        pub level: u8,
        pub prestige: u64,
        pub fund: u64,
        pub members: u8,
        pub capacity: u8,
        pub disband_at: u64,
        pub notice: String,
        pub admission: u8,
        pub min_level: u16,
        pub leader: String,
        pub role: u8,
        pub merit_week: u32,
        pub donated: u8,
        pub pending: u16,
    }

    pub fn mine(payload: &[u8]) -> Option<Mine> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::MINE {
            return None;
        }
        let mut m = Mine {
            joined: rd.u8()? == 1,
            ..Mine::default()
        };
        if !m.joined {
            m.rejoin_at = rd.u64()?;
            m.applied = rd.list_u8(|r| r.u32())?;
            return rd.done().then_some(m);
        }
        m.id = rd.u32()?;
        m.name = rd.str()?;
        m.flag = rd.u8()?;
        m.level = rd.u8()?;
        m.prestige = rd.u64()?;
        rd.u64()?;
        m.fund = rd.u64()?;
        rd.u64()?;
        m.members = rd.u8()?;
        m.capacity = rd.u8()?;
        rd.u32()?;
        rd.u8()?;
        m.disband_at = rd.u64()?;
        m.notice = rd.str()?;
        m.admission = rd.u8()?;
        m.min_level = rd.u16()?;
        rd.u64()?;
        m.leader = rd.str()?;
        m.role = rd.u8()?;
        rd.u64()?;
        m.merit_week = rd.u32()?;
        rd.u64()?;
        m.donated = rd.u8()?;
        rd.u8()?;
        m.pending = rd.u16()?;
        rd.done().then_some(m)
    }

    /// List: `(trang, tổng trang, [(mã, tên, quân số, đã xin)])`.
    pub type ListRow = (u32, String, u8, bool);

    pub fn list_page(payload: &[u8]) -> Option<(u16, u16, Vec<ListRow>)> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::LIST {
            return None;
        }
        let (page, pages) = (rd.u16()?, rd.u16()?);
        let rows = rd.list_u8(|r| {
            let (id, name) = (r.u32()?, r.str()?);
            r.u8()?;
            r.u8()?;
            let members = r.u8()?;
            r.u8()?;
            r.u8()?;
            r.u16()?;
            r.str()?;
            Some((id, name, members, r.u8()? == 1))
        })?;
        rd.done().then_some((page, pages, rows))
    }

    /// Applications: `[(mã, tên)]`.
    pub fn applications(payload: &[u8]) -> Option<Vec<(i64, String)>> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::APPLICATIONS {
            return None;
        }
        let v = rd.list_u8(|r| {
            let v = (r.u64()? as i64, r.str()?);
            r.u16()?;
            r.u64()?;
            Some(v)
        })?;
        rd.done().then_some(v)
    }

    /// Members: `[(mã, tên, chức, quân công tuần, online)]`.
    pub type MemberRow = (i64, String, u8, u32, bool);

    pub fn members(payload: &[u8]) -> Option<Vec<MemberRow>> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::MEMBERS {
            return None;
        }
        let v = rd.list_u8(|r| {
            let (id, name) = (r.u64()? as i64, r.str()?);
            r.u16()?;
            let (role, week) = (r.u8()?, r.u32()?);
            r.u64()?;
            let online = r.u8()? == 1;
            r.u64()?;
            Some((id, name, role, week, online))
        })?;
        rd.done().then_some(v)
    }

    pub fn logs(payload: &[u8]) -> Option<Vec<String>> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::LOGS {
            return None;
        }
        let v = rd.list_u8(|r| {
            r.u64()?;
            r.str()
        })?;
        rd.done().then_some(v)
    }

    /// Lượt đang diễn ra đã đọc: `(loại, ải, còn, tổng, hết lúc, đã đánh, tối đa, số ải, người khởi binh)`.
    pub type Raid = (u8, u8, u32, u32, u64, u8, u8, u8, String);

    fn raid_block(rd: &mut Reader) -> Option<Option<Raid>> {
        Some(match rd.u8()? {
            0 => None,
            _ => Some((
                rd.u8()?,
                rd.u8()?,
                rd.u32()?,
                rd.u32()?,
                rd.u64()?,
                rd.u8()?,
                rd.u8()?,
                rd.u8()?,
                rd.str()?,
            )),
        })
    }

    pub fn activity(payload: &[u8]) -> Option<Vec<(u8, u64, u64, u64)>> {
        activity_full(payload).map(|(goals, _, _)| goals)
    }

    /// Activity đủ: mục tiêu tuần, lượt `(TP còn, TP tổng, PT còn, PT tổng)`, lượt đang diễn ra.
    #[allow(clippy::type_complexity)]
    pub fn activity_full(
        payload: &[u8],
    ) -> Option<(Vec<(u8, u64, u64, u64)>, [u8; 4], Option<Raid>)> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::ACTIVITY {
            return None;
        }
        let v = rd.list_u8(|r| Some((r.u8()?, r.u64()?, r.u64()?, r.u64()?)))?;
        let turns = [rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?];
        let raid = raid_block(&mut rd)?;
        rd.done().then_some((v, turns, raid))
    }

    /// Raid (loại 103).
    pub fn raid(payload: &[u8]) -> Option<Option<Raid>> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::RAID {
            return None;
        }
        let raid = raid_block(&mut rd)?;
        rd.done().then_some(raid)
    }

    /// Invite: `(mã sứ quân, tên sứ quân, người mời, giây)`.
    pub fn invite(payload: &[u8]) -> Option<(u32, String, String, u16)> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::INVITE {
            return None;
        }
        let (id, name) = (rd.u32()?, rd.str()?);
        rd.u8()?;
        rd.u8()?;
        rd.u8()?;
        rd.u8()?;
        let v = (id, name, rd.str()?, rd.u16()?);
        rd.done().then_some(v)
    }

    /// ClanTags: `[(mã nhân vật, mã sứ quân, tên, cờ, chức, danh)]`.
    pub type TagRow = (i64, u32, String, u8, u8, u8);

    pub fn tags(payload: &[u8]) -> Option<Vec<TagRow>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|r| {
            Some((
                r.u64()? as i64,
                r.u32()?,
                r.str()?,
                r.u8()?,
                r.u8()?,
                r.u8()?,
            ))
        })?;
        rd.done().then_some(v)
    }
}
