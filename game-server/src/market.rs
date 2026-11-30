//! Chợ trời, như Ngọc Nga của game gốc (docs/app/events/14-npc.md#ngọc-nga): người chơi đăng bán món trong túi lấy
//! Xu, người khác mua; tiền bán được và món hết hạn về hòm thư (`mail.rs`).
//!
//! Luật đo được trên game gốc [Đo CT1, NP1]:
//! - Phí đăng bán 1.000 Xu (không hoàn khi thu hồi), bán trong 24 giờ, phí chợ 5% trừ vào tiền bán được, giá cao
//!   nhất 100.000.000 Xu, giá là Xu và là giá cả lần đăng (không phải giá mỗi cái). Món đã khoá không đăng bán được
//!   ("Vật phẩm không thể rao bán!"). Danh sách 20 món mỗi trang, mới đăng trước.
//! - Mua: túi đầy thì "Rương đã đầy…", không mất Xu; mua được thì món vào túi **không khoá**. Người bán nhận thư của
//!   Hệ Thống "Chợ trời: đã bán vật phẩm" với tiền đã trừ phí chợ; đang online thì nhận "thư mới" ngay, Xu chỉ cộng
//!   khi nhận thư.
//! - Thu hồi trả món về túi ("Đã nhận lại vật phẩm …"). Gia hạn: 1.000 Xu, cộng 24 giờ vào hạn cũ.
//! - Chợ dùng được ở mọi bản đồ: nút Chợ trời của thanh công cụ mở thẳng, không qua Ngọc Nga (NPC 104, M1), cả xem,
//!   mua lẫn đăng bán. Ở đây cũng vậy: không cần đứng gần NPC nào; chỉ không mua bán khi đang trong trận.
//!
//! Đoán (chưa đo): giá thấp nhất 1.000 Xu (món rẻ nhất trong 592 món đúng 1.000; một trong hai số `a`, `b` của
//! `s2c/116`); phí chợ làm tròn xuống; mỗi người tối đa 20 món đang bán; món hết hạn về thư "Chợ trời: vật phẩm
//! hết hạn"; thu hồi lúc túi đầy thì món về thư (game gốc chưa thử); không mua được món của chính mình.
//!
//! **Mục**: game gốc có 9 mục theo loại đồ và giới tính (Vũ Khí, Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Nhẫn, Vật Phẩm
//! Khác, Đá Quý, Vật Dụng). Dữ liệu vật phẩm của bản làm lại không có giới tính, nên mục tính từ vật phẩm: ô trang bị
//! (vũ khí 0, nón 1, giày 2, áo 3, dây chuyền 4, nhẫn 5), đá (`stone > 0`) 7 Đá Quý, món dùng được (`use`, búa) 8 Vật
//! Dụng, còn lại 6 Vật Phẩm Khác. Số mục vẫn là 9 và các mục 0, 1, 3, 5–8 giữ số của game gốc; hai mục Nữ (2, 4)
//! thành Giày và Dây Chuyền (game gốc không có mục riêng cho hai ô này).

use sqlx::postgres::PgRow;
use sqlx::{PgConnection, Row};

use crate::mail::{self, Mail, MailItem, NewMail, FULL_BAG};
use crate::pg::{self, PgStore};
use crate::protocol::{Reader, Writer};
use crate::store::{BagItem, BoxFuture, Character, MemoryStore, Store, StoreError};
use crate::wallet::{self, amount_text, Currency};
use crate::world::{Catalog, EquipSlot};

/// Phí đăng bán và phí gia hạn (Xu).
pub const LIST_FEE: u64 = 1_000;
/// Một lần đăng (hay gia hạn) bán trong 24 giờ.
pub const LIST_MS: u64 = 24 * 3_600_000;
/// Phí chợ: phần trăm giá, trừ vào tiền người bán nhận.
pub const FEE_PERCENT: u64 = 5;
/// Giá thấp nhất [Đoán] và cao nhất [Đo] của một lần đăng.
pub const PRICE_MIN: u64 = 1_000;
pub const PRICE_MAX: u64 = 100_000_000;
/// Số món mỗi trang.
pub const PAGE_SIZE: usize = 20;
/// Mục "Đang bán" (món của chính mình), như mục -1 của game gốc.
pub const MINE: u8 = 255;
/// Số món đang bán tối đa mỗi người [Đoán].
pub const LISTINGS_MAX: usize = 20;
/// Luật bán, đúng chữ game gốc (`s2c/1192` loại 0).
pub const RULES: &str = "Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về hộp thư.";
/// Tên các mục (xem đầu file).
pub const CATEGORIES: [&str; 9] = [
    "Vũ Khí",
    "Nón",
    "Giày",
    "Giáp",
    "Dây Chuyền",
    "Nhẫn",
    "Vật Phẩm Khác",
    "Đá Quý",
    "Vật Dụng",
];
/// Món không còn trên chợ (đã bán, thu hồi, hết hạn, không có) [Đoán chữ].
pub const GONE: &str = "Vật phẩm không còn trên chợ";

