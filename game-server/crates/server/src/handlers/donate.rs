//! Cửa sổ Nạp Kim trong game (`docs/rules/donate.md#nút-nạp-kim-trong-game`): trả thông tin chuyển khoản và tỉ lệ Kim của
//! tài khoản đang chơi. Chỉ đọc; tiền tới thì webhook ghi nhận.

use crate::packets::donate::info_body;
use crate::prelude::*;

/// DonateInfo (c2s, rỗng): trả DonateInfo.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    payload: &[u8],
) -> SessionResult {
    if !payload.is_empty() {
        return bad_layout(w, "DonateInfo").await;
    }
    let user = conn.user.as_deref().unwrap_or_default();
    let rules = shared.cat().donate.clone();
    let promo = if rules.open() {
        crate::donate::offer(shared, &rules, user, common::time::now_ms()).await
    } else {
        None
    };
    let body = info_body(&rules, user, promo.as_ref());
    send(w, s2c::DONATE_INFO, &body).await
}
