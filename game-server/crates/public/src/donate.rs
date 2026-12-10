//! Ủng hộ trên trang web (`docs/rules/public-api.md#ủng-hộ`, luật: docs/rules/donate.md):
//! - `GET /donate/config`: ngân hàng, mẫu nội dung, các mức gợi ý cho trang web `/donate` (không có tỉ lệ Ken).
//! - `GET /donate/mine`: nội dung chuyển khoản của người đang đăng nhập và các lần ủng hộ của họ (không có Ken).
//! - `POST /donate/webhook/sieuthicode`: SieuThiCode báo giao dịch ngân hàng; header `signature` là khoá webhook (đặt
//!   trên trang quản trị, hay `GAME_PUBLIC_DONATE_SECRET`; `game_server::donate::WebhookKeys`). Không bọc envelope: trả `{status, msg}` như dịch vụ chờ.

use axum::body::Bytes;
use axum::extract::State;
use axum::http::{HeaderMap, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::Json;
use game_server::donate::KeyCheck;
use serde::Serialize;
use serde_json::Value;

use game_core::donate::{memo, BankTx, DonateError, Donation, DonationStatus};

use super::Public;

/// Thân webhook lớn nhất (một lần báo có thể gồm nhiều giao dịch).
pub const WEBHOOK_BODY_MAX: usize = 256 * 1024;
/// Số giao dịch nhiều nhất một lần báo.
pub const WEBHOOK_TX_MAX: usize = 500;
/// Số lần ủng hộ trả về ở `/donate/mine`.
pub const MINE_MAX: usize = 20;

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct BankOut {
    name: String,
    bin: String,
    account_number: String,
    account_name: String,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ConfigOut {
    enabled: bool,
    /// `null` khi tắt hay chưa có ngân hàng.
    bank: Option<BankOut>,
    memo_template: String,
    min_amount: u64,
    step_amount: u64,
    presets: Vec<u64>,
}

pub(crate) async fn config(State(p): State<Public>) -> Json<ConfigOut> {
    let r = p.shared.cat().donate.clone();
    let open = r.enabled && r.has_bank();
    Json(ConfigOut {
        enabled: open,
        bank: open.then(|| BankOut {
            name: r.bank.name.clone(),
            bin: r.bank.bin.clone(),
            account_number: r.bank.account_number.clone(),
            account_name: r.bank.account_name.clone(),
        }),
        memo_template: r.memo_template,
        min_amount: r.min_amount,
        step_amount: r.step_amount,
        presets: r.presets,
    })
}

/// Trạng thái người chơi thấy: đã nhận, đang xử lý, đang chờ ban quản trị kiểm tra, không ghi nhận.
fn player_status(s: DonationStatus) -> &'static str {
    match s {
        DonationStatus::Credited => "done",
        DonationStatus::Processing | DonationStatus::Failed => "processing",
        DonationStatus::Ignored | DonationStatus::Outgoing => "closed",
        DonationStatus::NoMatch
        | DonationStatus::NoCharacter
        | DonationStatus::BelowMin
        | DonationStatus::Disabled => "review",
    }
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct MineRow {
    id: u64,
    amount: u64,
    /// `done`, `processing`, `review`, `closed`.
    status: &'static str,
    /// ms Unix.
    at: u64,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Mine {
    username: String,
    /// Nội dung chuyển khoản của tài khoản này.
    memo: String,
    donations: Vec<MineRow>,
}

fn mine_row(d: &Donation) -> MineRow {
    MineRow {
        id: d.id,
        amount: d.amount,
        status: player_status(d.status),
        at: d.created_at,
    }
}

pub(crate) async fn mine(State(p): State<Public>, headers: HeaderMap) -> Response {
    let a = match super::account::session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    let list = match p.shared.store.donations_of(&a.username, MINE_MAX).await {
        Ok(l) => l,
        Err(e) => return super::ApiError::server(e).into_response(),
    };
    let template = p.shared.cat().donate.memo_template.clone();
    Json(Mine {
        memo: memo::fill(&template, &a.username),
        username: a.username,
        donations: list.iter().map(mine_row).collect(),
    })
    .into_response()
}

/// Số tiền SieuThiCode gửi: số nguyên, số thực, hay chuỗi số. Chuỗi có dấu phân cách hàng nghìn kiểu Việt Nam
/// (`100.000`, `100,000`) đọc là số nguyên; chuỗi khác không đọc được thì 0 (dòng `failed`, ghi chú `amount=0`).
fn amount_of(v: &Value) -> i64 {
    match v {
        Value::Number(n) => n
            .as_i64()
            .or_else(|| n.as_f64().filter(|f| f.is_finite()).map(|f| f as i64))
            .unwrap_or(0),
        Value::String(s) => text_amount(s.trim()).unwrap_or(0),
        _ => 0,
    }
}

fn text_amount(s: &str) -> Option<i64> {
    if let Ok(v) = s.parse::<i64>() {
        return Some(v);
    }
    // `1.000.000` / `1,000,000`: nhóm 3 chữ số sau nhóm đầu 1–3 chữ số, cùng một dấu.
    for sep in ['.', ','] {
        let mut parts = s.split(sep);
        let head = parts.next().unwrap_or("");
        let rest: Vec<&str> = parts.collect();
        let digits = |p: &str| !p.is_empty() && p.bytes().all(|b| b.is_ascii_digit());
        if !rest.is_empty()
            && digits(head)
            && head.len() <= 3
            && rest.iter().all(|p| p.len() == 3 && digits(p))
        {
            return format!("{head}{}", rest.concat()).parse().ok();
        }
    }
    s.parse::<f64>()
        .ok()
        .filter(|v| v.is_finite())
        .map(|v| v as i64)
}

/// Chữ của một trường: chuỗi, số (mã giao dịch dạng số) hay `null`/thiếu (chuỗi rỗng).
fn text_of(v: Option<&Value>) -> String {
    match v {
        Some(Value::String(s)) => s.clone(),
        Some(Value::Number(n)) => n.to_string(),
        _ => String::new(),
    }
}

/// Một giao dịch trong thân webhook, đọc dễ dãi: trường sai kiểu không làm hỏng cả lô (dịch vụ sẽ báo lại mãi).
fn hook_tx(v: &Value) -> BankTx {
    BankTx {
        tx_id: text_of(v.get("transactionID")),
        description: text_of(v.get("description")),
        amount: v.get("amount").map_or(0, amount_of),
        incoming: text_of(v.get("type")).trim().eq_ignore_ascii_case("IN"),
    }
}

#[derive(Serialize)]
struct HookReply {
    status: bool,
    msg: String,
}

fn reply(code: StatusCode, ok: bool, msg: impl Into<String>) -> Response {
    (
        code,
        Json(HookReply {
            status: ok,
            msg: msg.into(),
        }),
    )
        .into_response()
}

pub(crate) async fn webhook(State(p): State<Public>, headers: HeaderMap, body: Bytes) -> Response {
    let given = headers
        .get("signature")
        .and_then(|v| v.to_str().ok())
        .unwrap_or("");
    match p.shared.donate_keys.check(given) {
        KeyCheck::Ok => {}
        KeyCheck::Off => {
            return reply(
                StatusCode::SERVICE_UNAVAILABLE,
                false,
                game_i18n::vi(&DonateError::WebhookOff),
            )
        }
        KeyCheck::Bad => {
            tracing::warn!("[ủng hộ] webhook sai chữ ký");
            return reply(
                StatusCode::UNAUTHORIZED,
                false,
                game_i18n::vi(&DonateError::BadSignature),
            );
        }
    }
    let Ok(req) = serde_json::from_slice::<Value>(&body) else {
        tracing::warn!("[ủng hộ] webhook thân không đọc được");
        return reply(StatusCode::BAD_REQUEST, false, "Bad request");
    };
    let list = match req.get("transactions") {
        Some(Value::Array(list)) => list.as_slice(),
        _ => &[],
    };
    // Quá nhiều thì từ chối cả lô (dịch vụ báo lại), không bỏ ngầm phần sau.
    if list.len() > WEBHOOK_TX_MAX {
        tracing::warn!(
            "[ủng hộ] webhook {} giao dịch một lần, quá {WEBHOOK_TX_MAX}",
            list.len()
        );
        return reply(
            StatusCode::PAYLOAD_TOO_LARGE,
            false,
            "Too many transactions",
        );
    }
    let mut failed = 0usize;
    for t in list {
        let tx = hook_tx(t);
        if let Err(e) = game_server::donate::receive(&p.shared, tx).await {
            tracing::error!("[ủng hộ] ghi giao dịch lỗi: {e:?}");
            failed += 1;
        }
    }
    if failed > 0 {
        // Dịch vụ báo lại sau: giao dịch đã ghi không ghi hai lần, dòng dở được gửi lại.
        return reply(StatusCode::INTERNAL_SERVER_ERROR, false, "Internal error");
    }
    reply(StatusCode::OK, true, "OK")
}

#[cfg(test)]
mod tests {
    use super::*;
    use serde_json::json;

    #[test]
    fn amounts_read_numbers_and_vietnamese_strings() {
        let cases = [
            (json!(100000), 100_000),
            (json!(30000.0), 30_000),
            (json!("5000"), 5_000),
            (json!(" 100.000 "), 100_000),
            (json!("1.000.000"), 1_000_000),
            (json!("100,000"), 100_000),
            (json!("100.5"), 100),
            (json!("1.00.000"), 0),
            (json!("abc"), 0),
            (json!(null), 0),
            (json!(-70000), -70_000),
        ];
        for (v, want) in cases {
            assert_eq!(amount_of(&v), want, "{v}");
        }
    }

    #[test]
    fn a_transaction_with_odd_fields_still_reads() {
        let tx = hook_tx(
            &json!({ "transactionID": 12345, "description": null, "amount": "50.000", "type": "in" }),
        );
        assert_eq!(
            (
                tx.tx_id.as_str(),
                tx.description.as_str(),
                tx.amount,
                tx.incoming
            ),
            ("12345", "", 50_000, true)
        );
        let tx = hook_tx(&json!({}));
        assert_eq!((tx.tx_id.as_str(), tx.amount, tx.incoming), ("", 0, false));
    }
}
