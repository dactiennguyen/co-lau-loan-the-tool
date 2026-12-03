//! Túi đồ, trang bị, điểm, kỹ năng, bán cho NPC, sửa, vứt, sắp xếp túi (`docs/rules/items.md`).

use crate::prelude::*;
use game_core::data::Panel;
use game_core::open;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::USE_ITEM => {
            let Some(slot) = rd.u8() else {
                return fail(w, "Gói UseItem sai bố cục").await;
            };
            // docs/app/battle-screen.md#số-thứ-tự-gói-trận
            let seq = if rd.done() { None } else { rd.u32() };
            if !rd.done() {
                return fail(w, "Gói UseItem sai bố cục").await;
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
                opened = Some(open::open(cat, p, slot, dice, out)?);
                Ok(())
            })
            .await?;
            if tried {
                conn.rng = Some(rng);
            }
            if let Some((p, out)) = r {
                if let Some(d) = opened {
                    send(w, s2c::OPEN_RESULT, &crate::packets::open::result_body(&d)).await?;
                }
                send_outcome(w, &shared.cat(), &p, &out, true).await?;
                if out.auto_changed {
                    super::auto::changed(w, shared, conn, &p.welfare.auto).await?;
                }
            }
        }
        c2s::EQUIP | c2s::UNEQUIP => {
            let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                return fail(w, "Gói Equip/Unequip sai bố cục").await;
            };
            let on = opcode == c2s::EQUIP;
            plain(w, shared, conn, peer, |cat, p, out| {
                if on {
                    inventory::equip(cat, p, slot, out)
                } else {
                    inventory::unequip(cat, p, slot, out)
                }
            })
            .await?;
        }
        c2s::ADD_POINTS => {
            let (Some(stat), Some(count)) = (rd.u8(), rd.u16()) else {
                return fail(w, "Gói AddPoints sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói AddPoints sai bố cục").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::add_points(p, stat, count, out)?;
                quests::added_points(cat, p, out);
                Ok(())
            })
            .await?;
        }
        c2s::SELL => {
            let (Some(npc), Some(slot), Some(qty)) = (rd.u32(), rd.u8(), rd.u16()) else {
                return fail(w, "Gói Sell sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói Sell sai bố cục").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::sell(cat, p, npc, slot, qty, out)
            })
            .await?;
        }
        c2s::LEARN_SKILL => {
            let Some(skill) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói LearnSkill sai bố cục").await;
            };
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::learn_skill(cat, p, skill, out)?;
                quests::learned_skill(cat, p, out);
                Ok(())
            })
            .await?;
        }
        c2s::OPEN_PANEL => {
            let Some(panel) = rd.u8().filter(|_| rd.done()).and_then(Panel::from_u8) else {
                return fail(w, "Gói OpenPanel sai bố cục").await;
            };
            // Trong trận thì bỏ qua, không báo: mở bảng không phải thao tác của người chơi cần trả lời.
            if conn.fight.is_some() {
                return Ok(());
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                quests::opened(cat, p, panel, out);
                Ok(())
            })
            .await?;
        }
        c2s::HIDE_HAT => {
            let Some(hide) = rd.u8().filter(|&v| v <= 1 && rd.done()) else {
                return fail(w, "Gói HideHat sai bố cục").await;
            };
            plain(w, shared, conn, peer, |_, p, out| {
                inventory::hide_hat(p, hide == 1, out)
            })
            .await?;
        }
        c2s::REPAIR => {
            let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
                return fail(w, "Gói Repair sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói Repair sai bố cục").await;
            }
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::repair(cat, p, place, slot, out)
            })
            .await?;
        }
        c2s::DROP_ITEM => {
            let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                return fail(w, "Gói DropItem sai bố cục").await;
            };
            plain(w, shared, conn, peer, |cat, p, out| {
                inventory::drop_item(cat, p, slot, out)
            })
            .await?;
        }
        c2s::SORT_BAG => {
            if !rd.done() {
                return fail(w, "Gói SortBag sai bố cục").await;
            }
            plain(w, shared, conn, peer, |_, p, out| {
                inventory::sort_bag(p, out)
            })
            .await?;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    Ok(())
}
