//! Ghi giao dịch ủng hộ và gửi thư cảm ơn (docs/rules/donate.md#ghi-nhận), dùng chung cho webhook (`crates/public`) và
//! trang quản trị (`crates/admin`). Luật thuần: `game_core::donate`.
//!
//! Thứ tự an toàn khi dừng giữa chừng hay webhook báo lại: ghi dòng (mã giao dịch không trùng) → gửi thư (khoá chống trùng
//! `donate:<mã>` theo nhân vật) → đổi dòng thành `credited`. Dòng còn `processing`/`failed` thì gửi lại cho đúng nhân vật
//! đã ghi, thư trùng khoá không thêm Lượng lần hai.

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

/// Gửi thư cảm ơn kèm Lượng cho nhân vật đã ghi trên dòng `d` (trạng thái `processing` hay `failed`), rồi đổi dòng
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
    tracing::info!(
        "[ủng hộ] {} gửi {} Lượng cho nhân vật {to}",
        d.tx_id,
        d.luong
    );
    match done {
        Some(d) => Ok(d),
        // Người khác vừa đổi dòng (lần báo lại chạy cùng lúc): đọc lại.
        None => Ok(shared.store.donation(d.id).await?.unwrap_or(d)),
    }
}