/// Mục của vật phẩm (xem đầu file).
pub fn category_of(cat: &Catalog, item_id: u32) -> u8 {
    let Some(def) = cat.item(item_id) else {
        return 6;
    };
    if let Some(e) = &def.equip {
        return match e.slot {
            EquipSlot::Weapon => 0,
            EquipSlot::Hat => 1,
            EquipSlot::Shoes => 2,
            EquipSlot::Armor => 3,
            EquipSlot::Necklace => 4,
            EquipSlot::Ring => 5,
        };
    }
    if def.stone > 0 {
        7
    } else if def.use_effect.is_some() || def.repair {
        8
    } else {
        6
    }
}

/// Phí chợ của giá `price` (làm tròn xuống).
pub fn fee(price: u64) -> u64 {
    price * FEE_PERCENT / 100
}

/// Một món đang bán.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Listing {
    pub id: u64,
    pub seller_id: i64,
    /// Tên người bán lúc đăng.
    pub seller: String,
    pub category: u8,
    /// Món (luôn không khoá: món khoá không đăng được).
    pub item: MailItem,
    pub price: u64,
    pub listed_at: u64,
    pub expires_at: u64,
}

impl Listing {
    pub fn expired(&self, now: u64) -> bool {
        now >= self.expires_at
    }
}

/// Đăng bán `qty` món ở ô `slot` của túi với giá `price`: kiểm, trừ phí đăng bán, lấy món khỏi túi. `open` là số
/// món người này đang bán. Từ chối thì không đổi gì. Trả món đã lấy.
pub fn list_item(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    slot: u8,
    qty: u16,
    price: u64,
    open: usize,
) -> Result<MailItem, String> {
    if !(PRICE_MIN..=PRICE_MAX).contains(&price) {
        return Err(format!(
            "Giá bán phải từ {} tới {} Xu",
            amount_text(PRICE_MIN),
            amount_text(PRICE_MAX)
        ));
    }
    let Some(b) = bag.iter().find(|b| b.slot == slot).copied() else {
        return Err("Ô túi không có vật phẩm".into());
    };
    if qty == 0 || qty > b.qty {
        return Err("Không đủ số lượng để rao bán".into());
    }
    if b.locked || cat.item(b.item_id).is_none() {
        return Err("Vật phẩm không thể rao bán!".into());
    }
    if open >= LISTINGS_MAX {
        return Err(format!("Chỉ được rao bán tối đa {LISTINGS_MAX} vật phẩm"));
    }
    wallet::pay(c, Currency::Xu, LIST_FEE)?;
    crate::items::take_at(bag, slot, qty);
    Ok(MailItem::of_bag(&b, qty))
}

/// Mua món `l`: kiểm, trả Xu, thêm món vào túi (không khoá). Từ chối thì không đổi gì. Trả thư gửi người bán.
pub fn buy(
    cat: &Catalog,
    buyer: i64,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    l: &Listing,
    now: u64,
) -> Result<NewMail, String> {
    if l.seller_id == buyer {
        return Err("Không thể mua vật phẩm của chính mình".into());
    }
    if l.expired(now) {
        return Err(GONE.into());
    }
    let mut next = bag.clone();
    let item = MailItem {
        locked: false,
        ..l.item
    };
    if !mail::add_items(cat, &mut next, &[item]) {
        return Err(FULL_BAG.into());
    }
    wallet::pay(c, Currency::Xu, l.price)?;
    *bag = next;
    Ok(sale_mail(cat, l))
}

/// Thu hồi `l`: món về túi; túi không đủ chỗ thì trả thư mang món về hòm thư (`Some`).
pub fn cancel(cat: &Catalog, bag: &mut Vec<BagItem>, l: &Listing) -> Option<NewMail> {
    if mail::add_items(cat, bag, &[l.item]) {
        return None;
    }
    let name = cat.item_name(l.item.item_id);
    let mut m = NewMail::system(
        "Chợ trời: thu hồi vật phẩm",
        format!(
            "Rương đã đầy, {name} x{} thu hồi từ Chợ trời được gửi về hộp thư.",
            l.item.qty
        ),
    );
    m.items = vec![l.item];
    Some(m)
}

/// Gia hạn `l`: 1.000 Xu, cộng 24 giờ vào hạn cũ (NP1). Món đã hết hạn thì không gia hạn được.
pub fn extend(c: &mut Character, l: &mut Listing, now: u64) -> Result<(), String> {
    if l.expired(now) {
        return Err(GONE.into());
    }
    wallet::pay(c, Currency::Xu, LIST_FEE)?;
    l.expires_at += LIST_MS;
    Ok(())
}

/// Thư tiền bán được, đúng chữ game gốc (NP1): "Thú cưng Slime x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu,
/// thực nhận 19.000 Xu."
pub fn sale_mail(cat: &Catalog, l: &Listing) -> NewMail {
    let f = fee(l.price);
    let mut m = NewMail::system(
        "Chợ trời: đã bán vật phẩm",
        format!(
            "{} x{} đã bán được {} Xu. Phí chợ {FEE_PERCENT}%: {} Xu, thực nhận {} Xu.",
            cat.item_name(l.item.item_id),
            l.item.qty,
            amount_text(l.price),
            amount_text(f),
            amount_text(l.price - f)
        ),
    );
    m.xu = l.price - f;
    m
}

