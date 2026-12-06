//! Gói Sứ quân: `s2c` 250 Clan (`u8 loại` + thân), 251 ClanTags (docs/rules/clan.md#giao-thức; như `s2c/1265`,
//! `s2c/1267` của game gốc).

use game_core::clan::{self, Clan, ListPage, Tag};

use crate::prelude::*;

/// Loại của gói Clan (trùng số lệnh xin dữ liệu đó, như game gốc).
pub(crate) mod kind {
    pub const MINE: u8 = 0;
    pub const LIST: u8 = 1;
    pub const APPLICATIONS: u8 = 6;
    pub const MEMBERS: u8 = 11;
    pub const LOGS: u8 = 22;
    pub const ACTIVITY: u8 = 23;
    pub const CONFIG: u8 = 100;
    pub const INVITE: u8 = 102;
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

/// Mine của thành viên `me` (docs/rules/clan.md, bảng loại 0).
pub(crate) fn mine_body(c: &Clan, me: i64) -> Vec<u8> {
    let my = c.member(me);
    let (need, cost) = clan::next_level(c.level).unwrap_or((0, 0));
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
        .u8(u8_of(c.capacity()))
        .u32(clan::upkeep(c.level).min(u32::MAX as u64) as u32)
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
        .u8(clan::DONATE_MERIT_WEEK)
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
pub(crate) fn activity_body(goals: &[(u8, u64, u64, u64)]) -> Vec<u8> {
    let goals = &goals[..goals.len().min(u8::MAX as usize)];
    goals
        .iter()
        .fold(
            Writer::new().u8(kind::ACTIVITY).u8(goals.len() as u8),
            |w, &(id, progress, target, mine)| w.u8(id).u64(progress).u64(target).u64(mine),
        )
        .into_bytes()
}

/// Số luật client cần để kiểm trước khi gửi (như `sqm`), gửi lúc vào game.
pub(crate) fn config_body() -> Vec<u8> {
    Writer::new()
        .u8(kind::CONFIG)
        .u8(clan::FLAGS)
        .u32(clan::CREATE_FEE_LUONG as u32)
        .u16(clan::CREATE_LEVEL)
        .u32(clan::DONATE_MIN as u32)
        .u32(clan::XU_PER_MERIT as u32)
        .u8(clan::DONATE_MERIT_WEEK)
        .u8(clan::NAME_MIN as u8)
        .u8(clan::NAME_MAX as u8)
        .u16(clan::NOTICE_MAX as u16)
        .u16(clan::MIN_LEVEL_LOW)
        .u16(clan::MIN_LEVEL_HIGH)
        .into_bytes()
}

/// Lời mời (như `sqo`): sứ quân của người mời, tên người mời, số giây còn lại.
pub(crate) fn invite_body(c: &Clan, inviter: &str, seconds: u16) -> Vec<u8> {
    Writer::new()
        .u8(kind::INVITE)
        .u32(c.id)
        .str(&c.name)
        .u8(c.flag)
        .u8(c.level)
        .u8(u8_of(c.members.len()))
        .u8(u8_of(c.capacity()))
        .str(inviter)
        .u16(seconds)
        .into_bytes()
}

/// ClanTags: `u16 n, n × {u64 mã nhân vật, u32 mã sứ quân (0 = bỏ thẻ), str tên, u8 cờ, u8 chức}`.
pub(crate) fn tags_body(tags: &[(i64, Option<Tag>)]) -> Vec<u8> {
    let tags = &tags[..tags.len().min(u16::MAX as usize)];
    tags.iter()
        .fold(Writer::new().u16(tags.len() as u16), |w, (id, t)| {
            let w = w.u64(*id as u64);
            match t {
                Some(t) => w.u32(t.clan).str(&t.name).u8(t.flag).u8(t.role.id()),
                None => w.u32(0).str("").u8(0).u8(0),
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

    pub fn activity(payload: &[u8]) -> Option<Vec<(u8, u64, u64, u64)>> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != kind::ACTIVITY {
            return None;
        }
        let v = rd.list_u8(|r| Some((r.u8()?, r.u64()?, r.u64()?, r.u64()?)))?;
        rd.done().then_some(v)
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

    /// ClanTags: `[(mã nhân vật, mã sứ quân, tên, cờ, chức)]`.
    pub type TagRow = (i64, u32, String, u8, u8);

    pub fn tags(payload: &[u8]) -> Option<Vec<TagRow>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|r| Some((r.u64()? as i64, r.u32()?, r.str()?, r.u8()?, r.u8()?)))?;
        rd.done().then_some(v)
    }
}
