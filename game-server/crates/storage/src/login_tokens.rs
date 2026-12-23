//! Mã ghi nhớ máy (migration 0088, docs/rules/remember.md): mỗi dòng là một máy đã đăng nhập đúng mật khẩu và được cấp mã
//! để đăng nhập lại không cần mật khẩu. Store chỉ nhận SHA-256 của mã; hạn, số mã mỗi tài khoản do server đặt
//! (`game_server::accounts::remember`).
//!
//! Đổi mật khẩu (`AdminStore::set_password`) và khoá tài khoản (`AdminStore::lock`) xoá mọi mã của tài khoản trong cùng
//! transaction, nên không đường đổi mật khẩu nào quên thu hồi.

use crate::{BoxFuture, StoreError};

/// Mã mới cấp cho một máy.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct NewLoginToken<'a> {
    /// Tên tài khoản đã chuẩn hoá.
    pub username: &'a str,
    /// SHA-256 của mã.
    pub token: [u8; 32],
    /// Băm mật khẩu mà kết nối xin mã đã chứng minh (`Account::hash`). Khác băm đang lưu (mật khẩu vừa đổi) thì không cấp.
    pub password: [u8; 32],
    /// Mã máy đã băm; khác rỗng thì mã cũ của cùng máy bị thay.
    pub device_id: &'a str,
    pub now: u64,
    pub expires_at: u64,
    /// Số mã tối đa của tài khoản sau khi thêm: thừa thì bỏ mã lâu không dùng nhất.
    pub keep: usize,
}

/// Một lần đăng nhập bằng mã.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct LoginTokenUse<'a> {
    /// Tên tài khoản đã chuẩn hoá.
    pub username: &'a str,
    /// SHA-256 của mã client gửi.
    pub token: [u8; 32],
    pub now: u64,
    /// Hạn mới khi mã dùng được.
    pub expires_at: u64,
}

pub trait LoginTokenStore: Send + Sync {
    /// Lưu mã mới: bỏ mã đã hết hạn của tài khoản, thay mã cũ của cùng máy, rồi giữ tối đa `keep` mã. `false` khi không có
    /// tài khoản, băm mật khẩu đang lưu khác `password`, hay tài khoản đang bị khoá lúc `now` (kết nối đăng nhập xong
    /// trước lệnh khoá không xin được mã dùng sau khi hết khoá). Kiểm và thêm mã chạy dưới khoá dòng tài khoản, nên một
    /// mã không thể lọt qua lần đổi mật khẩu hay lệnh khoá đang chạy cùng lúc.
    fn login_token_add<'a>(
        &'a self,
        t: NewLoginToken<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Mã còn hạn và đúng là của tài khoản: ghi lần dùng, đặt hạn mới, trả `true`. Tìm theo băm (khoá chính), không so
    /// từng byte với mã nào.
    fn login_token_use<'a>(
        &'a self,
        u: LoginTokenUse<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Xoá một mã của tài khoản (bỏ ghi nhớ máy đó). `false` khi không có.
    fn login_token_remove<'a>(
        &'a self,
        username: &'a str,
        token: [u8; 32],
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Số mã còn hạn của tài khoản lúc `now`.
    fn login_token_count<'a>(
        &'a self,
        username: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
}