/// Thư trả món hết hạn [Đoán: game gốc chưa đo chữ].
pub fn expired_mail(cat: &Catalog, l: &Listing) -> NewMail {
    let mut m = NewMail::system(
        "Chợ trời: vật phẩm hết hạn",
        format!(
            "{} x{} không bán được trong 24 giờ, vật phẩm được gửi trả về hộp thư.",
            cat.item_name(l.item.item_id),
            l.item.qty
        ),
    );
    m.items = vec![l.item];
    m
}

/// Một trang của chợ.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Page {
    pub category: u8,
    pub pages: u16,
    pub page: u16,
    pub rows: Vec<Listing>,
}

impl Page {
    /// Trang `page` (từ 1, ngoài khoảng thì về trang gần nhất) trong `total` món.
    fn bounds(total: usize, page: u16) -> (u16, u16, usize) {
        let pages = total.div_ceil(PAGE_SIZE).clamp(1, u16::MAX as usize) as u16;
        let page = page.clamp(1, pages);
        (pages, page, (page as usize - 1) * PAGE_SIZE)
    }
}

/// Một lần đổi túi, tiền của người đang thao tác (đăng bán, mua, thu hồi, gia hạn).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Trade {
    pub listing: Listing,
    pub bag_before: Vec<BagItem>,
    pub bag: Vec<BagItem>,
    pub money_changed: bool,
    /// Thư vừa gửi và người nhận: người bán khi mua; chính mình khi thu hồi lúc túi đầy.
    pub mail: Option<(i64, Mail)>,
}

/// Lời từ chối (gửi Notice), hay việc đã làm.
pub type Done = Result<Trade, String>;

/// Chợ trời trong `Store`. Mọi việc đổi túi, tiền chạy trong một transaction với khoá dòng nhân vật rồi khoá dòng món
/// (thứ tự này ở mọi đường), nên một món không bán được hai lần.
pub trait MarketStore: Send + Sync {
    /// Số món đang bán (chưa hết hạn) mỗi mục.
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>>;
    /// Trang `page` của mục `category` (`MINE`: món đang bán của `viewer`, kể cả món vừa hết hạn chưa trả về).
    fn market_page(
        &self,
        category: u8,
        viewer: i64,
        page: u16,
        now: u64,
    ) -> BoxFuture<'_, Result<Page, StoreError>>;
    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    fn market_extend(
        &self,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Done, StoreError>>;
    /// Món quá hạn: thôi bán, gửi thư trả món cho người bán. Trả các thư đã gửi `(người nhận, thư)`.
    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>>;
}

// ---------------------------------------------------------------------------------------------------------------
// Trong bộ nhớ: chỉ giữ món đang bán.

#[derive(Default)]
pub struct MemoryMarket {
    last_id: u64,
    open: Vec<Listing>,
}

impl MemoryMarket {
    fn find(&self, id: u64) -> Option<usize> {
        self.open.iter().position(|l| l.id == id)
    }
}

impl MemoryStore {
    /// Chạy `f` với người chơi `id` (khoá như `update_player`) và chợ; `f` trả lời từ chối hay việc đã làm. Chỉ ghi
    /// túi, tiền khi `f` làm được.
    async fn trade<'a, F>(&'a self, id: i64, f: F) -> Result<Done, StoreError>
    where
        F: FnOnce(&mut Character, &mut Vec<BagItem>, &mut MemoryMarket) -> Done + Send + 'a,
    {
        let mut out = Err(String::new());
        self.update_player(
            id,
            Box::new(|p| {
                let mut m = self.market.lock().unwrap();
                let (mut c, mut bag) = (p.character.clone(), p.bag.clone());
                out = f(&mut c, &mut bag, &mut m);
                if out.is_ok() {
                    (p.character, p.bag) = (c, bag);
                }
            }),
        )
        .await?;
        Ok(out)
    }
}

impl MarketStore for MemoryStore {
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>> {
        let mut n = [0u32; 9];
        for l in self.market.lock().unwrap().open.iter() {
            if !l.expired(now) {
                n[l.category.min(8) as usize] += 1;
            }
        }
        Box::pin(async move { Ok(n) })
    }

