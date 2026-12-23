//! Sứ quân đợt 2b (docs/rules/clan.md): chi tiết một sứ quân (lệnh 2), lịch sử kênh sứ quân (ClanChat), mục tiêu tuần 2
//! (Điểm năng động), mã sứ quân từ sequence.

use game_core::clan::{Actor, Book, ClanError, Plan};

use crate::packets::clan_info::{chat_history_body, detail_body};
use crate::prelude::*;

/// ClanChat thay cả kênh sứ quân của `character` (không ở sứ quân: rỗng, client xoá kênh).
pub(super) fn history_body(book: &Book, character: i64) -> Vec<u8> {
    chat_history_body(true, book.chat_of(character))
}

/// ClanChat lúc vào game của `character`; `None` khi kênh rỗng (chưa ở sứ quân, chưa ai nói): client vừa vào game chưa có
/// dòng nào để xoá.
pub(super) fn history_of(book: &Book, character: i64) -> Option<Vec<u8>> {
    let lines = book.chat_of(character);
    (!lines.is_empty()).then(|| chat_history_body(true, lines))
}

/// Lúc vào game, sau Config (game gốc gửi `s2c/1266` cờ 1 lúc vào game, Đo gói). Sổ đang bị một lệnh giữ (đang ghi
/// database) thì không chờ: xếp hàng (`queue.rs`), gói tới sau qua kênh của người đó, vẫn thay cả kênh như thường.
pub(super) async fn history<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
) -> SessionResult {
    let read = shared
        .clans
        .book
        .try_lock()
        .ok()
        .map(|book| history_of(&book, me));
    match read {
        Some(Some(b)) => send(w, s2c::CLAN_CHAT, &b).await,
        Some(None) => Ok(()),
        None => {
            super::queue::push(shared, super::queue::Job::History(me)).await;
            Ok(())
        }
    }
}

/// Lệnh 2: chi tiết sứ quân `id` (hộp `sqbg` của game gốc).
pub(super) async fn detail<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    id: u32,
    now: u64,
) -> SessionResult {
    let body = shared
        .clans
        .lock()
        .await
        .detail(id, me, now)
        .map(|d| detail_body(&d));
    match body {
        Some(b) => send(w, s2c::CLAN, &b).await,
        None => notice_with(w, &ClanError::NoSuchClan).await,
    }
}

/// Lấy mã cho sứ quân sắp lập: kiểm luật trước (lệnh bị từ chối thì không tốn mã), rồi `clan_next_id`. `None` khi đã gửi
/// câu từ chối hay lỗi.
pub(super) async fn new_id<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    actor: &Actor,
    name: &str,
    flag: u8,
    now: u64,
) -> SessionResult<Option<u32>> {
    let check = shared
        .clans
        .lock()
        .await
        .create(actor, name, flag, 0, now)
        .map(|_| ());
    if let Err(e) = check {
        notice_with(w, &e).await?;
        return Ok(None);
    }
    match shared.store.clan_next_id().await {
        Ok(id) => Ok(Some(id)),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (mã sứ quân): {e:?}");
            fail_with(w, &CommonError::ServerError).await?;
            Ok(None)
        }
    }
}

/// Người chơi nói `text` (đã làm sạch) trên kênh sứ quân (`presence::chat`): vào lịch sử, việc nền ghi sau.
pub(crate) async fn said(shared: &Shared, character: i64, text: &str) {
    let now = (shared.clock)();
    shared.clans.lock().await.said(character, text, now);
}

/// `points` điểm năng động `character` vừa nhận (`session::act_with`, vào trận Bạch Hổ): mục tiêu tuần 2. Xếp hàng
/// (`queue.rs`): thao tác vừa xong (cả trận vừa hết) không chờ khoá sổ.
pub(crate) async fn activity(shared: &Shared, character: i64, points: u32) {
    if points == 0 {
        return;
    }
    let job = super::queue::Job::Activity {
        character,
        points,
        at: (shared.clock)(),
    };
    super::queue::push(shared, job).await;
}

/// [`activity`] dưới khoá sổ (task của hàng việc gọi); `at`: lúc nhận điểm.
pub(super) async fn activity_now(shared: &Shared, character: i64, points: u32, at: u64) {
    let mut book = shared.clans.lock().await;
    if let Some((id, say)) = book.activity(character, points, at) {
        let plan = Plan {
            says: vec![(id, say)],
            ..Plan::default()
        };
        super::fan_out(shared, &mut book, &plan, character, at);
    }
}
