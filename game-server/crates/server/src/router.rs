//! Vòng chính của một kết nối: kiểm thứ tự gói rồi chuyển tới `handlers` (README.md, mục "Giao thức").

use crate::handlers;
use crate::limits::{Gate, Packets};
use crate::net::Incoming;
use game_core::action::ProtocolError;

use crate::prelude::*;

pub(crate) async fn run<W>(
    rx: &mut Incoming,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    conn: &mut Conn,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    let mut idle_at = Instant::now() + IDLE;
    let mut packets = Packets::new(&shared.limits.limits, Instant::now());
    loop {
        // Từ đây tới gói kế của client là việc server tự làm (đồng hồ, gói của người khác): lời từ chối không kèm Refused.
        conn.request = None;
        handlers::arena::adopt(shared, conn).await;
        presence::update(shared, conn, None, None, None);
        handlers::welfare::watch(w, shared, conn).await?;
        handlers::spend::watch(w, shared, conn).await?;
        handlers::topup::watch(w, shared, conn).await?;
        handlers::snow::watch(w, shared, conn).await?;
        let now_ms = common::time::now_ms();
        handlers::effects::watch(w, conn, now_ms).await?;
        handlers::titles::watch(w, shared, conn, peer).await?;
        handlers::auto::watch(w, shared, conn, peer).await?;
        if conn.gear_stale && !conn.in_battle() {
            handlers::gear::refresh(w, shared, conn, peer).await?;
        }
        if conn.raid_back && !conn.in_battle() {
            handlers::clan::raid::over(w, shared, conn, peer).await?;
        }
        let turn_at = conn.fight.as_ref().and_then(|f| f.deadline);
        let duel_at = handlers::arena::deadline(conn);
        let wake = [turn_at, duel_at, presence::due(conn)]
            .into_iter()
            .flatten()
            .fold(idle_at, Instant::min);
        let wake = handlers::welfare::due(shared, conn).map_or(wake, |t| wake.min(t));
        let wake = handlers::spend::due(shared, conn).map_or(wake, |t| wake.min(t));
        let wake = handlers::topup::due(shared, conn).map_or(wake, |t| wake.min(t));
        let wake = handlers::snow::due(shared, conn).map_or(wake, |t| wake.min(t));
        let wake = handlers::effects::due(conn, now_ms).map_or(wake, |t| wake.min(t));
        let wake = handlers::auto::due(shared, conn).map_or(wake, |t| wake.min(t));
        let wake = handlers::titles::due(shared, conn).map_or(wake, |t| wake.min(t));
        let got = tokio::select! {
            // Gói của người khác ghi ra trước khi xử lý gói mới của client.
            biased;
            // Server đang dừng (`shutdown.rs`): phiên dừng, `net::handle` cho nhân vật rời game (lưu vị trí, phút online, rời
            // trận) rồi mới đóng socket. Không gửi gói Kicked (chủ game 29/12: bảo trì vài phút thì người chơi phải tự nối lại):
            // client nào cũng coi Kicked là "bị chặn, không nối lại" và về màn Đăng nhập; đóng không kèm câu thì client coi là
            // đứt mạng, hiện hộp "đang kết nối lại" và vào lại khi server mới lên. Lịch sử đăng nhập vẫn ghi câu bảo trì.
            _ = shared.shutdown.stopped() => {
                return Err(SessionError::Kicked(crate::text::tr(&ProtocolError::Maintenance)));
            }
            ev = presence::next(&mut conn.session) => {
                match ev {
                    presence::Event::Refresh => handlers::gear::refresh(w, shared, conn, peer).await?,
                    presence::Event::RaidOver => handlers::clan::raid::over(w, shared, conn, peer).await?,
                    ev => presence::deliver(w, ev).await?,
                }
                continue;
            }
            _ = handlers::boss::ended(&mut conn.boss) => {
                conn.op = c2s::BATTLE_MOVE;
                handlers::fight::boss_over(w, shared, conn, peer).await?;
                continue;
            }
            _ = handlers::arena::ended(&mut conn.duel) => {
                conn.duel = None;
                continue;
            }
            _ = handlers::arena::viewer_ended(&mut conn.watch) => {
                conn.watch = None;
                continue;
            }
            got = rx.recv() => got,
            _ = tokio::time::sleep_until(wake.into()) => {
                let now = Instant::now();
                if now >= idle_at {
                    return Err(SessionError::Idle);
                }
                presence::flush(shared, conn, now);
                if turn_at.is_some_and(|t| now >= t) {
                    conn.op = c2s::BATTLE_MOVE;
                    handlers::fight::turn_timeout(w, shared, conn, peer).await?;
                }
                if duel_at.is_some_and(|t| now >= t) {
                    handlers::arena::timeout(shared, conn).await;
                }
                continue;
            }
        };
        let frame = match got {
            None | Some(Err(FrameError::Closed)) => return Ok(()),
            Some(Err(FrameError::BadLength(n))) => {
                return fail_with(w, &ProtocolError::BadLength { len: n }).await
            }
            Some(Err(FrameError::Io(e))) => return Err(SessionError::Io(e)),
            Some(Ok(f)) => f,
        };
        idle_at = Instant::now() + IDLE;
        match packets.check(frame.opcode, Instant::now()) {
            Gate::Take => {}
            Gate::Skip => continue,
            Gate::Close => return fail_with(w, &ProtocolError::TooFast).await,
        }
        if !conn.hello && frame.opcode != c2s::HELLO {
            return fail_with(w, &ProtocolError::HelloFirst).await;
        }
        let in_game = matches!(
            frame.opcode,
            c2s::TALK_NPC
                | c2s::NPC_CHOOSE
                | c2s::MOVE
                | c2s::USE_PORTAL
                | c2s::WORLD_MAP
                | c2s::ENTER_REGION
                | c2s::BATTLE_CHAT
                | c2s::CHALLENGE
                | c2s::BATTLE_MOVE
                | c2s::FLEE
                | c2s::USE_ITEM
                | c2s::USE_MANY
                | c2s::EQUIP
                | c2s::UNEQUIP
                | c2s::ADD_POINTS
                | c2s::OPEN_SHOP
                | c2s::BUY
                | c2s::SELL
                | c2s::LEARN_SKILL
                | c2s::OPEN_PANEL
                | c2s::HIDE_HAT
                | c2s::HIDE_COSTUME
                | c2s::HIDE_STATS
                | c2s::END_EFFECT
                | c2s::BATTLE_SKILL
                | c2s::REPAIR
                | c2s::DROP_ITEM
                | c2s::SORT_BAG
                | c2s::CHAT
                | c2s::DAILY_MENU
                | c2s::DAILY_ACTION
                | c2s::BOSS_BOARD
                | c2s::BOSS_HISTORY
                | c2s::BOSS_SESSION
                | c2s::PICK_UP
                | c2s::SMITH_UPGRADE
                ..=c2s::SMITH_CHARM
                    | c2s::SMITH_GEAR_WASH
                    | c2s::SMITH_GEM
                    | c2s::SMITH_AUTO_STONES
        ) || (c2s::MAIL_LIST..=c2s::MARKET_SEARCH).contains(&frame.opcode)
            || (c2s::RANKING_OPEN..=c2s::RANKING_TAB).contains(&frame.opcode)
            || (c2s::WELFARE_OPEN..=c2s::WELFARE_CLAIM).contains(&frame.opcode)
            || (c2s::OPEN_ITEM..=c2s::OPEN_PICK).contains(&frame.opcode)
            || frame.opcode == c2s::ITEM_DETAIL
            || (c2s::CRAFT_LIST..=c2s::CRAFT).contains(&frame.opcode)
            || (c2s::FRIEND_LIST..=c2s::WHISPER).contains(&frame.opcode)
            || frame.opcode == c2s::GIFT_CODE
            || (c2s::ZONE_LIST..=c2s::ZONE_SWITCH).contains(&frame.opcode)
            || matches!(frame.opcode, c2s::LUCKY_FLIP | c2s::LUCKY_MILESTONES)
            || frame.opcode == c2s::AUTO
            || matches!(
                frame.opcode,
                c2s::SPEND_CLAIM | c2s::TOPUP_CLAIM | c2s::STASH | c2s::PIN_LOCK | c2s::SNOW
            )
            || matches!(frame.opcode, c2s::DUEL_INVITE | c2s::DUEL_ANSWER)
            || (c2s::WATCH_LIST..=c2s::WATCH_LEAVE).contains(&frame.opcode)
            || (c2s::PLAYER_INFO..=c2s::REPORT).contains(&frame.opcode)
            || (c2s::ARENA_STATUS..=c2s::ARENA_SIGNUP).contains(&frame.opcode)
            || matches!(frame.opcode, c2s::TITLES | c2s::TITLE_WEAR)
            || frame.opcode == c2s::CLAN
            || matches!(
                frame.opcode,
                c2s::DEVICE_REPORT | c2s::DONATE_INFO | c2s::REFERRAL | c2s::SECURITY
            )
            || frame.opcode == c2s::CLAN_WAR
            || matches!(frame.opcode, c2s::PROFILE | c2s::TRIALS);
        let needs_login = in_game
            || matches!(
                frame.opcode,
                c2s::ENTER_GAME | c2s::CHARACTER_OPTIONS | c2s::CREATE_CHARACTER
            );
        let early = needs_login && conn.user.is_none() || in_game && conn.pos.is_none();
        // Client tự nối lại trên bản đồ báo ngay chỗ đứng, trước cả gói đăng nhập: đóng kết nối là đẩy người chơi về màn Đăng
        // nhập giữa lúc nối lại. Move không cần trả lời và chỗ đứng lúc vào game do server quyết định, nên bỏ qua.
        if early && frame.opcode == c2s::MOVE {
            continue;
        }
        if early {
            tracing::info!("[{peer}] gói {} tới trước khi vào game", frame.opcode);
        }
        if needs_login && conn.user.is_none() {
            return fail_with(w, &ProtocolError::NotLoggedIn).await;
        }
        if in_game && conn.pos.is_none() {
            return fail_with(w, &CommonError::NotInGame).await;
        }
        let blocked_in_battle = matches!(
            frame.opcode,
            c2s::TALK_NPC
                | c2s::NPC_CHOOSE
                | c2s::MOVE
                | c2s::USE_PORTAL
                | c2s::ENTER_REGION
                | c2s::CHALLENGE
                | c2s::ENTER_GAME
                | c2s::EQUIP
                | c2s::UNEQUIP
                | c2s::ADD_POINTS
                | c2s::OPEN_SHOP
                | c2s::BUY
                | c2s::SELL
                | c2s::LEARN_SKILL
                | c2s::REPAIR
                | c2s::DROP_ITEM
                | c2s::SORT_BAG
                | c2s::DAILY_MENU
                | c2s::DAILY_ACTION
                | c2s::PICK_UP
                | c2s::SMITH_UPGRADE
                ..=c2s::SMITH_CHARM
                    | c2s::SMITH_GEAR_WASH
                    | c2s::SMITH_GEM
                    | c2s::SMITH_AUTO_STONES
        );
        let blocked_in_battle = blocked_in_battle
            || matches!(
                frame.opcode,
                c2s::WELFARE_CHECK_IN
                    | c2s::WELFARE_CLAIM
                    | c2s::SPEND_CLAIM
                    | c2s::TOPUP_CLAIM
                    | c2s::STASH
                    | c2s::SNOW
                    | c2s::USE_MANY
                    | c2s::OPEN_ITEM
                    | c2s::OPEN_CHOOSE
                    | c2s::OPEN_PICK
                    | c2s::CRAFT
                    | c2s::ZONE_SWITCH
                    | c2s::MAIL_SEND
                    | c2s::DUEL_INVITE
                    | c2s::DUEL_ANSWER
                    | c2s::WATCH_START
                    | c2s::ARENA_SIGNUP
                    | c2s::TITLE_WEAR
            );
        conn.request = Some(frame.opcode);
        if blocked_in_battle && conn.in_battle() {
            refuse_with(w, conn, &CommonError::InBattle).await?;
            continue;
        }
        conn.op = frame.opcode;
        crate::tasks::metrics::still_active(shared, conn);
        if handlers::pin_lock::blocks(w, shared, conn, frame.opcode, &frame.payload).await? {
            continue;
        }
        match frame.opcode {
            c2s::HELLO
            | c2s::REGISTER
            | c2s::LOGIN
            | c2s::PING
            | c2s::ENTER_GAME
            | c2s::CHARACTER_OPTIONS
            | c2s::CREATE_CHARACTER
            | c2s::CAPTCHA => {
                handlers::auth::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::TALK_NPC
            | c2s::NPC_CHOOSE
            | c2s::MOVE
            | c2s::USE_PORTAL
            | c2s::WORLD_MAP
            | c2s::ENTER_REGION => {
                handlers::world::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::BATTLE_MOVE | c2s::FLEE | c2s::BATTLE_SKILL if conn.duel.is_some() => {
                handlers::arena::battle(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::BATTLE_CHAT => {
                handlers::arena::chat(w, shared, conn, &frame.payload).await?;
            }
            c2s::FLEE if conn.watch.is_some() => {
                handlers::arena::watch_packet(w, shared, conn, peer, c2s::WATCH_LEAVE, &[]).await?;
            }
            c2s::WATCH_LIST | c2s::WATCH_START | c2s::WATCH_LEAVE => {
                handlers::arena::watch_packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::ARENA_STATUS | c2s::ARENA_LEAVE_QUEUE | c2s::ARENA_SIGNUP => {
                handlers::arena::ranked::packet(
                    w,
                    shared,
                    conn,
                    peer,
                    frame.opcode,
                    &frame.payload,
                )
                .await?;
            }
            c2s::TITLES | c2s::TITLE_WEAR => {
                handlers::titles::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::DUEL_INVITE | c2s::DUEL_ANSWER => {
                handlers::arena::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::CHALLENGE | c2s::BATTLE_MOVE | c2s::FLEE | c2s::BATTLE_SKILL => {
                handlers::fight::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::USE_ITEM
            | c2s::USE_MANY
            | c2s::EQUIP
            | c2s::UNEQUIP
            | c2s::ADD_POINTS
            | c2s::SELL
            | c2s::LEARN_SKILL
            | c2s::OPEN_PANEL
            | c2s::HIDE_HAT
            | c2s::HIDE_COSTUME
            | c2s::HIDE_STATS
            | c2s::END_EFFECT
            | c2s::REPAIR
            | c2s::DROP_ITEM
            | c2s::SORT_BAG => {
                handlers::items::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::CHAT => {
                handlers::chat::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::DAILY_MENU | c2s::DAILY_ACTION => {
                handlers::daily::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::BOSS_BOARD | c2s::BOSS_HISTORY | c2s::BOSS_SESSION => {
                handlers::boss::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::PICK_UP => {
                handlers::ground::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::OPEN_SHOP | c2s::BUY => {
                handlers::smith::shop(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::SMITH_UPGRADE..=c2s::SMITH_CHARM
            | c2s::SMITH_GEAR_WASH
            | c2s::SMITH_GEM
            | c2s::SMITH_AUTO_STONES => {
                handlers::smith::handle(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::MAIL_LIST..=c2s::MAIL_DELETE_SPENT => {
                handlers::mail::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::MAIL_SEND | c2s::MAIL_SENT_LIST => {
                handlers::mailsend::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::MARKET_OPEN..=c2s::MARKET_SEARCH => {
                handlers::market::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::RANKING_OPEN | c2s::RANKING_TAB => {
                handlers::ranking::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::WELFARE_OPEN..=c2s::WELFARE_CLAIM => {
                handlers::welfare::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::CRAFT_LIST | c2s::CRAFT => {
                handlers::craft::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::ITEM_DETAIL => {
                handlers::gear::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::ZONE_LIST | c2s::ZONE_SWITCH => {
                handlers::zones::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::GIFT_CODE => {
                handlers::giftcode::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::FRIEND_LIST..=c2s::WHISPER => {
                handlers::friends::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::OPEN_ITEM..=c2s::OPEN_PICK => {
                handlers::open::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::LUCKY_FLIP => {
                handlers::lucky::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::LUCKY_MILESTONES => {
                handlers::lucky::milestones(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::SPEND_CLAIM => {
                handlers::spend::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::TOPUP_CLAIM => {
                handlers::topup::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::SNOW => {
                handlers::snow::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::TRIALS => {
                handlers::trials::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::STASH => {
                handlers::stash::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::PIN_LOCK => {
                handlers::pin_lock::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::AUTO => {
                handlers::auto::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::PLAYER_INFO..=c2s::REPORT => {
                handlers::social::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::CLAN => {
                handlers::clan::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::DEVICE_REPORT => {
                handlers::device::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            // App nguy hiểm (docs/rules/package-guard.md): trước khi đăng nhập được; chưa được mời thì bỏ.
            c2s::PACKAGE_REPORT => {
                handlers::package_guard::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::EMAIL_VERIFY_SEND | c2s::EMAIL_VERIFY_CODE => {
                handlers::verify::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            c2s::SECURITY => {
                handlers::security::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::DONATE_INFO => {
                handlers::donate::packet(w, shared, conn, &frame.payload).await?;
            }
            c2s::REFERRAL => {
                handlers::referral::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            c2s::CLAN_WAR => {
                handlers::clan::war::packet(w, shared, conn, &frame.payload).await?;
            }
            // Ghi nhớ máy (giao thức 19): phiên chào bằng số nhỏ hơn gửi các gói này là gói lạ, như với server cũ.
            c2s::LOGIN_TOKEN | c2s::REMEMBER_DEVICE | c2s::FORGET_DEVICE
                if conn
                    .protocol
                    .is_some_and(|v| v >= game_protocol::LOGIN_TOKEN_PROTOCOL) =>
            {
                handlers::remember::packet(w, shared, conn, peer, frame.opcode, &frame.payload)
                    .await?;
            }
            // Trong trận: hỏi giá được, đổi thì nơi xử lý báo "đang trong trận".
            c2s::PROFILE => {
                handlers::profile::packet(w, shared, conn, peer, &frame.payload).await?;
            }
            other => return unknown_opcode(w, other).await,
        }
    }
}
