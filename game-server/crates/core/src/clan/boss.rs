//! Thưởng sứ quân sau một phiên boss thế giới (Bạch Hổ; docs/rules/clan.md#thưởng-bạch-hổ). Game gốc chỉ có tin "Sứ quân
//! … dẫn đầu Bạch Hổ hôm nay" [Đo gói BH2]; Thanh thế, quân lương, quân công là [project đặt] (`[clan_rules.boss]`).
//!
//! Server gọi [`Book::boss_reward`] với bảng của phiên vừa hết (`boss::Record`), ghi [`Plan`] như mọi lệnh rồi mới đổi sổ.
//! Mỗi sứ quân giữ lúc mở phiên đã thưởng theo spawn ([`super::RaidWeek::boss_paid`]): gọi lại cùng phiên (thử lại sau lỗi
//! database, ghi mơ hồ) không thưởng hai lần.

use std::collections::BTreeMap;

use super::rules::BossReward;
use super::{Book, ClanLog, ClanSay, Plan};

/// Một người đã vào đánh trong phiên.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct BossHit {
    pub id: i64,
    pub damage: u64,
    /// Đủ ngưỡng tham gia của bậc mình.
    pub reached: bool,
}

/// Một phiên vừa hết, đủ để tính thưởng sứ quân.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BossRun {
    pub spawn: u32,
    /// Lúc mở phiên (ms): cùng `spawn` là khoá chống thưởng hai lần.
    pub started: u64,
    pub killed: bool,
    /// Tên boss (nhật ký, kênh sứ quân).
    pub boss: String,
    pub hits: Vec<BossHit>,
}

/// Kết quả: sổ phải ghi (cùng dòng kênh của từng sứ quân) và sứ quân dẫn đầu (mã, tên) để server báo kênh hệ thống.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct BossPayout {
    pub plan: Plan,
    pub lead: Option<(u32, String)>,
}

/// `per × n`, chặn ở `max` (0: không chặn).
fn capped(per: u64, n: u64, max: u64) -> u64 {
    let v = per.saturating_mul(n);
    if max == 0 {
        v
    } else {
        v.min(max)
    }
}

impl Book {
    /// Thưởng sứ quân của phiên `run` theo `r`: mỗi sứ quân (không đang giải tán, chưa thưởng phiên này) có thành viên được
    /// tính (sát thương > 0; `reached_only` thì phải đủ ngưỡng) nhận Thanh thế, quân lương theo số người, mỗi người đó
    /// `merit` quân công; sứ quân có tổng sát thương lớn nhất (bằng nhau: nhiều người hơn, rồi mã nhỏ hơn) thêm
    /// `lead_prestige`. Boss tẩu thoát chỉ thưởng khi `on_escape`, không có dẫn đầu. Thành viên tính theo sổ lúc trả.
    pub fn boss_reward(&self, r: &BossReward, run: &BossRun, now: u64) -> BossPayout {
        let mut out = BossPayout::default();
        if r.is_off() || (!run.killed && !r.on_escape) {
            return out;
        }
        // Theo sứ quân: (người được tính, tổng sát thương).
        let mut by_clan: BTreeMap<u32, (Vec<i64>, u64)> = BTreeMap::new();
        for h in &run.hits {
            if h.damage == 0 || (r.reached_only && !h.reached) {
                continue;
            }
            let Some(c) = self.clan_of(h.id) else {
                continue;
            };
            if c.disbanding() || c.raid.boss_paid.get(&run.spawn) >= Some(&run.started) {
                continue;
            }
            let e = by_clan.entry(c.id).or_default();
            if !e.0.contains(&h.id) {
                e.0.push(h.id);
            }
            e.1 = e.1.saturating_add(h.damage);
        }
        let lead = run
            .killed
            .then(|| {
                by_clan
                    .iter()
                    .max_by(|a, b| {
                        (a.1 .1, a.1 .0.len())
                            .cmp(&(b.1 .1, b.1 .0.len()))
                            .then(b.0.cmp(a.0))
                    })
                    .map(|(&id, _)| id)
            })
            .flatten();
        for (id, (ids, _)) in by_clan {
            let Some(mut c) = self.clan(id).cloned() else {
                continue;
            };
            c.settle(&self.core, now);
            let n = ids.len() as u64;
            let prestige = capped(r.prestige, n, r.prestige_max);
            let fund = capped(r.fund, n, r.fund_max);
            c.prestige = c.prestige.saturating_add(prestige);
            c.fund = c.fund.saturating_add(fund);
            for m in c.members.iter_mut().filter(|m| ids.contains(&m.id)) {
                m.merit_week = m.merit_week.saturating_add(r.merit);
                m.merit_total = m.merit_total.saturating_add(r.merit as u64);
            }
            c.raid.boss_paid.insert(run.spawn, run.started);
            let members = n.min(u32::MAX as u64) as u32;
            c.log(
                now,
                ClanLog::Boss {
                    boss: run.boss.clone(),
                    members,
                    prestige,
                    fund,
                },
            );
            out.plan.says.push((
                id,
                ClanSay::Boss {
                    boss: run.boss.clone(),
                    members,
                    prestige,
                    merit: r.merit,
                },
            ));
            if lead == Some(id) {
                c.prestige = c.prestige.saturating_add(r.lead_prestige);
                c.log(
                    now,
                    ClanLog::BossLead {
                        boss: run.boss.clone(),
                        prestige: r.lead_prestige,
                    },
                );
                out.plan.says.push((
                    id,
                    ClanSay::BossLead {
                        boss: run.boss.clone(),
                        prestige: r.lead_prestige,
                    },
                ));
                out.lead = Some((id, c.name.clone()));
            }
            // Thành viên đang online nhận lại Mine (Thanh thế, quân lương, quân công mới).
            out.plan.tags.extend(c.members.iter().map(|m| m.id));
            out.plan.save.push(c);
        }
        out
    }
}
