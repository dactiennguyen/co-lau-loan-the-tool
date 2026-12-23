//! Ghi một `Plan` của sổ sứ quân (docs/rules/clan.md#ghi-và-mất-kết-nối). Mọi chỗ ghi sứ quân (lệnh người chơi, Quân nhu,
//! Tiễu phỉ, 12 châu, việc nền, quản trị, thưởng Bạch Hổ) đi qua [`commit`], giữ khoá sổ suốt lúc ghi như trước.
//!
//! Lỗi kết nối (`StoreError`) không cho biết PostgreSQL đã ghi transaction hay chưa (mất trả lời của `COMMIT`). Thay vì
//! đoán, server đọc lại sứ quân trong database ngay và so (`Book::verdict`): đã ghi thì đổi sổ như ghi được, chưa ghi thì sổ
//! không đổi; đọc được mà không khớp bản nào (vd. nhân vật vừa bị xoá nên database bỏ thành viên đó) thì sổ lấy luôn bản
//! trong database; không đọc lại được thì các sứ quân đó "chưa rõ" (`Book::suspect`) tới lần đọc lại được sau ([`resync`]:
//! mỗi lần ghi và mỗi lần việc nền chạy), trong lúc đó lệnh đổi chúng báo [`ClanError::Unsure`].
//!
//! Lệnh tính `Plan` từ sổ trước khi gọi [`commit`]: `Plan` đụng sứ quân chưa rõ là tính trên bản có thể cũ, nên bị từ chối
//! ([`ClanError::Unsure`]) **trước** khi đọc lại (đọc lại xong mới bỏ dấu chưa rõ); lần sau người chơi (hay việc nền, thưởng
//! boss thử lại) tính lại từ sổ mới.
//!
//! Sứ quân bị xoá (giải tán xong, quản trị giải tán, hay đọc lại thấy database đã xoá) mà còn thư quà giữ châu chưa gửi
//! (12 châu): [`commit`] và [`resync`] lấy các thư đó trước khi ghi / đọc lại, sứ quân không còn trong sổ thì gửi ngay
//! (`siege::pay_gone`), không mất thư lặng lẽ.

use std::future::Future;

use game_core::clan::{Book, ClanError, Plan, SiegeMail};
use game_storage::StoreError;

use super::fan_out;
use crate::prelude::*;

/// Kết quả ghi.
pub(crate) enum Wrote<T> {
    /// Đã ghi và sổ đã đổi (`apply`). `None`: biết đã ghi nhờ đọc lại database, không có kết quả của lần ghi (túi mới).
    Done(Option<T>),
    /// Bị từ chối (không đủ tiền, túi đầy, sứ quân chưa rõ): không ghi gì, sổ không đổi.
    Refused(GameError),
    /// Lỗi database. `unsure`: không đọc lại được database, các sứ quân đó đã đánh dấu chưa rõ; không thì sổ đã theo
    /// database (chưa ghi: sổ không đổi; không khớp: sổ lấy bản trong database).
    Failed { unsure: bool },
}

impl<T> Wrote<T> {
    /// Lời cho trang quản trị khi lỗi database.
    pub(crate) fn failed_text(unsure: bool) -> &'static str {
        if unsure {
            "sứ quân: lỗi database lúc ghi, không đọc lại được database; sứ quân tạm khoá tới khi đọc lại được"
        } else {
            "sứ quân: lỗi database lúc ghi (đã đọc lại database, sổ theo database)"
        }
    }
}

/// Ghi `plan` bằng `write` (gọi `clan_commit` hay `clan_commit_grant`), rồi `apply` khi đã ghi. Không gọi `fan_out`.
pub(crate) async fn commit<T, F, Fut>(
    shared: &Shared,
    book: &mut Book,
    plan: &Plan,
    what: &str,
    now: u64,
    write: F,
) -> Wrote<T>
where
    F: FnOnce() -> Fut,
    Fut: Future<Output = Result<Result<T, GameError>, StoreError>>,
{
    let unpaid = unpaid_of(book, |id| plan.delete.contains(&id));
    let out = write_plan(shared, book, plan, what, now, write).await;
    pay_if_gone(shared, book, unpaid, now).await;
    out
}

