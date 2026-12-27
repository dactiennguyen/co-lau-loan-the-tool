//! Đồng hồ boss thế giới và `Bosses` kèm kênh báo phiên vừa hết (`docs/rules/boss.md`).

use std::collections::HashMap;
use std::ops::Deref;

use tokio::sync::watch;

use game_core::boss::{self as wb, Award, BossNotice, BossText, End, Event, Record};

use crate::handlers::boss::{names, push_hp};
use crate::handlers::mail::push;
use crate::packets::boss::board_body;
use crate::prelude::*;
use crate::text::tr;

pub struct Bosses {
    inner: wb::Bosses,
    ended: HashMap<u32, Arc<watch::Sender<u32>>>,
}

impl Bosses {
    pub fn new(cat: &Catalog, now: u64) -> Bosses {
        let mut ended = HashMap::new();
        let inner = wb::Bosses::with_on_end(cat, now, |spawn| {
            let tx = Arc::new(watch::channel(0).0);
            ended.insert(spawn, tx.clone());
            Box::new(move |session| {
                tx.send_replace(session);
            })
        });
        Bosses { inner, ended }
    }

    /// Giá trị là phiên vừa hết.
    pub fn subscribe(&self, spawn: u32) -> Option<watch::Receiver<u32>> {
        Some(self.ended.get(&spawn)?.subscribe())
    }
}

impl Deref for Bosses {
    type Target = wb::Bosses;

    fn deref(&self) -> &wb::Bosses {
        &self.inner
    }
}

pub const TICK: Duration = Duration::from_millis(100);

pub(crate) async fn run(shared: Shared) {
    let spawns = shared.bosses.spawns();
    if spawns.is_empty() {
        return;
    }
    let mut every = tokio::time::interval(TICK);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        let now = common::time::now_ms();
        // Bản sửa của quản trị viên (khoá `world_bosses`) chưa vào được phiên đang mở thì vào khi phiên đó hết.
        shared.bosses.reconfigure(&shared.cat(), now, false);
        for &spawn in &spawns {
            // Phần quà lấy khỏi bể mà chưa gửi xong chỉ nằm trong vòng này: giữ dấu để lúc dừng server chờ vòng gửi hết.
            let _paying = shared.shutdown.job();
            let (events, due) = {
                let Some(mut pool) = shared.bosses.get(spawn) else {
                    continue;
                };
                let (events, snap) = pool.tick(now);
                if let Some(s) = snap {
                    push_hp(&shared, &pool, spawn, &s);
                }
                if events.iter().any(|e| matches!(e, Event::Ended { .. })) {
                    for id in pool.recipients() {
                        let body = board_body(&pool.board(spawn, id));
                        shared.presence.send_to(&[id], s2c::BOSS_BOARD, &body);
                    }
                }
                (events, pool.due_payouts(now))
            };
            dispatch(&shared, spawn, events);
            for (session, id, award) in due {
                pay(&shared, spawn, session, id, award).await;
            }
        }
    }
}

/// Việc của các sự kiện một nhịp: báo cả server; phiên vừa hết thì giao thưởng sứ quân
/// (docs/rules/clan.md#thưởng-bạch-hổ) và ghi lịch sử phiên, ngoài khoá boss, là việc `serve` chờ lúc dừng.
fn dispatch(shared: &Shared, spawn: u32, events: Vec<Event>) {
    for ev in events {
        announce(shared, spawn, &ev);
        if let Event::Ended { record, .. } = ev {
            let run = crate::handlers::clan::boss::run_of(&record, names(&shared.cat(), spawn).0);
            let s = shared.clone();
            shared.spawn_job(async move {
                crate::handlers::clan::boss::reward(&s, &run).await;
            });
            shared.spawn_job(save(shared.clone(), record));
        }
    }
}

