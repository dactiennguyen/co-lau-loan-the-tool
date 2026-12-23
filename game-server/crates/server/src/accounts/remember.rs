//! Ghi nhớ máy (`docs/rules/remember.md`): cấp, dùng và bỏ mã ghi nhớ. Mã là 32 byte ngẫu nhiên của hệ điều hành, gửi cho
//! máy đúng một lần (64 chữ số hex); store chỉ nhận SHA-256 của nó. Gói: `handlers::remember`.

use sha2::{Digest, Sha256};

use game_core::common::time::HOUR_MS;
use game_core::model::Account;
use game_core::rules::normalize_username;
use game_storage::{LoginTokenUse, NewLoginToken, StoreError};

use crate::Shared;

/// Số byte ngẫu nhiên của một mã.
pub const TOKEN_BYTES: usize = 32;
/// Mã dùng được chừng này ngày kể từ lần dùng gần nhất (mỗi lần đăng nhập bằng mã là tính lại).
pub const TOKEN_DAYS: u64 = 30;
/// `TOKEN_DAYS` tính ra mili giây.
pub const TOKEN_TTL_MS: u64 = TOKEN_DAYS * 24 * HOUR_MS;
/// Mỗi tài khoản giữ tối đa chừng này mã (máy); cấp thêm thì bỏ mã lâu không dùng nhất.
pub const TOKENS_PER_ACCOUNT: usize = 5;

/// Một kết nối được gửi chừng này gói ForgetDevice; quá thì bỏ qua không hỏi database (gói này dùng được trước khi đăng
/// nhập và không trả lời, bản game thật chỉ gửi vài lần: bỏ tick, nút xoá, đăng xuất).
pub const FORGETS_PER_CONN: u32 = 10;

/// SHA-256 của mã client gửi. `None`: không đúng dạng (64 chữ số hex), chắc chắn không phải mã server cấp.
fn digest(token: &str) -> Option<[u8; 32]> {
    let hex = token.as_bytes();
    if hex.len() != TOKEN_BYTES * 2 {
        return None;
    }
    let mut raw = [0u8; TOKEN_BYTES];
    for (out, pair) in raw.iter_mut().zip(hex.chunks_exact(2)) {
        let digit = |b: u8| (b as char).to_digit(16);
        *out = (digit(pair[0])? * 16 + digit(pair[1])?) as u8;
    }
    Some(Sha256::digest(raw).into())
}

/// Mã mới và băm của nó.
fn fresh() -> Option<(String, [u8; 32])> {
    let mut raw = [0u8; TOKEN_BYTES];
    getrandom::fill(&mut raw).ok()?;
    let text = raw.iter().map(|b| format!("{b:02x}")).collect();
    Some((text, Sha256::digest(raw).into()))
}

/// Cấp mã cho máy `device_id` (mã máy đã băm, rỗng khi không biết) của tài khoản `username`, khi băm mật khẩu đang lưu
/// vẫn là `password` (băm kết nối đã chứng minh lúc đăng nhập). Trả mã để gửi cho máy; `None`: không cấp (tài khoản
/// không còn, mật khẩu đã đổi từ lúc đăng nhập, hệ điều hành không cấp được số ngẫu nhiên).
pub async fn issue(
    shared: &Shared,
    username: &str,
    password: [u8; 32],
    device_id: &str,
) -> Result<Option<String>, StoreError> {
    let Some((text, token)) = fresh() else {
        return Ok(None);
    };
    let now = (shared.clock)();
    let added = shared
        .store
        .login_token_add(NewLoginToken {
            username: &normalize_username(username),
            token,
            password,
            device_id,
            now,
            expires_at: now + TOKEN_TTL_MS,
            keep: TOKENS_PER_ACCOUNT,
        })
        .await?;
    Ok(added.then_some(text))
}

/// Đăng nhập bằng mã: mã còn hạn và đúng là của `username` thì gia hạn thêm `TOKEN_DAYS` ngày và trả tài khoản. `None`:
/// mã sai, hết hạn, đã thu hồi, hay không có tài khoản. Khoá tài khoản, xác minh Gmail do người gọi kiểm như với mật khẩu.
pub async fn redeem(
    shared: &Shared,
    username: &str,
    token: &str,
) -> Result<Option<Account>, StoreError> {
    let user = normalize_username(username);
    let Some(token) = digest(token) else {
        return Ok(None);
    };
    // Tên không thể là tài khoản: như mã sai (được đếm), không hỏi database.
    if game_core::rules::impossible_username(&user) {
        return Ok(None);
    }
    // Đọc tài khoản trước khi dùng mã: mật khẩu đổi ngay sau đó thì phiên này còn giữ băm cũ và bị EnterGame chặn
    // (`AccountError::PasswordChanged`), không lọt qua lần thu hồi.
    let Some(account) = shared.store.find_account(&user).await? else {
        return Ok(None);
    };
    let now = (shared.clock)();
    let used = shared
        .store
        .login_token_use(LoginTokenUse {
            username: &user,
            token,
            now,
            expires_at: now + TOKEN_TTL_MS,
        })
        .await?;
    Ok(used.then_some(account))
}

/// Bỏ ghi nhớ một máy: xoá đúng mã đó của `username`. `false` khi không có mã như thế.
pub async fn forget(shared: &Shared, username: &str, token: &str) -> Result<bool, StoreError> {
    let Some(token) = digest(token) else {
        return Ok(false);
    };
    shared
        .store
        .login_token_remove(&normalize_username(username), token)
        .await
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_token_is_64_hex_digits_and_its_digest_is_the_sha256_of_the_bytes() {
        let (text, hash) = fresh().unwrap();
        assert_eq!(text.len(), TOKEN_BYTES * 2);
        assert!(text
            .bytes()
            .all(|b| b.is_ascii_digit() || (b'a'..=b'f').contains(&b)));
        assert_eq!(digest(&text), Some(hash));
        assert_eq!(digest(&text.to_uppercase()), Some(hash));
        // SHA-256 của 32 byte 0.
        let zeros = "00".repeat(TOKEN_BYTES);
        let want = "66687aadf862bd776c8fc18b8e9f8e20089714856ee233b3902a591d0d5f2925";
        let got: String = digest(&zeros)
            .unwrap()
            .iter()
            .map(|b| format!("{b:02x}"))
            .collect();
        assert_eq!(got, want);
        assert_ne!(fresh().unwrap().0, text);
    }

    #[test]
    fn anything_that_is_not_a_token_has_no_digest() {
        for bad in [
            "",
            "abc",
            &"0".repeat(63),
            &"0".repeat(65),
            &"g".repeat(64),
            &"é".repeat(32),
        ] {
            assert_eq!(digest(bad), None, "{bad}");
        }
    }
}
