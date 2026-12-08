//! `[clan_rules]` của `data/world.toml` (khoá cấu hình `clan_rules`, sửa lúc chạy ở trang quản trị): lọc từ cấm cho tên
//! sứ quân, cáo thị, chat sứ quân (docs/rules/clan.md#lọc-từ-cấm) và thưởng sứ quân sau mỗi phiên boss thế giới
//! (docs/rules/clan.md#thưởng-bạch-hổ). Mọi số ở đây là [project đặt]: game gốc chưa đo.

use serde::{Deserialize, Serialize};

use super::ClanError;
use crate::chat::WordFilter;
use crate::data::{Catalog, XU_MAX};

/// Quân công mỗi người tối đa của một phiên (kiểm dữ liệu).
const BOSS_MERIT_MAX: u32 = 1_000_000;

#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ClanRules {
    /// Từ cấm của tên sứ quân, cáo thị (từ chối) và chat sứ quân (thay bằng `*`).
    pub filter: WordFilter,
    /// Thưởng sứ quân có thành viên đánh boss thế giới.
    pub boss: BossReward,
}

/// Thưởng sứ quân sau một phiên boss thế giới (Bạch Hổ): mỗi thành viên được tính (đã gây sát thương, `reached_only` thì
/// phải đủ ngưỡng tham gia của bậc mình) cộng `prestige` Thanh thế và `fund` quân lương cho sứ quân (tối đa `prestige_max`,
/// `fund_max` mỗi phiên; 0 là không giới hạn) và `merit` quân công cho chính người đó. Sứ quân có tổng sát thương lớn nhất
/// thêm `lead_prestige` Thanh thế và tin "Sứ quân … dẫn đầu Bạch Hổ hôm nay" (chỉ khi boss bị tiêu diệt).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct BossReward {
    pub prestige: u64,
    pub prestige_max: u64,
    pub fund: u64,
    pub fund_max: u64,
    pub merit: u32,
    pub lead_prestige: u64,
    /// Chỉ tính người đủ ngưỡng tham gia của bậc (như quà tham gia); tắt thì mọi người đã gây sát thương.
    pub reached_only: bool,
    /// Boss tẩu thoát (hết giờ chưa chết) cũng thưởng (không có tin dẫn đầu, không thưởng dẫn đầu).
    pub on_escape: bool,
}

impl Default for BossReward {
    fn default() -> Self {
        BossReward {
            prestige: 20,
            prestige_max: 400,
            fund: 1_000,
            fund_max: 20_000,
            merit: 3,
            lead_prestige: 200,
            reached_only: true,
            on_escape: false,
        }
    }
}

impl BossReward {
    /// Không thưởng gì (mọi số 0): việc nền bỏ qua.
    pub fn is_off(&self) -> bool {
        self.prestige == 0 && self.fund == 0 && self.merit == 0 && self.lead_prestige == 0
    }
}

impl ClanRules {
    /// Tên sứ quân có từ cấm (so trên chữ đã đưa về NFC, như tên sẽ lưu): lời từ chối kèm đoạn bị cấm.
    pub fn check_name(&self, name: &str) -> Result<(), ClanError> {
        match self.filter.first(name) {
            Some(word) => Err(ClanError::NameBanned { word }),
            None => Ok(()),
        }
    }

    /// Cáo thị có từ cấm (chữ đã làm sạch như chat).
    pub fn check_notice(&self, text: &str) -> Result<(), ClanError> {
        match self.filter.first(&crate::chat::squash(text)) {
            Some(word) => Err(ClanError::NoticeBanned { word }),
            None => Ok(()),
        }
    }

    /// Lời chat sứ quân (đã làm sạch) với mỗi ký tự của từ cấm thay bằng `*` (không dài thêm).
    pub fn mask_chat(&self, text: &str) -> String {
        self.filter.mask(text)
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_rules;
    r.filter.problems("clan_rules.filter", out);
    let b = &r.boss;
    for (what, n) in [
        ("prestige", b.prestige),
        ("prestige_max", b.prestige_max),
        ("fund", b.fund),
        ("fund_max", b.fund_max),
        ("lead_prestige", b.lead_prestige),
    ] {
        if n > XU_MAX {
            out.push(format!("clan_rules.boss: {what} tối đa {XU_MAX}"));
        }
    }
    if b.merit > BOSS_MERIT_MAX {
        out.push(format!("clan_rules.boss: merit tối đa {BOSS_MERIT_MAX}"));
    }
}