    fn market_page(
        &self,
        category: u8,
        viewer: i64,
        page: u16,
        now: u64,
    ) -> BoxFuture<'_, Result<Page, StoreError>> {
        let m = self.market.lock().unwrap();
        let mut all: Vec<&Listing> = m
            .open
            .iter()
            .filter(|l| match category {
                MINE => l.seller_id == viewer,
                c => l.category == c && !l.expired(now),
            })
            .collect();
        all.sort_by_key(|l| std::cmp::Reverse(l.id));
        let (pages, page, skip) = Page::bounds(all.len(), page);
        let rows = all
            .into_iter()
            .skip(skip)
            .take(PAGE_SIZE)
            .cloned()
            .collect();
        let p = Page {
            category,
            pages,
            page,
            rows,
        };
        Box::pin(async move { Ok(p) })
    }

    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let open = m.open.iter().filter(|l| l.seller_id == seller).count();
            let bag_before = bag.clone();
            let item = list_item(cat, c, bag, slot, qty, price, open)?;
            m.last_id += 1;
            let l = Listing {
                id: m.last_id,
                seller_id: seller,
                seller: c.name.clone(),
                category: category_of(cat, item.item_id),
                item,
                price,
                listed_at: now,
                expires_at: now + LIST_MS,
            };
            m.open.push(l.clone());
            Ok(Trade {
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: true,
                mail: None,
            })
        }))
    }

    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(buyer, move |c, bag, m| {
            let i = m.find(id).ok_or(GONE)?;
            let l = m.open[i].clone();
            let bag_before = bag.clone();
            let note = buy(cat, buyer, c, bag, &l, now)?;
            m.open.remove(i);
            let sent = self.mail.lock().unwrap().insert(l.seller_id, note, now);
            Ok(Trade {
                mail: sent.map(|s| (l.seller_id, s)),
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: true,
            })
        }))
    }

    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |_, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = m.open.remove(i.ok_or(GONE)?);
            let bag_before = bag.clone();
            let back = cancel(cat, bag, &l);
            let sent = back.and_then(|note| self.mail.lock().unwrap().insert(seller, note, now));
            Ok(Trade {
                mail: sent.map(|s| (seller, s)),
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: false,
            })
        }))
    }

    fn market_extend(
        &self,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = &mut m.open[i.ok_or(GONE)?];
            extend(c, l, now)?;
            Ok(Trade {
                listing: l.clone(),
                bag_before: bag.clone(),
                bag: bag.clone(),
                money_changed: true,
                mail: None,
            })
        }))
    }

    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>> {
        let mut m = self.market.lock().unwrap();
        let (gone, open): (Vec<Listing>, Vec<Listing>) =
            m.open.drain(..).partition(|l| l.expired(now));
        m.open = open;
        let mut book = self.mail.lock().unwrap();
        let sent: Vec<(i64, Mail)> = gone
            .iter()
            .filter_map(|l| {
                let s = book.insert(l.seller_id, expired_mail(cat, l), now)?;
                Some((l.seller_id, s))
            })
            .collect();
        Box::pin(async move { Ok(sent) })
    }
}

// ---------------------------------------------------------------------------------------------------------------
// PostgreSQL (migration 0014).

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

const LISTING_COLUMNS: &str =
    "id, seller_id, seller_name, category, item_id, qty, durability, plus, element, \
     quality, price, listed_at, expires_at";

fn listing_row(r: &PgRow) -> Listing {
    Listing {
        id: r.get::<i64, _>("id") as u64,
        seller_id: r.get("seller_id"),
        seller: r.get("seller_name"),
        category: r.get::<i16, _>("category") as u8,
        item: MailItem {
            item_id: r.get::<i32, _>("item_id") as u32,
            qty: r.get::<i32, _>("qty").clamp(0, u16::MAX as i32) as u16,
            durability: r.get::<i32, _>("durability").max(0) as u32,
            locked: false,
            plus: r.get::<i16, _>("plus") as u8,
            element: r.get::<i16, _>("element") as u8,
            quality: r.get::<i16, _>("quality") as u8,
        },
        price: r.get::<i64, _>("price").max(0) as u64,
        listed_at: r.get::<i64, _>("listed_at").max(0) as u64,
        expires_at: r.get::<i64, _>("expires_at").max(0) as u64,
    }
}

/// Khoá món `id` đang bán (`FOR UPDATE`); đã bán, thu hồi, hết hạn hay không có thì `None`. Người mua khác đang
/// giữ khoá thì chờ; họ mua xong thì dòng không còn `status = 0` nữa.
async fn lock_listing(db_: &mut PgConnection, id: u64) -> Result<Option<Listing>, StoreError> {
    let row = sqlx::query(&format!(
        "SELECT {LISTING_COLUMNS} FROM market_listings WHERE id = $1 AND status = 0 FOR UPDATE"
    ))
    .bind(big(id))
    .fetch_optional(db_)
    .await
    .map_err(db)?;
    Ok(row.as_ref().map(listing_row))
}

async fn close(
    db_: &mut PgConnection,
    id: u64,
    status: i16,
    buyer: Option<i64>,
    now: u64,
) -> Result<(), StoreError> {
    sqlx::query(
        "UPDATE market_listings SET status = $2, buyer_id = $3, closed_at = $4 WHERE id = $1",
    )
    .bind(big(id))
    .bind(status)
    .bind(buyer)
    .bind(big(now))
    .execute(db_)
    .await
    .map_err(db)?;
    Ok(())
}

