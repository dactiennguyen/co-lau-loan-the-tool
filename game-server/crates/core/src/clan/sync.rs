//! Sổ sứ quân và database (docs/rules/clan.md#ghi-và-mất-kết-nối):
//!
//! - **Bảng Binh pháp đọc không khoá** ([`TacticView`]): mỗi lần sổ đổi thành viên, cấp Binh pháp hay số tuần thiếu
//!   lương (`Book::apply`, nạp, [`Book::resync`], và sang tuần ngay trong bộ nhớ ở trận thắng quái, điểm năng động, trận
//!   Tiễu phỉ: [`Book::settle_in_place`], `raid_tick`) sổ chép cấp Binh pháp, số tuần thiếu lương của mỗi sứ quân sang
//!   một bảng riêng mà server đọc dưới `RwLock` (không lấy khoá sổ trên đường nóng: mỗi trận thắng quái, mỗi lần nhặt Xu
//!   khóa). `Book::bonus` chỉ đọc đúng mấy thứ đó, nên [`view_bonus`] luôn bằng nó.
//!   Cùng bảng đó mang những thứ server cần lúc một người vào game, qua cổng (mã, tên, cờ sứ quân, chức của người đó, có
//!   lượt Tiễu phỉ đang đánh không: [`view_clan`], [`view_tag`], [`view_raiding`]), để vào game không chờ khoá sổ trong
//!   lúc một lệnh sứ quân đang ghi database. Chúng chỉ đổi khi sổ đổi thành viên hay tài liệu (các chỗ chép ở trên) và khi
//!   lượt Tiễu phỉ kết thúc, bị xoá (`raid_won`, `raid_tick` chép lại), nên bảng luôn bằng `Book::clan_of`, `Book::tag`,
//!   `Book::raid_running` ở lần sổ được thả khoá gần nhất.
//! - **Ghi mơ hồ** ([`Book::verdict`], [`Book::suspect`], [`Book::resync`]): lỗi kết nối lúc ghi (`StoreError`) không cho
//!   biết PostgreSQL đã ghi transaction hay chưa. Server đọc lại các sứ quân trong database và so với bản trong sổ và bản
//!   định ghi: khớp bản định ghi là đã ghi (đổi sổ như ghi được), khớp bản cũ là chưa ghi (sổ không đổi); không đọc được
//!   hay không khớp bản nào thì đánh dấu các sứ quân đó là "chưa rõ": việc nền không ghi đè chúng, lệnh đổi chúng bị từ
//!   chối, tới khi đọc được database thì lấy bản trong database (database là đúng).

use std::collections::{BTreeMap, BTreeSet, HashMap};
use std::sync::{Arc, RwLock};

use super::camp::{CampRules, TacticEffect};
use super::{Book, Clan, Plan, Role, Tag};

/// Binh pháp và mấy thông tin chung của một sứ quân như trong sổ ở lần chép gần nhất.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TacticState {
    /// Mã, tên, cờ của sứ quân (thẻ trên đầu thành viên).
    pub clan: u32,
    pub name: String,
    pub flag: u8,
    /// Có lượt Tiễu phỉ (hay Phỉ tướng) đang đánh (`Clan::raid_running`).
    pub raiding: bool,
    pub unpaid_weeks: u8,
    pub tactics: BTreeMap<u8, u8>,
    /// Châu đang giữ (12 châu): `(châu, lúc chốt gần nhất)`, cho quyền lợi giữ châu ([`super::siege::view_perks`]).
    pub holds: Vec<(u8, u64)>,
}

/// Bảng Binh pháp theo nhân vật (thành viên). Không có nhân vật nào là không ở sứ quân.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct TacticView {
    pub by_member: HashMap<i64, Arc<TacticState>>,
    /// Lúc vào sứ quân của mỗi thành viên (quyền lợi giữ châu cần đủ ngày ở sứ quân).
    pub joined: HashMap<i64, u64>,
    /// Chức của mỗi thành viên (thẻ trên đầu).
    pub roles: HashMap<i64, Role>,
}

/// Bảng dùng chung giữa sổ (ghi) và server (đọc).
pub type SharedView = Arc<RwLock<TacticView>>;

/// Chỗ giữ bảng trong sổ. Bản sao của sổ (test, tính thử) không mang bảng theo: chỉ sổ của server chép sang.
#[derive(Debug, Default)]
pub(super) struct ViewSlot(Option<SharedView>);

impl Clone for ViewSlot {
    fn clone(&self) -> Self {
        ViewSlot(None)
    }
}

/// % (hay số lượt) Binh pháp `effect` của `character` theo bảng, như `Book::bonus`.
pub fn view_bonus(view: &TacticView, r: &CampRules, character: i64, effect: TacticEffect) -> u32 {
    view.by_member.get(&character).map_or(0, |s| {
        super::camp::bonus_of(r, &s.tactics, s.unpaid_weeks, effect)
    })
}

/// Mã sứ quân của `character` theo bảng (0 khi không ở sứ quân nào), như `Book::clan_of`.
pub fn view_clan(view: &TacticView, character: i64) -> u32 {
    view.by_member.get(&character).map_or(0, |s| s.clan)
}

/// Thẻ trên đầu `character` theo bảng (`None` khi không ở sứ quân nào), như [`Book::tag`].
pub fn view_tag(view: &TacticView, r: &CampRules, character: i64) -> Option<Tag> {
    let s = view.by_member.get(&character)?;
    Some(Tag {
        clan: s.clan,
        name: s.name.clone(),
        flag: s.flag,
        role: *view.roles.get(&character)?,
        renown: super::camp::bonus_of(r, &s.tactics, s.unpaid_weeks, TacticEffect::Renown) > 0,
    })
}

