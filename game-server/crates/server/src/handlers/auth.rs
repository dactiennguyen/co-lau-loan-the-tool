//! Hello, đăng ký, đăng nhập, Ping, vào game, tạo nhân vật (`docs/rules/accounts.md`).

use crate::accounts;
use crate::packets::auth::{auth_body, options_body, pong_body, welcome_body};
use crate::packets::character::{
    bag_body, character, durability_body, effects_body, equipment_body, info_body, skills_body,
};
use crate::packets::map::map_body;
use crate::packets::quests::{quest_goals_body, quests_body};
use crate::prelude::*;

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
        c2s::HELLO => {
            let version = rd.u16().filter(|_| rd.done());
            if version != Some(PROTOCOL_VERSION) {
                // Client cũ hơn server (bố cục gói đã đổi): báo cập nhật như "Phiên bản game đã cũ" của game gốc.
                let msg = match version {
                    Some(v) if v < PROTOCOL_VERSION => format!(
                        "Phiên bản game đã cũ, vui lòng cập nhật bản mới (server dùng giao thức {PROTOCOL_VERSION})"
                    ),
                    _ => format!("Phiên bản giao thức không hỗ trợ (server dùng {PROTOCOL_VERSION})"),
                };
                return fail(w, &msg).await;
            }
            conn.hello = true;
            send(w, s2c::WELCOME, &welcome_body()).await?;
        }
        c2s::REGISTER => {
            let Some(form) = parse_register(&mut rd) else {
                return fail(w, "Gói Register sai bố cục").await;
            };
            let Some(ticket) = shared.limits.reserve_register(peer.ip(), Instant::now()) else {
                let msg = "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau";
                send(w, s2c::REGISTER_RESULT, &auth_body(&Err(msg.into()))).await?;
                return Ok(());
            };
            let result = accounts::register(
                shared.store.as_ref(),
                &shared.hashing,
                form,
                (shared.today)(),
            )
            .await;
            match &result {
                Ok(_) => drop(ticket),
                Err(_) => shared.limits.release_register(ticket),
            }
            if let Ok(a) = &result {
                leave_game(shared, conn, peer).await;
                conn.user = Some(a.username.clone());
                conn.login_hash = Some(a.hash);
                eprintln!("[{peer}] đăng ký {}", a.username);
                crate::tasks::metrics::mark(shared, conn, &a.username, true).await;
            }
            send(w, s2c::REGISTER_RESULT, &auth_body(&result)).await?;
        }
        c2s::LOGIN => {
            let (Some(user), Some(pass)) = (rd.str(), rd.str()) else {
                return fail(w, "Gói Login sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói Login sai bố cục").await;
            }
            let result = accounts::login(
                shared.store.as_ref(),
                &shared.hashing,
                &user,
                &pass,
                (shared.clock)(),
            )
            .await;
            match &result {
                Ok(a) => {
                    leave_game(shared, conn, peer).await;
                    conn.user = Some(a.username.clone());
                    conn.login_hash = Some(a.hash);
                    eprintln!("[{peer}] đăng nhập {}", a.username);
                    crate::tasks::metrics::mark(shared, conn, &a.username, false).await;
                }
                Err(_) => conn.login_fails += 1,
            }
            send(w, s2c::LOGIN_RESULT, &auth_body(&result)).await?;
            if conn.login_fails >= MAX_LOGIN_FAILS {
                return fail(w, "Sai mật khẩu quá nhiều lần").await;
            }
        }
        c2s::PING => {
            let Some(token) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói Ping sai bố cục").await;
            };
            send(w, s2c::PONG, &pong_body(token)).await?;
        }
        c2s::ENTER_GAME => {
            if !rd.done() {
                return fail(w, "Gói EnterGame sai bố cục").await;
            }
            leave_game(shared, conn, peer).await;
            let user = conn.user.clone().unwrap_or_default();
            // Bị khoá sau lúc đăng nhập (chưa vào game nên lệnh khoá không đẩy ra được): kiểm lại ở đây.
            match shared.store.find_account(&user).await {
                Ok(Some(a)) if a.locked_at((shared.clock)()) => {
                    return fail(w, &accounts::locked_message(&a)).await;
                }
                // Quản trị viên đặt lại mật khẩu sau lúc đăng nhập: phiên đăng nhập bằng mật khẩu cũ phải đăng nhập lại.
                Ok(Some(a)) if conn.login_hash.is_some_and(|h| h != a.hash) => {
                    return fail(w, accounts::PASSWORD_CHANGED).await;
                }
                Ok(_) => {}
                Err(e) => {
                    eprintln!("[{peer}] lỗi database: {e:?}");
                    return fail(w, SERVER_ERROR).await;
                }
            }
            let found = match shared.store.character(&user).await {
                Ok(found) => found,
                Err(e) => {
                    eprintln!("[{peer}] lỗi database: {e:?}");
                    return fail(w, SERVER_ERROR).await;
                }
            };
            let Some(c) = found else {
                send(w, s2c::ENTER_RESULT, &[0]).await?;
                return Ok(());
            };
            // Chờ kết nối cũ của nhân vật này lưu xong rồi mới đọc nhân vật bên dưới.
            if !presence::claim(shared, conn, c.id).await {
                return fail(w, presence::BUSY).await;
            }
            let cat = &*shared.cat();
            let layouts = shared.layouts.as_ref();
            let mut out = Outcome::default();
            let mut snap = None;
            let r = shared
                .store
                .update_player(
                    c.id,
                    Box::new(|p| {
                        // Độ bền theo dữ liệu hiện tại (món có từ trước migration 0008 thì đầy).
                        items::normalize(cat, p);
                        let c = &mut p.character;
                        if !cat.inside(c.map, c.x, c.y) {
                            let s = cat.start;
                            (c.map, c.x, c.y) = (s.map, s.x, s.y);
                        }
                        enter(cat, layouts, c);
                        // Dữ liệu (công thức, bảng EXP, đồ) có thể đã đổi từ lần lưu trước.
                        if characters::gain_exp(c, 0, cat) > 0 {
                            stats::refill(cat, p);
                        }
                        stats::clamp(cat, p);
                        quests::refresh(cat, p, &mut out);
                        snap = Some(p.clone());
                    }),
                )
                .await;
            let Some(p) = snap.filter(|_| r.is_ok()) else {
                eprintln!("[{peer}] lỗi database: {r:?}");
                return fail(w, SERVER_ERROR).await;
            };
            conn.character_id = Some(c.id);
            let c = &p.character;
            conn.pos = Some(Pos::arrive(c.map, c.x, c.y));
            send(w, s2c::ENTER_RESULT, &[1]).await?;
            send(w, s2c::CHARACTER_INFO, &info_body(cat, &p)).await?;
            let look = items::look_of(cat, &p);
            let others =
                presence::join(shared, conn, &p.character, Some(look), None).unwrap_or_default();
            let room = (p.character.map, presence::zone(conn));
            send(w, s2c::MAP, &map_body(cat, &shared.layouts, &p.character)).await?;
            super::zones::send_zone(w, room).await?;
            super::fight::send_mobs(w, shared, room).await?;
            presence::send_players(w, &others).await?;
            super::ground::send_list(w, shared, room).await?;
            let cap = items::capacity(&p.character);
            send(w, s2c::BAG, &bag_body(cat, cap, &p.bag)).await?;
            send(w, s2c::EQUIPMENT, &equipment_body(cat, &p)).await?;
            send(w, s2c::SKILLS, &skills_body(cat, &p)).await?;
            send(w, s2c::QUESTS, &quests_body(cat, &p)).await?;
            send(w, s2c::QUEST_GOALS, &quest_goals_body(cat, &p)).await?;
            let now = inventory::now_ms();
            send(w, s2c::EFFECTS, &effects_body(&p.character, now)).await?;
            super::effects::seen(conn, &p.character, now);
            send(w, s2c::DURABILITY, &durability_body(cat, &p)).await?;
            if let Some(q) = p.daily.quest {
                let body = crate::packets::daily::news_body(cat, &daily::News::Quest(q));
                send(w, s2c::DAILY_QUEST, &body).await?;
            }
            send_outcome(w, cat, &p, &out, false).await?;
            super::mail::send_unread(w, shared, c.id, peer, false).await?;
            super::welfare::enter(w, shared, conn, &p).await?;
            eprintln!("[{peer}] {user} vào game với {}", c.name);
        }
        c2s::CHARACTER_OPTIONS => {
            if !rd.done() {
                return fail(w, "Gói CharacterOptions sai bố cục").await;
            }
            send(w, s2c::CHARACTER_OPTIONS, &options_body()).await?;
        }
        c2s::CREATE_CHARACTER => {
            let Some((name, appearance)) = parse_create(&mut rd) else {
                return fail(w, "Gói CreateCharacter sai bố cục").await;
            };
            let user = conn.user.clone().unwrap_or_default();
            let result = crate::characters::create(
                shared.store.as_ref(),
                &shared.cat(),
                &user,
                &name,
                appearance,
            )
            .await;
            if let Ok(c) = &result {
                eprintln!("[{peer}] {user} tạo nhân vật {}", c.name);
            }
            let body = match &result {
                Ok(c) => character(Writer::new().u8(1), c).into_bytes(),
                Err(e) => Writer::new().u8(0).str(e).into_bytes(),
            };
            send(w, s2c::CREATE_RESULT, &body).await?;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    Ok(())
}

pub(crate) fn parse_register(rd: &mut Reader) -> Option<RegisterForm> {
    let form = RegisterForm {
        username: rd.str()?,
        password: rd.str()?,
        confirm: rd.str()?,
        full_name: rd.str()?,
        birth_date: rd.str()?,
        email: rd.str()?,
    };
    rd.done().then_some(form)
}

pub(crate) fn parse_create(rd: &mut Reader) -> Option<(String, Appearance)> {
    let name = rd.str()?;
    let mut a = [0u8; 6];
    for v in a.iter_mut() {
        *v = rd.u8()?;
    }
    rd.done().then_some((name, a))
}