async fn write_plan<T, F, Fut>(
    shared: &Shared,
    book: &mut Book,
    plan: &Plan,
    what: &str,
    now: u64,
    write: F,
) -> Wrote<T>
where
    F: FnOnce() -> Fut,
    Fut: Future<Output = Result<Result<T, GameError>, StoreError>>,
{
    // `plan` tính trên bản có thể cũ: từ chối trước, đọc lại để lần sau tính trên bản mới.
    let stale = book.touches_unsure(plan);
    resync(shared, book, now).await;
    if stale || book.touches_unsure(plan) {
        return Wrote::Refused(ClanError::Unsure.into());
    }
    match write().await {
        Ok(Ok(t)) => {
            book.apply(plan);
            Wrote::Done(Some(t))
        }
        Ok(Err(e)) => Wrote::Refused(e),
        Err(e) => {
            tracing::error!(
                "Sứ quân ({what}): lỗi database lúc ghi: {e:?}; đọc lại để biết đã ghi chưa"
            );
            match shared.store.clan_load(now).await {
                Ok((db, waits)) => match book.verdict(plan, &db) {
                    Some(true) => {
                        tracing::warn!("Sứ quân ({what}): database đã ghi, đổi sổ theo");
                        book.apply(plan);
                        Wrote::Done(None)
                    }
                    Some(false) => {
                        tracing::warn!("Sứ quân ({what}): database chưa ghi, sổ giữ nguyên");
                        Wrote::Failed { unsure: false }
                    }
                    None => {
                        tracing::error!(
                            "Sứ quân ({what}): database không khớp bản cũ lẫn bản định ghi; sổ lấy bản trong database"
                        );
                        book.suspect(plan);
                        let tags = book.resync(db, waits);
                        let plan = Plan {
                            tags,
                            ..Plan::default()
                        };
                        fan_out(shared, book, &plan, 0, now);
                        Wrote::Failed { unsure: false }
                    }
                },
                Err(e) => {
                    tracing::error!(
                        "Sứ quân ({what}): không đọc lại được database: {e:?}; chờ đọc lại"
                    );
                    book.suspect(plan);
                    Wrote::Failed { unsure: true }
                }
            }
        }
    }
}

/// Có sứ quân chưa rõ thì đọc lại database và lấy bản trong đó; thành viên của chúng đang online nhận lại thẻ, Mine, lịch
/// sử kênh. `true` khi không còn sứ quân chưa rõ.
pub(crate) async fn resync(shared: &Shared, book: &mut Book, now: u64) -> bool {
    if !book.unsure() {
        return true;
    }
    match shared.store.clan_load(now).await {
        Ok((db, waits)) => {
            let unpaid = unpaid_of(book, |_| true);
            let tags = book.resync(db, waits);
            tracing::warn!(
                "Sứ quân: đã đọc lại database cho các sứ quân chưa rõ ({} người)",
                tags.len()
            );
            let plan = Plan {
                tags,
                ..Plan::default()
            };
            fan_out(shared, book, &plan, 0, now);
            pay_if_gone(shared, book, unpaid, now).await;
            true
        }
        Err(e) => {
            tracing::error!("Sứ quân: chưa đọc lại được database: {e:?}");
            false
        }
    }
}

/// Thư quà giữ châu còn chờ của các sứ quân `pick` chọn: `(mã sứ quân, tên, thư)`.
type Unpaid = Vec<(u32, String, Vec<SiegeMail>)>;

fn unpaid_of(book: &Book, pick: impl Fn(u32) -> bool) -> Unpaid {
    book.siege_unpaid()
        .into_iter()
        .filter(|(id, _, _)| pick(*id))
        .collect()
}

/// Sứ quân trong `unpaid` đã không còn trong sổ (đã xoá): gửi thư của chúng ngay (một lần; lỗi thì ghi log để quản trị gửi
/// tay). Không khoá sổ; mỗi thư một khoá nên gửi lại không thành hai thư.
async fn pay_if_gone(shared: &Shared, book: &Book, unpaid: Unpaid, now: u64) {
    let gone: Unpaid = unpaid
        .into_iter()
        .filter(|(id, _, _)| book.clan(*id).is_none())
        .collect();
    if !gone.is_empty() {
        super::siege::pay_gone(shared, gone, now).await;
    }
}
