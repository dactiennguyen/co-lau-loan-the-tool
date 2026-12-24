//! Ghi giao dịch ủng hộ và gửi thư cảm ơn (docs/rules/donate.md#ghi-nhận), dùng chung cho webhook (`crates/public`) và
//! trang quản trị (`crates/admin`). Luật thuần: `game_core::donate`.
//!
//! Thứ tự an toàn khi dừng giữa chừng hay webhook báo lại: ghi dòng (mã giao dịch không trùng) → gửi Kim → đổi dòng thành
//! `credited`. Gửi Kim qua thư (`via_mail`): thư cảm ơn (khoá chống trùng `donate:<mã>` theo nhân vật) → thư các mốc tích
//! luỹ vừa vượt (khoá `donate_ms:<kỳ>:<mốc>`) → đổi dòng. Cộng thẳng (mặc định): thư mốc → cộng Kim và đổi dòng trong một
//! transaction. Thưởng mã giới thiệu (`referral.rs`) gửi trước cả hai. Dòng còn `processing`/`failed` thì gửi lại cho đúng nhân vật đã ghi, không thêm Kim lần hai.

use game_core::donate::{
    self, memo, BankTx, DonateRules, Donation, DonationStatus, Quote, Recipient, DESCRIPTION_MAX,
    NOTE_MAX, TX_ID_MAX,
};
use game_core::wallet::Currency;
use game_protocol::s2c;
use game_storage::{DonationSet, MilestoneGrant, NewDonation, StoreError, WalletCredit};

use crate::packets::quests::notice_body;

use crate::Shared;

/// Một lúc chỉ một giao dịch được tính Kim và gửi quà (webhook, quản trị viên gán tay, gửi lại). Đợt chỉ thưởng lần đầu
/// và mốc tích luỹ đọc các giao dịch đã ghi của tài khoản: hai giao dịch cùng tài khoản chạy song song sẽ cùng thấy tổng
/// cũ (cả hai ăn đợt lần đầu, hay không ai vượt mốc). Ủng hộ ít, giữ một khoá chung là đủ.
static GATE: tokio::sync::Mutex<()> = tokio::sync::Mutex::const_new(());

