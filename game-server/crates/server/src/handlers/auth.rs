//! Hello, đăng ký, đăng nhập, Ping, vào game, tạo nhân vật (`docs/rules/accounts.md`).

use crate::accounts;
use crate::history;
use crate::packets::auth::{auth_body, options_body, pong_body, welcome_body};
use crate::packets::character::{
    bag_body, character, durability_body, effects_body, equipment_body, info_body, self_id_body,
    skills_body, stats_hidden_body,
};
use crate::packets::map::{map_body, map_graph_body};
use crate::packets::quests::{quest_goals_body, quest_maps_body, quests_body};
use crate::prelude::*;
use game_core::history::{LoginChannel, LoginResult, SessionEnd};
use game_core::rules::AccountError;
use game_core::verify::{VerifyError, VerifyNotice};

/// Phiên mới của kết nối (đăng nhập hay đăng ký thành công): phiên cũ trên cùng kết nối kết thúc lý do `relogin`, ghi
/// dòng lịch sử đăng nhập mang mã phiên (lúc vào game, lúc đóng kết nối ghi thêm vào dòng này).
fn begin_session(
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    now: u64,
    username: &str,
    result: LoginResult,
) {
    if let Some(old) = conn.login_session.take() {
        shared
            .history
            .login_end(old, now, (SessionEnd::Relogin, None));
    }
    let session = shared.history.new_session();
    conn.login_session = Some(session);
    shared.history.login(history::login_row(
        now,
        username.to_string(),
        LoginChannel::Game,
        result,
        peer.ip(),
        conn.protocol,
        Some(session),
    ));
}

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
        c2s::HELLO => {
            let version = rd.u16().filter(|_| rd.done());
            if version != Some(PROTOCOL_VERSION) {
                // Client cũ hơn server (bố cục gói đã đổi): báo cập nhật như "Phiên bản game đã cũ" của game gốc.
                let server = PROTOCOL_VERSION;
                let (msg, result) = match version {
                    Some(v) if v < PROTOCOL_VERSION => {
                        (AccountError::OldClient { server }, LoginResult::OldClient)
                    }
                    _ => (
                        AccountError::UnsupportedProtocol { server },
                        LoginResult::BadProtocol,
                    ),
                };
                // Chưa có tài khoản: dòng tên rỗng, để thấy IP nào còn dùng bản cũ.
                shared.history.login(history::login_row(
                    (shared.clock)(),
                    String::new(),
                    LoginChannel::Game,
                    result,
                    peer.ip(),
                    version,
                    None,
                ));
                return fail_with(w, &msg).await;
            }
            conn.hello = true;
            conn.protocol = version;
            send(w, s2c::WELCOME, &welcome_body()).await?;
        }
        c2s::REGISTER => {
            let Some(form) = parse_register(&mut rd) else {
                return bad_layout(w, "Register").await;
            };
            // Giới hạn theo IP, ghi ngày đăng ký: chung với API web (`accounts::register_from`).
            let result = accounts::register_from(shared, peer.ip(), form)
                .await
                .map_err(|e| crate::text::tr(&e));
            if let Ok(a) = &result {
                leave_game(shared, conn, peer).await;
                // Đăng ký trong game là vào luôn: một phiên như đăng nhập (lịch sử đăng nhập, kết quả `register`).
                let now = (shared.clock)();
                begin_session(
                    shared,
                    conn,
                    peer,
                    now,
                    &a.username,
                    LoginResult::Registered,
                );
                // Bắt buộc xác minh Gmail (docs/rules/verify.md): đăng ký xong phải đăng nhập, lúc đó mới hỏi mã.
                conn.verify = None;
                conn.user =
                    (crate::verify::needed(shared, a) != Some(true)).then(|| a.username.clone());
                conn.login_hash = Some(a.hash);
                tracing::info!("[{peer}] đăng ký {}", a.username);
                crate::tasks::metrics::mark(shared, conn, &a.username).await;
            }
            send(w, s2c::REGISTER_RESULT, &auth_body(&result)).await?;
        }
        c2s::LOGIN => {
            let (Some(user), Some(pass)) = (rd.str(), rd.str()) else {
                return bad_layout(w, "Login").await;
            };
            if !rd.done() {
                return bad_layout(w, "Login").await;
            }
            let now = (shared.clock)();
            let checked =
                accounts::login_checked(shared.store.as_ref(), &shared.hashing, &user, &pass, now)
                    .await;
            match &checked {
                // Đúng mật khẩu nhưng chưa xác minh Gmail: EmailVerify đã gửi, LoginResult báo lỗi (client cũ hiện câu
                // này). Không đụng tới phiên cũ của kết nối.
                Ok(a) if super::verify::ask(w, shared, conn, a).await? => {
                    tracing::info!("[{peer}] {} chưa xác minh Gmail", a.username);
                    shared.history.login(history::login_row(
                        now,
                        a.username.clone(),
                        LoginChannel::Game,
                        LoginResult::Unverified,
                        peer.ip(),
                        conn.protocol,
                        None,
                    ));
                    let refused = Err(crate::text::tr(&VerifyNotice::NeedVerify));
                    return send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await;
                }
                Ok(a) => {
                    leave_game(shared, conn, peer).await;
                    begin_session(shared, conn, peer, now, &a.username, LoginResult::Ok);
                    conn.user = Some(a.username.clone());
                    conn.login_hash = Some(a.hash);
                    tracing::info!("[{peer}] đăng nhập {}", a.username);
                    crate::tasks::metrics::mark(shared, conn, &a.username).await;
                }
                Err(e) => {
                    conn.verify = None;
                    conn.login_fails += 1;
                    shared.history.login(history::login_row(
                        now,
                        game_core::rules::normalize_username(&user),
                        LoginChannel::Game,
                        e.result(),
                        peer.ip(),
                        conn.protocol,
                        None,
                    ));
                }
            }
            let result = checked.map_err(|e| crate::text::tr(&e));
            send(w, s2c::LOGIN_RESULT, &auth_body(&result)).await?;
            if conn.login_fails >= MAX_LOGIN_FAILS {
                return fail_with(w, &AccountError::TooManyLoginFails).await;
            }
        }
        c2s::PING => {
            let Some(token) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "Ping").await;
            };
            send(w, s2c::PONG, &pong_body(token)).await?;
        }
        c2s::ENTER_GAME => {
            if !rd.done() {
                return bad_layout(w, "EnterGame").await;
            }
            leave_game(shared, conn, peer).await;
            let user = conn.user.clone().unwrap_or_default();
            // Bị khoá sau lúc đăng nhập (chưa vào game nên lệnh khoá không đẩy ra được): kiểm lại ở đây.
            match shared.store.find_account(&user).await {
                Ok(Some(a)) if a.locked_at((shared.clock)()) => {
                    return fail_with(w, &accounts::locked(&a)).await;
                }
                // Quản trị viên đặt lại mật khẩu sau lúc đăng nhập: phiên đăng nhập bằng mật khẩu cũ phải đăng nhập lại.
                Ok(Some(a)) if conn.login_hash.is_some_and(|h| h != a.hash) => {
                    return fail_with(w, &AccountError::PasswordChanged).await;
                }
                // Vừa bật bắt buộc xác minh Gmail (hay quản trị viên bỏ dấu, đổi Gmail) sau lúc đăng nhập: phải đăng nhập lại để
                // nhập mã. Login đã chặn trước rồi; đây là chốt cuối, không đường nào vào game mà bỏ qua.
                Ok(Some(a)) if crate::verify::needed(shared, &a) == Some(true) => {
                    return fail_with(w, &VerifyError::LoginAgain).await;
                }
                Ok(_) => {}
                Err(e) => {
                    tracing::error!("[{peer}] lỗi database: {e:?}");
                    return fail_with(w, &CommonError::ServerError).await;
                }
            }
            let found = match shared.store.character(&user).await {
                Ok(found) => found,
                Err(e) => {
                    tracing::error!("[{peer}] lỗi database: {e:?}");
                    return fail_with(w, &CommonError::ServerError).await;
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
            // Ở Doanh Trại mà không còn sứ quân (bị trục xuất, giải tán lúc vắng): về chỗ rời trại [project đặt].
            let in_clan = super::clan::clan_id(shared, c.id).await != 0;
            // Ở ải Tiễu phỉ mà sứ quân không còn lượt đang đánh: về Doanh Trại (không còn sứ quân: chỗ rời trại)
            // [project đặt; game gốc CÒN MỞ].
            let raiding = super::clan::raid::running(shared, c.id).await;
            // Doanh Trại, ải hết khu (đủ sứ quân khác đang ở đó): về chỗ rời trại [project đặt].
            let (camp_room, raid_room) = {
                let cat = shared.cat();
                (
                    super::clan::room_for(shared, c.id, cat.clan_camp.map).await,
                    super::clan::room_for(shared, c.id, cat.clan_raid.map).await,
                )
            };
            let cat = &*shared.cat();
            let layouts = shared.layouts.as_ref();
            let mut out = Outcome::default();
            let mut snap = None;
            let mut journal = Vec::new();
            let r = shared
                .store
                .update_player(
                    c.id,
                    Box::new(|p| {
                        let before = p.clone();
                        // Độ bền theo dữ liệu hiện tại (món có từ trước migration 0008 thì đầy).
                        items::normalize(cat, p);
                        let c = &mut p.character;
                        if !cat.inside(c.map, c.x, c.y) {
                            let s = cat.start;
                            (c.map, c.x, c.y) = (s.map, s.x, s.y);
                        }
                        let camp = &cat.clan_camp;
                        if cat.clan_raid.is_raid(c.map) && !(raiding && raid_room) {
                            (c.map, c.x, c.y) = (camp.map, camp.enter_x, camp.enter_y);
                        }
                        if camp.is_camp(c.map) && !(in_clan && camp_room) {
                            (c.map, c.x, c.y) = (camp.leave_map, camp.leave_x, camp.leave_y);
                        }
                        enter(cat, layouts, c);
                        // Dữ liệu (công thức, bảng EXP, đồ) có thể đã đổi từ lần lưu trước.
                        if characters::gain_exp(c, 0, cat) > 0 {
                            stats::refill(cat, p);
                        }
                        stats::clamp(cat, p);
                        quests::refresh(cat, p, &mut out);
                        // Bảng EXP, nhiệm vụ đổi từ lần trước: lên cấp, nhận nhiệm vụ lúc vào game (nguồn `login`).
                        journal = game_core::history::journal(cat, &before, p, true, Some(&out));
                        snap = Some(p.clone());
                    }),
                )
                .await;
            let Some(p) = snap.filter(|_| r.is_ok()) else {
                tracing::error!("[{peer}] lỗi database: {r:?}");
                return fail_with(w, &CommonError::ServerError).await;
            };
            conn.character_id = Some(c.id);
            let now = (shared.clock)();
            shared.history.journal(c.id, "login", now, journal);
            if let Some(session) = conn.login_session {
                shared
                    .history
                    .login_update(game_storage::LoginUpdate::Enter {
                        session,
                        at: now,
                        character_id: c.id,
                        character_name: p.character.name.clone(),
                    });
            }
            let c = &p.character;
            conn.pos = Some(Pos::arrive(c.map, c.x, c.y));
            send(w, s2c::ENTER_RESULT, &[1]).await?;
            send_costume(w, cat, &p).await?;
            send(w, s2c::CHARACTER_INFO, &info_body(cat, &p, now)).await?;
            send(w, s2c::SELF_ID, &self_id_body(c.id)).await?;
            send(w, s2c::STATS_HIDDEN, &stats_hidden_body(c.id, c.hide_stats)).await?;
            let look = items::look_of(cat, &p, now);
            let hp = presence::Hp::of(cat, &p);
            let others = super::clan::join(shared, conn, &p.character, look, hp).await;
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
            send(w, s2c::QUEST_MAPS, &quest_maps_body(cat, &p)).await?;
            send(w, s2c::MAP_GRAPH, &map_graph_body(cat, &p)).await?;
            let now = common::time::now_ms();
            send(w, s2c::EFFECTS, &effects_body(&p.character, now)).await?;
            super::effects::seen(conn, &p.character, now);
            super::titles::seen(conn, &p);
            send(w, s2c::DURABILITY, &durability_body(cat, &p)).await?;
            // Kiểm tra thiết bị (docs/rules/device.md): client cũ bỏ qua; client mới chỉ gửi DeviceReport sau gói này.
            super::device::invite(w, shared, conn).await?;
            // Sứ quân (giao thức 9): Config ngay sau DeviceCheck (client xin Mine khi nhận); thẻ gửi sau cùng.
            super::clan::enter(w, shared, c).await?;
            if let Some(q) = p.daily.quest {
                let body = crate::packets::daily::news_body(cat, &daily::News::Quest(q));
                send(w, s2c::DAILY_QUEST, &body).await?;
            }
            send_outcome(w, (shared.clock)(), cat, &p, &out, false).await?;
            super::mail::send_unread(w, shared, c.id, peer, false).await?;
            super::welfare::enter(w, shared, conn, &p).await?;
            super::lucky::enter(w, shared, conn, peer, &p).await?;
            super::spend::enter(w, shared, conn, &p).await?;
            super::snow::enter(w, shared, conn, &p).await?;
            super::clan::arrived(w, shared, c.id, &others).await?;
            // Nút Donate (docs/rules/donate.md#nút-donate-trong-game): không nhận là ẩn, nên chỉ gửi khi có nền tảng hiện nút.
            let donate = shared.cat().donate.clone();
            if donate.button_mask() != 0 {
                let body = crate::packets::donate::button_body(&donate);
                send(w, s2c::DONATE_BUTTON, &body).await?;
            }
            // Phần thưởng khiêu chiến (docs/rules/arena.md#phần-thưởng-khiêu-chiến): không nhận là ẩn.
            let arena = &shared.cat().arena;
            if arena.enabled() && arena.prize.enabled {
                let body = crate::packets::arena::prize_rules_body(&arena.prize);
                send(w, s2c::DUEL_PRIZE_RULES, &body).await?;
            }
            tracing::info!("[{peer}] {user} vào game với {}", c.name);
        }
        c2s::CHARACTER_OPTIONS => {
            if !rd.done() {
                return bad_layout(w, "CharacterOptions").await;
            }
            send(w, s2c::CHARACTER_OPTIONS, &options_body()).await?;
        }
        c2s::CREATE_CHARACTER => {
            let Some((name, appearance)) = parse_create(&mut rd) else {
                return bad_layout(w, "CreateCharacter").await;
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
                tracing::info!("[{peer}] {user} tạo nhân vật {}", c.name);
            }
            let body = match &result {
                Ok(c) => character(Writer::new().u8(1), c).into_bytes(),
                Err(e) => Writer::new().u8(0).str(&crate::text::tr(e)).into_bytes(),
            };
            send(w, s2c::CREATE_RESULT, &body).await?;
        }
        other => return unknown_opcode(w, other).await,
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
