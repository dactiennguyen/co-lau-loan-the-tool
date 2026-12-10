//! Việc của trang quản trị với một sứ quân (`docs/rules/admin.md#sứ-quân`): sửa cáo thị, đổi tên vi phạm, giải tán ngay,
//! mời thành viên ra, trao chức Chủ soái, chỉnh Thanh thế / quân lương / cấp, xoá lịch sử kênh sứ quân, trả lại lượt Tiễu
//! phỉ / Phỉ tướng tuần này, huỷ giải tán đang chờ, đặt cấp Binh pháp.
//! Không cần chức trong sứ quân; trả [`Plan`] như lệnh của người chơi (server ghi rồi mới đổi sổ, báo thành viên).

use crate::action::GameError;

use super::camp::CampRules;
use super::{
    clean_name, Book, ClanError, ClanLog, ClanSay, Plan, RaidKind, Role, MAX_LEVEL, NOTICE_MAX,
};

/// Chỉnh của quản trị: cộng (âm là trừ) Thanh thế, quân lương; đặt cấp (`None` giữ nguyên).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Adjust {
    pub prestige: i64,
    pub fund: i64,
    pub level: Option<u8>,
}

/// `base + delta`, `None` khi âm hay tràn.
fn add(base: u64, delta: i64) -> Option<u64> {
    if delta >= 0 {
        base.checked_add(delta as u64)
    } else {
        base.checked_sub(delta.unsigned_abs())
    }
}

impl Book {
    fn admin_clan(&self, id: u32, now: u64) -> Result<super::Clan, ClanError> {
        self.other(id, now)
    }

    /// Đặt cáo thị (rỗng là xoá), làm sạch như của Chủ soái; nhật ký "Quản trị sửa cáo thị", kênh sứ quân "Sứ quân có
    /// cáo thị mới".
    pub fn admin_notice(&self, id: u32, text: &str, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let text = crate::chat::squash(text);
        if text.chars().count() > NOTICE_MAX {
            return Err(ClanError::NoticeTooLong { max: NOTICE_MAX }.into());
        }
        c.notice = text;
        c.log(now, ClanLog::AdminNotice);
        let mut plan = Plan::saving(c);
        plan.says.push((id, ClanSay::NewNotice));
        Ok(plan)
    }

    /// Đổi tên (tên vi phạm): cùng luật tên lúc lập, không trùng sứ quân khác; thẻ trên đầu mọi thành viên đổi theo.
    pub fn admin_rename(&self, id: u32, raw: &str, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let name = clean_name(raw)?;
        let key = name.to_lowercase();
        if self
            .clans
            .values()
            .any(|o| o.id != id && o.name.to_lowercase() == key)
        {
            return Err(ClanError::NameTaken.into());
        }
        let from = std::mem::replace(&mut c.name, name.clone());
        c.log(now, ClanLog::AdminRename { from, to: name });
        let mut plan = Plan::saving(c.clone());
        plan.tags.extend(c.members.iter().map(|m| m.id));
        Ok(plan)
    }

    /// Mời `target` ra (người vi phạm, nick bị khoá): không phải chờ để vào sứ quân khác. Chủ soái thì trao chức trước.
    /// [project đặt]
    pub fn admin_kick(&self, id: u32, target: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let t = c.member(target).cloned().ok_or(ClanError::NoSuchMember)?;
        if t.role == Role::Leader {
            return Err(ClanError::AdminKickLeader.into());
        }
        c.members.retain(|m| m.id != target);
        c.log(
            now,
            ClanLog::AdminKicked {
                name: t.name.clone(),
            },
        );
        let mut plan = Plan::saving(c);
        plan.says.push((id, ClanSay::Left { name: t.name }));
        plan.tags.push(target);
        Ok(plan)
    }

    /// Trao chức Chủ soái cho `target` (Chủ soái bỏ game): không cần ở đủ [`super::TRANSFER_DAYS`] ngày; Chủ soái cũ về
    /// Quân sĩ như khi tự nhường. [project đặt]
    pub fn admin_leader(&self, id: u32, target: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let t = c.member(target).cloned().ok_or(ClanError::NoSuchMember)?;
        if t.role == Role::Leader {
            return Err(ClanError::AlreadyLeader.into());
        }
        let old = c.leader().map(|m| (m.id, m.name.clone()));
        for m in &mut c.members {
            if m.id == target {
                m.role = Role::Leader;
            } else if m.role == Role::Leader {
                m.role = Role::Soldier;
            }
        }
        c.log(
            now,
            ClanLog::AdminLeader {
                from: old.as_ref().map(|o| o.1.clone()).unwrap_or_default(),
                to: t.name,
            },
        );
        let mut plan = Plan::saving(c);
        plan.tags.push(target);
        plan.tags.extend(old.map(|o| o.0));
        Ok(plan)
    }