impl MarketStore for PgStore {
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT category, count(*) AS n FROM market_listings
                 WHERE status = 0 AND expires_at > $1 GROUP BY category",
            )
            .bind(big(now))
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            let mut n = [0u32; 9];
            for r in rows {
                let c = (r.get::<i16, _>("category").clamp(0, 8)) as usize;
                n[c] = r.get::<i64, _>("n").clamp(0, u32::MAX as i64) as u32;
            }
            Ok(n)
        })
    }

    fn market_page(
        &self,
        category: u8,
        viewer: i64,
        page: u16,
        now: u64,
    ) -> BoxFuture<'_, Result<Page, StoreError>> {
        Box::pin(async move {
            // Đang bán: mọi món của mình còn `status = 0`; mục thường: chưa hết hạn.
            let mine = category == MINE;
            let (filter, key) = if mine {
                ("seller_id = $1", viewer)
            } else {
                ("category = $1 AND expires_at > $2", category as i64)
            };
            let count_sql =
                format!("SELECT count(*) FROM market_listings WHERE status = 0 AND {filter}");
            let mut count = sqlx::query_scalar::<_, i64>(&count_sql).bind(key);
            if !mine {
                count = count.bind(big(now));
            }
            let total = count.fetch_one(self.pool()).await.map_err(db)?;
            let (pages, page, skip) = Page::bounds(total.max(0) as usize, page);
            let rows_sql = format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE status = 0 AND {filter}
                 ORDER BY id DESC LIMIT {PAGE_SIZE} OFFSET {skip}"
            );
            let mut q = sqlx::query(&rows_sql).bind(key);
            if !mine {
                q = q.bind(big(now));
            }
            let rows = q.fetch_all(self.pool()).await.map_err(db)?;
            Ok(Page {
                category,
                pages,
                page,
                rows: rows.iter().map(listing_row).collect(),
            })
        })
    }

    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, seller).await?;
            let mut bag = pg::bag_rows(&mut tx, seller).await?;
            let open: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM market_listings WHERE seller_id = $1 AND status = 0",
            )
            .bind(seller)
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            let bag_before = bag.clone();
            let item = match list_item(cat, &mut c, &mut bag, slot, qty, price, open as usize) {
                Ok(item) => item,
                Err(e) => return Ok(Err(e)),
            };
            let mut l = Listing {
                id: 0,
                seller_id: seller,
                seller: c.name.clone(),
                category: category_of(cat, item.item_id),
                item,
                price,
                listed_at: now,
                expires_at: now + LIST_MS,
            };
            let id: i64 = sqlx::query_scalar(
                "INSERT INTO market_listings (seller_id, seller_name, category, item_id, qty, durability, plus,
                     element, quality, price, listed_at, expires_at)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12) RETURNING id",
            )
            .bind(seller)
            .bind(&l.seller)
            .bind(l.category as i16)
            .bind(item.item_id.min(i32::MAX as u32) as i32)
            .bind(item.qty as i32)
            .bind(item.durability.min(i32::MAX as u32) as i32)
            .bind(item.plus as i16)
            .bind(item.element as i16)
            .bind(item.quality as i16)
            .bind(big(price))
            .bind(big(now))
            .bind(big(l.expires_at))
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            l.id = id as u64;
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                listing: l,
                bag_before,
                bag,
                money_changed: true,
                mail: None,
            }))
        })
    }

    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, buyer).await?;
            let mut bag = pg::bag_rows(&mut tx, buyer).await?;
            let Some(l) = lock_listing(&mut tx, id).await? else {
                return Ok(Err(GONE.into()));
            };
            let bag_before = bag.clone();
            let note = match buy(cat, buyer, &mut c, &mut bag, &l, now) {
                Ok(n) => n,
                Err(e) => return Ok(Err(e)),
            };
            close(&mut tx, id, 1, Some(buyer), now).await?;
            let sent = mail::insert_mail(&mut tx, l.seller_id, note, now).await?;
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                mail: sent.map(|s| (l.seller_id, s)),
                listing: l,
                bag_before,
                bag,
                money_changed: true,
            }))
        })
    }

    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let c = mail::lock_purse(&mut tx, seller).await?;
            let mut bag = pg::bag_rows(&mut tx, seller).await?;
            let Some(l) = lock_listing(&mut tx, id)
                .await?
                .filter(|l| l.seller_id == seller)
            else {
                return Ok(Err(GONE.into()));
            };
            let bag_before = bag.clone();
            close(&mut tx, id, 2, None, now).await?;
            let sent = match cancel(cat, &mut bag, &l) {
                Some(note) => mail::insert_mail(&mut tx, seller, note, now).await?,
                None => None,
            };
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                mail: sent.map(|s| (seller, s)),
                listing: l,
                bag_before,
                bag,
                money_changed: false,
            }))
        })
    }

    fn market_extend(
        &self,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, seller).await?;
            let Some(mut l) = lock_listing(&mut tx, id)
                .await?
                .filter(|l| l.seller_id == seller)
            else {
                return Ok(Err(GONE.into()));
            };
            if let Err(e) = extend(&mut c, &mut l, now) {
                return Ok(Err(e));
            }
            sqlx::query("UPDATE market_listings SET expires_at = $2 WHERE id = $1")
                .bind(big(id))
                .bind(big(l.expires_at))
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            let bag = pg::bag_rows(&mut tx, seller).await?;
            mail::save_purse(&mut tx, &c, &bag, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                listing: l,
                bag_before: bag.clone(),
                bag,
                money_changed: true,
                mail: None,
            }))
        })
    }

    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>> {
        Box::pin(async move {
            const BATCH: i64 = 100;
            let mut sent = Vec::new();
            loop {
                let mut tx = self.pool().begin().await.map_err(db)?;
                // SKIP LOCKED: món đang có người mua (hay thu hồi) thì để lần sau, không chờ.
                let rows = sqlx::query(&format!(
                    "SELECT {LISTING_COLUMNS} FROM market_listings WHERE status = 0 AND expires_at <= $1
                     ORDER BY id LIMIT $2 FOR UPDATE SKIP LOCKED"
                ))
                .bind(big(now))
                .bind(BATCH)
                .fetch_all(&mut *tx)
                .await
                .map_err(db)?;
                let mut batch = Vec::new();
                for l in rows.iter().map(listing_row) {
                    close(&mut tx, l.id, 3, None, now).await?;
                    if let Some(m) =
                        mail::insert_mail(&mut tx, l.seller_id, expired_mail(cat, &l), now).await?
                    {
                        batch.push((l.seller_id, m));
                    }
                }
                tx.commit().await.map_err(db)?;
                sent.extend(batch);
                if (rows.len() as i64) < BATCH {
                    return Ok(sent);
                }
            }
        })
    }
}

