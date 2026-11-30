//! Hòm thư, như game gốc (docs/app/events/14-npc.md#hòm-thư, 11-panels.md): thư của Hệ Thống gửi tới một nhân vật
//! (kể cả khi offline), mang tiền (Xu, Xu khóa, Lượng) và vật phẩm; người chơi xem, nhận, nhận hết, xoá.
//!
//! Luật đo được trên game gốc [Đo G1]:
//! - Một thư nhận cả hoặc không nhận gì. Thư chỉ có tiền thì nhận được dù túi đầy.
//! - Túi không đủ chỗ: "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa", không lấy gì (kể cả tiền).
//! - Nhận hết: nhận từng thư còn chỗ, bỏ qua thư không đủ chỗ; báo "Đã nhận quà của N thư", "Đã nhận quà của N thư,
//!   rương đã đầy", hay "Không có quà nào để nhận". Món chồng được thì cộng vào chồng sẵn có.
//! - Chấm đỏ của nút Thư (`s2c/1220`): còn thư chưa đọc. Thư nhận bằng Nhận hết vẫn là chưa đọc.
//! - Hộp hiện 50 thư mới nhất; thư hết hạn vẫn còn trong danh sách nhưng không nhận quà được nữa [Cẩm nang].
//!
//! **Khác game gốc (cố ý):** "Xóa hết" của game gốc (`c2s/1221`) xoá mọi thư, kể cả thư còn quà chưa nhận, và người
//! chơi đã mất quà như vậy (manina2, G1). Ở đây Xóa hết (`MailDeleteSpent`) chỉ xoá thư không còn gì để nhận: thư
//! không có quà, thư đã nhận, thư đã hết hạn. Xoá từng thư (`MailDelete`) thì xoá được mọi thư như game gốc (client
//! phải hỏi lại trước khi xoá thư còn quà).
//!
//! Nhận quà chạy trong một transaction với khoá dòng nhân vật (`lock_purse`, chặn cả `Store::update_player` của cùng
//! nhân vật) và khoá các dòng thư: tiền, túi và cờ đã nhận đổi cùng lúc, một thư không bao giờ nhận được hai lần.

use std::collections::{HashMap, HashSet};

use sqlx::postgres::PgRow;
use sqlx::{PgConnection, Row};

use crate::items::{self, Grant, BAG_CAPACITY};
use crate::pg::{self, PgStore};
use crate::protocol::{Reader, Writer};
use crate::store::{BagItem, BoxFuture, Character, MemoryStore, Store, StoreError};
use crate::wallet::{self, Currency};
use crate::world::Catalog;

/// Số thư mới nhất gửi xuống (game gốc: "hộp hiện 50 thư mới nhất" [Cẩm nang]).
pub const LIST_MAX: usize = 50;
/// Người gửi của mọi thư do server gửi (game gốc: "Hệ Thống").
pub const SYSTEM: &str = "Hệ Thống";
/// Chữ game gốc khi túi không đủ chỗ cho thư (`s2c/1256`, G1).
pub const FULL_BAG: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
/// Chữ game gốc khi Nhận hết mà không còn thư nào có quà.
pub const NOTHING: &str = "Không có quà nào để nhận";
/// Giới hạn chữ và số món của một thư (để mỗi gói nằm gọn trong một khung 64 KB); dài hơn thì cắt.
pub const TITLE_MAX: usize = 100;
pub const BODY_MAX: usize = 1000;
pub const SENDER_MAX: usize = 50;
pub const ITEMS_MAX: usize = 20;

/// Một món trong thư (hay trên Chợ trời), như một ô túi không có số ô.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct MailItem {
    pub item_id: u32,
    pub qty: u16,
    /// Độ bền của trang bị (giữ nguyên khi đồ đi qua thư, Chợ trời); 0 với món không có độ bền.
    pub durability: u32,
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
}

impl MailItem {
    /// Món mới (quà): đầy độ bền.
    pub fn grant(cat: &Catalog, g: Grant) -> Self {
        MailItem {
            item_id: g.item_id,
            qty: g.qty,
            durability: cat.max_durability(g.item_id),
            locked: g.locked,
            plus: g.plus,
            element: g.element,
            quality: g.quality,
        }
    }

    /// `qty` món lấy từ ô túi `b`, giữ độ bền và thuộc tính.
    pub fn of_bag(b: &BagItem, qty: u16) -> Self {
        MailItem {
            item_id: b.item_id,
            qty,
            durability: b.durability,
            locked: b.locked,
            plus: b.plus,
            element: b.element,
            quality: b.quality,
        }
    }
}

/// Thư sắp gửi.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct NewMail {
    pub title: String,
    pub body: String,
    pub sender: String,
    pub xu: u64,
    pub xu_khoa: u64,
    pub luong: u64,
    pub items: Vec<MailItem>,
    /// Hết hạn lúc này (ms Unix); `None` là không hết hạn.
    pub expires_at: Option<u64>,
    /// Khoá chống gửi trùng: đã có thư cùng khoá của nhân vật đó thì không gửi nữa (`send_mail` trả `None`).
    pub key: Option<String>,
}

