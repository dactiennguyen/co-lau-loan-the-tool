//! Lịch sử kênh chat sứ quân (`docs/rules/clan.md#lịch-sử-chat`): game gốc gửi `s2c/1266` lúc vào game với 30 dòng gần
//! nhất và cờ `a = 1` (client `com.mh.d.sqf.a(Z, sqh[])` 0x1c3fbf0 xoá kênh sứ quân rồi thêm, Đo code). Ở đây sổ giữ
//! [`CHAT_KEEP`] dòng trong tài liệu sứ quân (ghi cùng lần ghi định kỳ), server gửi gói ClanChat.

use serde::{Deserialize, Serialize};

use super::{Book, ClanSay, Role};

/// Dòng giữ lại mỗi sứ quân. [Đo gói: `s2c/1266` lúc vào game có tối đa 30 dòng ở 4 lần bắt (guild.jsonl:295, arena
/// phone.jsonl:91, lg1, n1)]
pub const CHAT_KEEP: usize = 30;

/// Chữ của một dòng: người chơi nói (đã làm sạch như chat) hay dòng hệ thống (dịch lúc gửi).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub enum ChatText {
    Said(String),
    System(ClanSay),
}

/// Một dòng kênh sứ quân (`sqi` của game gốc).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct ChatLine {
    /// ms Unix.
    pub at: u64,
    /// Mã người nói, 0 là dòng hệ thống (tên rỗng, chức 0 như game gốc).
    pub from: i64,
    pub name: String,
    pub role: Role,
    pub text: ChatText,
}

impl Book {
    fn push_chat(&mut self, clan: u32, line: ChatLine) {
        let Some(c) = self.clans.get_mut(&clan) else {
            return;
        };
        c.chat.push(line);
        let over = c.chat.len().saturating_sub(CHAT_KEEP);
        c.chat.drain(..over);
        self.dirty.insert(clan);
    }

    /// `character` nói `text` (đã làm sạch) trên kênh sứ quân: thêm vào lịch sử của sứ quân người đó.
    pub fn said(&mut self, character: i64, text: &str, now: u64) {
        let Some(c) = self.clan_of(character) else {
            return;
        };
        let Some(m) = c.member(character) else {
            return;
        };
        let line = ChatLine {
            at: now,
            from: character,
            name: m.name.clone(),
            role: m.role,
            text: ChatText::Said(text.to_string()),
        };
        let id = c.id;
        self.push_chat(id, line);
    }

    /// Dòng hệ thống vừa gửi (`Plan::says`, trận thắng): thêm vào lịch sử. Sứ quân đã xoá thì bỏ.
    pub fn heard(&mut self, says: &[(u32, ClanSay)], now: u64) {
        for (id, say) in says {
            let line = ChatLine {
                at: now,
                from: 0,
                name: String::new(),
                role: Role::Soldier,
                text: ChatText::System(say.clone()),
            };
            self.push_chat(*id, line);
        }
    }

    /// Lịch sử kênh sứ quân của `character` (cũ trước); không ở sứ quân thì rỗng.
    pub fn chat_of(&self, character: i64) -> &[ChatLine] {
        self.clan_of(character).map_or(&[], |c| c.chat.as_slice())
    }
}
