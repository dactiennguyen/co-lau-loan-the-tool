//! Gói boss thế giới (README.md, bảng giao thức).

use game_core::boss::{Board, Killer, Mine, Row, Snapshot, TierBoard};

use crate::prelude::*;

pub(crate) fn hp_body(spawn: u32, s: &Snapshot) -> Vec<u8> {
    Writer::new()
        .u32(spawn)
        .u32(s.session)
        .u32(s.hp)
        .u32(s.max_hp)
        .u16(s.fighting)
        .u16(s.players)
        .into_bytes()
}

pub(crate) fn board_body(b: &Board) -> Vec<u8> {
    let k = b.killer.as_ref();
    let mut w = Writer::new()
        .u32(b.spawn)
        .u8(b.state)
        .u32(b.session)
        .u64(b.started)
        .u64(b.next_open)
        .u32(b.hp)
        .u32(b.max_hp)
        .u64(k.map_or(0, |k| k.id as u64))
        .str(k.map_or("", |k| k.name.as_str()))
        .u8(k.map_or(0, |k| k.tier))
        .u64(k.map_or(0, |k| k.damage))
        .u8(b.tiers.len() as u8);
    for t in &b.tiers {
        w = w
            .u8(t.tier)
            .u16(t.min_level)
            .u16(t.max_level)
            .u64(t.threshold)
            .u32(t.count)
            .u8(t.rows.len() as u8);
        for r in &t.rows {
            w = w
                .u32(r.rank)
                .u64(r.id as u64)
                .str(&r.name)
                .u16(r.level)
                .u64(r.damage);
        }
    }
    let me = b.me.unwrap_or(Mine {
        tier: 0,
        rank: 0,
        damage: 0,
        reached: false,
    });
    w.u8(me.tier)
        .u32(me.rank)
        .u64(me.damage)
        .u8(me.reached as u8)
        .into_bytes()
}

pub(crate) fn reward_body(spawn: u32, boss: &str, titles: &[String], lines: &[String]) -> Vec<u8> {
    let w = Writer::new().u32(spawn).str(boss).u8(titles.len() as u8);
    let w = titles.iter().fold(w, |w, t| w.str(t)).u8(lines.len() as u8);
    lines.iter().fold(w, |w, l| w.str(l)).into_bytes()
}

pub mod client {
    use super::*;

    pub fn ask_board(spawn: u32) -> Vec<u8> {
        spawn.to_be_bytes().to_vec()
    }

    /// BossHp: `(mã spawn, máu)`.
    pub fn hp(payload: &[u8]) -> Option<(u32, Snapshot)> {
        let mut rd = Reader::new(payload);
        let spawn = rd.u32()?;
        let s = Snapshot {
            session: rd.u32()?,
            hp: rd.u32()?,
            max_hp: rd.u32()?,
            fighting: rd.u16()?,
            players: rd.u16()?,
        };
        rd.done().then_some((spawn, s))
    }

    pub fn board(payload: &[u8]) -> Option<Board> {
        let mut rd = Reader::new(payload);
        let (spawn, state, session, started, next_open, hp, max_hp) = (
            rd.u32()?,
            rd.u8()?,
            rd.u32()?,
            rd.u64()?,
            rd.u64()?,
            rd.u32()?,
            rd.u32()?,
        );
        let (kid, kname, ktier, kdamage) = (rd.u64()? as i64, rd.str()?, rd.u8()?, rd.u64()?);
        let tiers = (0..rd.u8()?)
            .map(|_| {
                let (tier, min_level, max_level, threshold, count) =
                    (rd.u8()?, rd.u16()?, rd.u16()?, rd.u64()?, rd.u32()?);
                let rows = (0..rd.u8()?)
                    .map(|_| {
                        Some(Row {
                            rank: rd.u32()?,
                            id: rd.u64()? as i64,
                            name: rd.str()?,
                            level: rd.u16()?,
                            damage: rd.u64()?,
                        })
                    })
                    .collect::<Option<Vec<_>>>()?;
                Some(TierBoard {
                    tier,
                    min_level,
                    max_level,
                    threshold,
                    count,
                    rows,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        let (tier, rank, damage, reached) = (rd.u8()?, rd.u32()?, rd.u64()?, rd.u8()? == 1);
        let b = Board {
            spawn,
            state,
            session,
            started,
            next_open,
            hp,
            max_hp,
            killer: (kid != 0).then_some(Killer {
                id: kid,
                name: kname,
                tier: ktier,
                damage: kdamage,
            }),
            tiers,
            me: (tier != 0).then_some(Mine {
                tier,
                rank,
                damage,
                reached,
            }),
        };
        rd.done().then_some(b)
    }

    /// BossReward: `(mã spawn, tên boss, danh hiệu, phần thưởng)`.
    pub fn reward(payload: &[u8]) -> Option<(u32, String, Vec<String>, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let (spawn, boss) = (rd.u32()?, rd.str()?);
        let titles = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        let lines = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((spawn, boss, titles, lines))
    }
}

#[cfg(test)]
mod tests;