// ---------------------------------------------------------------------------------------------------------------
// Gói tin (90–99, README.md).

/// MarketInfo: `u8 n (9), n × {u8 mục, str tên, u32 số món}, str luật, u64 phí đăng bán, u16 số giờ bán, u8 phí chợ
/// (%), u64 giá thấp nhất, u64 giá cao nhất, u8 số món đang bán tối đa`. Như `s2c/116` của game gốc.
pub fn info_body(counts: &[u32; 9]) -> Vec<u8> {
    let w = Writer::new().u8(CATEGORIES.len() as u8);
    CATEGORIES
        .iter()
        .enumerate()
        .fold(w, |w, (i, name)| w.u8(i as u8).str(name).u32(counts[i]))
        .str(RULES)
        .u64(LIST_FEE)
        .u16((LIST_MS / 3_600_000) as u16)
        .u8(FEE_PERCENT as u8)
        .u64(PRICE_MIN)
        .u64(PRICE_MAX)
        .u8(LISTINGS_MAX as u8)
        .into_bytes()
}

/// Tên mục (`MINE`: "Đang bán").
pub fn category_name(category: u8) -> &'static str {
    match category {
        MINE => "Đang bán",
        c => CATEGORIES.get(c as usize).copied().unwrap_or(""),
    }
}

/// MarketPage: `u8 mục (255 Đang bán), str tên mục, u16 số trang, u16 trang, u8 n`; mỗi món: `u64 mã tin, u32 mã
/// vật phẩm, str tên, str người bán, u16 số lượng, u8 cấp cường hoá, u8 hệ, u8 phẩm chất, u32 độ bền, u32 độ bền tối
/// đa (0: không có độ bền), u64 giá (Xu, cả lần đăng), u64 hết hạn lúc (ms Unix)`.
pub fn page_body(cat: &Catalog, p: &Page) -> Vec<u8> {
    let w = Writer::new()
        .u8(p.category)
        .str(category_name(p.category))
        .u16(p.pages)
        .u16(p.page)
        .u8(p.rows.len() as u8);
    p.rows
        .iter()
        .fold(w, |w, l| {
            w.u64(l.id)
                .u32(l.item.item_id)
                .str(&cat.item_name(l.item.item_id))
                .str(&l.seller)
                .u16(l.item.qty)
                .u8(l.item.plus)
                .u8(l.item.element)
                .u8(l.item.quality)
                .u32(l.item.durability)
                .u32(cat.max_durability(l.item.item_id))
                .u64(l.price)
                .u64(l.expires_at)
        })
        .into_bytes()
}

/// MarketListed: `u64 mã tin, u8 ô túi, u16 số lượng` (như `s2c/112`).
pub fn listed_body(id: u64, slot: u8, qty: u16) -> Vec<u8> {
    Writer::new().u64(id).u8(slot).u16(qty).into_bytes()
}

/// MarketBought, MarketCancelled: `u64 mã tin` (như `s2c/115`, `s2c/113`).
pub fn id_body(id: u64) -> Vec<u8> {
    id.to_be_bytes().to_vec()
}

/// Dựng gói client và đọc gói server của Chợ trời (test, client thử); dùng qua `server::client`.
pub mod client {
    use super::*;

    /// MarketPage: `u8 mục (255 Đang bán), u16 trang (từ 1)`.
    pub fn market_page_of(category: u8, page: u16) -> Vec<u8> {
        Writer::new().u8(category).u16(page).into_bytes()
    }