impl NewMail {
    /// Thư của Hệ Thống, chưa có quà.
    pub fn system(title: impl Into<String>, body: impl Into<String>) -> Self {
        NewMail {
            title: title.into(),
            body: body.into(),
            sender: SYSTEM.into(),
            ..Default::default()
        }
    }

    pub fn with_key(mut self, key: impl Into<String>) -> Self {
        self.key = Some(key.into());
        self
    }

    /// Cắt chữ quá dài, bỏ món số lượng 0 và món quá `ITEMS_MAX`.
    fn clamped(mut self) -> Self {
        cut(&mut self.title, TITLE_MAX);
        cut(&mut self.body, BODY_MAX);
        cut(&mut self.sender, SENDER_MAX);
        self.items.retain(|i| i.qty > 0);
        self.items.truncate(ITEMS_MAX);
        self
    }

    fn into_mail(self, id: u64, now: u64) -> Mail {
        Mail {
            id,
            title: self.title,
            body: self.body,
            sender: self.sender,
            sent_at: now,
            expires_at: self.expires_at,
            read: false,
            claimed: false,
            xu: self.xu,
            xu_khoa: self.xu_khoa,
            luong: self.luong,
            items: self.items,
        }
    }
}

fn cut(s: &mut String, max: usize) {
    if let Some((i, _)) = s.char_indices().nth(max) {
        s.truncate(i);
    }
}

/// Một thư đã gửi.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Mail {
    pub id: u64,
    pub title: String,
    pub body: String,
    pub sender: String,
    /// Giờ gửi, ms Unix.
    pub sent_at: u64,
    pub expires_at: Option<u64>,
    pub read: bool,
    /// Đã nhận quà.
    pub claimed: bool,
    pub xu: u64,
    pub xu_khoa: u64,
    pub luong: u64,
    pub items: Vec<MailItem>,
}

impl Mail {
    /// Có quà (tiền hay vật phẩm), như cờ `cóQuà` của `s2c/1215`.
    pub fn has_gift(&self) -> bool {
        self.xu > 0 || self.xu_khoa > 0 || self.luong > 0 || !self.items.is_empty()
    }

    pub fn expired(&self, now: u64) -> bool {
        self.expires_at.is_some_and(|t| now >= t)
    }

    /// Còn quà nhận được.
    pub fn claimable(&self, now: u64) -> bool {
        self.has_gift() && !self.claimed && !self.expired(now)
    }

    /// Không còn gì để nhận (Xóa hết chỉ xoá các thư này).
    pub fn spent(&self, now: u64) -> bool {
        !self.claimable(now)
    }
}

/// Thêm các món vào túi, cả hoặc không gì. Như `items::add_grants`, nhưng trang bị giữ đúng độ bền của món (đồ đã
/// dùng gửi qua thư, Chợ trời) và mỗi món vào ô trống thấp nhất.
pub fn add_items(cat: &Catalog, bag: &mut Vec<BagItem>, list: &[MailItem]) -> bool {
    let mut next = bag.clone();
    for it in list {
        if cat.max_durability(it.item_id) == 0 {
            let g = Grant {
                item_id: it.item_id,
                qty: it.qty,
                locked: it.locked,
                plus: it.plus,
                element: it.element,
                quality: it.quality,
            };
            if !items::add_grants(cat, &mut next, &[g]) {
                return false;
            }
            continue;
        }
        let stack = cat.stack(it.item_id).max(1);
        let mut left = it.qty;
        while left > 0 {
            let Some(slot) = (0..BAG_CAPACITY).find(|s| next.iter().all(|b| b.slot != *s)) else {
                return false;
            };
            let put = left.min(stack);
            next.push(BagItem {
                slot,
                item_id: it.item_id,
                qty: put,
                durability: it.durability,
                locked: it.locked,
                plus: it.plus,
                element: it.element,
                quality: it.quality,
            });
            left -= put;
        }
    }
    next.sort_by_key(|b| b.slot);
    *bag = next;
    true
}

/// Nhận một thư hay nhận hết.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Pick {
    One(u64),
    All,
}

/// Kết quả nhận quà.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Claim {
    /// Mã các thư vừa nhận.
    pub claimed: Vec<u64>,
    /// Câu báo cho người chơi: lý do không nhận được (một thư), hay tổng kết (Nhận hết). Nhận được một thư thì không
    /// có câu nào (game gốc chỉ trả `s2c/1217` ok 1).
    pub notice: Option<String>,
    /// Túi trước và sau.
    pub bag_before: Vec<BagItem>,
    pub bag: Vec<BagItem>,
    /// Tiền có đổi.
    pub money_changed: bool,
}