/// Lúc dừng server (`net::serve`, sau khi mọi kết nối đã rời game): phiên vừa hết mà đồng hồ chưa kịp lấy sự kiện (boss
/// bị hạ trong nhịp cuối) thì giao thưởng sứ quân và lịch sử phiên của nó như thường; rồi gửi ngay mọi phần quà còn trong
/// bể, kể cả phần đang chờ thử lại sau lỗi database (mỗi phần thử một lần). Phần vẫn không gửi được thì ghi `error!` và
/// mất khi server tắt (thư đã gửi có khoá chống trùng nên không ai nhận hai lần).
pub(crate) async fn flush(shared: &Shared) {
    let _paying = shared.shutdown.job();
    let now = common::time::now_ms();
    // Chỉ đếm phần của lần gọi này: đồng hồ boss còn chạy và có thể đưa thêm phần vào bể trong lúc gửi.
    let (mut sent, mut lost) = (0usize, 0usize);
    for spawn in shared.bosses.spawns() {
        let (events, due) = match shared.bosses.get(spawn) {
            Some(mut pool) => (pool.tick(now).0, pool.due_payouts(u64::MAX)),
            None => continue,
        };
        dispatch(shared, spawn, events);
        for (session, id, award) in due {
            if pay(shared, spawn, session, id, award).await {
                sent += 1;
            } else {
                // `pay` trả phần gửi lỗi về bể để thử lại; server đang tắt nên không còn lần thử nào.
                lost += 1;
                tracing::error!(
                    "dừng server: phần quà boss (spawn {spawn}, phiên {session}) của nhân vật {id} chưa gửi được, mất khi tắt"
                );
            }
        }
    }
    if sent + lost > 0 {
        tracing::info!(
            "dừng server: gửi {sent} phần quà boss thế giới đang chờ, {lost} phần không gửi được"
        );
    }
}

fn announce(shared: &Shared, spawn: u32, ev: &Event) {
    let cat = &shared.cat();
    let (boss, map, map_name) = names(cat, spawn);
    let text = match ev {
        Event::Opened { .. } => tr(&BossNotice::Opened {
            boss,
            map: map_name,
        }),
        Event::Ended {
            end: End::Killed,
            killer,
            leaders,
            ..
        } => {
            let killer = killer.clone().unwrap_or_else(|| "?".to_string());
            if leaders.is_empty() {
                tr(&BossNotice::Killed { boss, killer })
            } else {
                let l: Vec<String> = leaders.iter().map(tr).collect();
                tr(&BossNotice::KilledLeaders {
                    boss,
                    killer,
                    leaders: l.join(&tr(&BossText::LeaderSep)),
                })
            }
        }
        Event::Ended {
            end: End::Escaped, ..
        } => tr(&BossNotice::EscapedFrom {
            boss,
            map: map_name,
        }),
    };
    shared.presence.announce(&text);
    // Mỗi khu có người một danh sách quái của khu đó (boss chung cả bản đồ).
    for (zone, n) in shared.presence.zone_counts(map).into_iter().enumerate() {
        if n > 0 {
            let zone = zone as u8;
            let body = crate::packets::battle::mobs_body(shared, map, zone);
            shared.presence.send_in_room((map, zone), s2c::MOBS, &body);
        }
    }
}

/// Lần thử ghi lịch sử phiên tối đa (mỗi `PAYOUT_RETRY_MS`, chừng 10 phút) khi database lỗi.
const SAVE_TRIES: u32 = 120;

/// Ghi lịch sử phiên (docs/rules/boss.md#lịch-sử-phiên) ngoài khoá boss; database lỗi thì thử lại, ghi lại không thành
/// hai dòng (khoá spawn + lúc mở).
async fn save(shared: Shared, record: Box<Record>) {
    let (spawn, session) = (record.spawn, record.session);
    for n in 1..=SAVE_TRIES {
        match shared.store.boss_session_insert(&record).await {
            Ok(id) => {
                tracing::info!("lịch sử boss: spawn {spawn} phiên {session} ghi mã {id}");
                return;
            }
            Err(e) if n == 1 || n == SAVE_TRIES => {
                tracing::error!(
                    "không ghi được lịch sử boss (spawn {spawn}, phiên {session}, lần {n}): {e:?}"
                );
            }
            Err(_) => {}
        }
        tokio::time::sleep(Duration::from_millis(game_core::boss::PAYOUT_RETRY_MS)).await;
    }
    tracing::error!("bỏ lịch sử boss (spawn {spawn}, phiên {session}) sau {SAVE_TRIES} lần thử");
}

pub(crate) fn reward_body(cat: &Catalog, spawn: u32, award: &Award, lines: &[String]) -> Vec<u8> {
    let titles: Vec<String> = award.titles.iter().map(tr).collect();
    crate::packets::boss::reward_body(spawn, &names(cat, spawn).0, &titles, lines)
}

