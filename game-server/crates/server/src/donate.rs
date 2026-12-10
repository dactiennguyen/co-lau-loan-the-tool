//! Ghi giao dịch ủng hộ và gửi thư cảm ơn (docs/rules/donate.md#ghi-nhận), dùng chung cho webhook (`crates/public`) và
//! trang quản trị (`crates/admin`). Luật thuần: `game_core::donate`.
//!
//! Thứ tự an toàn khi dừng giữa chừng hay webhook báo lại: ghi dòng (mã giao dịch không trùng) → gửi thư (khoá chống trùng
//! `donate:<mã>` theo nhân vật) → đổi dòng thành `credited`. Dòng còn `processing`/`failed` thì gửi lại cho đúng nhân vật
//! đã ghi, thư trùng khoá không thêm Ken lần hai.

use game_core::donate::{
    self, memo, BankTx, Donation, DonationStatus, Recipient, DESCRIPTION_MAX, NOTE_MAX, TX_ID_MAX,
};
use game_storage::{DonationSet, NewDonation, StoreError};

use crate::Shared;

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

/// Ghi một giao dịch ngân hàng báo về và gửi quà nếu đủ điều kiện. `None` khi giao dịch không có mã (bỏ qua). Báo lại
/// giao dịch đã ghi thì không ghi thêm; dòng còn dở (`processing`, `failed`) thì gửi lại.
pub async fn receive(shared: &Shared, tx: BankTx) -> Result<Option<Donation>, StoreError> {
    let tx_id = donate::cut(tx.tx_id.trim(), TX_ID_MAX);
    if tx_id.is_empty() {
        tracing::warn!("[ủng hộ] giao dịch không có mã, bỏ qua");
        return Ok(None);
    }
    let rules = shared.cat().donate.clone();
    let to = if tx.incoming {
        recipient(shared, &rules.memo_template, &tx.description).await?
    } else {
        Recipient::None
    };
    let d = donate::decide(&rules, &tx, &to);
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
            luong: d.quote.luong,
            bonus_percent: d.quote.bonus_percent,
            note: d.note,
            at: (shared.clock)(),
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
        return match credit(shared, row, None).await {
            Ok(d) => Ok(Some(d)),
            Err(e) => {
                tracing::warn!("[ủng hộ] giao dịch {id} đã ghi, chưa gửi được quà: {e:?}");
                Ok(shared.store.donation(id).await.ok().flatten())
            }
        };
    }
    Ok(Some(row))
}

/// Gửi thư cảm ơn kèm Ken cho nhân vật đã ghi trên dòng `d` (trạng thái `processing` hay `failed`), rồi đổi dòng
/// thành `credited`. Gửi thư lỗi thì dòng thành `failed`.
pub async fn credit(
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
    let mail = donate::thank_mail(&d.tx_id, d.amount, d.luong, crate::text::translate());
    match shared.store.send_mail(to, mail, now).await {
        Ok(Some(m)) => crate::handlers::mail::push(shared, to, &m),
        // Đã gửi ở lần trước (dừng trước khi đổi dòng).
        Ok(None) => {}
        Err(e) => {
            tracing::error!("[ủng hộ] {} gửi thư lỗi: {e:?}", d.tx_id);
            let set = DonationSet {
                note: Some(donate::cut(&format!("mail: {e:?}"), NOTE_MAX)),
                ..DonationSet::status(DonationStatus::Failed, now)
            };
            let _ = shared
                .store
                .donation_move(
                    d.id,
                    &[DonationStatus::Processing, DonationStatus::Failed],
                    set,
                )
                .await;
            return Err(e);
        }
    }
    let set = DonationSet {
        actor,
        ..DonationSet::status(DonationStatus::Credited, now)
    };
    let done = shared
        .store
        .donation_move(
            d.id,
            &[DonationStatus::Processing, DonationStatus::Failed],
            set,
        )
        .await?;
    tracing::info!("[ủng hộ] {} gửi {} Ken cho nhân vật {to}", d.tx_id, d.luong);
    match done {
        Some(d) => Ok(d),
        // Người khác vừa đổi dòng (lần báo lại chạy cùng lúc): đọc lại.
        None => Ok(shared.store.donation(d.id).await?.unwrap_or(d)),
    }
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