/// Nhận quà của thư `pick` trong `mails` (thư của nhân vật `c`): cộng tiền, thêm món vào túi, đánh dấu đã nhận.
/// Nhận hết đi từ thư mới nhất tới cũ nhất [Đoán: thứ tự của game gốc chưa đo], bỏ qua thư không đủ chỗ.
pub fn claim(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    mails: &mut [Mail],
    pick: Pick,
    now: u64,
) -> Claim {
    let mut out = Claim {
        bag_before: bag.clone(),
        ..Default::default()
    };
    let mut order: Vec<usize> = (0..mails.len()).collect();
    order.sort_by_key(|&i| std::cmp::Reverse(mails[i].id));
    let mut skipped = 0;
    let mut any = false;
    for i in order {
        let m = &mut mails[i];
        if let Pick::One(id) = pick {
            if m.id != id {
                continue;
            }
            let refused = if !m.has_gift() {
                Some("Thư này không có quà")
            } else if m.claimed {
                Some("Thư này đã nhận quà rồi")
            } else if m.expired(now) {
                Some("Thư đã hết hạn, không nhận quà được nữa")
            } else {
                None
            };
            if let Some(r) = refused {
                out.notice = Some(r.into());
                break;
            }
        }
        if !m.claimable(now) {
            continue;
        }
        any = true;
        // Tiền vượt `XU_MAX` thì không nhận thư (nhận thì mất phần vượt).
        let money = [
            (Currency::Xu, m.xu),
            (Currency::XuKhoa, m.xu_khoa),
            (Currency::Luong, m.luong),
        ];
        if let Some(&(cur, _)) = money.iter().find(|&&(cur, a)| !wallet::fits(c, cur, a)) {
            if matches!(pick, Pick::One(_)) {
                out.notice = Some(wallet::over_cap(cur));
            }
            skipped += 1;
            continue;
        }
        if !add_items(cat, bag, &m.items) {
            skipped += 1;
            continue;
        }
        for (cur, amount) in money {
            if amount > 0 {
                wallet::gain(c, cur, amount);
                out.money_changed = true;
            }
        }
        m.claimed = true;
        out.claimed.push(m.id);
    }
    let n = out.claimed.len();
    match pick {
        Pick::One(_) if out.notice.is_some() || n > 0 => {}
        Pick::One(_) if skipped > 0 => out.notice = Some(FULL_BAG.into()),
        Pick::One(_) => out.notice = Some("Thư không tồn tại".into()),
        Pick::All if !any => out.notice = Some(NOTHING.into()),
        Pick::All if n == 0 => out.notice = Some(FULL_BAG.into()),
        Pick::All if skipped > 0 => {
            out.notice = Some(format!("Đã nhận quà của {n} thư, rương đã đầy"))
        }
        Pick::All => out.notice = Some(format!("Đã nhận quà của {n} thư")),
    }
    out.bag = bag.clone();
    out
}

/// Hòm thư trong `Store`. Thư gửi được cho nhân vật offline; chỉ server gửi thư (quà boss, Chợ trời).
pub trait MailStore: Send + Sync {
    /// Gửi thư cho nhân vật `to`. Trả thư đã gửi; `None` khi đã có thư cùng `key` (không gửi lại).
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>>;
    /// `limit` thư mới nhất, mới trước.
    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>>;
    /// Mở thư: đánh dấu đã đọc, trả thư (không có thì `None`).
    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>>;
    /// Còn thư chưa đọc.
    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Nhận quà (`claim`) trong một transaction với khoá dòng nhân vật và các dòng thư.
    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>>;
    /// Xoá một thư (còn quà cũng xoá). Trả có xoá được không.
    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Xóa hết: chỉ các thư không còn gì để nhận (`Mail::spent`). Trả số thư đã xoá.
    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>>;
}

// ---------------------------------------------------------------------------------------------------------------
// Trong bộ nhớ.

/// Thư của `MemoryStore` (khoá riêng; thứ tự khoá: nhân vật → chợ → thư).
#[derive(Default)]
pub struct MemoryMail {
    last_id: u64,
    by_character: HashMap<i64, Vec<Mail>>,
    keys: HashSet<(i64, String)>,
}

impl MemoryMail {
    pub(crate) fn insert(&mut self, to: i64, mail: NewMail, now: u64) -> Option<Mail> {
        let mail = mail.clamped();
        if let Some(k) = &mail.key {
            if !self.keys.insert((to, k.clone())) {
                return None;
            }
        }
        self.last_id += 1;
        let m = mail.into_mail(self.last_id, now);
        self.by_character.entry(to).or_default().push(m.clone());
        Some(m)
    }

    fn of(&mut self, character_id: i64) -> &mut Vec<Mail> {
        self.by_character.entry(character_id).or_default()
    }
}

