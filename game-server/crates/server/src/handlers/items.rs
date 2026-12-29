//! Túi đồ, trang bị, điểm, kỹ năng, bán cho NPC, sửa, vứt, sắp xếp túi (`docs/rules/items.md`).

use crate::packets::character::{stats_hidden_body, EFFECT_EXP_LOCK};
use crate::prelude::*;
use game_core::data::Panel;
use game_core::events::{self as game_events, GameEvent};
use game_core::open;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::USE_ITEM => {
            let Some(slot) = rd.u8() else {
                return bad_layout(w, "UseItem").await;
            };
            // docs/app/battle-screen.md#số-thứ-tự-gói-trận
            let seq = if rd.done() { None } else { rd.u32() };
            if !rd.done() {
                return bad_layout(w, "UseItem").await;
            }
            if conn.watch.is_some() {
                // Đang xem trận (docs/rules/arena.md#xem-trận): bận như đang trong trận.
                return refuse_with(w, conn, &CommonError::InBattle).await;
            }
            if conn.duel.is_some() {
                // Khiêu chiến: không dùng bình (docs/rules/arena.md#trận).
                return refuse_with(w, conn, &game_core::arena::ArenaError::NoPotion).await;
            }
            if conn.fight.is_some() {
                super::fight::use_item(w, shared, conn, peer, slot, seq).await?;
                return Ok(());
            }
            // Món có trong [[open]] mà không có `use`: Sử dụng là đập (game gốc nhận c2s/84 cho trứng,
            // docs/rules/open.md). Số ngẫu nhiên lấy từ bản sao, chỉ ghi lại khi thật sự đập.
            let mut rng = super::conn_rng(shared, conn).clone();
            let (mut tried, mut opened) = (false, None);
            let r = act(w, shared, conn, peer, |cat, p, out| {
                if !open::on_use(cat, p, slot) {
                    return inventory::use_item_at(cat, p, slot, (shared.clock)(), out);
                }
                tried = true;
                let dice = (rng.next_u64(), rng.next_u64(), rng.next_u64());
                let d = open::open(cat, p, slot, dice, out)?;
                let (seed, now) = (rng.next_u64(), (shared.clock)());
                super::open::count_for_events(cat, p, d.item, 1, seed, now, out);
                opened = Some(d);
                Ok(())
            })
            .await?;
            if tried {
                conn.rng = Some(rng);
            }
            if let Some((p, out)) = r {
                if let Some(d) = opened {
                    super::log_action(shared, conn, d.action());
                    send(w, s2c::OPEN_RESULT, &crate::packets::open::result_body(&d)).await?;
                }
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                if out.auto_changed {
                    super::auto::changed(w, shared, conn, &p.welfare.auto).await?;
                }
            }
        }
        c2s::USE_MANY => {
            // Dùng nhiều (docs/rules/items.md#dùng-nhiều): router chặn khi đang trong trận.
            let (Some(slot), Some(count)) = (rd.u8(), rd.u16()) else {
                return bad_layout(w, "UseMany").await;
            };
            if !rd.done() || count == 0 {
                return bad_layout(w, "UseMany").await;
            }
            let now = (shared.clock)();
            let r = act(w, shared, conn, peer, |cat, p, out| {
                inventory::use_many(cat, p, slot, count, now, out)
            })
            .await?;
            if let Some((p, out)) = r {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                if out.auto_changed {
                    super::auto::changed(w, shared, conn, &p.welfare.auto).await?;
                }
            }
        }
        c2s::EQUIP | c2s::UNEQUIP => {
            let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                return bad_layout(w, "Equip/Unequip").await;
            };
            let on = opcode == c2s::EQUIP;
            let now = (shared.clock)();
            plain(w, shared, conn, peer, |cat, p, out| {
                if on {
                    inventory::equip_at(cat, p, slot, now, out)
                } else {
                    inventory::unequip(cat, p, slot, out)
                }
            })
            .await?;
        }
        c2s::ADD_POINTS => {
            let (Some(stat), Some(count)) = (rd.u8(), rd.u16()) else {
                return bad_layout(w, "AddPoints").await;
            };
            if !rd.done() {
                return bad_layout(w, "AddPoints").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::add_points(p, stat, count, out)?;
                game_events::apply(cat, p, &GameEvent::PointsAdded, out);
                Ok(())
            })
            .await?;
        }
        c2s::SELL => {
            let (Some(npc), Some(slot), Some(qty)) = (rd.u32(), rd.u8(), rd.u16()) else {
                return bad_layout(w, "Sell").await;
            };
            if !rd.done() {
                return bad_layout(w, "Sell").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::sell(cat, p, npc, slot, qty, out)
            })
            .await?;
        }
        c2s::LEARN_SKILL => {
            let Some(skill) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "LearnSkill").await;
            };
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::learn_skill(cat, p, skill, out)?;
                game_events::apply(cat, p, &GameEvent::SkillLearned, out);
                Ok(())
            })
            .await?;
        }
        c2s::OPEN_PANEL => {
            let Some(panel) = rd.u8().filter(|_| rd.done()).and_then(Panel::from_u8) else {
                return bad_layout(w, "OpenPanel").await;
            };
            // Trong trận thì bỏ qua, không báo: mở bảng không phải thao tác của người chơi cần trả lời.
            if conn.in_battle() {
                return Ok(());
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                game_events::apply(cat, p, &GameEvent::PanelOpened { panel }, out);
                Ok(())
            })
            .await?;
        }
        c2s::HIDE_HAT => {
            let Some(hide) = rd.u8().filter(|&v| v <= 1 && rd.done()) else {
                return bad_layout(w, "HideHat").await;
            };
            plain(w, shared, conn, peer, |_, p, out| {
                inventory::hide_hat(p, hide == 1, out)
            })
            .await?;
        }
        c2s::HIDE_COSTUME => {
            let Some(hide) = rd.u8().filter(|&v| v <= 1 && rd.done()) else {
                return bad_layout(w, "HideCostume").await;
            };
            plain(w, shared, conn, peer, |_, p, out| {
                game_core::costume::hide(p, hide == 1, out)
            })
            .await?;
        }
        c2s::HIDE_STATS => {
            let Some(hide) = rd.u8().filter(|&v| v <= 1 && rd.done()) else {
                return bad_layout(w, "HideStats").await;
            };
            let done = act(w, shared, conn, peer, |_, p, out| {
                game_core::social::hide_stats(p, hide == 1, out)
            })
            .await?;
            if let Some((p, out)) = done {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                let c = &p.character;
                send(w, s2c::STATS_HIDDEN, &stats_hidden_body(c.id, c.hide_stats)).await?;
            }
        }
        c2s::END_EFFECT => {
            if rd.u8() != Some(EFFECT_EXP_LOCK) || !rd.done() {
                return bad_layout(w, "EndEffect").await;
            }
            plain(w, shared, conn, peer, |_, p, out| {
                inventory::end_exp_lock(p, (shared.clock)(), out)
            })
            .await?;
        }
        c2s::REPAIR => {
            let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
                return bad_layout(w, "Repair").await;
            };
            if !rd.done() {
                return bad_layout(w, "Repair").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::repair(cat, p, place, slot, out)
            })
            .await?;
        }
        c2s::DROP_ITEM => {
            let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                return bad_layout(w, "DropItem").await;
            };
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::drop_item(cat, p, slot, out)
            })
            .await?;
        }
        c2s::SORT_BAG => {
            if !rd.done() {
                return bad_layout(w, "SortBag").await;
            }
            plain(w, shared, conn, peer, |_, p, out| {
                inventory::sort_bag(p, out)
            })
            .await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}
