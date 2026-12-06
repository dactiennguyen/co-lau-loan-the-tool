using Games.Core.Boss;

namespace Games.UI.Screens
{
    // Chế độ Online: bảng công trạng Bạch Hổ của server (game-server/docs/rules/boss.md). Mở cửa sổ hay Làm mới thì hỏi BossBoard; bảng
    // tới thì đánh dấu, mỗi khung hình đổ vào HUD một lần rồi vẽ lại cửa sổ đang mở.
    sealed class WorldBachHo : IHudBachHo
    {
        RemoteBoss _boss;
        bool _dirty, _pickTier;

        public WorldBachHo(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal void Attach(RemoteBoss boss)
        {
            if (_boss == boss) return;
            if (_boss != null)
            {
                _boss.BoardChanged -= Mark;
                _boss.HpChanged -= OnHp;
            }
            _boss = boss;
            Host._hud.BachHoHandler = _boss != null ? this : null;
            if (_boss != null)
            {
                _boss.BoardChanged += Mark;
                _boss.HpChanged += OnHp;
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

        void Mark(BossBoard b) => _dirty = true;

        // RemoteBoss đã chép máu cùng phiên vào Board.Hp: vẽ lại dòng "Đang diễn ra - HP x%" của cửa sổ đang mở.
        void OnHp(BossHp h)
        {
            BossBoard b = _boss?.Board;
            if (b != null && b.Spawn == h.Spawn && b.Session == h.Session && b.State == BossState.Open) _dirty = true;
        }

        internal void Apply()
        {
            if (_boss?.Board == null || !_dirty) return;
            _dirty = false;
            HudBachHo.Apply(Host._hud.State.BachHo, _boss.Board, _pickTier);
            _pickTier = false;
            Host._hud.BachHoUpdated();
        }
    }
}