/// Mỗi thư có khoá chống trùng (boss, lúc mở phiên, loại quà): lỗi database thì thử lại sau `PAYOUT_RETRY_MS`, thư đã gửi không gửi lại.
/// `false` khi còn thư chưa gửi được (phần quà đã về lại bể chờ thử lại).
async fn pay(shared: &Shared, spawn: u32, session: u32, id: i64, award: Award) -> bool {
    let cat = shared.cat();
    let boss = names(&cat, spawn).0;
    let now = common::time::now_ms();
    let mut sent = Vec::new();
    let mut paid = true;
    for g in &award.gifts {
        let (title, body) = g.mail_texts(&boss, award.started);
        let sender = tr(&game_core::mail::MailText::Sender);
        let m = g.mail(&cat, spawn, award.started, sender, tr(&title), tr(&body));
        match shared.store.send_mail(id, m, now).await {
            Ok(Some(m)) => sent.push(m),
            Ok(None) => {}
            Err(e) => {
                tracing::error!(
                    "không gửi được thư quà boss (spawn {spawn}, phiên {session}) cho {id}: {e:?}; thử lại sau"
                );
                if let Some(mut pool) = shared.bosses.get(spawn) {
                    let at = now + game_core::boss::PAYOUT_RETRY_MS;
                    pool.retry_at(session, id, award.clone(), at);
                }
                paid = false;
                break;
            }
        }
    }
    let pr = &shared.presence;
    if sent.is_empty() || !pr.is_online(id) {
        return paid;
    }
    let lines: Vec<String> = award.prize.lines(&cat).iter().map(tr).collect();
    pr.send_to(
        &[id],
        s2c::BOSS_REWARD,
        &reward_body(&cat, spawn, &award, &lines),
    );
    for m in &sent {
        push(shared, id, m);
        let text = tr(&BossNotice::MailSent {
            title: m.title.clone(),
        });
        pr.send_to(
            &[id],
            s2c::NOTICE,
            &crate::packets::quests::notice_body(&text),
        );
    }
    paid
}

#[cfg(test)]
mod tests {
    use game_core::common::Date;
    use game_core::model::Character;
    use game_storage::{BossStore, MailStore, MemoryStore, Store};

    use super::*;

    /// Boss bị hạ ngay trước lúc dừng, đồng hồ boss chưa chạy nhịp nào sau đó: `flush` gửi thư quà còn trong bể và giao
    /// lịch sử phiên (sự kiện phiên hết chưa ai lấy). Một phần quà không gửi được (nhân vật không còn) chỉ ghi log và về
    /// lại bể, không làm hỏng lần gửi của người khác.
    #[tokio::test]
    async fn flush_pays_and_records_a_boss_killed_in_the_last_tick() {
        const SOON: Duration = Duration::from_secs(30);
        const GONE: i64 = 999;
        let store = Arc::new(MemoryStore::default());
        let shared = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 8,
        })
        .with_catalog(Catalog::builtin());
        let c = Character {
            username: "u1".into(),
            name: "An".into(),
            level: 60,
            ..Character::default()
        };
        let id = store.insert_character(c, vec![]).await.unwrap().id;
        let spawn = shared.bosses.spawns()[0];
        let now = common::time::now_ms();
        {
            let mut pool = shared.bosses.get(spawn).unwrap();
            // Chạy trong giờ mở hằng ngày (21:00–22:00) thì bể đã mở sẵn và `open_now` trả false: chỉ cần bể đang mở.
            pool.open_now(now);
            let joined = pool.join(id, "An", 60, now).unwrap();
            pool.join(GONE, "Ma", 60, now).unwrap();
            pool.hit(joined.session, GONE, joined.hp as u64 / 2, now);
            assert!(pool.hit(joined.session, id, u64::MAX, now).killed);
        }

        flush(&shared).await;

        assert!(
            !store.mails(id, 50).await.unwrap().is_empty(),
            "thư quà của người còn nhân vật đã gửi"
        );
        tokio::time::timeout(SOON, shared.shutdown.jobs_idle())
            .await
            .expect("việc lịch sử phiên và thưởng sứ quân phải xong");
        let page = store.boss_sessions(Some(spawn), 10, 0).await.unwrap();
        assert_eq!(page.total, 1, "lịch sử phiên đã ghi");
        // Phần của nhân vật không còn về lại bể chờ thử lại; không còn sự kiện nào chờ đồng hồ.
        let mut pool = shared.bosses.get(spawn).unwrap();
        assert!(pool.tick(now).0.is_empty());
        let left: Vec<i64> = pool.due_payouts(u64::MAX).iter().map(|p| p.1).collect();
        assert_eq!(left, [GONE]);
    }
}