/// Giữ khoá [`GATE`]; [`credit`] và [`quote_for`] đòi có nó.
pub struct Gate(#[allow(dead_code)] tokio::sync::MutexGuard<'static, ()>);

/// Chờ tới lượt tính và gửi quà một giao dịch.
pub async fn gate() -> Gate {
    Gate(GATE.lock().await)
}

/// Người nhận theo nội dung chuyển khoản: đúng một tài khoản có tên (bỏ `_`) khớp.
async fn recipient(
    shared: &Shared,
    template: &str,
    description: &str,
) -> Result<Recipient, StoreError> {
    let Some(name) = memo::Template::parse(template).and_then(|t| t.capture(description)) else {
        return Ok(Recipient::None);
    };
    let found = shared.store.donation_accounts(&name).await?;
    Ok(match found.as_slice() {
        [(username, Some(id))] => Recipient::Character {
            username: username.clone(),
            id: *id,
        },
        [(username, None)] => Recipient::NoCharacter {
            username: username.clone(),
        },
        // Không có, hay nhiều tài khoản cùng khớp sau khi bỏ `_` (quản trị viên chọn tay).
        _ => Recipient::None,
    })
}

/// Các đợt chỉ thưởng lần đầu (`first_only`) đang chạy lúc `at` mà tài khoản `username` đã ủng hộ trong đợt, từ đầu đợt
/// tới trước `until`, cho `donate::quote`. Webhook xét tới `at` (tính cả giao dịch cùng mili giây trong một lô); gán tay
/// xét cả đợt, vì giao dịch muộn hơn của tài khoản có thể đã nhận đợt rồi.
async fn used_promos(
    shared: &Shared,
    r: &DonateRules,
    username: Option<&str>,
    at: u64,
    until: u64,
) -> Result<Vec<usize>, StoreError> {
    let Some(username) = username else {
        return Ok(Vec::new());
    };
    let mut used = Vec::new();
    for i in donate::first_only_promos(r, at) {
        let p = &r.promos[i];
        // Dòng đang xét chưa ghi (webhook) hay chưa ở trạng thái gửi quà (gán tay), nên không tự đếm mình.
        if shared.store.donation_had(username, p.start, until).await? {
            used.push(i);
        }
    }
    Ok(used)
}

/// Kim của giao dịch `amount` đồng tới lúc `at` cho tài khoản `username` theo cài đặt `r` (bậc thưởng hay đợt khuyến
/// mại, lấy mức cao hơn). Trang quản trị dùng khi gán người nhận, giữ [`Gate`] tới khi gửi quà xong.
pub async fn quote_for(
    _gate: &Gate,
    shared: &Shared,
    r: &DonateRules,
    username: &str,
    amount: u64,
    at: u64,
) -> Result<Quote, StoreError> {
    let used = used_promos(shared, r, Some(username), at, u64::MAX).await?;
    Ok(donate::quote(r, amount, at, |i| used.contains(&i)))
}

/// Đợt khuyến mại `username` được nếu nạp lúc `now` (cửa sổ Nạp Kim ghi số Kim theo đợt này). Không cần [`Gate`]: chỉ để
/// hiện, Kim thật tính lúc tiền tới. Lỗi database thì coi như không có đợt (hiện ít hơn chứ không hứa nhiều hơn).
pub async fn offer(
    shared: &Shared,
    r: &DonateRules,
    username: &str,
    now: u64,
) -> Option<donate::Promo> {
    let used = match used_promos(shared, r, Some(username), now, u64::MAX).await {
        Ok(used) => used,
        Err(e) => {
            tracing::warn!("[nạp kim] không đọc được giao dịch của {username}: {e:?}");
            return None;
        }
    };
    donate::best_promo(r, now, |i| used.contains(&i)).cloned()
}

/// Ghi một giao dịch ngân hàng báo về và gửi quà nếu đủ điều kiện. `None` khi giao dịch không có mã (bỏ qua). Báo lại
/// giao dịch đã ghi thì không ghi thêm; dòng còn dở (`processing`, `failed`) thì gửi lại.
pub async fn receive(shared: &Shared, tx: BankTx) -> Result<Option<Donation>, StoreError> {
    let tx_id = donate::cut(tx.tx_id.trim(), TX_ID_MAX);
    if tx_id.is_empty() {
        tracing::warn!("[ủng hộ] giao dịch không có mã, bỏ qua");
        return Ok(None);
    }
    let gate = gate().await;
    let rules = shared.cat().donate.clone();
    let to = if tx.incoming {
        recipient(shared, &rules.memo_template, &tx.description).await?
    } else {
        Recipient::None
    };
    let at = (shared.clock)();
    let username = match &to {
        Recipient::Character { username, .. } => Some(username.as_str()),
        _ => None,
    };
    let used = used_promos(shared, &rules, username, at, at.saturating_add(1)).await?;
    let d = donate::decide(&rules, &tx, &to, at, |i| used.contains(&i));
    let (row, fresh) = shared
        .store
        .donation_insert(NewDonation {
            tx_id,
            description: donate::cut(tx.description.trim(), DESCRIPTION_MAX),
            // Tiền ra ghi số dương, chiều ở `incoming`.
            amount: tx.amount.unsigned_abs(),
            incoming: tx.incoming,
            status: d.status,
            username: d.username,
            character_id: d.character_id,
            kim: d.quote.kim,
            bonus_percent: d.quote.bonus_percent,
            promo: d.quote.promo,
            note: d.note,
            at,
        })
        .await?;
    if fresh {
        tracing::info!(
            "[ủng hộ] {} {} đồng, {} ({})",
            row.tx_id,
            row.amount,
            row.status.code(),
            row.username.as_deref().unwrap_or("-")
        );
    }
    let again = !fresh && row.status.retryable() && row.character_id.is_some();
    if (fresh && row.status == DonationStatus::Processing) || again {
        // Dòng đã ghi: gửi thư lỗi thì dòng thành `failed` cho quản trị viên xử lý, không bắt dịch vụ báo lại mãi.
        let id = row.id;
        return match credit(&gate, shared, row, None).await {
            Ok(d) => Ok(Some(d)),
            Err(e) => {
                tracing::warn!("[ủng hộ] giao dịch {id} đã ghi, chưa gửi được quà: {e:?}");
                Ok(shared.store.donation(id).await.ok().flatten())
            }
        };
    }
    Ok(Some(row))
}

/// Trạng thái còn gửi quà được.
const OPEN: [DonationStatus; 2] = [DonationStatus::Processing, DonationStatus::Failed];

/// Gửi Kim cho nhân vật đã ghi trên dòng `d` (trạng thái `processing` hay `failed`) theo `DonateRules::via_mail`, gửi thư
/// quà các mốc tích luỹ vừa vượt, rồi đổi dòng thành `credited`. Lỗi thì dòng thành `failed`. Giữ [`Gate`] từ lúc tính
/// Kim.
pub async fn credit(
    _gate: &Gate,
    shared: &Shared,
    d: Donation,
    actor: Option<String>,
) -> Result<Donation, StoreError> {
    let Some(to) = d
        .character_id
        .filter(|_| d.status.retryable() && d.amount > 0)
    else {
        return Ok(d);
    };
    let now = (shared.clock)();
    let set = DonationSet {
        actor,
        ..DonationSet::status(DonationStatus::Credited, now)
    };
    let paid = match pay(shared, &d, to, now, &set).await {
        Ok(p) => p,
        Err(e) => {
            tracing::error!("[ủng hộ] {} gửi quà lỗi: {e:?}", d.tx_id);
            let set = DonationSet {
                note: Some(donate::cut(&format!("mail: {e:?}"), NOTE_MAX)),
                ..DonationSet::status(DonationStatus::Failed, now)
            };
            let _ = shared.store.donation_move(d.id, &OPEN, set).await;
            return Err(e);
        }
    };
    if let Some(row) = paid {
        return Ok(row);
    }
    let done = shared.store.donation_move(d.id, &OPEN, set).await?;
    tracing::info!(
        "[ủng hộ] {} gửi thư {} Kim cho nhân vật {to}",
        d.tx_id,
        d.kim
    );
    match done {
        Some(d) => Ok(d),
        // Người khác vừa đổi dòng (lần báo lại chạy cùng lúc): đọc lại.
        None => Ok(shared.store.donation(d.id).await?.unwrap_or(d)),
    }
}

/// Cộng thẳng (`via_mail` tắt) hay gửi thư cảm ơn, cùng thư quà mốc. `Some`: đã cộng thẳng, dòng đã `credited` (hay lần
/// khác vừa đổi: dòng đọc lại); `None`: đã gửi thư, dòng chưa đổi. Cộng thẳng: thư mốc trước (khoá thư chống trả trùng,
/// dòng chưa `credited` nên tổng trước chưa gồm `d`), rồi cộng Kim và đổi dòng trong một transaction; ví đầy, hay thư cảm ơn
/// đã gửi ở lần trước (đổi `via_mail` giữa hai lần gửi), thì đi đường thư (không cộng hai lần).
async fn pay(
    shared: &Shared,
    d: &Donation,
    to: i64,
    now: u64,
    set: &DonationSet,
) -> Result<Option<Donation>, StoreError> {
    let via_mail = shared.cat().donate.via_mail;
    // Thưởng mã giới thiệu trước khi đổi dòng: lỗi thì dòng thành `failed`, gửi lại không trả hai lần.
    crate::referral::pay(shared, d, to, now).await?;
    if !via_mail {
        milestones(shared, d, to, now).await?;
        match shared
            .store
            .donation_credit_wallet(d.id, &OPEN, to, d.kim, &d.mail_key(), set.clone())
            .await?
        {
            WalletCredit::Done { row, balance } => {
                credited(shared, &row, to, balance, now);
                return Ok(Some(*row));
            }
            WalletCredit::Gone => {
                let row = shared
                    .store
                    .donation(d.id)
                    .await?
                    .unwrap_or_else(|| d.clone());
                return Ok(Some(row));
            }
            WalletCredit::Full => {
                tracing::info!("[ủng hộ] {} ví nhân vật {to} đầy Kim: gửi thư", d.tx_id);
            }
            // Thư cảm ơn đã gửi ở lần trước: chỉ đổi dòng (gửi thư dưới đây không thêm thư).
            WalletCredit::Mailed => {}
        }
    }
    let mail = donate::thank_mail(
        &d.tx_id,
        d.amount,
        d.kim,
        d.promo.as_deref(),
        crate::text::translate(),
    );
    // `None`: đã gửi ở lần trước (dừng trước khi đổi dòng).
    if let Some(m) = shared.store.send_mail(to, mail, now).await? {
        crate::handlers::mail::push(shared, to, &m);
    }
    if via_mail {
        milestones(shared, d, to, now).await?;
    }
    Ok(None)
}

/// Sau khi cộng thẳng Kim ủng hộ.
fn credited(shared: &Shared, d: &Donation, to: i64, balance: u64, now: u64) {
    tracing::info!(
        "[ủng hộ] {} cộng thẳng {} Kim cho nhân vật {to}",
        d.tx_id,
        d.kim
    );
    let note = donate::credited_notice(d.amount, d.kim, d.promo.as_deref());
    let note = crate::text::tr(&note);
    announce(
        shared,
        to,
        crate::history::DONATE,
        d.kim,
        balance,
        &note,
        now,
    );
}

/// Vừa cộng thẳng `kim` Kim vào `to` (`balance`: ví sau khi cộng): ghi lịch sử đồ theo `source` (tab Thu nhập đếm được),
/// người đang online nhận Notice `note` và gói nhân vật mới (`presence::Event::Refresh`).
pub(crate) fn announce(
    shared: &Shared,
    to: i64,
    source: &'static str,
    kim: u64,
    balance: u64,
    note: &str,
    now: u64,
) {
    if kim > 0 {
        let delta = game_core::history::Delta {
            item_id: Currency::Kim.item_id(),
            qty: kim.min(i64::MAX as u64) as i64,
            plus: 0,
            quality: 0,
            roll: 0,
            element: 0,
            locked: false,
            term: Default::default(),
            balance_after: balance.min(i64::MAX as u64) as i64,
        };
        shared.history.items(to, source, now, vec![delta]);
    }
    let pr = &shared.presence;
    if pr.send_to(&[to], s2c::NOTICE, &notice_body(note)) > 0 {
        pr.refresh(&[to]);
    }
}

/// Gửi thư các mốc tích luỹ mà giao dịch `d` (chưa `credited`) làm tổng của tài khoản trong kỳ vượt qua: tổng trước là
/// các giao dịch đã gửi quà cùng kỳ (theo giờ của `d`), tổng sau cộng thêm `d`. Thư có khoá `donate_ms:<kỳ>:<mốc>` theo
/// nhân vật nên gửi lại, hay hai giao dịch cùng vượt một mốc, không trả hai lần. Dùng cài đặt mốc đang chạy.
async fn milestones(shared: &Shared, d: &Donation, to: i64, now: u64) -> Result<(), StoreError> {
    let Some(username) = d.username.as_deref() else {
        return Ok(());
    };
    let cat = shared.cat();
    let r = &cat.donate;
    if r.milestones.tiers.is_empty() || !d.incoming {
        return Ok(());
    }
    let w = donate::milestone_window(r.milestones.period, d.created_at);
    let before = shared.store.donation_sum(username, w.from, w.to).await?;
    let after = before.saturating_add(d.amount);
    for t in donate::crossed(r, before, after) {
        let mail = donate::milestone_mail(&cat, t, &w.key, crate::text::translate());
        // `None`: đã gửi (lần trước của giao dịch này dừng giữa chừng, hay giao dịch khác cùng vượt mốc này).
        if let Some(m) = shared.store.send_mail(to, mail, now).await? {
            crate::handlers::mail::push(shared, to, &m);
            tracing::info!(
                "[ủng hộ] {} vượt mốc {} ({}): gửi quà cho nhân vật {to}",
                d.tx_id,
                t.amount,
                w.key
            );
        }
        // Ghi cả khi thư đã có (lần trước gửi thư xong mà ghi lỗi); đã ghi thì không ghi lại.
        shared
            .store
            .donate_milestone_add(MilestoneGrant {
                id: 0,
                username: username.to_string(),
                character_id: to,
                window: w.key.clone(),
                amount: t.amount,
                kim: t.kim,
                items: t.items.clone(),
                tx_id: d.tx_id.clone(),
                at: now,
            })
            .await?;
    }
    Ok(())
}

/// Khoá đang dùng được lấy từ đâu.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum KeySource {
    /// Đặt trên trang quản trị (database).
    Admin,
    /// Biến môi trường `GAME_PUBLIC_DONATE_SECRET`.
    Env,
}