impl MailStore for MemoryStore {
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            // Qua `update_player` để nhân vật không có thì báo lỗi như khoá ngoại của PostgreSQL.
            let mut sent = None;
            self.update_player(
                to,
                Box::new(|_| sent = self.mail.lock().unwrap().insert(to, mail, now)),
            )
            .await?;
            Ok(sent)
        })
    }

    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v: Vec<Mail> = book
            .of(character_id)
            .iter()
            .rev()
            .take(limit)
            .cloned()
            .collect();
        Box::pin(async move { Ok(v) })
    }

    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let found = book
            .of(character_id)
            .iter_mut()
            .find(|m| m.id == mail_id)
            .map(|m| {
                m.read = true;
                m.clone()
            });
        Box::pin(async move { Ok(found) })
    }

    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let any = self
            .mail
            .lock()
            .unwrap()
            .of(character_id)
            .iter()
            .any(|m| !m.read);
        Box::pin(async move { Ok(any) })
    }

    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>> {
        Box::pin(async move {
            let mut done = Claim::default();
            self.update_player(
                character_id,
                Box::new(|p| {
                    let mut book = self.mail.lock().unwrap();
                    done = claim(
                        cat,
                        &mut p.character,
                        &mut p.bag,
                        book.of(character_id),
                        pick,
                        now,
                    );
                }),
            )
            .await?;
            Ok(done)
        })
    }

    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v = book.of(character_id);
        let before = v.len();
        v.retain(|m| m.id != mail_id);
        let gone = v.len() < before;
        Box::pin(async move { Ok(gone) })
    }

    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v = book.of(character_id);
        let before = v.len();
        v.retain(|m| !m.spent(now));
        let n = (before - v.len()) as u32;
        Box::pin(async move { Ok(n) })
    }
}

// ---------------------------------------------------------------------------------------------------------------
// PostgreSQL (migration 0013).

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

const MAIL_COLUMNS: &str =
    "id, title, body, sender, created_at, expires_at, read, claimed, xu, xu_khoa, luong";

fn mail_row(r: &PgRow) -> Mail {
    Mail {
        id: r.get::<i64, _>("id") as u64,
        title: r.get("title"),
        body: r.get("body"),
        sender: r.get("sender"),
        sent_at: r.get::<i64, _>("created_at").max(0) as u64,
        expires_at: r
            .get::<Option<i64>, _>("expires_at")
            .map(|t| t.max(0) as u64),
        read: r.get("read"),
        claimed: r.get("claimed"),
        xu: r.get::<i64, _>("xu").max(0) as u64,
        xu_khoa: r.get::<i64, _>("xu_khoa").max(0) as u64,
        luong: r.get::<i64, _>("luong").max(0) as u64,
        items: Vec::new(),
    }
}

/// Đọc các dòng thư `rows` cùng vật phẩm của chúng, giữ thứ tự.
async fn with_items(db_: &mut PgConnection, rows: Vec<PgRow>) -> Result<Vec<Mail>, StoreError> {
    let mut mails: Vec<Mail> = rows.iter().map(mail_row).collect();
    if mails.is_empty() {
        return Ok(mails);
    }
    let ids: Vec<i64> = mails.iter().map(|m| m.id as i64).collect();
    let items = sqlx::query(
        "SELECT mail_id, item_id, qty, durability, locked, plus, element, quality
         FROM mail_items WHERE mail_id = ANY($1) ORDER BY mail_id, pos",
    )
    .bind(&ids)
    .fetch_all(db_)
    .await
    .map_err(db)?;
    for r in items {
        let id = r.get::<i64, _>("mail_id") as u64;
        if let Some(m) = mails.iter_mut().find(|m| m.id == id) {
            m.items.push(MailItem {
                item_id: r.get::<i32, _>("item_id") as u32,
                qty: r.get::<i32, _>("qty").clamp(0, u16::MAX as i32) as u16,
                durability: r.get::<i32, _>("durability").max(0) as u32,
                locked: r.get("locked"),
                plus: r.get::<i16, _>("plus") as u8,
                element: r.get::<i16, _>("element") as u8,
                quality: r.get::<i16, _>("quality") as u8,
            });
        }
    }
    Ok(mails)
}

/// Thêm thư trong transaction đang mở (Chợ trời gửi thư cho người bán trong cùng transaction với lần mua).
/// Đã có thư cùng khoá thì không thêm và trả `None`.
pub(crate) async fn insert_mail(
    db_: &mut PgConnection,
    to: i64,
    mail: NewMail,
    now: u64,
) -> Result<Option<Mail>, StoreError> {
    let mail = mail.clamped();
    let id = sqlx::query_scalar::<_, i64>(
        "INSERT INTO mails (character_id, title, body, sender, created_at, expires_at, xu, xu_khoa, luong, dedup_key)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
         ON CONFLICT (character_id, dedup_key) WHERE dedup_key IS NOT NULL DO NOTHING
         RETURNING id",
    )
    .bind(to)
    .bind(&mail.title)
    .bind(&mail.body)
    .bind(&mail.sender)
    .bind(big(now))
    .bind(mail.expires_at.map(big))
    .bind(big(mail.xu))
    .bind(big(mail.xu_khoa))
    .bind(big(mail.luong))
    .bind(&mail.key)
    .fetch_optional(&mut *db_)
    .await
    .map_err(db)?;
    let Some(id) = id else {
        return Ok(None);
    };
    for (pos, it) in mail.items.iter().enumerate() {
        sqlx::query(
            "INSERT INTO mail_items (mail_id, pos, item_id, qty, durability, locked, plus, element, quality)
             VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)",
        )
        .bind(id)
        .bind(pos as i16)
        .bind(it.item_id.min(i32::MAX as u32) as i32)
        .bind(it.qty as i32)
        .bind(it.durability.min(i32::MAX as u32) as i32)
        .bind(it.locked)
        .bind(it.plus as i16)
        .bind(it.element as i16)
        .bind(it.quality as i16)
        .execute(&mut *db_)
        .await
        .map_err(db)?;
    }
    Ok(Some(mail.into_mail(id as u64, now)))
}