/// Sứ quân của `character` có lượt Tiễu phỉ đang đánh không, theo bảng, như `Book::raid_running`.
pub fn view_raiding(view: &TacticView, character: i64) -> bool {
    view.by_member.get(&character).is_some_and(|s| s.raiding)
}

/// Database có đúng bản `want` của sứ quân `id` không (`None`: không còn).
fn same(db: &[Clan], id: u32, want: Option<&Clan>) -> bool {
    db.iter().find(|c| c.id == id) == want
}

impl Book {
    /// Gắn bảng Binh pháp của server và chép ngay.
    pub fn share_view(&mut self, view: SharedView) {
        self.view = ViewSlot(Some(view));
        self.publish();
    }

    /// Sang tuần (hay bỏ đơn quá hạn) sứ quân `id` ngay trong sổ: có đổi thì đánh dấu chưa ghi và chép lại bảng Binh
    /// pháp (sang tuần có thể đổi số tuần thiếu lương).
    pub(super) fn settle_in_place(&mut self, id: u32, now: u64) {
        let Some(c) = self.clans.get_mut(&id) else {
            return;
        };
        if c.settle(&self.core, now) {
            self.dirty.insert(id);
            self.publish();
        }
    }

    /// Chép bảng Binh pháp (gọi sau mỗi lần sổ đổi thành viên hay tài liệu).
    pub(super) fn publish(&self) {
        let Some(view) = &self.view.0 else {
            return;
        };
        let mut by_member = HashMap::with_capacity(self.index.len());
        let mut joined = HashMap::with_capacity(self.index.len());
        let mut roles = HashMap::with_capacity(self.index.len());
        for c in self.clans.values() {
            let s = Arc::new(TacticState {
                clan: c.id,
                name: c.name.clone(),
                flag: c.flag,
                raiding: c.raid_running().is_some(),
                unpaid_weeks: c.unpaid_weeks,
                tactics: c.tactics.clone(),
                holds: c
                    .siege
                    .holds
                    .iter()
                    .map(|h| (h.chau, h.locked_at))
                    .collect(),
            });
            for m in &c.members {
                by_member.insert(m.id, s.clone());
                joined.insert(m.id, m.joined_at);
                roles.insert(m.id, m.role);
            }
        }
        let mut v = match view.write() {
            Ok(v) => v,
            Err(poisoned) => poisoned.into_inner(),
        };
        *v = TacticView {
            by_member,
            joined,
            roles,
        };
    }

    /// Sau lỗi kết nối lúc ghi `plan`: `db` là mọi sứ quân đọc lại từ database. `Some(true)` đã ghi (mọi tài liệu khớp bản
    /// định ghi, sứ quân xoá đã mất), `Some(false)` chưa ghi (khớp bản trong sổ), `None` không biết (lẫn lộn, hay `plan`
    /// không đổi tài liệu nào).
    pub fn verdict(&self, plan: &Plan, db: &[Clan]) -> Option<bool> {
        let (mut yes, mut no) = (0, 0);
        for s in &plan.save {
            let old = self.clans.get(&s.id);
            if old == Some(s) {
                continue;
            }
            if same(db, s.id, Some(s)) {
                yes += 1;
            } else if same(db, s.id, old) {
                no += 1;
            } else {
                return None;
            }
        }
        for &id in &plan.delete {
            let Some(old) = self.clans.get(&id) else {
                continue;
            };
            if same(db, id, None) {
                yes += 1;
            } else if same(db, id, Some(old)) {
                no += 1;
            } else {
                return None;
            }
        }
        match (yes, no) {
            (y, 0) if y > 0 => Some(true),
            (0, n) if n > 0 => Some(false),
            _ => None,
        }
    }

    /// Đánh dấu các sứ quân `plan` đụng tới là chưa rõ (ghi mơ hồ, chưa đọc lại được database).
    pub fn suspect(&mut self, plan: &Plan) {
        self.suspect.extend(
            plan.save
                .iter()
                .map(|c| c.id)
                .chain(plan.delete.iter().copied()),
        );
    }

    /// Có sứ quân chưa rõ.
    pub fn unsure(&self) -> bool {
        !self.suspect.is_empty()
    }

    /// `plan` đụng tới một sứ quân chưa rõ: không ghi (sổ có thể cũ hơn database).
    pub fn touches_unsure(&self, plan: &Plan) -> bool {
        plan.save
            .iter()
            .map(|c| c.id)
            .chain(plan.delete.iter().copied())
            .any(|id| self.suspect.contains(&id))
    }

    /// Lấy bản trong database cho các sứ quân chưa rõ (và mọi thời gian chờ: chỉ đổi khi ghi). Trả mã thành viên cũ và mới
    /// của các sứ quân đó để server gửi lại thẻ, Mine. Đổi trong bộ nhớ chưa ghi của các sứ quân đó (trận thắng gần nhất)
    /// mất như khi server tắt đột ngột.
    pub fn resync(&mut self, db: Vec<Clan>, waits: Vec<(i64, u64)>) -> Vec<i64> {
        let ids = std::mem::take(&mut self.suspect);
        let mut touched: BTreeSet<i64> = BTreeSet::new();
        let mut fresh: BTreeMap<u32, Clan> = db
            .into_iter()
            .filter(|c| ids.contains(&c.id))
            .map(|c| (c.id, c))
            .collect();
        for id in &ids {
            if let Some(old) = self.clans.remove(id) {
                touched.extend(old.members.iter().map(|m| m.id));
            }
            self.dirty.remove(id);
            if let Some(c) = fresh.remove(id) {
                touched.extend(c.members.iter().map(|m| m.id));
                self.clans.insert(*id, c);
            }
        }
        self.waits = waits.into_iter().collect();
        self.reindex();
        touched.into_iter().collect()
    }
}
