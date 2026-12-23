//! Mã ghi nhớ máy của `MemoryStore` (`crate::login_tokens`).

use super::MemoryStore;
use crate::{BoxFuture, LoginTokenStore, LoginTokenUse, NewLoginToken, StoreError};

/// Một mã đã cấp.
#[derive(Debug, Clone, PartialEq, Eq)]
pub(crate) struct MemoryLoginToken {
    token: [u8; 32],
    username: String,
    device_id: String,
    created_at: u64,
    last_used_at: u64,
    expires_at: u64,
}

impl MemoryStore {
    /// Xoá mọi mã ghi nhớ của tài khoản (đổi mật khẩu, khoá tài khoản). Gọi được khi đang giữ `inner`.
    pub(crate) fn forget_devices(&self, username: &str) {
        self.login_tokens
            .lock()
            .unwrap()
            .retain(|t| t.username != username);
    }
}

impl LoginTokenStore for MemoryStore {
    fn login_token_add<'a>(
        &'a self,
        t: NewLoginToken<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        // Giữ `inner` tới khi thêm xong: `set_password` và `lock` cũng giữ `inner` lúc xoá mã.
        let m = self.inner.lock().unwrap();
        let known = m
            .accounts
            .get(t.username)
            .is_some_and(|a| a.hash == t.password && !a.locked_at(t.now));
        if known {
            let mut all = self.login_tokens.lock().unwrap();
            all.retain(|o| {
                o.username != t.username
                    || (t.now < o.expires_at
                        && (t.device_id.is_empty() || o.device_id != t.device_id))
            });
            all.push(MemoryLoginToken {
                token: t.token,
                username: t.username.to_string(),
                device_id: t.device_id.to_string(),
                created_at: t.now,
                last_used_at: t.now,
                expires_at: t.expires_at,
            });
            // Thừa thì bỏ mã lâu không dùng nhất (không bao giờ là mã vừa thêm).
            let mut mine: Vec<(u64, u64, [u8; 32])> = all
                .iter()
                .filter(|o| o.username == t.username && o.token != t.token)
                .map(|o| (o.last_used_at, o.created_at, o.token))
                .collect();
            mine.sort_unstable_by(|a, b| b.cmp(a));
            let dropped: Vec<[u8; 32]> = mine
                .into_iter()
                .skip(t.keep.saturating_sub(1))
                .map(|(_, _, token)| token)
                .collect();
            all.retain(|o| !dropped.contains(&o.token));
        }
        Box::pin(async move { Ok(known) })
    }

    fn login_token_use<'a>(
        &'a self,
        u: LoginTokenUse<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut all = self.login_tokens.lock().unwrap();
        let found = all
            .iter_mut()
            .find(|t| t.token == u.token && t.username == u.username && u.now < t.expires_at)
            .map(|t| {
                t.last_used_at = u.now;
                t.expires_at = u.expires_at;
            });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn login_token_remove<'a>(
        &'a self,
        username: &'a str,
        token: [u8; 32],
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut all = self.login_tokens.lock().unwrap();
        let before = all.len();
        all.retain(|t| !(t.token == token && t.username == username));
        let removed = all.len() != before;
        Box::pin(async move { Ok(removed) })
    }

    fn login_token_count<'a>(
        &'a self,
        username: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let all = self.login_tokens.lock().unwrap();
        let n = all
            .iter()
            .filter(|t| t.username == username && now < t.expires_at)
            .count() as u64;
        Box::pin(async move { Ok(n) })
    }
}