/// Khoá dòng nhân vật và đọc phần tiền, tên. `FOR NO KEY UPDATE`: chặn `update_player` (`FOR UPDATE`) và đường khác
/// của cùng nhân vật như nhau, nhưng không chặn khoá ngoại của dòng thư mới gửi tới nhân vật này (`KEY SHARE`). Nhờ
/// vậy người mua (giữ dòng mình và dòng món) gửi thư cho người bán đang thu hồi chính món đó (giữ dòng người bán, chờ
/// dòng món) không thành khoá vòng.
pub(crate) async fn lock_purse(
    db_: &mut PgConnection,
    character_id: i64,
) -> Result<Character, StoreError> {
    let r = sqlx::query(
        "SELECT name, xu, xu_khoa, luong FROM characters WHERE id = $1 FOR NO KEY UPDATE",
    )
    .bind(character_id)
    .fetch_one(db_)
    .await
    .map_err(db)?;
    Ok(Character {
        id: character_id,
        name: r.get("name"),
        xu: r.get::<i64, _>("xu").max(0) as u64,
        xu_khoa: r.get::<i64, _>("xu_khoa").max(0) as u64,
        luong: r.get::<i64, _>("luong").max(0) as u64,
        ..Default::default()
    })
}

/// Ghi tiền và túi đã đổi của nhân vật đang khoá (`lock_purse`).
pub(crate) async fn save_purse(
    db_: &mut PgConnection,
    c: &Character,
    before: &[BagItem],
    bag: &[BagItem],
) -> Result<(), StoreError> {
    sqlx::query("UPDATE characters SET xu = $2, xu_khoa = $3, luong = $4 WHERE id = $1")
        .bind(c.id)
        .bind(big(c.xu))
        .bind(big(c.xu_khoa))
        .bind(big(c.luong))
        .execute(&mut *db_)
        .await
        .map_err(db)?;
    if before != bag {
        sqlx::query("DELETE FROM bag_items WHERE character_id = $1")
            .bind(c.id)
            .execute(&mut *db_)
            .await
            .map_err(db)?;
        for it in bag {
            pg::put_bag_item(db_, c.id, it).await?;
        }
    }
    Ok(())
}

impl MailStore for PgStore {
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let sent = insert_mail(&mut tx, to, mail, now).await?;
            tx.commit().await.map_err(db)?;
            Ok(sent)
        })
    }

    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(&format!(
                "SELECT {MAIL_COLUMNS} FROM mails WHERE character_id = $1 ORDER BY id DESC LIMIT $2"
            ))
            .bind(character_id)
            .bind(limit as i64)
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            with_items(&mut c, rows).await
        })
    }

    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(&format!(
                "UPDATE mails SET read = true WHERE character_id = $1 AND id = $2 RETURNING {MAIL_COLUMNS}"
            ))
            .bind(character_id)
            .bind(big(mail_id))
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            Ok(with_items(&mut c, rows).await?.pop())
        })
    }

    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar::<_, bool>(
                "SELECT EXISTS (SELECT 1 FROM mails WHERE character_id = $1 AND NOT read)",
            )
            .bind(character_id)
            .fetch_one(self.pool())
            .await
            .map_err(db)
        })
    }

    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            // Khoá nhân vật trước rồi mới tới thư, như mọi đường khác có cả hai.
            let mut c = lock_purse(&mut tx, character_id).await?;
            let mut bag = pg::bag_rows(&mut tx, character_id).await?;
            let filter = match pick {
                Pick::One(_) => "id = $2",
                Pick::All => "NOT claimed",
            };
            let sql = format!(
                "SELECT {MAIL_COLUMNS} FROM mails WHERE character_id = $1 AND {filter}
                 ORDER BY id DESC FOR UPDATE"
            );
            let mut q = sqlx::query(&sql).bind(character_id);
            if let Pick::One(id) = pick {
                q = q.bind(big(id));
            }
            let rows = q.fetch_all(&mut *tx).await.map_err(db)?;
            let mut mails = with_items(&mut tx, rows).await?;
            let done = claim(cat, &mut c, &mut bag, &mut mails, pick, now);
            if done.claimed.is_empty() {
                return Ok(done);
            }
            save_purse(&mut tx, &c, &done.bag_before, &done.bag).await?;
            let ids: Vec<i64> = done.claimed.iter().map(|&i| big(i)).collect();
            sqlx::query("UPDATE mails SET claimed = true WHERE id = ANY($1)")
                .bind(&ids)
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            tx.commit().await.map_err(db)?;
            Ok(done)
        })
    }

    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM mails WHERE character_id = $1 AND id = $2")
                .bind(character_id)
                .bind(big(mail_id))
                .execute(self.pool())
                .await
                .map_err(db)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            // Cùng điều kiện với `Mail::spent`: không có quà, đã nhận, hay đã hết hạn.
            let r = sqlx::query(
                "DELETE FROM mails m WHERE m.character_id = $1 AND (
                     m.claimed
                     OR (m.expires_at IS NOT NULL AND m.expires_at <= $2)
                     OR (m.xu = 0 AND m.xu_khoa = 0 AND m.luong = 0
                         AND NOT EXISTS (SELECT 1 FROM mail_items i WHERE i.mail_id = m.id)))",
            )
            .bind(character_id)
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(db)?;
            Ok(r.rows_affected().min(u32::MAX as u64) as u32)
        })
    }
}

