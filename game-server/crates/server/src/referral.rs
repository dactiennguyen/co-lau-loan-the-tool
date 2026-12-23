//! Mã giới thiệu (docs/rules/referral.md), dùng chung cho gói trong game (`handlers::referral`), trang web (`crates/public`)
//! và lúc gửi quà ủng hộ (`donate.rs`). Luật thuần: `game_core::referral`.

use game_core::donate::{self, Donation};
use game_core::referral::{self, ReferralError, ReferralRules, ReferralText};
use game_core::wallet::amount_text;
use game_storage::{InvitedList, ReferralAdd, ReferralCredit, ReferralGrant, StoreError};

use crate::Shared;

/// Số người đã nhập mã trả về nhiều nhất, mới trước.
pub const INVITED_MAX: usize = 50;

/// Mã giới thiệu của một nhân vật, để hiện trong game và trên web.
pub struct View {
    pub rules: ReferralRules,
    /// Mã của mình; rỗng khi đang tắt.
    pub code: String,
    /// Người mình đã nhập mã.
    pub inviter: Option<String>,
    /// Đã nhập mã và thưởng có thời hạn: số ngày còn lại (`core::referral::days_left`).
    pub days_left: u32,
    /// Còn được nhập mã không.
    pub entry: Result<(), ReferralError>,
    pub invited: InvitedList,
}

/// Mã của nhân vật, chưa có thì tạo. Trùng mã người khác thì bốc lại.
async fn own_code(shared: &Shared, id: i64) -> Result<String, StoreError> {
    for _ in 0..20 {
        let fresh = referral::new_code(crate::email::random_u32);
        if let Some(code) = shared.store.referral_code(id, fresh).await? {
            return Ok(code);
        }
    }
    Err(StoreError::Backend(format!(
        "không tạo được mã giới thiệu cho nhân vật {id}"
    )))
}

pub async fn view(shared: &Shared, id: i64) -> Result<View, StoreError> {
    let rules = shared.cat().referral;
    let now = (shared.clock)();
    let inviter = shared.store.referral_of(id).await?;
    let entry = match shared.store.referral_person(id).await? {
        Some(me) => referral::can_enter(&rules, inviter.is_some(), me.created_at, now),
        None => Err(ReferralError::NoCharacter),
    };
    let code = if rules.enabled && !matches!(entry, Err(ReferralError::NoCharacter)) {
        own_code(shared, id).await?
    } else {
        String::new()
    };
    Ok(View {
        rules,
        code,
        days_left: inviter
            .as_ref()
            .map_or(0, |l| referral::days_left(&rules, l.at, now)),
        inviter: inviter.map(|l| l.name),
        entry,
        invited: shared.store.referral_invited(id, INVITED_MAX).await?,
    })
}

/// Nhân vật `id` nhập `text`; được thì trả tên người giới thiệu.
pub async fn enter(
    shared: &Shared,
    id: i64,
    text: &str,
) -> Result<Result<String, ReferralError>, StoreError> {
    let rules = shared.cat().referral;
    let store = &shared.store;
    let now = (shared.clock)();
    let Some(me) = store.referral_person(id).await? else {
        return Ok(Err(ReferralError::NoCharacter));
    };
    let entered = store.referral_of(id).await?.is_some();
    if let Err(e) = referral::can_enter(&rules, entered, me.created_at, now) {
        return Ok(Err(e));
    }
    let code = match referral::parse_code(text) {
        Ok(c) => c,
        Err(e) => return Ok(Err(e)),
    };
    let Some(inviter) = store.referral_by_code(&code).await? else {
        return Ok(Err(ReferralError::NoPlayer));
    };
    if inviter.id == id {
        return Ok(Err(ReferralError::Own));
    }
    if rules.block_same_device
        && store
            .login_devices(&me.username, 0)
            .await?
            .iter()
            .any(|d| d.username == inviter.username)
    {
        return Ok(Err(ReferralError::SameDevice));
    }
    match store.referral_add(id, inviter.id, now).await? {
        ReferralAdd::Added => {}
        // Vừa nhập ở nơi khác (web và game cùng lúc).
        ReferralAdd::Already => return Ok(Err(ReferralError::Already)),
        ReferralAdd::Mutual => return Ok(Err(ReferralError::Mutual)),
        ReferralAdd::Missing => return Ok(Err(ReferralError::NoPlayer)),
    }
    tracing::info!("[giới thiệu] nhân vật {id} nhập mã của {}", inviter.id);
    Ok(Ok(inviter.name))
}

