//! Dòng menu NPC server tự làm (`docs/rules/npc-menu.md#dòng-server-tự-làm`): Mã quà tặng, Đổi Kim, Nhiệm vụ hàng
//! ngày và Điểm năng động của Hương Lão Trần Bá, như `s2c/57` của game gốc: menu con trong cùng hộp thoại, chọn là làm
//! ngay, không hỏi lại; Mã quà tặng mở tab Giftcode (như `s2c/1224`). `world::choose` đã kiểm đúng NPC, cùng bản đồ và
//! khoảng cách; mỗi lần bấm vẫn có một gói tắt hộp chờ của client (NpcSay, Notice hay NpcClose; đổi được thì Notice rồi
//! CharacterInfo; Mã quà tặng thì GiftCodeOpen rồi NpcClose).

use game_core::activity;
use game_core::daily;
use game_core::npc_menu::{self, Action, Dynamic, Open, Row};
use game_core::shops::{self, ShopsNotice};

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
) -> SessionResult {
    conn.npc_menu = None;
    match action {
        Action::Kim => {
            let mut menu = None;
            let mut rates = None;
            act(w, shared, conn, peer, |cat, p, _| {
                menu = Some(shops::exchange_menu(cat, p, npc)?);
                rates = Some(cat.kim_exchange.clone());
                Ok(())
            })
            .await?;
            let (Some(menu), Some(rates)) = (menu, rates) else {
                return Ok(()); // `act` đã báo
            };
            if menu.is_empty() {
                return notice_with(w, &npc_menu::unavailable_notice(npc_menu::KIM_LABEL)).await;
            }
            let rows: Vec<Row> = menu
                .iter()
                .enumerate()
                .map(|(i, e)| (i as u8, crate::text::tr(&e.label)))
                .collect();
            send(
                w,
                s2c::NPC_SAY,
                &npc_say_body(
                    npc,
                    name,
                    &crate::text::tr(&ShopsNotice::ExchangeText),
                    &rows,
                ),
            )
            .await?;
            conn.npc_menu = Some(Open {
                npc,
                path: None,
                dynamic: Some(Dynamic::Kim {
                    options: menu.iter().map(|e| e.option).collect(),
                    rates,
                }),
            });
        }
        Action::GiftCode => {
            // Game gốc chỉ gửi `s2c/1224`; NpcClose để client chưa biết GiftCodeOpen không kẹt hộp chờ.
            send(w, s2c::GIFT_CODE_OPEN, &[]).await?;
            send(w, s2c::NPC_CLOSE, &[]).await?;
        }
        Action::Stash => return super::stash::open(w, shared, conn, peer).await,
        Action::Daily => {
            let today = (shared.today)();
            let mut menu = None;
            act(w, shared, conn, peer, |cat, p, _| {
                menu = Some(daily::menu(cat, p, npc, today)?);
                Ok(())
            })
            .await?;
            let Some(menu) = menu else {
                return Ok(()); // `act` đã báo
            };
            let rows: Vec<Row> = menu
                .actions
                .iter()
                .enumerate()
                .map(|(i, (_, label))| (i as u8, crate::text::tr(label)))
                .collect();
            send(
                w,
                s2c::NPC_SAY,
                &npc_say_body(npc, name, &crate::text::tr(&menu.text()), &rows),
            )
            .await?;
            conn.npc_menu = Some(Open {
                npc,
                path: None,
                dynamic: Some(Dynamic::Daily {
                    actions: menu.actions.iter().map(|&(a, _)| a).collect(),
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
                text = Some((
                    activity::text(cat, p, today, used),
                    activity::rows(cat),
                    cat.activity.items.clone(),
                ));
                Ok(())
            })
            .await?;
            let Some((text, labels, items)) = text else {
                return Ok(());
            };
            let rows: Vec<Row> = labels
                .iter()
                .enumerate()
                .map(|(i, l)| (i as u8, crate::text::tr(l)))
                .collect();
            send(
                w,
                s2c::NPC_SAY,
                &npc_say_body(npc, name, &crate::text::tr(&text), &rows),
            )
            .await?;
            conn.npc_menu = Some(Open {
                npc,
                path: None,
                dynamic: Some(Dynamic::Activity { items }),
            });
        }
        Action::WarEnter => return super::clan::war::enter(w, shared, conn, peer).await,
        Action::WarLeave => return super::clan::war::leave(w, shared, conn, peer).await,
        Action::CampEnter
        | Action::CampLeave
        | Action::CampTactics
        | Action::CampSupplies
        | Action::RaidStart
        | Action::WarlordStart
        | Action::RaidEnter
        | Action::SiegeEnter
        | Action::SiegeLeave => {
            return super::clan::npc(w, shared, conn, peer, action).await;
        }
        Action::ArenaEnter
        | Action::ArenaLeave
        | Action::ArenaRules
        | Action::ArenaReward
        | Action::ArenaMatches
        | Action::RankedSignup
        | Action::RankedLeave
        | Action::RankedPoints
        | Action::RankedBoard
        | Action::Close => {
            return super::arena::npc(w, shared, conn, peer, npc, name, action).await;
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
) -> SessionResult {
    match dynamic {
        Dynamic::Kim { options, rates } => {
            let Some(&option) = options.get(row as usize) else {
                return send(w, s2c::NPC_CLOSE, &[]).await;
            };
            conn.npc_menu = None;
            if super::pin_lock::refused(w, shared, conn).await? {
                return Ok(());
            }
            let r = act_as(
                w,
                shared,
                conn,
                peer,
                crate::history::EXCHANGE,
                |cat, p, out| {
                    if cat.kim_exchange != rates {
                        return Err(shops::ShopsError::Stale.into());
                    }
                    shops::exchange(cat, p, npc, option, out)
                },
            )
            .await?;
            if let Some((p, out)) = r {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
            }
            Ok(())
        }
        Dynamic::Daily { actions } => {
            let Some(&action) = actions.get(row as usize) else {
                return send(w, s2c::NPC_CLOSE, &[]).await;
            };
            conn.npc_menu = None;
            let (today, now) = ((shared.today)(), (shared.clock)());
            let r = act(w, shared, conn, peer, |cat, p, out| {
                super::daily::act_with_events(cat, p, npc, action, today, now, out)
            })
            .await?;
            if let Some((p, out)) = r {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                // Hoàn thành nhiệm vụ không có lời báo (game gốc NP1): NpcClose tắt hộp chờ.
                if out.notices.is_empty() {
                    send(w, s2c::NPC_CLOSE, &[]).await?;
                }
            }
            Ok(())
        }
        // NPC của Sự kiện Noel đi đường riêng (`handlers::snow::choose`).
        Dynamic::Snow => send(w, s2c::NPC_CLOSE, &[]).await,
        Dynamic::Activity { items } => match activity::row(items.len(), row) {
            Some(activity::Row::Exchange) => {
                conn.npc_menu = None;
                if super::pin_lock::refused(w, shared, conn).await? {
                    return Ok(());
                }
                let today = (shared.today)();
                // Đếm suất và đổi dưới cùng một khoá: hai người đổi cùng lúc không vượt `slots`.
                let r = {
                    let _slot = shared.activity.lock().await;
                    let Some(used) = used(w, shared, peer, today).await? else {
                        return Ok(());
                    };
                    act_as(
                        w,
                        shared,
                        conn,
                        peer,
                        crate::history::ACTIVITY,
                        |cat, p, out| activity::exchange(cat, p, today, used, out),
                    )
                    .await?
                };
                if let Some((p, out)) = r {
                    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                }
                Ok(())
            }
            Some(activity::Row::Item(i)) => {
                conn.npc_menu = None;
                let Some(&item) = items.get(i) else {
                    return send(w, s2c::NPC_CLOSE, &[]).await;
                };
                if super::pin_lock::refused(w, shared, conn).await? {
                    return Ok(());
                }
                let today = (shared.today)();
                // Như Đổi Xu: đếm suất của dòng và đổi dưới cùng khoá `Shared::activity`.
                let r = {
                    let _slot = shared.activity.lock().await;
                    let Some(used) = items_used(w, shared, peer, today, item.item).await? else {
                        return Ok(());
                    };
                    act_as(
                        w,
                        shared,
                        conn,
                        peer,
                        crate::history::ACTIVITY,
                        |cat, p, out| activity::exchange_item(cat, p, today, &item, used, out),
                    )
                    .await?
                };
                if let Some((p, out)) = r {
                    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                }
                Ok(())
            }
            Some(activity::Row::Help) => {
                let help = crate::text::tr(&activity::help(&shared.cat()));
                let help = npc_menu::wrap(&help, npc_menu::LINE_MAX);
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
            Some(activity::Row::Close) => {
                // Game gốc không trả gì (client kẹt hộp chờ); bản này đóng.
                conn.npc_menu = None;
                send(w, s2c::NPC_CLOSE, &[]).await
            }
            None => send(w, s2c::NPC_CLOSE, &[]).await,
        },
    }
}

/// Số suất đã dùng của tuần chứa `today`; lỗi database thì báo lỗi máy chủ và trả `None`.
async fn used<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    today: Date,
) -> SessionResult<Option<u32>> {
    match shared
        .store
        .activity_exchanged(activity::week_of(today))
        .await
    {
        Ok(n) => Ok(Some(n)),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            fail_with(w, &CommonError::ServerError).await.map(|()| None)
        }
    }
}

/// Số lần cả server đã đổi dòng vật phẩm món `item` trong tuần chứa `today`; lỗi database thì báo lỗi máy chủ và trả
/// `None`.
async fn items_used<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    today: Date,
    item: u32,
) -> SessionResult<Option<u32>> {
    match shared
        .store
        .activity_items_used(activity::week_of(today), item)
        .await
    {
        Ok(n) => Ok(Some(n)),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            fail_with(w, &CommonError::ServerError).await.map(|()| None)
        }
    }
}