// ---------------------------------------------------------------------------------------------------------------
// Gói tin (80–89, README.md).

/// Đầu thư (trong MailList, MailNew): `u64 mã, str tiêu đề, str người gửi, u8 đã đọc, u8 có quà, u8 đã nhận,
/// u8 hết hạn, u64 giờ gửi (ms Unix), u64 hết hạn lúc (0: không hết hạn)`. Như một thư của `s2c/1215`.
fn header(w: Writer, m: &Mail, now: u64) -> Writer {
    w.u64(m.id)
        .str(&m.title)
        .str(&m.sender)
        .u8(m.read as u8)
        .u8(m.has_gift() as u8)
        .u8(m.claimed as u8)
        .u8(m.expired(now) as u8)
        .u64(m.sent_at)
        .u64(m.expires_at.unwrap_or(0))
}

/// MailList: `u8 n`, n đầu thư, mới trước.
pub fn list_body(mails: &[Mail], now: u64) -> Vec<u8> {
    mails
        .iter()
        .take(u8::MAX as usize)
        .fold(Writer::new().u8(mails.len().min(255) as u8), |w, m| {
            header(w, m, now)
        })
        .into_bytes()
}

/// MailNew: một đầu thư (thư vừa tới).
pub fn new_body(m: &Mail, now: u64) -> Vec<u8> {
    header(Writer::new(), m, now).into_bytes()
}

/// MailContent: `u64 mã, str tiêu đề, str nội dung, str người gửi, u8 đã nhận, u8 hết hạn, u64 Xu, u64 Xu khóa,
/// u64 Lượng, u8 n`, mỗi món như một món của Bag: `u32 mã, str tên, u16 số lượng, u8 khoá, u8 cấp cường hoá, u8 hệ,
/// u8 phẩm chất`.
pub fn content_body(cat: &Catalog, m: &Mail, now: u64) -> Vec<u8> {
    let w = Writer::new()
        .u64(m.id)
        .str(&m.title)
        .str(&m.body)
        .str(&m.sender)
        .u8(m.claimed as u8)
        .u8(m.expired(now) as u8)
        .u64(m.xu)
        .u64(m.xu_khoa)
        .u64(m.luong)
        .u8(m.items.len() as u8);
    m.items
        .iter()
        .fold(w, |w, it| {
            w.u32(it.item_id)
                .str(&cat.item_name(it.item_id))
                .u16(it.qty)
                .u8(it.locked as u8)
                .u8(it.plus)
                .u8(it.element)
                .u8(it.quality)
        })
        .into_bytes()
}

/// MailClaimed, MailDeleted: `u64 mã, u8 được (1) hay không (0)`.
pub fn result_body(id: u64, ok: bool) -> Vec<u8> {
    Writer::new().u64(id).u8(ok as u8).into_bytes()
}

/// MailUnread: `u8` 1 khi còn thư chưa đọc.
pub fn unread_body(any: bool) -> Vec<u8> {
    vec![any as u8]
}

/// Dựng gói client và đọc gói server của hòm thư (test, client thử); dùng qua `server::client`.
pub mod client {
    use super::*;