/// Một khoá: chỉ giữ SHA-256 và vài ký tự cuối, không giữ khoá gốc.
#[derive(Debug, Clone, PartialEq, Eq)]
struct Key {
    hash: [u8; 32],
    hint: String,
}

impl Key {
    fn of(secret: &str) -> Self {
        Key {
            hash: hash_key(secret),
            hint: donate::webhook_key_hint(secret),
        }
    }
}

/// SHA-256 của khoá (cột `donate_webhook_key.hash`).
pub fn hash_key(secret: &str) -> [u8; 32] {
    use sha2::Digest;
    sha2::Sha256::digest(secret.as_bytes()).into()
}

/// Kết quả kiểm header `signature` của webhook.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum KeyCheck {
    /// Chưa có khoá nào: webhook tắt.
    Off,
    Bad,
    Ok,
}

/// Khoá đang dùng, để trang quản trị hiện (không có khoá gốc).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct KeyStatus {
    /// `None`: chưa có khoá, webhook tắt.
    pub source: Option<KeySource>,
    /// Vài ký tự cuối của khoá đang dùng.
    pub hint: Option<String>,
    /// Khoá trên trang quản trị: giờ đặt (ms) và người đặt.
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
    /// Có biến môi trường `GAME_PUBLIC_DONATE_SECRET` (dùng khi xoá khoá trên trang quản trị).
    pub env: bool,
}

