using Games.Core.Boss;

namespace Games.UI.Screens
{
    // Chế độ Online: bảng công trạng Bạch Hổ của server (game-server/docs/rules/boss.md). Mở cửa sổ hay Làm mới thì hỏi BossBoard; bảng
    // tới thì đánh dấu, mỗi khung hình đổ vào HUD một lần rồi vẽ lại cửa sổ đang mở. Lịch sử (BossHistory, BossSession; khác game gốc,
    // chủ game chọn 08/12) đi cùng đường đó vào HudState.BachHoHistory.
    sealed class WorldBachHo : IHudBachHo
    {
        RemoteBoss _boss;
        bool _dirty, _pickTier, _historyDirty, _sessionDirty;
        // Lời Notice khi server từ chối trang Lịch sử / bảng phiên (null: không có); mã phiên bị từ chối.
        string _historyRefused, _sessionRefused;
        ulong _refusedId;

        public WorldBachHo(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal void Attach(RemoteBoss boss)
        {
            if (_boss == boss) return;
            if (_boss != null)
            {
                _boss.BoardChanged -= Mark;
                _boss.HpChanged -= OnHp;
                _boss.HistoryChanged -= MarkHistory;
                _boss.SessionChanged -= MarkSession;
                _boss.HistoryRefused -= OnHistoryRefused;
                _boss.SessionRefused -= OnSessionRefused;
            }
            _boss = boss;
            Host._hud.BachHoHandler = _boss != null ? this : null;
            if (_boss != null)
            {
                _boss.BoardChanged += Mark;
                _boss.HpChanged += OnHp;
                _boss.HistoryChanged += MarkHistory;
                _boss.SessionChanged += MarkSession;
                _boss.HistoryRefused += OnHistoryRefused;
                _boss.SessionRefused += OnSessionRefused;
            }
        }

        public bool Refresh(bool opening)
        {
            if (_boss == null) return false;
            if (opening)
            {
                if (_boss.Board != null) HudBachHo.Apply(Host._hud.State.BachHo, _boss.Board, pickTier: true);
                else HudBachHo.Loading(Host._hud.State.BachHo);
                _pickTier = true;
            }
            return _boss.AskBoard();
        }

        public bool History(int page)
        {
            if (_boss == null) return false;
            HudBachHo.LoadingHistory(Host._hud.State.BachHoHistory, page);
            return _boss.AskHistory(page);
        }

        public bool Session(ulong id)
        {
            if (_boss == null) return false;
            BachHoHistoryState h = Host._hud.State.BachHoHistory;
            // Bảng của phiên đã kết thúc không đổi nữa: đã có thì vẽ ngay, không hỏi lại.
            if (_boss.Session != null && _boss.Session.Id == id)
            {
                HudBachHo.ApplySession(h, _boss.Session);
                return true;
            }
            HudBachHo.LoadingSession(h, id);
            return _boss.AskSession(id);
        }

        void Mark(BossBoard b) => _dirty = true;

        void MarkHistory(BossHistoryPage p) => _historyDirty = true;

        void MarkSession(BossPastSession s) => _sessionDirty = true;

        void OnHistoryRefused(string text) => _historyRefused = text;

        void OnSessionRefused(ulong id, string text)
        {
            _refusedId = id;
            _sessionRefused = text;
        }

        // RemoteBoss đã chép máu cùng phiên vào Board.Hp: vẽ lại dòng "Đang diễn ra - HP x%" của cửa sổ đang mở.
        void OnHp(BossHp h)
        {
            BossBoard b = _boss?.Board;
            if (b != null && b.Spawn == h.Spawn && b.Session == h.Session && b.State == BossState.Open) _dirty = true;
        }

        internal void Apply()
        {
            if (_boss == null) return;
            if (_dirty && _boss.Board != null)
            {
                _dirty = false;
                HudBachHo.Apply(Host._hud.State.BachHo, _boss.Board, _pickTier);
                _pickTier = false;
                Host._hud.BachHoUpdated();
            }
            bool history = false;
            BachHoHistoryState h = Host._hud.State.BachHoHistory;
            if (_historyDirty && _boss.History != null)
            {
                _historyDirty = false;
                HudBachHo.ApplyHistory(h, _boss.History);
                history = true;
            }
            if (_sessionDirty && _boss.Session != null)
            {
                _sessionDirty = false;
                // Chỉ bảng của phiên đang chọn: bấm nhanh hai dòng thì bảng về trước không đè lên phiên vừa chọn.
                if (_boss.Session.Id == h.SessionId)
                {
                    HudBachHo.ApplySession(h, _boss.Session);
                    history = true;
                }
            }
            if (_historyRefused != null)
            {
                HudBachHo.HistoryRefused(h, _historyRefused);
                _historyRefused = null;
                history = true;
            }
            if (_sessionRefused != null)
            {
                // Chỉ phiên đang chọn (bấm sang dòng khác rồi thì bỏ qua).
                if (_refusedId == h.SessionId)
                {
                    HudBachHo.SessionRefused(h, _sessionRefused);
                    history = true;
                }
                _sessionRefused = null;
            }
            if (history) Host._hud.BachHoHistoryUpdated();
        }
    }
}
