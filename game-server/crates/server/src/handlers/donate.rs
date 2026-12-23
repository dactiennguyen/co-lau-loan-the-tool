//! Cửa sổ Donate trong game (`docs/rules/donate.md#nút-donate-trong-game`): trả thông tin chuyển khoản của tài khoản đang
//! chơi. Chỉ đọc cấu hình; tiền tới thì webhook ghi nhận như donate trên web.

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
    let body = info_body(&shared.cat().donate, user);
    send(w, s2c::DONATE_INFO, &body).await
}