    /// Bù hay phạt: cộng Thanh thế, quân lương (không được âm), đặt cấp 1…[`MAX_LEVEL`] đủ chỗ cho số người đang có.
    /// Không trả tiền nâng cấp, không đổi cấp Binh pháp đã nghiên cứu. [project đặt]
    pub fn admin_adjust(&self, id: u32, a: Adjust, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let prestige = add(c.prestige, a.prestige).ok_or(ClanError::AdminBelowZero)?;
        let fund = add(c.fund, a.fund).ok_or(ClanError::AdminBelowZero)?;
        let level = a.level.unwrap_or(c.level);
        if !(1..=MAX_LEVEL).contains(&level) {
            return Err(ClanError::AdminBadLevel { max: MAX_LEVEL }.into());
        }
        // Chỉ kiểm khi đổi cấp: quân số hạ dưới số người đang có (khoá `clan_core`) không chặn việc bù quân lương.
        if level != c.level && c.members.len() > self.core.capacity(level) {
            return Err(ClanError::AdminLevelTooSmall {
                members: c.members.len(),
            }
            .into());
        }
        if prestige == c.prestige && fund == c.fund && level == c.level {
            return Err(ClanError::AdminNothing.into());
        }
        if prestige != c.prestige || fund != c.fund {
            c.log(
                now,
                ClanLog::AdminFunds {
                    prestige: a.prestige,
                    fund: a.fund,
                },
            );
        }
        let rose = level > c.level;
        if level != c.level {
            c.log(
                now,
                ClanLog::AdminLevel {
                    from: c.level,
                    to: level,
                },
            );
            c.level = level;
            c.level_at = now;
        }
        c.prestige = prestige;
        c.fund = fund;
        let mut plan = Plan::saving(c.clone());
        // Thành viên đang online nhận lại Mine (cấp, quân số, Thanh thế, quân lương mới).
        plan.tags.extend(c.members.iter().map(|m| m.id));
        if rose {
            plan.says.push((id, ClanSay::LevelUp { level }));
        }
        Ok(plan)
    }

    /// Xoá các dòng kênh sứ quân server giữ: server gửi lịch sử rỗng cờ thay cho thành viên đang online (máy xoá kênh ngay),
    /// người vào game sau thấy kênh rỗng.
    pub fn admin_clear_chat(&self, id: u32, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        if c.chat.is_empty() {
            return Err(ClanError::AdminNothing.into());
        }
        c.chat.clear();
        c.log(now, ClanLog::AdminChatCleared);
        Ok(Plan::saving(c))
    }

    /// Trả lại một lượt `kind` đã khởi binh tuần này (lỗi server, lượt bị hỏng): số lượt đã khởi binh của tuần giảm 1.
    /// Lượt đang đánh (nếu có) vẫn đánh tiếp; lượt trả lại khởi binh được khi lượt đó xong. [project đặt]
    pub fn admin_refund(&self, id: u32, kind: RaidKind, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let (used, empty, line) = match kind {
            RaidKind::Bandits => (
                &mut c.raid.started,
                ClanError::AdminNoRaidUsed,
                ClanLog::AdminRaidRefund,
            ),
            RaidKind::Warlord => (
                &mut c.raid.warlord_started,
                ClanError::AdminNoWarlordUsed,
                ClanLog::AdminWarlordRefund,
            ),
        };
        if *used == 0 {
            return Err(empty.into());
        }
        *used -= 1;
        c.log(now, line);
        let mut plan = Plan::saving(c.clone());
        // Thành viên đang online nhận lại Mine; server gửi thêm Activity (lượt còn).
        plan.tags.extend(c.members.iter().map(|m| m.id));
        Ok(plan)
    }

    /// Huỷ giải tán đang chờ (Chủ soái lỡ tay, tranh chấp): như Chủ soái huỷ, nhật ký "Quản trị huỷ giải tán". [project đặt]
    pub fn admin_cancel_disband(&self, id: u32, now: u64) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        if !c.disbanding() {
            return Err(ClanError::NotDisbanding.into());
        }
        c.disband_at = 0;
        c.log(now, ClanLog::AdminDisbandCancelled);
        let mut plan = Plan::saving(c.clone());
        plan.tags.extend(c.members.iter().map(|m| m.id));
        Ok(plan)
    }

    /// Đặt cấp Binh pháp `tactic` thành `level` (0 là bỏ; bù, phạt, sửa lỗi): không trừ hay trả quân lương, không cần cấp
    /// sứ quân. Uy danh đổi thì thẻ trên đầu thành viên đổi theo (`Book::renown_sync`). [project đặt]
    pub fn admin_tactic(
        &self,
        r: &CampRules,
        id: u32,
        tactic: u8,
        level: u8,
        now: u64,
    ) -> Result<Plan, GameError> {
        let mut c = self.admin_clan(id, now)?;
        let t = r.tactic(tactic).ok_or(ClanError::NoSuchTactic)?;
        if level > t.max() {
            return Err(ClanError::AdminTacticLevel { max: t.max() }.into());
        }
        let from = c.tactics.get(&tactic).copied().unwrap_or(0);
        if from == level {
            return Err(ClanError::AdminNothing.into());
        }
        if level == 0 {
            c.tactics.remove(&tactic);
        } else {
            c.tactics.insert(tactic, level);
        }
        c.log(
            now,
            ClanLog::AdminTactic {
                tactic: t.name.clone(),
                from,
                to: level,
            },
        );
        let mut plan = Plan::saving(c.clone());
        plan.tags.extend(c.members.iter().map(|m| m.id));
        Ok(plan)
    }

    /// Giải tán ngay (không chờ [`super::DISBAND_MS`]); thành viên không phải chờ để vào sứ quân khác. [project đặt]
    pub fn admin_disband(&self, id: u32) -> Result<Plan, GameError> {
        let c = self.clans.get(&id).ok_or(ClanError::NoSuchClan)?;
        Ok(Plan {
            delete: vec![id],
            tags: c.members.iter().map(|m| m.id).collect(),
            ..Plan::default()
        })
    }
}
