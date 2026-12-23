//! Bảng xếp hạng: chỉ đọc, dùng được cả trong trận (`docs/rules/ranking.md`).

use std::collections::HashMap;
use std::sync::Mutex;

use game_core::ranking::{self, Mine, RankingError, Row, Source};

use crate::packets::ranking::{list_body, tabs_body, tabs_with_war_body};
use crate::prelude::*;

/// Top 100 của một tab giữ chừng này rồi mới đọc lại database: client bấm tab liên tục không quét bảng
/// nhân vật mỗi lần. Hạng của chính người hỏi luôn đọc mới.
pub(crate) const CACHE_TTL: Duration = Duration::from_secs(30);

type Cached = (Instant, Arc<Vec<Row>>);

pub(crate) struct Cache {
    ttl: Duration,
    tabs: Mutex<HashMap<u8, Cached>>,
    /// Bảng Người Tuyết (`handlers::snow`): của đợt nào.
    snow: Mutex<Option<(u64, Cached)>>,
}

impl Cache {
    pub(crate) fn new(ttl: Duration) -> Self {
        Self {
            ttl,
            tabs: Mutex::new(HashMap::new()),
            snow: Mutex::new(None),
        }
    }

    pub(crate) fn ttl(&self) -> Duration {
        self.ttl
    }

    fn get(&self, tab: u8, now: Instant) -> Option<Arc<Vec<Row>>> {
        let tabs = self.tabs.lock().unwrap();
        let (at, rows) = tabs.get(&tab)?;
        (now.duration_since(*at) < self.ttl).then(|| rows.clone())
    }

    fn put(&self, tab: u8, now: Instant, rows: Arc<Vec<Row>>) {
        if !self.ttl.is_zero() {
            self.tabs.lock().unwrap().insert(tab, (now, rows));
        }
    }

    /// Bỏ mọi bảng đang giữ: lần hỏi sau đọc lại database (nhân vật vừa đổi tên, docs/rules/profile.md).
    pub(crate) fn clear(&self) {
        self.tabs.lock().unwrap().clear();
        *self.snow.lock().unwrap() = None;
    }

    /// Top bảng Người Tuyết của đợt `event` còn mới.
    pub(crate) fn snow(&self, event: u64, now: Instant) -> Option<Arc<Vec<Row>>> {
        let snow = self.snow.lock().unwrap();
        let (of, (at, rows)) = snow.as_ref()?;
        (*of == event && now.duration_since(*at) < self.ttl).then(|| rows.clone())
    }

    pub(crate) fn put_snow(&self, event: u64, now: Instant, rows: Arc<Vec<Row>>) {
        if !self.ttl.is_zero() {
            *self.snow.lock().unwrap() = Some((event, (now, rows)));
        }
    }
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
    let tab = match opcode {
        c2s::RANKING_OPEN => Some(ranking::MASTERS),
        _ => rd.u8(),
    };
    let Some(tab) = tab.filter(|_| rd.done()) else {
        return bad_layout(w, "xếp hạng").await;
    };
    // Tab Đấu Trường 7–10: chỉ đổi tab được (mở từ Lôi Đài Quan), không có trong RankingOpen; Đấu Trường hay xếp hạng tắt
    // (cấu hình) thì như tab không có [project đặt].
    if let Some(bracket) = game_core::arena::ranked::tab_bracket(tab) {
        if opcode != c2s::RANKING_TAB || !super::arena::ranked::ranked_on(&shared.cat()) {
            return notice_with(w, &RankingError::BadTab).await;
        }
        let me = conn.character_id.unwrap_or(0);
        return super::arena::ranked::board_list(w, shared, me, bracket, peer).await;
    }
    let Some(src) = ranking::source(tab) else {
        return notice_with(w, &RankingError::BadTab).await;
    };
    let war_tabs = conn.protocol.unwrap_or(0) >= super::clan::war::PROTOCOL;
    if matches!(tab, ranking::WAR_BOSS | ranking::WAR_PK) && !war_tabs {
        return notice_with(w, &RankingError::BadTab).await;
    }
    if opcode == c2s::RANKING_OPEN {
        let tabs = if war_tabs {
            tabs_with_war_body()
        } else {
            tabs_body()
        };
        send(w, s2c::RANKING_TABS, &tabs).await?;
    }
    if matches!(tab, ranking::WAR_BOSS | ranking::WAR_PK) {
        let me = conn.character_id.unwrap_or(0);
        let (rows, mine) = super::clan::war::ranking(shared, me, tab == ranking::WAR_PK).await;
        return send(w, s2c::RANKING_LIST, &list_body(tab, &rows, &mine)).await;
    }
    if tab == ranking::LORDS {
        let me = conn.character_id.unwrap_or(0);
        let (rows, mine) = super::clan::ranking(shared, me).await;
        return send(w, s2c::RANKING_LIST, &list_body(tab, &rows, &mine)).await;
    }
    if tab == ranking::PROVINCES {
        let me = conn.character_id.unwrap_or(0);
        let (rows, mine) = super::clan::siege_ranking(shared, me).await;
        return send(w, s2c::RANKING_LIST, &list_body(tab, &rows, &mine)).await;
    }
    if src == Source::Empty {
        return send(w, s2c::RANKING_LIST, &list_body(tab, &[], &Mine::default())).await;
    }
    let store = shared.store.as_ref();
    let rows = match shared.ranking.get(tab, Instant::now()) {
        Some(rows) => rows,
        None => {
            let rows = Arc::new(db(w, peer, store.ranking_top(src, ranking::TOP).await).await?);
            shared.ranking.put(tab, Instant::now(), rows.clone());
            rows
        }
    };
    let me = conn.character_id.unwrap_or(0);
    let mine = db(w, peer, store.ranking_mine(src, me).await).await?;
    send(w, s2c::RANKING_LIST, &list_body(tab, &rows, &mine)).await
}

pub(crate) async fn db<W: AsyncWrite + Unpin, T>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<T, game_storage::StoreError>,
) -> SessionResult<T> {
    match r {
        Ok(v) => Ok(v),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (xếp hạng): {e:?}");
            fail_with(w, &CommonError::ServerError)
                .await
                .and(Err(SessionError::Refused(crate::text::tr(
                    &CommonError::ServerError,
                ))))
        }
    }
}