    /// MarketSell: `u8 ô túi, u16 số lượng, u64 giá`.
    pub fn market_sell(slot: u8, qty: u16, price: u64) -> Vec<u8> {
        Writer::new().u8(slot).u16(qty).u64(price).into_bytes()
    }

    /// MarketBuy, MarketCancel, MarketExtend: `u64 mã tin`.
    pub fn listing_id(id: u64) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MarketInfo {
        pub categories: Vec<(u8, String, u32)>,
        pub rules: String,
        pub fee: u64,
        pub hours: u16,
        pub percent: u8,
        pub min_price: u64,
        pub max_price: u64,
        pub per_seller: u8,
    }

    pub fn market_info(payload: &[u8]) -> Option<MarketInfo> {
        let mut rd = Reader::new(payload);
        let categories = (0..rd.u8()?)
            .map(|_| Some((rd.u8()?, rd.str()?, rd.u32()?)))
            .collect::<Option<Vec<_>>>()?;
        let info = MarketInfo {
            categories,
            rules: rd.str()?,
            fee: rd.u64()?,
            hours: rd.u16()?,
            percent: rd.u8()?,
            min_price: rd.u64()?,
            max_price: rd.u64()?,
            per_seller: rd.u8()?,
        };
        rd.done().then_some(info)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ListingRow {
        pub id: u64,
        pub item_id: u32,
        pub name: String,
        pub seller: String,
        pub qty: u16,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
        pub durability: u32,
        pub max_durability: u32,
        pub price: u64,
        pub expires_at: u64,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MarketPage {
        pub category: u8,
        pub name: String,
        pub pages: u16,
        pub page: u16,
        pub rows: Vec<ListingRow>,
    }

    pub fn market_page(payload: &[u8]) -> Option<MarketPage> {
        let mut rd = Reader::new(payload);
        let mut p = MarketPage {
            category: rd.u8()?,
            name: rd.str()?,
            pages: rd.u16()?,
            page: rd.u16()?,
            rows: Vec::new(),
        };
        for _ in 0..rd.u8()? {
            p.rows.push(ListingRow {
                id: rd.u64()?,
                item_id: rd.u32()?,
                name: rd.str()?,
                seller: rd.str()?,
                qty: rd.u16()?,
                plus: rd.u8()?,
                element: rd.u8()?,
                quality: rd.u8()?,
                durability: rd.u32()?,
                max_durability: rd.u32()?,
                price: rd.u64()?,
                expires_at: rd.u64()?,
            });
        }
        rd.done().then_some(p)
    }

    /// MarketListed: `(mã tin, ô túi, số lượng)`.
    pub fn market_listed(payload: &[u8]) -> Option<(u64, u8, u16)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()?, rd.u8()?, rd.u16()?);
        rd.done().then_some(v)
    }

