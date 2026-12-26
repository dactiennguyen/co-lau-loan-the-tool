//! Thông báo hẹn giờ (docs/rules/admin.md#thông-báo-hẹn-giờ): mỗi 10 giây xem thông báo nào tới mốc, giữ mốc trong
//! database (`announcement_claim`) rồi mới gửi ở kênh chat Hệ Thống (s2c Chat kênh 2, như tin gõ ở terminal), nên khởi
//! động lại không gửi lại mốc đã gửi. Thư gửi kèm (một lần) chạy nền.

use serde_json::{json, Value};

use game_core::announce::{self, Announcement, MAIL_KEY};
use game_core::mail::{MailText, NewMail};
use game_storage::{AuditEntry, PlayerFilter, LIST_MAX};

use crate::handlers::mail::push;
use crate::prelude::*;

pub const TICK_EVERY: Duration = Duration::from_secs(10);
/// Người làm của các dòng lịch sử thao tác do server tự ghi.
pub const ACTOR: &str = "system";

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(TICK_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        fire(&shared, (shared.clock)()).await;
    }
}

/// Gửi các thông báo tới mốc lúc `now` (`announce::due`); trả số thông báo đã gửi. Lỗi database chỉ ghi log, để lần
/// sau.
pub async fn fire(shared: &Shared, now: u64) -> usize {
    let list = match shared.store.announcements().await {
        Ok(l) => l,
        Err(e) => {
            tracing::error!("không đọc được thông báo hẹn giờ: {e:?}");
            return 0;
        }
    };
    let mut n = 0;
    for a in list {
        let Some(slot) = announce::due(&a, now) else {
            continue;
        };
        // Giữ dấu việc từ trước khi ghi "đã gửi mốc này": dừng server giữa lúc ghi dấu và lúc gửi thì `serve` chờ, mốc
        // đã ghi không bị bỏ dở.
        let _firing = shared.shutdown.job();
        match shared.store.announcement_claim(a.id, slot, now).await {
            Ok(true) => {}
            // Đã gửi mốc này (server khác, hay vừa tắt).
            Ok(false) => continue,
            Err(e) => {
                tracing::error!("không giữ được mốc thông báo {}: {e:?}", a.id);
                continue;
            }
        }
        let sent = send(shared, &a, now).await;
        tracing::info!("Thông báo hẹn giờ {} tới {} người.", a.id, sent.recipients);
        audit(
            shared,
            "announcement.fire",
            &a,
            json!({ "slot": slot }),
            sent.json(),
            now,
        )
        .await;
        n += 1;
    }
    n
}

/// Kết quả một lần gửi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Sent {
    /// Số người đang online nhận ở kênh chat.
    pub recipients: usize,
    /// Lần này bắt đầu gửi thư tới mọi nhân vật (chạy nền).
    pub mailing: bool,
}

impl Sent {
    pub fn json(self) -> Value {
        json!({ "recipients": self.recipients, "mailing": self.mailing })
    }
}

/// Gửi `a` ngay (không đụng lịch): mọi người đang online nhận ở kênh chat Hệ Thống; có thư mà chưa gửi thư lần nào thì
/// giữ việc gửi thư rồi gửi nền tới mọi nhân vật (khoá chống trùng `announcement:<mã>`).
pub async fn send(shared: &Shared, a: &Announcement, now: u64) -> Sent {
    let recipients = shared.presence.announce(&a.text);
    let mut mailing = false;
    if let Some(title) = &a.mail_title {
        // Dấu "đã gửi thư" ghi một lần và giữ mãi: việc gửi phải được `serve` chờ từ **trước** khi ghi dấu, không thì
        // server dừng đúng giữa hai bước sẽ thấy không còn việc nào và bỏ hẳn lá thư.
        let busy = shared.shutdown.job();
        match shared.store.announcement_mail_claim(a.id, now).await {
            Ok(true) => {
                mailing = true;
                let job = mail_all(shared.clone(), a.clone(), title.clone(), now);
                shared.spawn_job(async move {
                    let _busy = busy;
                    job.await;
                });
            }
            Ok(false) => {}
            Err(e) => tracing::error!("không giữ được việc gửi thư của thông báo {}: {e:?}", a.id),
        }
    }
    Sent {
        recipients,
        mailing,
    }
}

/// Thư tới mọi nhân vật (đọc theo trang `LIST_MAX`), người online nhận MailNew ngay. Xong ghi một dòng lịch sử.
async fn mail_all(shared: Shared, a: Announcement, title: String, now: u64) {
    let key = format!("{MAIL_KEY}{}", a.id);
    let sender = crate::text::tr(&MailText::Sender);
    let (mut offset, mut sent, mut duplicate, mut failed) = (0usize, 0u32, 0u32, 0u32);
    loop {
        let page = match shared
            .store
            .search(&PlayerFilter::default(), LIST_MAX, offset)
            .await
        {
            Ok(p) => p,
            Err(e) => {
                tracing::error!(
                    "thông báo {}: không đọc được danh sách nhân vật: {e:?}",
                    a.id
                );
                failed += 1;
                break;
            }
        };
        let n = page.rows.len();
        offset += n;
        for row in page.rows {
            // Bộ lọc mặc định chỉ có nhân vật (`CharacterScope::With`), nên dòng nào cũng có mã.
            let Some(id) = row.character_id else { continue };
            let mail = NewMail::system(sender.clone(), title.clone(), a.text.clone())
                .with_key(key.clone());
            match shared.store.send_mail(id, mail, now).await {
                Ok(Some(m)) => {
                    sent += 1;
                    push(&shared, id, &m);
                }
                Ok(None) => duplicate += 1,
                Err(e) => {
                    tracing::error!("thông báo {}: không gửi được thư cho {id}: {e:?}", a.id);
                    failed += 1;
                }
            }
        }
        if n < LIST_MAX {
            break;
        }
    }
    audit(
        &shared,
        "announcement.mail",
        &a,
        json!({ "title": title }),
        json!({ "sent": sent, "duplicate": duplicate, "failed": failed }),
        (shared.clock)(),
    )
    .await;
}

async fn audit(
    shared: &Shared,
    action: &str,
    a: &Announcement,
    request: Value,
    result: Value,
    at: u64,
) {
    let entry = AuditEntry {
        id: 0,
        at,
        actor: ACTOR.to_string(),
        action: action.to_string(),
        target: Some(format!("announcement:{}", a.id)),
        request: request.to_string(),
        result: Some(result.to_string()),
        ok: true,
    };
    if let Err(e) = shared.store.audit(entry).await {
        tracing::error!("không ghi được lịch sử {action}: {e:?}");
    }
}
