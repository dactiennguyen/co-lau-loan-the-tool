//! Phiên đăng nhập trên web (`docs/rules/public-api.md#phiên-đăng-nhập`): token JWT HS256 ký bằng
//! `GAME_PUBLIC_SESSION_SECRET`, nằm trong cookie HttpOnly `ahlt_session` (SameSite=Strict, Path=/api, 7 ngày). Token mang
//! dấu của băm mật khẩu: đổi mật khẩu (quản trị viên đặt lại) là token cũ hết dùng. Mỗi request đọc lại tài khoản, nên
//! khoá tài khoản có hiệu lực ngay.

use std::sync::Arc;

use base64::engine::general_purpose::URL_SAFE_NO_PAD as B64;
use base64::Engine;
use hmac::{Hmac, KeyInit, Mac};
use serde::{Deserialize, Serialize};
use sha2::Sha256;
use subtle::ConstantTimeEq;

use game_core::model::Account;

pub const COOKIE: &str = "ahlt_session";
/// Đường dẫn của cookie: chỉ gửi tới API, trang web (Next) không nhận được.
pub const COOKIE_PATH: &str = "/api";
/// Token và cookie sống 7 ngày kể từ lúc đăng nhập.
pub const TTL_SECS: u64 = 7 * 24 * 3600;
/// Khoá ký ít nhất chừng này byte.
pub const SECRET_MIN: usize = 32;
/// `iss` của token, khác token của trang quản trị (`cllt-admin`).
pub const ISSUER: &str = "ahlt-web";
const HEADER: &str = r#"{"alg":"HS256","typ":"JWT"}"#;

/// Chuỗi bí mật: `Debug` không in giá trị.
#[derive(Clone, PartialEq, Eq)]
pub struct Secret(pub String);

impl std::fmt::Debug for Secret {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.write_str("Secret(***)")
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Claims {
    pub iss: String,
    /// Tên đăng nhập (chữ thường).
    pub sub: String,
    /// Dấu của băm mật khẩu lúc cấp (`Keys::password_tag`).
    pub pw: String,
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

    fn mac(&self, data: &[u8]) -> Hmac<Sha256> {
        let mut m =
            <Hmac<Sha256> as KeyInit>::new_from_slice(&self.0).expect("HMAC nhận khoá mọi độ dài");
        m.update(data);
        m
    }

    /// HMAC của băm mật khẩu (16 byte đầu, base64): không lộ gì về băm, đổi mật khẩu là đổi dấu.
    pub fn password_tag(&self, a: &Account) -> String {
        let mut m = self.mac(b"pw:");
        m.update(&a.hash);
        m.update(&a.salt);
        B64.encode(&m.finalize().into_bytes()[..16])
    }

    pub fn issue(&self, a: &Account, now_ms: u64) -> String {
        let iat = now_ms / 1000;
        self.sign(&Claims {
            iss: ISSUER.into(),
            sub: a.username.clone(),
            pw: self.password_tag(a),
            iat,
            exp: iat + TTL_SECS,
        })
    }

    pub fn sign(&self, c: &Claims) -> String {
        let body = serde_json::to_vec(c).expect("Claims ra JSON được");
        let signed = format!("{}.{}", B64.encode(HEADER), B64.encode(body));
        let sig = self.mac(signed.as_bytes()).finalize().into_bytes();
        format!("{signed}.{}", B64.encode(sig))
    }

    /// Token đúng chữ ký (chỉ nhận HS256), đúng `iss`, chưa hết hạn lúc `now_ms`.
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
        self.mac(format!("{h}.{p}").as_bytes())
            .verify_slice(&sig)
            .ok()?;
        let c: Claims = serde_json::from_slice(&B64.decode(p).ok()?).ok()?;
        (c.iss == ISSUER && c.exp.saturating_mul(1000) > now_ms).then_some(c)
    }

    /// Token cấp cho đúng mật khẩu hiện tại của `a`.
    pub fn matches(&self, c: &Claims, a: &Account) -> bool {
        c.sub == a.username && bool::from(c.pw.as_bytes().ct_eq(self.password_tag(a).as_bytes()))
    }
}

/// `Set-Cookie` đặt phiên (`token`) hay xoá phiên (`None`).
pub fn cookie(token: Option<&str>, secure: bool) -> String {
    let secure = if secure { "; Secure" } else { "" };
    match token {
        Some(t) => format!(
            "{COOKIE}={t}; Path={COOKIE_PATH}; Max-Age={TTL_SECS}; HttpOnly; SameSite=Strict{secure}"
        ),
        None => format!(
            "{COOKIE}=; Path={COOKIE_PATH}; Max-Age=0; HttpOnly; SameSite=Strict{secure}"
        ),
    }
}

/// Giá trị cookie phiên trong các header `Cookie`.
pub fn from_headers(headers: &axum::http::HeaderMap) -> Option<String> {
    headers
        .get_all(axum::http::header::COOKIE)
        .iter()
        .filter_map(|v| v.to_str().ok())
        .flat_map(|v| v.split(';'))
        .find_map(|kv| {
            let (k, v) = kv.trim().split_once('=')?;
            (k == COOKIE && !v.is_empty()).then(|| v.to_string())
        })
}