    /// MarketBought, MarketCancelled: mã tin.
    pub fn market_id(payload: &[u8]) -> Option<u64> {
        let mut rd = Reader::new(payload);
        let v = rd.u64()?;
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn seller() -> (Character, Vec<BagItem>) {
        let c = Character {
            id: 1,
            name: "Người Bán".into(),
            xu: 1_500,
            ..Default::default()
        };
        let bag = vec![
            BagItem {
                slot: 0,
                item_id: 1,
                qty: 10,
                ..Default::default()
            },
            BagItem {
                slot: 2,
                item_id: 3,
                qty: 1,
                durability: 33,
                plus: 2,
                ..Default::default()
            },
            BagItem {
                slot: 3,
                item_id: 4,
                qty: 1,
                durability: 60,
                locked: true,
                ..Default::default()
            },
        ];
        (c, bag)
    }

    #[test]
    fn categories_follow_the_item_data() {
        let cat = Catalog::sample();
        assert_eq!(category_of(&cat, 3), 0, "Kiếm gỗ: vũ khí");
        assert_eq!(category_of(&cat, 4), 3, "Áo vải: giáp");
        assert_eq!(category_of(&cat, 5), 1, "Nón lá");
        assert_eq!(category_of(&cat, 1), 8, "bình máu: vật dụng");
        assert_eq!(category_of(&cat, 999), 6, "không có trong dữ liệu");
        let real = Catalog::builtin();
        assert_eq!(category_of(&real, 415), 7, "Đá cấp 5: đá quý");
        assert_eq!(category_of(&real, 10002), 8, "Búa Sửa Chữa: vật dụng");
        assert_eq!(fee(20_000), 1_000);
        assert_eq!(fee(1_999), 99);
    }

    #[test]
    fn listing_checks_everything_before_taking_anything() {
        let cat = Catalog::sample();
        let (mut c, mut bag) = seller();
        let (c0, bag0) = (c.clone(), bag.clone());
        let mut try_list = |slot, qty, price, open| {
            let r = list_item(&cat, &mut c, &mut bag, slot, qty, price, open);
            r.map(|i| (i.item_id, i.qty))
        };
        assert_eq!(
            try_list(0, 1, 999, 0),
            Err("Giá bán phải từ 1.000 tới 100.000.000 Xu".into())
        );
        assert!(try_list(0, 1, PRICE_MAX + 1, 0).is_err());
        assert_eq!(
            try_list(1, 1, 5_000, 0),
            Err("Ô túi không có vật phẩm".into())
        );
        assert!(try_list(0, 11, 5_000, 0).is_err());
        assert_eq!(
            try_list(3, 1, 5_000, 0),
            Err("Vật phẩm không thể rao bán!".into())
        );
        assert!(try_list(0, 1, 5_000, LISTINGS_MAX).is_err());
        assert_eq!(
            (c.clone(), bag.clone()),
            (c0, bag0),
            "từ chối thì không đổi gì"
        );
        let item = list_item(&cat, &mut c, &mut bag, 0, 4, 5_000, 0).unwrap();
        assert_eq!((item.item_id, item.qty, c.xu), (1, 4, 500));
        assert_eq!(bag[0].qty, 6);
        let sword = list_item(&cat, &mut c, &mut bag, 2, 1, 9_000, 1);
        assert_eq!(sword, Err("Không đủ Xu để thực hiện".into()));
        c.xu = 1_000;
        let sword = list_item(&cat, &mut c, &mut bag, 2, 1, 9_000, 1).unwrap();
        assert_eq!((sword.durability, sword.plus, c.xu), (33, 2, 0));
        assert!(bag.iter().all(|b| b.slot != 2));
    }

    #[test]
    fn buying_pays_unlocks_and_mails_the_seller() {
        let cat = Catalog::sample();
        let l = Listing {
            id: 7,
            seller_id: 1,
            seller: "Người Bán".into(),
            category: 0,
            item: MailItem {
                item_id: 3,
                qty: 1,
                durability: 33,
                plus: 2,
                ..Default::default()
            },
            price: 20_000,
            listed_at: 0,
            expires_at: LIST_MS,
        };
        let mut c = Character {
            id: 2,
            xu: 25_000,
            ..Default::default()
        };
        let mut bag = Vec::new();
        assert_eq!(
            buy(&cat, 1, &mut c, &mut bag, &l, 0),
            Err("Không thể mua vật phẩm của chính mình".into())
        );
        assert_eq!(
            buy(&cat, 2, &mut c, &mut bag, &l, LIST_MS),
            Err(GONE.into())
        );
        let note = buy(&cat, 2, &mut c, &mut bag, &l, 1).unwrap();
        assert_eq!(c.xu, 5_000);
        assert_eq!(
            (
                bag[0].item_id,
                bag[0].durability,
                bag[0].plus,
                bag[0].locked
            ),
            (3, 33, 2, false)
        );
        assert_eq!(note.title, "Chợ trời: đã bán vật phẩm");
        assert_eq!(
            note.body,
            "Kiếm gỗ x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu."
        );
        assert_eq!((note.xu, note.sender.as_str()), (19_000, mail::SYSTEM));
        // Thiếu Xu: không đổi gì.
        let before = bag.clone();
        assert_eq!(
            buy(&cat, 2, &mut c, &mut bag, &l, 1),
            Err("Không đủ Xu để thực hiện".into())
        );
        assert_eq!(bag, before);
        let mut l2 = l.clone();
        assert!(extend(&mut c, &mut l2, 1).is_ok());
        assert_eq!((l2.expires_at, c.xu), (2 * LIST_MS, 4_000));
    }

    #[test]
    fn pages_clamp_to_what_exists() {
        assert_eq!(Page::bounds(0, 5), (1, 1, 0));
        assert_eq!(Page::bounds(41, 3), (3, 3, 40));
        assert_eq!(Page::bounds(41, 9), (3, 3, 40));
        assert_eq!(Page::bounds(20, 0), (1, 1, 0));
    }

    #[test]
    fn packets_read_back() {
        let cat = Catalog::sample();
        let info = client::market_info(&info_body(&[1, 0, 0, 2, 0, 0, 0, 0, 5])).unwrap();
        assert_eq!(info.categories.len(), 9);
        assert_eq!(info.categories[8], (8, "Vật Dụng".into(), 5));
        assert_eq!((info.fee, info.hours, info.percent), (1_000, 24, 5));
        assert_eq!(info.max_price, 100_000_000);
        let p = Page {
            category: MINE,
            pages: 1,
            page: 1,
            rows: vec![Listing {
                id: 3,
                seller: "An".into(),
                item: MailItem {
                    item_id: 3,
                    qty: 1,
                    durability: 50,
                    ..Default::default()
                },
                price: 9_000,
                expires_at: 77,
                ..Default::default()
            }],
        };
        let got = client::market_page(&page_body(&cat, &p)).unwrap();
        assert_eq!((got.category, got.name.as_str()), (MINE, "Đang bán"));
        let r = &got.rows[0];
        assert_eq!(
            (
                r.id,
                r.name.as_str(),
                r.durability,
                r.max_durability,
                r.price
            ),
            (3, "Kiếm gỗ", 50, 60, 9_000)
        );
        assert_eq!(
            client::market_listed(&listed_body(3, 2, 1)),
            Some((3, 2, 1))
        );
        assert_eq!(client::market_id(&id_body(3)), Some(3));
    }
}