/// Khoá webhook của cả server: khoá đặt trên trang quản trị dùng trước, không có thì khoá của biến môi trường. Đổi lúc
/// chạy có hiệu lực ngay cho webhook tới sau.
#[derive(Debug, Default)]
pub struct WebhookKeys {
    env: std::sync::RwLock<Option<Key>>,
    admin: std::sync::RwLock<Option<game_storage::WebhookKeyRow>>,
}

impl WebhookKeys {
    /// Khoá từ biến môi trường (`crates/public`, lúc khởi động).
    pub fn set_env(&self, secret: &str) {
        *self.env.write().unwrap() = Some(Key::of(secret));
    }

    fn set_admin(&self, row: Option<game_storage::WebhookKeyRow>) {
        *self.admin.write().unwrap() = row;
    }

    /// So header `signature` với khoá đang dùng, thời gian hằng.
    pub fn check(&self, given: &str) -> KeyCheck {
        use subtle::ConstantTimeEq;
        let want = match &*self.admin.read().unwrap() {
            Some(row) => row.hash,
            None => match &*self.env.read().unwrap() {
                Some(k) => k.hash,
                None => return KeyCheck::Off,
            },
        };
        if bool::from(hash_key(given).ct_eq(&want)) {
            KeyCheck::Ok
        } else {
            KeyCheck::Bad
        }
    }