/// Trao thưởng mã giới thiệu của giao dịch `d` (nhân vật `to` ủng hộ). Số Kim ghi vào `referral_grants` trước rồi mới trao: thư
/// có khoá theo giao dịch, cộng thẳng thì đánh dấu trong dòng thưởng, nên chạy lại sau khi dừng giữa chừng trao đúng số cũ và
/// không trao hai lần. Gọi khi đang giữ
/// `donate::Gate`: mức tối đa mỗi người và phần lẻ để dành đọc từ các dòng đã ghi.
pub(crate) async fn pay(
    shared: &Shared,
    d: &Donation,
    to: i64,
    now: u64,
) -> Result<(), StoreError> {
    let store = &shared.store;
    let g = match store.referral_grant(&d.tx_id).await? {
        Some(g) => g,
        None => {
            let cat = shared.cat();
            let r = &cat.referral;
            if !r.enabled || !d.incoming {
                return Ok(());
            }
            let Some(link) = store.referral_of(to).await? else {
                return Ok(());
            };
            if !referral::counts(r, link.at, d.created_at) {
                return Ok(());
            }
            let paid = store.referral_paid(link.inviter, to).await?;
            let reward = referral::reward(r, donate::base_kim(&cat.donate, d.amount), paid);
            store
                .referral_grant_add(ReferralGrant {
                    tx_id: d.tx_id.clone(),
                    inviter: link.inviter,
                    invitee: to,
                    amount: d.amount,
                    inviter_kim: reward.inviter,
                    invitee_kim: reward.invitee,
                    inviter_rest: reward.inviter_rest,
                    invitee_rest: reward.invitee_rest,
                    inviter_credited: false,
                    invitee_credited: false,
                    at: now,
                })
                .await?
        }
    };
    let (Some(inviter), Some(invitee)) = (
        store.referral_person(g.inviter).await?,
        store.referral_person(g.invitee).await?,
    ) else {
        return Ok(());
    };
    let sides = [
        (
            g.inviter,
            g.inviter_kim,
            g.inviter_credited,
            ReferralText::MailInviter {
                name: invitee.name,
                kim: amount_text(g.inviter_kim),
            },
        ),
        (
            g.invitee,
            g.invitee_kim,
            g.invitee_credited,
            ReferralText::MailInvitee {
                name: inviter.name,
                kim: amount_text(g.invitee_kim),
            },
        ),
    ];
    for (id, kim, credited, body) in sides {
        if kim > 0 && !credited {
            give(shared, &g.tx_id, id, kim, &body, now).await?;
        }
    }
    Ok(())
}

/// Trao `kim` Kim của giao dịch `tx_id` cho một bên chưa được cộng thẳng: qua thư, hay cộng thẳng khi `via_mail` tắt (ví
/// đầy thì vẫn gửi thư). Thư đã gửi ở lần trước thì không trao nữa, kể cả khi `via_mail` vừa đổi.
async fn give(
    shared: &Shared,
    tx_id: &str,
    id: i64,
    kim: u64,
    body: &ReferralText,
    now: u64,
) -> Result<(), StoreError> {
    if !shared.cat().referral.via_mail {
        let key = referral::mail_key(tx_id);
        match shared.store.referral_credit(tx_id, id, kim, &key).await? {
            ReferralCredit::Done { balance } => {
                let note = crate::text::tr(body);
                let source = crate::history::REFERRAL;
                crate::donate::announce(shared, id, source, kim, balance, &note, now);
                tracing::info!("[giới thiệu] {tx_id}: cộng thẳng {kim} Kim cho nhân vật {id}");
                return Ok(());
            }
            ReferralCredit::Gone | ReferralCredit::Mailed => return Ok(()),
            ReferralCredit::Full => {
                tracing::info!("[giới thiệu] {tx_id}: ví nhân vật {id} đầy Kim, gửi thư");
            }
        }
    }
    let mail = referral::mail(tx_id, body, kim, crate::text::translate());
    // `None`: đã gửi ở lần trước.
    if let Some(m) = shared.store.send_mail(id, mail, now).await? {
        crate::handlers::mail::push(shared, id, &m);
        tracing::info!("[giới thiệu] {tx_id}: {kim} Kim cho nhân vật {id}");
    }
    Ok(())
}
