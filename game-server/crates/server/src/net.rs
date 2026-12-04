//! Nhận kết nối TCP, task đọc gói, ghi gói có hạn giờ (README.md, mục "Giao thức").

use tokio::net::TcpListener;
use tokio::sync::mpsc;

use game_protocol::{read_frame, write_frame};

use crate::prelude::*;

pub async fn serve(listener: TcpListener, shared: Shared) -> std::io::Result<()> {
    tokio::spawn(crate::tasks::boss::run(shared.clone()));
    tokio::spawn(crate::tasks::map_boss::run(shared.clone()));
    tokio::spawn(crate::tasks::ground::run(shared.clone()));
    tokio::spawn(crate::tasks::market::run(shared.clone()));
    tokio::spawn(crate::tasks::events::run(shared.clone()));
    tokio::spawn(crate::tasks::history::run(shared.clone()));
    tokio::spawn(crate::tasks::metrics::run(shared.clone()));
    loop {
        let (stream, peer) = listener.accept().await?;
        let _ = stream.set_nodelay(true);
        let shared = shared.clone();
        tokio::spawn(async move {
            let (mut r, mut w) = stream.into_split();
            // `_slot` giữ chỗ của IP tới khi kết nối đóng.
            let Some(_slot) = shared.limits.connect(peer.ip()) else {
                eprintln!("[{peer}] đóng: quá nhiều kết nối từ một IP");
                let _ = fail(&mut w, "Quá nhiều kết nối từ địa chỉ này").await;
                return;
            };
            // Task riêng đọc trọn từng gói, để vòng chính chờ được cả đồng hồ lượt mà không cắt ngang gói đang đọc dở.
            let (tx, rx) = mpsc::channel(32);
            let reader = tokio::spawn(async move {
                loop {
                    let f = read_frame(&mut r).await;
                    let stop = f.is_err();
                    if tx.send(f).await.is_err() || stop {
                        break;
                    }
                }
            });
            if let Err(reason) = handle(rx, &mut w, &shared, peer).await {
                eprintln!("[{peer}] đóng: {reason}");
            }
            reader.abort();
        });
    }
}

pub type Incoming = mpsc::Receiver<Result<Frame, FrameError>>;

pub async fn handle<W>(
    mut rx: Incoming,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut conn = Conn {
        id: shared.next_conn.fetch_add(1, Ordering::Relaxed),
        ..Conn::default()
    };
    let r = crate::router::run(&mut rx, w, shared, peer, &mut conn).await;
    leave_game(shared, &mut conn, peer).await;
    r
}

pub(crate) async fn send<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
    body: &[u8],
) -> Result<(), String> {
    match tokio::time::timeout(WRITE_TIMEOUT, write_frame(w, opcode, body)).await {
        Ok(r) => r.map_err(|e| e.to_string()),
        Err(_) => Err("ghi gói quá lâu (client không đọc)".into()),
    }
}

pub(crate) async fn fail<W: AsyncWrite + Unpin>(w: &mut W, message: &str) -> Result<(), String> {
    // Qua `send` (có hạn giờ): client không đọc thì không treo phiên trong game mãi.
    let _ = send(w, s2c::ERROR, &crate::packets::auth::reason_body(message)).await;
    Err(message.to_string())
}

/// Như `fail` với câu của enum lời.
pub(crate) async fn fail_with<W: AsyncWrite + Unpin, M: game_core::action::Msg + ?Sized>(
    w: &mut W,
    msg: &M,
) -> Result<(), String> {
    fail(w, &crate::text::tr(msg)).await
}

/// Opcode không thuộc nhóm gói đang xử lý: gửi Error rồi trả `Err` để đóng kết nối.
pub(crate) async fn unknown_opcode<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
) -> Result<(), String> {
    fail_with(
        w,
        &game_core::action::ProtocolError::UnknownOpcode { opcode },
    )
    .await
}

/// Gói của client sai bố cục (`packet`: tên gói, ví dụ `"Challenge"`): gửi Error rồi trả `Err` để đóng kết nối.
pub(crate) async fn bad_layout<W: AsyncWrite + Unpin>(
    w: &mut W,
    packet: &str,
) -> Result<(), String> {
    let e = game_core::action::ProtocolError::BadLayout {
        packet: packet.to_string(),
    };
    fail_with(w, &e).await
}