    pub fn status(&self) -> KeyStatus {
        let env = self.env.read().unwrap().clone();
        let has_env = env.is_some();
        match &*self.admin.read().unwrap() {
            Some(row) => KeyStatus {
                source: Some(KeySource::Admin),
                hint: Some(row.hint.clone()),
                updated_at: Some(row.updated_at),
                updated_by: Some(row.updated_by.clone()),
                env: has_env,
            },
            None => KeyStatus {
                source: env.as_ref().map(|_| KeySource::Env),
                hint: env.map(|k| k.hint),
                updated_at: None,
                updated_by: None,
                env: has_env,
            },
        }
    }

    pub fn active(&self) -> bool {
        self.status().source.is_some()
    }
}

/// Nạp khoá đặt trên trang quản trị từ database (lúc khởi động).
pub async fn load_webhook_key(shared: &Shared) -> Result<(), StoreError> {
    let row = shared.store.donate_webhook_key().await?;
    shared.donate_keys.set_admin(row);
    Ok(())
}

/// Đặt (`Some`, đã qua `donate::check_webhook_key`) hay xoá (`None`) khoá trên trang quản trị: ghi database rồi dùng ngay.
pub async fn set_webhook_key(
    shared: &Shared,
    secret: Option<&str>,
    by: &str,
) -> Result<(), StoreError> {
    let row = secret.map(|s| {
        let k = Key::of(s);
        game_storage::WebhookKeyRow {
            hash: k.hash,
            hint: k.hint,
            updated_at: (shared.clock)(),
            updated_by: by.to_string(),
        }
    });
    shared.store.donate_webhook_key_set(row.clone()).await?;
    shared.donate_keys.set_admin(row);
    Ok(())
}