    /// MailOpen, MailClaim, MailDelete: `u64 mã thư`.
    pub fn mail_id(id: u64) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    /// Một đầu thư.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailHeader {
        pub id: u64,
        pub title: String,
        pub sender: String,
        pub read: bool,
        pub has_gift: bool,
        pub claimed: bool,
        pub expired: bool,
        pub sent_at: u64,
        pub expires_at: u64,
    }

    fn read_header(rd: &mut Reader) -> Option<MailHeader> {
        Some(MailHeader {
            id: rd.u64()?,
            title: rd.str()?,
            sender: rd.str()?,
            read: rd.u8()? != 0,
            has_gift: rd.u8()? != 0,
            claimed: rd.u8()? != 0,
            expired: rd.u8()? != 0,
            sent_at: rd.u64()?,
            expires_at: rd.u64()?,
        })
    }

    pub fn mail_list(payload: &[u8]) -> Option<Vec<MailHeader>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u8()?)
            .map(|_| read_header(&mut rd))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    pub fn mail_new(payload: &[u8]) -> Option<MailHeader> {
        let mut rd = Reader::new(payload);
        let h = read_header(&mut rd)?;
        rd.done().then_some(h)
    }

    /// Một món trong thư: `(mã, tên, số lượng, khoá)` và cấp cường hoá, hệ, phẩm chất.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailItemRow {
        pub item_id: u32,
        pub name: String,
        pub qty: u16,
        pub locked: bool,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailContent {
        pub id: u64,
        pub title: String,
        pub body: String,
        pub sender: String,
        pub claimed: bool,
        pub expired: bool,
        pub xu: u64,
        pub xu_khoa: u64,
        pub luong: u64,
        pub items: Vec<MailItemRow>,
    }

    pub fn mail_content(payload: &[u8]) -> Option<MailContent> {
        let mut rd = Reader::new(payload);
        let mut m = MailContent {
            id: rd.u64()?,
            title: rd.str()?,
            body: rd.str()?,
            sender: rd.str()?,
            claimed: rd.u8()? != 0,
            expired: rd.u8()? != 0,
            xu: rd.u64()?,
            xu_khoa: rd.u64()?,
            luong: rd.u64()?,
            items: Vec::new(),
        };
        for _ in 0..rd.u8()? {
            m.items.push(MailItemRow {
                item_id: rd.u32()?,
                name: rd.str()?,
                qty: rd.u16()?,
                locked: rd.u8()? != 0,
                plus: rd.u8()?,
                element: rd.u8()?,
                quality: rd.u8()?,
            });
        }
        rd.done().then_some(m)
    }

    /// MailClaimed, MailDeleted: `(mã thư, được hay không)`.
    pub fn mail_result(payload: &[u8]) -> Option<(u64, bool)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()?, rd.u8()? != 0);
        rd.done().then_some(v)
    }

    pub fn mail_unread(payload: &[u8]) -> Option<bool> {
        match payload {
            [v] => Some(*v != 0),
            _ => None,
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn gift(id: u64, xu_khoa: u64, items: Vec<MailItem>) -> Mail {
        Mail {
            id,
            title: format!("Thư {id}"),
            sender: SYSTEM.into(),
            xu_khoa,
            items,
            ..Default::default()
        }
    }

    fn full_bag(cat: &Catalog) -> Vec<BagItem> {
        (0..BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
                durability: cat.max_durability(3),
                ..Default::default()
            })
            .collect()
    }

    #[test]
    fn a_mail_is_claimed_whole_or_not_at_all() {
        let cat = Catalog::sample();
        let mut c = Character::default();
        let mut bag = full_bag(&cat);
        let sword = MailItem::grant(&cat, Grant::locked(3, 1));
        let mut mails = vec![gift(1, 5_000, vec![sword])];
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
        assert_eq!(r.notice.as_deref(), Some(FULL_BAG));
        assert!(r.claimed.is_empty() && !r.money_changed);
        assert_eq!(
            (c.xu_khoa, mails[0].claimed),
            (0, false),
            "không lấy cả tiền"
        );
        // Dọn một ô thì nhận được cả thư.
        bag.pop();
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
        assert_eq!((r.claimed.clone(), r.notice.clone()), (vec![1], None));
        assert_eq!(c.xu_khoa, 5_000);
        let last = bag.last().unwrap();
        assert_eq!((last.slot, last.item_id, last.locked), (41, 3, true));
        assert_eq!(r.bag, bag);
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
        assert_eq!(r.notice.as_deref(), Some("Thư này đã nhận quà rồi"));
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(9), 0);
        assert_eq!(r.notice.as_deref(), Some("Thư không tồn tại"));
    }

    #[test]
    fn money_only_mails_claim_with_a_full_bag() {
        let cat = Catalog::sample();
        let mut c = Character::default();
        let mut bag = full_bag(&cat);
        let mut mails = vec![Mail {
            id: 4,
            xu: 19_000,
            luong: 3,
            ..Default::default()
        }];
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(4), 0);
        assert_eq!(r.claimed, [4]);
        assert_eq!((c.xu, c.luong), (19_000, 3));
        assert_eq!(r.bag, r.bag_before);
    }

    #[test]
    fn claim_all_takes_what_fits_and_says_so() {
        let cat = Catalog::sample();
        let mut c = Character::default();
        let mut bag = full_bag(&cat);
        bag.pop();
        let potion = |n| MailItem::grant(&cat, Grant::locked(1, n));
        let sword = MailItem::grant(&cat, Grant::locked(3, 1));
        let mut mails = vec![
            gift(1, 100, vec![sword]),
            gift(2, 0, vec![sword, sword]),
            gift(3, 0, Vec::new()),
            gift(4, 50, vec![potion(5)]),
            Mail {
                expires_at: Some(10),
                ..gift(5, 999, Vec::new())
            },
        ];
        // Mới trước: thư 4 (bình, vào ô 41), thư 2 không đủ chỗ, thư 1 không còn chỗ; thư 3 không có quà; thư 5 hết hạn.
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
        assert_eq!(r.claimed, [4]);
        assert_eq!(
            r.notice.as_deref(),
            Some("Đã nhận quà của 1 thư, rương đã đầy")
        );
        assert_eq!(c.xu_khoa, 50);
        bag.retain(|b| b.slot < 38);
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
        assert_eq!(r.claimed, [2, 1]);
        assert_eq!(r.notice.as_deref(), Some("Đã nhận quà của 2 thư"));
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
        assert_eq!(r.notice.as_deref(), Some(NOTHING));
        let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(5), 10);
        assert_eq!(
            r.notice.as_deref(),
            Some("Thư đã hết hạn, không nhận quà được nữa")
        );
        assert!(mails[4].spent(10) && mails[2].spent(10) && mails[0].spent(10));
        assert!(!mails[4].spent(9), "chưa hết hạn thì còn quà");
        // Không thư nào vừa: chỉ câu túi đầy.
        let mut bag = full_bag(&cat);
        let mut more = vec![gift(7, 0, vec![sword])];
        let r = claim(&cat, &mut c, &mut bag, &mut more, Pick::All, 0);
        assert_eq!(r.notice.as_deref(), Some(FULL_BAG));
    }

    #[test]
    fn items_keep_their_durability_and_traits() {
        let cat = Catalog::sample();
        let mut bag = Vec::new();
        let worn = MailItem {
            item_id: 3,
            qty: 1,
            durability: 17,
            plus: 4,
            element: 2,
            quality: 3,
            ..Default::default()
        };
        assert!(add_items(
            &cat,
            &mut bag,
            &[worn, MailItem::grant(&cat, Grant::new(1, 3))]
        ));
        assert_eq!(
            (
                bag[0].durability,
                bag[0].plus,
                bag[0].element,
                bag[0].quality
            ),
            (17, 4, 2, 3)
        );
        assert_eq!((bag[1].item_id, bag[1].qty, bag[1].durability), (1, 3, 0));
    }

    #[test]
    fn long_texts_are_cut_and_keys_dedupe() {
        let mut book = MemoryMail::default();
        let m = NewMail {
            items: vec![MailItem::default(); 3],
            ..NewMail::system("ầ".repeat(150), "b")
        }
        .with_key("k");
        let sent = book.insert(7, m.clone(), 5).unwrap();
        assert_eq!(sent.title.chars().count(), TITLE_MAX);
        assert!(sent.items.is_empty(), "món số lượng 0 bị bỏ");
        assert_eq!(
            (sent.id, sent.sent_at, sent.sender.as_str()),
            (1, 5, SYSTEM)
        );
        assert_eq!(
            book.insert(7, m.clone(), 6),
            None,
            "cùng khoá: không gửi lại"
        );
        assert!(book.insert(8, m, 6).is_some(), "khoá tính theo người nhận");
    }

    #[test]
    fn packets_read_back() {
        let cat = Catalog::sample();
        let m = Mail {
            id: 6273,
            title: "Quà Alpha Test Ngày 1".into(),
            body: "Chào mừng Sứ Quân".into(),
            sender: SYSTEM.into(),
            sent_at: 1_000,
            expires_at: Some(2_000),
            xu_khoa: 1_000_000,
            items: vec![MailItem::grant(&cat, Grant::locked(7, 1))],
            ..Default::default()
        };
        let h = client::mail_new(&new_body(&m, 2_000)).unwrap();
        assert_eq!(
            (h.id, h.has_gift, h.claimed, h.read, h.expired, h.expires_at),
            (6273, true, false, false, true, 2_000)
        );
        assert_eq!(
            client::mail_list(&list_body(std::slice::from_ref(&m), 0)).unwrap()[0].id,
            6273
        );
        let c = client::mail_content(&content_body(&cat, &m, 0)).unwrap();
        assert_eq!(
            (c.xu_khoa, c.body.as_str()),
            (1_000_000, "Chào mừng Sứ Quân")
        );
        assert_eq!(
            (c.items[0].name.as_str(), c.items[0].qty, c.items[0].locked),
            ("Tăng Kinh Nghiệm", 1, true)
        );
        assert_eq!(client::mail_result(&result_body(9, true)), Some((9, true)));
        assert_eq!(client::mail_unread(&unread_body(true)), Some(true));
    }
}
