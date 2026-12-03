//! Dòng menu NPC server tự làm (`docs/rules/npc-menu.md#dòng-server-tự-làm`): Đổi lượng và Điểm năng động của Hương
//! Lão Trần Bá, như `s2c/57` của game gốc: menu con trong cùng hộp thoại, chọn là làm ngay, không hỏi lại.
//! `world::choose` đã kiểm đúng NPC, cùng bản đồ và khoảng cách; mỗi lần bấm vẫn có đúng một gói trả lời (NpcSay,
//! Notice hay NpcClose; đổi được thì Notice rồi CharacterInfo).

use game_core::activity;
use game_core::npc_menu::{self, Action, Dynamic, Open, Row};
use game_core::shops::{self, EXCHANGE_TEXT};

use crate::packets::quests::npc_say_body;
use crate::prelude::*;

/// Bấm dòng lá `action` của menu NPC: gửi menu con.
pub(crate) async fn open<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    name: &str,
    action: Action,
) -> Result<(), String> {
    conn.npc_menu = None;
    match action {
        Action::Luong => {
            let mut menu = None;
            let mut rates = None;
            act(w, shared, conn, peer, |cat, p, _| {
                menu = Some(shops::exchange_menu(cat, p, npc)?);
                rates = Some(cat.luong_exchange.clone());
                Ok(())
            })
            .await?;
            let (Some(menu), Some(rates)) = (menu, rates) else {
                return Ok(()); // `act` đã báo
            };
            if menu.is_empty() {
                return notice(w, &npc_menu::unavailable_notice(npc_menu::LUONG_LABEL)).await;
            }
            let rows: Vec<Row> = menu
                .iter()
                .enumerate()
                .map(|(i, e)| (i as u8, e.label.clone()))
                .collect();
            send(
                w,
                s2c::NPC_SAY,
                &npc_say_body(npc, name, EXCHANGE_TEXT, &rows),
            )
            .await?;
            conn.npc_menu = Some(Open {
                npc,
                path: None,
                dynamic: Some(Dynamic::Luong {
                    options: menu.iter().map(|e| e.option).collect(),
                    rates,
                }),
            });
        }
        Action::Activity => {
            let today = (shared.today)();
            let Some(used) = used(w, shared, peer, today).await? else {
                return Ok(());
            };
            let mut text = None;
            act(w, shared, conn, peer, |cat, p, _| {
                text = Some(activity::text(cat, p, today, used));
                Ok(())
            })
            .await?;
            let Some(text) = text else {
                return Ok(());
            };
            let rows: Vec<Row> = activity::ROWS
                .iter()
                .enumerate()
                .map(|(i, l)| (i as u8, l.to_string()))
                .collect();
            send(w, s2c::NPC_SAY, &npc_say_body(npc, name, &text, &rows)).await?;
            conn.npc_menu = Some(Open {
                npc,
                path: None,
                dynamic: Some(Dynamic::Activity),
            });
        }
    }
    Ok(())
}

/// Bấm nút `row` của menu con server dựng (`open.dynamic`).
#[allow(clippy::too_many_arguments)]
pub(crate) async fn choose<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    name: &str,
    dynamic: Dynamic,
    row: u8,
) -> Result<(), String> {
    match dynamic {
        Dynamic::Luong { options, rates } => {
            let Some(&option) = options.get(row as usize) else {
                return send(w, s2c::NPC_CLOSE, &[]).await;
            };
            conn.npc_menu = None;
            plain(w, shared, conn, peer, |cat, p, out| {
                if cat.luong_exchange != rates {
                    return Err(super::smith::SHOP_STALE.into());
                }
                shops::exchange(cat, p, npc, option, out)
            })
            .await
        }
        Dynamic::Activity => match row {
            activity::EXCHANGE => {
                conn.npc_menu = None;
                let today = (shared.today)();
                // Đếm suất và đổi dưới cùng một khoá: hai người đổi cùng lúc không vượt `slots`.
                let r = {
                    let _slot = shared.activity.lock().await;
                    let Some(used) = used(w, shared, peer, today).await? else {
                        return Ok(());
                    };
                    act(w, shared, conn, peer, |cat, p, out| {
                        activity::exchange(cat, p, today, used, out)
                    })
                    .await?
                };
                if let Some((p, out)) = r {
                    send_outcome(w, &shared.cat(), &p, &out, true).await?;
                }
                Ok(())
            }
            activity::HELP => {
                let help =
                    npc_menu::wrap(&activity::help(&shared.cat().activity), npc_menu::LINE_MAX);
                send(
                    w,
                    s2c::NPC_SAY,
                    &npc_say_body(npc, name, &help, &npc_menu::ok()),
                )
                .await?;
                // Hộp chỉ có nút OK: bấm thì đóng (`npc_menu::pick`).
                conn.npc_menu = Some(Open::at(npc, None));
                Ok(())
            }
            activity::CLOSE => {
                // Game gốc không trả gì (client kẹt hộp chờ); bản này đóng.
                conn.npc_menu = None;
                send(w, s2c::NPC_CLOSE, &[]).await
            }
            _ => send(w, s2c::NPC_CLOSE, &[]).await,
        },
    }
}

/// Số suất đã dùng của tuần chứa `today`; lỗi database thì báo lỗi máy chủ và trả `None`.
async fn used<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    today: Date,
) -> Result<Option<u32>, String> {
    match shared
        .store
        .activity_exchanged(activity::week_of(today))
        .await
    {
        Ok(n) => Ok(Some(n)),
        Err(e) => {
            eprintln!("[{peer}] lỗi database: {e:?}");
            fail(w, SERVER_ERROR).await.map(|()| None)
        }
    }
}
