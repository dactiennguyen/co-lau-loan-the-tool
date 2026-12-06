using Games.Core.Ranking;

namespace Games.UI.Screens
{
    // Chế độ Online (bước 6): Bảng xếp hạng của server (game-server/docs/rules/ranking.md). Mở cửa sổ, bấm tab thì gửi gói; gói tới
    // thì đánh dấu, mỗi khung hình đổ vào HUD một lần rồi vẽ lại cửa sổ BXH đang mở.
    sealed class WorldRanking : IHudRanking
    {
        RemoteRanking _ranking;
        bool _dirty;

        public WorldRanking(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal void Attach(RemoteRanking ranking)
        {
            if (_ranking == ranking) return;
            if (_ranking != null)
            {
                _ranking.Changed -= Mark;
                _ranking.ArenaOpened -= OpenArena;
            }
            _ranking = ranking;
            Host._hud.RankingHandler = _ranking != null ? this : null;
            if (_ranking == null) return;
            _ranking.Changed += Mark;
            _ranking.ArenaOpened += OpenArena;
            _dirty = true;
        }

        // Lôi Đài Quan › Bảng xếp hạng (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng): server gửi tab 7–10 rồi bảng của bậc mình.
        void OpenArena(int tab) => Host._hud.OpenArenaRanking(tab);

        public void Opening(bool arena)
        {
            if (_ranking == null) return;
            HudRanking.Apply(Host._hud.State.Ranking, _ranking);
            _dirty = false;
        }

        void Mark() => _dirty = true;

        /// <summary>Đổ bảng của server vào HUD khi có gói mới (hay <paramref name="force"/>: nguồn giả vừa đổ bảng mẫu).</summary>
        internal void Apply(bool force)
        {
            if (_ranking == null || !(_dirty || force)) return;
            _dirty = false;
            HudRanking.Apply(Host._hud.State.Ranking, _ranking);
            Host._hud.RankingUpdated();
        }

        // Mở lại hiện bảng đã tải lần trước (nếu có) trong lúc chờ số mới. RankingOpen luôn trả tab 0; đang ở tab khác thì xin thêm tab đó.
        public void Opened(int tab)
        {
            if (_ranking == null) return;
            _ranking.Open();
            if (tab != 0) _ranking.RequestTab(tab);
        }

        // Server giữ top 100 mỗi tab 30 giây nên bấm qua lại không tốn database; hạng của mình luôn mới.
        public void TabPicked(int tab) => _ranking?.RequestTab(tab);
    }
}
