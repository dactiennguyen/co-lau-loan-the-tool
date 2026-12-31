//! Hello, đăng ký, đăng nhập, Ping, vào game, tạo nhân vật (`docs/rules/accounts.md`).

use crate::accounts;
use crate::history;
use crate::packets::auth::{
    auth_body, captcha_body, guard_body, login_captcha_body, login_notice_body, options_body,
    pong_body, ticket_body, welcome_body,
};
use crate::packets::character::{
    bag_body, character, durability_body, effects_body, equipment_body, info_body, self_id_body,
    skills_body, stats_hidden_body,
};
use crate::packets::map::{map_body, map_graph_body};
use crate::packets::quests::{quest_goals_body, quest_maps_body, quests_body};
use crate::prelude::*;
use game_core::history::{LoginChannel, LoginResult, SessionEnd};
use game_core::register_guard::{Channel, GuardError};
use game_core::rules::AccountError;
use game_core::verify::{VerifyError, VerifyNotice};

use crate::register_guard::{Attempt, CaptchaAnswer, LoginAttempt};

/// Đăng nhập được, bằng mật khẩu (`LoginResult::Ok`) hay mã ghi nhớ máy (`LoginResult::Token`): rời nhân vật đang chơi
/// trên kết nối, mở phiên mới, ghi tài khoản của kết nối. Hai đường dùng chung hàm này nên phiên của chúng giống hệt nhau.
pub(super) async fn logged_in(
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    now: u64,
    a: &Account,
    result: LoginResult,
) {
    leave_game(shared, conn, peer).await;
    begin_session(shared, conn, peer, now, &a.username, result);
    conn.user = Some(a.username.clone());
    conn.login_hash = Some(a.hash);
    // Mật khẩu vừa được chứng minh: máy này được xin một mã ghi nhớ. Vào bằng mã thì máy đã có mã rồi.
    conn.can_remember = result == LoginResult::Ok;
    crate::tasks::metrics::mark(shared, conn, &a.username).await;
}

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
    shared.history.login(conn.login_row(
        now,
        username.to_string(),
        result,
        peer.ip(),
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
            // `u16 giao thức`, rồi máy (`packets::auth::read_machine`) nếu client gửi; đuôi sai bố cục coi như giao thức lạ.
            let mut version = rd.u16();
            if !rd.done() {
                conn.machine = crate::packets::auth::read_machine(&mut rd);
                if conn.machine.is_none() || !rd.done() {
                    version = None;
                }
            }
            let known = game_protocol::MIN_PROTOCOL_VERSION..=PROTOCOL_VERSION;
            if !version.is_some_and(|v| known.contains(&v)) {
                // Client cũ hơn server (bố cục gói đã đổi, hay chào bằng một số trước khi đặt lại về 1): báo cập nhật như
                // "Phiên bản game đã cũ" của game gốc.
                let server = PROTOCOL_VERSION;
                let (msg, result) = match version {
                    Some(v)
                        if v < PROTOCOL_VERSION
                            || game_protocol::RETIRED_PROTOCOLS.contains(&v) =>
                    {
                        (AccountError::OldClient { server }, LoginResult::OldClient)
                    }
                    _ => (
                        AccountError::UnsupportedProtocol { server },
                        LoginResult::BadProtocol,
                    ),
                };
                // Chưa có tài khoản: dòng tên rỗng, để thấy IP nào còn dùng bản cũ.
                let mut row = history::login_row(
                    (shared.clock)(),
                    String::new(),
                    LoginChannel::Game,
                    result,
                    peer.ip(),
                    version,
                    None,
                );
                row.device = conn.machine.clone();
                shared.history.login(row);
                return fail_with(w, &msg).await;
            }
            conn.hello = true;
            conn.protocol = version;
            // Trả lại đúng số client gửi: client so Welcome với số của mình (client 17 vẫn vào được, chỉ thiếu tính năng mới).
            send(
                w,
                s2c::WELCOME,
                &welcome_body(version.unwrap_or(PROTOCOL_VERSION)),
            )
            .await?;
            // Chống lập nick (docs/rules/register-guard.md): captcha trong game đang bật (đăng ký hay đăng nhập) thì báo; client
            // cũ bỏ qua. Tắt hết thì không gửi gì (như server cũ), client mới hiểu là tắt.
            let (register, login) = guard_flags(shared);
            if register || login {
                send(w, s2c::REGISTER_GUARD, &guard_body(register, login)).await?;
            }
            // App nguy hiểm (docs/rules/package-guard.md): trước Thông báo ở màn Đăng nhập, để game so gói và hiện cảnh báo
            // trước; client cũ bỏ qua.
            super::package_guard::invite(w, shared, conn).await?;
            // Thông báo ở màn Đăng nhập (docs/rules/login-notice.md): trang quản trị bật và có lời thì gửi; client cũ bỏ qua.
            let notice = shared.cat().login_notice.notice();
            if let Some((title, text)) = notice {
                send(w, s2c::LOGIN_NOTICE, &login_notice_body(&title, &text)).await?;
            }
        }
        c2s::CAPTCHA => {
            conn.captcha_requests += 1;
            if conn.captcha_requests > crate::session::MAX_CAPTCHA_REQUESTS {
                return fail_with(w, &GuardError::CaptchaTooMany).await;
            }
            // Rỗng: ảnh để đăng ký. `u8 1`: ảnh để đăng nhập.
            if rd.done() {
                conn.captcha_asked = true;
                captcha(w, shared, conn, peer).await?;
            } else if rd.u8() == Some(1) && rd.done() {
                conn.login_captcha_asked = true;
                // Chưa biết tài khoản nào: chỉ xét cả IP. Tài khoản bị sai nhiều thì ảnh tới sau lần Login bị chặn.
                login_captcha(w, shared, conn, peer, None).await?;
            } else {
                return bad_layout(w, "Captcha").await;
            }
        }
        c2s::REGISTER => {
            let Some((form, answer)) = parse_register(&mut rd) else {
                return bad_layout(w, "Register").await;
            };
            let attempt = Attempt {
                channel: Channel::Game,
                captcha: answer,
                knows_captcha: conn.captcha_asked,
                free_image: free_image(conn),
            };
            // Chống lập nick, giới hạn theo IP, ghi ngày đăng ký: chung với API web (`accounts::register_from`).
            let result = accounts::register_from(shared, peer.ip(), form, &attempt).await;
            if matches!(
                &result,
                Err(accounts::RegisterError::Guard(GuardError::CaptchaOldClient))
            ) {
                // Kết nối mở từ trước khi bật captcha nên chưa nhận RegisterGuard: báo lại để bản game mới hiện ô mã (bản cũ bỏ
                // qua gói lạ).
                let (register, login) = guard_flags(shared);
                send(w, s2c::REGISTER_GUARD, &guard_body(register, login)).await?;
            }
            let result = result.map_err(|e| crate::text::tr(&e));
            if result.is_err() && conn.captcha_asked {
                // Mã đã dùng (đúng hay sai): ảnh mới cho lần sau, hay mã 0 khi lúc này không cần nhập.
                captcha(w, shared, conn, peer).await?;
            }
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
                // Vừa đặt mật khẩu: đã vào luôn thì máy này được xin mã ghi nhớ (docs/rules/remember.md).
                conn.can_remember = conn.user.is_some();
                tracing::info!("[{peer}] đăng ký {}", a.username);
                crate::tasks::metrics::mark(shared, conn, &a.username).await;
                // Vé đăng nhập: lần Login ngay sau (bắt buộc xác minh Gmail) và tự nối lại không bị hỏi mã.
                send_ticket(w, shared, &a.username, None).await?;
            }
            send(w, s2c::REGISTER_RESULT, &auth_body(&result)).await?;
        }
        c2s::LOGIN => {
            let Some(LoginPacket { user, pass, extra }) = parse_login(&mut rd) else {
                return bad_layout(w, "Login").await;
            };
            let now = (shared.clock)();
            // Mã xác nhận khi đăng nhập (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập): kiểm trước mật khẩu. Tắt
            // (mặc định) thì hai ô thêm bị bỏ qua, không gì khác trước.
            if extra.is_some() {
                conn.login_captcha_asked = true;
            }
            let (captcha_answer, ticket) = login_extra(&extra);
            // Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu): trước mã xác nhận và trước khi băm. Bị từ
            // chối thì mã vừa gửi kèm chưa dùng, lần sai không tính thêm; kết nối gửi mãi thì ngắt như sai mật khẩu.
            // `_hold`: chỗ của lần kiểm này trong giới hạn của tài khoản, giữ tới hết nhánh (qua lúc băm và lúc ghi lần sai).
            let gate = crate::register_guard::login_gate(shared, peer.ip(), &user, ticket);
            let held = gate.and_then(|gate| {
                crate::register_guard::login_hold(shared, peer.ip(), &user, gate).map(|h| (gate, h))
            });
            let (gate, _hold) = match held {
                Ok(held) => held,
                Err(e) => {
                    shared.history.login(conn.login_row(
                        now,
                        game_core::rules::normalize_username(&user),
                        LoginResult::TooManyFails,
                        peer.ip(),
                        None,
                    ));
                    conn.verify = None;
                    conn.login_fails += 1;
                    let refused = Err(crate::text::tr(&e));
                    send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await?;
                    if conn.login_fails >= MAX_LOGIN_FAILS {
                        return fail_with(w, &AccountError::TooManyLoginFails).await;
                    }
                    return Ok(());
                }
            };
            let attempt = LoginAttempt {
                channel: Channel::Game,
                username: &user,
                captcha: captcha_answer,
                ticket,
                knows_captcha: conn.login_captcha_asked,
                free_image: free_image(conn),
            };
            if let Err(e) = crate::register_guard::login_check(shared, peer.ip(), &attempt) {
                return captcha_refused(w, shared, conn, peer, &user, now, &e).await;
            }
            let checked =
                accounts::login_checked(shared.store.as_ref(), &shared.hashing, &user, &pass, now)
                    .await;
            // Đúng mật khẩu mà máy có app của nhóm không cho vào game (docs/rules/package-guard.md): từ chối trước cả hỏi
            // xác minh Gmail. Không tính là lần sai.
            let blocked = match &checked {
                Ok(a) => super::package_guard::refused(shared, conn, peer, &a.username).await,
                Err(_) => None,
            };
            if let (Some(text), Ok(a)) = (blocked, &checked) {
                shared.history.login(conn.login_row(
                    now,
                    a.username.clone(),
                    LoginResult::AppBlocked,
                    peer.ip(),
                    None,
                ));
                conn.verify = None;
                if conn.login_captcha_asked && guard_flags(shared).1 {
                    login_captcha(w, shared, conn, peer, Some(&user)).await?;
                }
                return send(w, s2c::LOGIN_RESULT, &auth_body(&Err(text))).await;
            }
            match &checked {
                // Đúng mật khẩu nhưng chưa xác minh Gmail: EmailVerify đã gửi, LoginResult báo lỗi (client cũ hiện câu
                // này). Không đụng tới phiên cũ của kết nối.
                Ok(a) if super::verify::ask(w, shared, conn, a).await? => {
                    tracing::info!("[{peer}] {} chưa xác minh Gmail", a.username);
                    shared.history.login(conn.login_row(
                        now,
                        a.username.clone(),
                        LoginResult::Unverified,
                        peer.ip(),
                        None,
                    ));
                    // Mật khẩu đúng: vé cho lần Login sau khi xác minh xong.
                    send_ticket(w, shared, &a.username, ticket).await?;
                    if conn.login_captcha_asked && guard_flags(shared).1 {
                        // Mã vừa dùng đã bỏ: ảnh mới, như mọi LoginResult lỗi khác trên kết nối đã xin ảnh.
                        login_captcha(w, shared, conn, peer, Some(&user)).await?;
                    }
                    let refused = Err(crate::text::tr(&VerifyNotice::NeedVerify));
                    return send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await;
                }
                Ok(a) => {
                    logged_in(shared, conn, peer, now, a, LoginResult::Ok).await;
                    tracing::info!("[{peer}] đăng nhập {}", a.username);
                    send_ticket(w, shared, &a.username, ticket).await?;
                }
                Err(e) => {
                    conn.verify = None;
                    conn.login_fails += 1;
                    let known = match e {
                        accounts::LoginError::Wrong => Some(true),
                        accounts::LoginError::NoAccount => Some(false),
                        _ => None,
                    };
                    if let Some(known) = known {
                        crate::register_guard::login_failed(shared, peer.ip(), &user, known, gate);
                    }
                    if conn.login_captcha_asked && guard_flags(shared).1 {
                        // Mã vừa dùng đã bỏ, và lần sai này có thể làm IP chạm ngưỡng: ảnh mới, hay mã 0 khi chưa phải nhập.
                        // Captcha đăng nhập tắt thì không gửi gì thêm (như server cũ).
                        login_captcha(w, shared, conn, peer, Some(&user)).await?;
                    }
                    shared.history.login(conn.login_row(
                        now,
                        game_core::rules::normalize_username(&user),
                        e.result(),
                        peer.ip(),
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
            super::world::clock_ping(shared, conn);
            // Còn online: giữ vé đăng nhập (docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game). Server không cấp vé
            // thì không làm gì.
            if let Some(user) = &conn.user {
                crate::register_guard::online(shared, user);
            }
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
            // Chốt cuối của App nguy hiểm (docs/rules/package-guard.md): máy báo gói của nhóm không cho vào sau lúc đăng nhập
            // (quét lại khi quay lại game), hay trang quản trị vừa đổi nhóm sang không cho vào.
            if let Some(text) = super::package_guard::refused(shared, conn, peer, &user).await {
                return fail(w, &text).await;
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
            let at = (shared.clock)();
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
                        // Chiến trường Tranh Bá: đăng nhập lại luôn về chỗ rời, muốn vào lại thì gặp NPC vào
                        // (docs/rules/clan.md#tranh-bá-sứ-quân).
                        let war = &cat.clan_war;
                        if war.is_map(c.map) {
                            (c.map, c.x, c.y) = (war.leave_map, war.leave_x, war.leave_y);
                        }
                        enter(cat, layouts, c);
                        // Dữ liệu (công thức, bảng EXP, đồ) có thể đã đổi từ lần lưu trước.
                        if characters::gain_exp(c, 0, cat) > 0 {
                            stats::refill(cat, p);
                        }
                        stats::clamp(cat, p);
                        quests::refresh(cat, p, &mut out);
                        // Lượt Thập Nhị Ải bỏ dở (rớt mạng giữa trận, qua 0:00 mà không mở lại cửa sổ): kết thúc ngay lúc vào game
                        // để Nhật ký và thống kê có dòng `trial`, không đợi lần mở cửa sổ sau.
                        game_core::trials::sync(cat, p, at, false, &mut out);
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
            // Luật Bảo thạch (giao thức 21): app chặn trước, hiện giá tháo và chỉ số đá rời theo gói này.
            let body = crate::packets::smith::gem_rules_body(cat);
            send(w, s2c::GEM_RULES, &body).await?;
            // % mỗi sao (gói mới, client cũ bỏ qua): bảng chi tiết món tách phần đá + sao.
            let body = crate::packets::smith::gem_stars_body(cat);
            send(w, s2c::GEM_STARS, &body).await?;
            // Việc Pháp sư làm thêm (Tự chọn đá): app mới chỉ hiện nút khi nhận cờ; client cũ bỏ qua.
            let body = crate::packets::smith::features_body();
            send(w, s2c::SMITH_FEATURES, &body).await?;
            // Kiểm tra thiết bị (docs/rules/device.md): client cũ bỏ qua; client mới chỉ gửi DeviceReport sau gói này.
            super::device::invite(w, shared, conn).await?;
            super::pin_lock::send_state(w, shared, conn, &p, None).await?;
            // Mục Bảo mật (docs/rules/security.md): không nhận là ẩn.
            super::security::send_state(w, shared, conn, None).await?;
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
            super::topup::enter(w, shared, conn, &p).await?;
            super::snow::enter(w, shared, conn, &p).await?;
            super::clan::arrived(w, shared, c.id, &others).await?;
            // Nút Nạp Kim (docs/rules/donate.md#nút-nạp-kim-trong-game): không nhận là ẩn, nên chỉ gửi khi có nền tảng hiện nút.
            let donate = shared.cat().donate.clone();
            if donate.button_mask() != 0 {
                let body = crate::packets::donate::button_body(&donate);
                send(w, s2c::DONATE_BUTTON, &body).await?;
            }
            // Tab Mã giới thiệu (docs/rules/referral.md): không nhận là ẩn.
            let referral = shared.cat().referral;
            if referral.enabled {
                let body = crate::packets::referral::state_body(&referral);
                send(w, s2c::REFERRAL_STATE, &body).await?;
            }
            // Tranh Bá Sứ Quân (giao thức 18): trạng thái để client hiện nút, giờ (docs/rules/clan.md#gói-tranh-bá).
            super::clan::war::enter_game(w, shared, conn).await?;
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

/// Form và mã xác nhận (`u32 mã, str đáp án` ở cuối, khi client có ô mã: docs/rules/register-guard.md#giao-thức).
pub(crate) fn parse_register(rd: &mut Reader) -> Option<(RegisterForm, Option<CaptchaAnswer>)> {
    let form = RegisterForm {
        username: rd.str()?,
        password: rd.str()?,
        confirm: rd.str()?,
        full_name: rd.str()?,
        birth_date: rd.str()?,
        email: rd.str()?,
    };
    if rd.done() {
        return Some((form, None));
    }
    let captcha = CaptchaAnswer {
        id: rd.u32()?,
        text: rd.str()?,
    };
    rd.done().then_some((form, Some(captcha)))
}

/// Gói Login đã đọc. `extra`: hai ô thêm `u32 mã, str đáp án` (mã 0: đáp án là vé).
pub(crate) struct LoginPacket {
    pub(crate) user: String,
    pub(crate) pass: String,
    pub(crate) extra: Option<(u32, String)>,
}

/// Login (c2s 3): `str tên, str mật khẩu`, thêm `u32 mã, str đáp án` ở cuối khi client có ô mã hay có vé (mã 0: đáp án là vé).
pub(crate) fn parse_login(rd: &mut Reader) -> Option<LoginPacket> {
    let (user, pass) = (rd.str()?, rd.str()?);
    let extra = if rd.done() {
        None
    } else {
        Some((rd.u32()?, rd.str()?))
    };
    rd.done().then_some(LoginPacket { user, pass, extra })
}

/// Hai ô thêm của Login hay LoginToken: `(đáp án của ô mã, vé)`. Mã 0: đáp án là vé.
pub(super) fn login_extra(extra: &Option<(u32, String)>) -> (Option<CaptchaAnswer>, Option<&str>) {
    match extra {
        Some((0, t)) => (None, Some(t.as_str())),
        Some((id, t)) => (
            Some(CaptchaAnswer {
                id: *id,
                text: t.clone(),
            }),
            None,
        ),
        None => (None, None),
    }
}

/// Lần đăng nhập (Login hay LoginToken) bị mã xác nhận chặn (`register_guard::login_check`): dòng lịch sử, ảnh mới (hay
/// RegisterGuard cho bản game chưa hiện ô mã), LoginResult lỗi. Không tính vào lần sai mật khẩu, nhưng một kết nối bị chặn
/// đủ `MAX_CAPTCHA_FAILS` lần thì đóng (mỗi lần là một dòng lịch sử).
pub(super) async fn captcha_refused<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    user: &str,
    now: u64,
    e: &GuardError,
) -> SessionResult {
    shared.history.login(conn.login_row(
        now,
        game_core::rules::normalize_username(user),
        LoginResult::Captcha,
        peer.ip(),
        None,
    ));
    if conn.login_captcha_asked {
        // Mã đã dùng (đúng hay sai): ảnh mới cho lần sau.
        login_captcha(w, shared, conn, peer, Some(user)).await?;
    } else {
        // Bản game mới chưa hiện ô mã: gói này là "xin ảnh ngay" (bản cũ bỏ qua).
        let (register, _) = guard_flags(shared);
        send(w, s2c::REGISTER_GUARD, &guard_body(register, true)).await?;
    }
    let refused = Err(crate::text::tr(e));
    send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await?;
    conn.captcha_fails += 1;
    if conn.captcha_fails >= crate::session::MAX_CAPTCHA_FAILS {
        return fail_with(w, &GuardError::LoginTooMany).await;
    }
    Ok(())
}

/// Captcha trong game đang bật: `(đăng ký, đăng nhập)`.
pub(super) fn guard_flags(shared: &Shared) -> (bool, bool) {
    (
        crate::register_guard::captcha_on(shared, Channel::Game),
        crate::register_guard::login_captcha_on(shared, Channel::Game),
    )
}

/// Gửi LoginTicket khi server đang cấp vé (`GuardRules::login_tickets_on`). `presented`: vé gói Login vừa kèm (còn
/// đúng thì gửi lại chính vé đó).
pub(super) async fn send_ticket<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    username: &str,
    presented: Option<&str>,
) -> SessionResult {
    match crate::register_guard::login_ticket(shared, username, presented) {
        Some(t) => send(w, s2c::LOGIN_TICKET, &ticket_body(&t)).await,
        None => Ok(()),
    }
}

/// Kết nối này còn ảnh mã riêng (`FREE_IMAGES_PER_CONN`): IP hết ảnh vẫn lấy được mã.
pub(super) fn free_image(conn: &Conn) -> bool {
    conn.free_images < crate::register_guard::FREE_IMAGES_PER_CONN
}

/// Ảnh vừa cấp (nếu có); ảnh riêng của kết nối thì trừ vào `Conn::free_images`.
fn took(
    conn: &mut Conn,
    peer: SocketAddr,
    issued: Result<Option<(crate::register_guard::Issued, bool)>, GuardError>,
) -> Option<crate::register_guard::Issued> {
    match issued {
        Ok(Some((image, free))) => {
            conn.free_images += u32::from(free);
            Some(image)
        }
        Ok(None) => None,
        Err(e) => {
            tracing::info!("[{peer}] không cấp ảnh mã: {e:?}");
            None
        }
    }
}

/// Gửi Captcha cho đăng nhập: ảnh mới khi lần đăng nhập sắp tới phải nhập mã, mã 0 khi không cần hay đã xin quá nhiều ảnh.
pub(crate) async fn login_captcha<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    username: Option<&str>,
) -> SessionResult {
    let free = free_image(conn);
    let issued =
        crate::register_guard::login_image_with(shared, Channel::Game, peer.ip(), username, free);
    let image = took(conn, peer, issued);
    send(w, s2c::CAPTCHA, &login_captcha_body(image.as_ref())).await
}

/// Gửi Captcha: ảnh mới khi lần đăng ký sắp tới phải nhập mã, mã 0 khi không cần hay đã xin quá nhiều ảnh.
pub(crate) async fn captcha<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let free = free_image(conn);
    let issued = crate::register_guard::image_with(shared, Channel::Game, peer.ip(), free).await;
    let image = took(conn, peer, issued);
    send(w, s2c::CAPTCHA, &captcha_body(image.as_ref())).await
}

pub(crate) fn parse_create(rd: &mut Reader) -> Option<(String, Appearance)> {
    let name = rd.str()?;
    let mut a = [0u8; 6];
    for v in a.iter_mut() {
        *v = rd.u8()?;
    }
    rd.done().then_some((name, a))
}
