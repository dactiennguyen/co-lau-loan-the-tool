//! JWT HS256 cho access token của trang quản trị (docs/rules/admin.md#đăng-nhập). Chỉ nhận đúng header
//! `{"alg":"HS256"}` (không nhận `none` hay thuật toán khác), kiểm chữ ký bằng so sánh thời gian không đổi.

use std::sync::Arc;

use base64::engine::general_purpose::URL_SAFE_NO_PAD as B64;
use base64::Engine;
use hmac::{Hmac, KeyInit, Mac};
use serde::{Deserialize, Serialize};
use sha2::Sha256;

/// `iss` của mọi access token.
pub const ISSUER: &str = "cllt-admin";
/// Khoá ký ít nhất chừng này byte (`GAME_ADMIN_JWT_SECRET`).
pub const SECRET_MIN: usize = 32;
const HEADER: &str = r#"{"alg":"HS256","typ":"JWT"}"#;

/// Nội dung access token.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Claims {
    pub iss: String,
    /// Mã tài khoản quản trị (chuỗi, như chuẩn JWT).
    pub sub: String,
    /// Tên đăng nhập.
    pub name: String,
    /// Lần đăng nhập: `family` của refresh token.
    pub sid: String,
    /// `password_changed_at` lúc cấp (ms Unix): đổi mật khẩu thì token cũ hết dùng.
    pub pwd: u64,
    /// `token_epoch` của tài khoản lúc cấp: mỗi lần khoá tăng số này, nên token cấp trước lúc khoá hết dùng hẳn, kể cả
    /// sau khi mở khoá. Token cũ không có trường này đọc là 0.
    #[serde(default)]
    pub ep: u64,
    /// Giây Unix.
    pub iat: u64,
    /// Giây Unix.
    pub exp: u64,
}

/// Khoá ký HS256.
#[derive(Clone)]
pub struct Keys(Arc<[u8]>);

impl Keys {
    pub fn new(secret: &[u8]) -> Self {
        Self(secret.into())
    }

    /// Khoá ngẫu nhiên (khi không đặt `GAME_ADMIN_JWT_SECRET`): khởi động lại thì access token cũ hết dùng, trang quản
    /// trị tự lấy token mới bằng refresh token.
    pub fn random() -> Self {
        let mut raw = [0u8; 32];
        getrandom::fill(&mut raw).expect("hệ điều hành cho số ngẫu nhiên");
        Self::new(&raw)
    }

    fn mac(&self, signed: &str) -> Hmac<Sha256> {
        let mut m =
            <Hmac<Sha256> as KeyInit>::new_from_slice(&self.0).expect("HMAC nhận khoá mọi độ dài");
        m.update(signed.as_bytes());
        m
    }

    pub fn sign(&self, c: &Claims) -> String {
        let body = serde_json::to_vec(c).expect("Claims ra JSON được");
        let signed = format!("{}.{}", B64.encode(HEADER), B64.encode(body));
        let sig = self.mac(&signed).finalize().into_bytes();
        format!("{signed}.{}", B64.encode(sig))
    }

    /// Token đúng chữ ký, đúng `iss`, chưa hết hạn lúc `now_ms`.
    pub fn verify(&self, token: &str, now_ms: u64) -> Option<Claims> {
        let mut parts = token.split('.');
        let (h, p, s) = (parts.next()?, parts.next()?, parts.next()?);
        if parts.next().is_some() {
            return None;
        }
        let header: serde_json::Value = serde_json::from_slice(&B64.decode(h).ok()?).ok()?;
        if header.get("alg").and_then(|v| v.as_str()) != Some("HS256") {
            return None;
        }
        let sig = B64.decode(s).ok()?;
        self.mac(&format!("{h}.{p}")).verify_slice(&sig).ok()?;
        let c: Claims = serde_json::from_slice(&B64.decode(p).ok()?).ok()?;
        (c.iss == ISSUER && c.exp.saturating_mul(1000) > now_ms).then_some(c)
    }
}
