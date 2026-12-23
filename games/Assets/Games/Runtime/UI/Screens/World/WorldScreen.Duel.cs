using Games.Core.Arena;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        IDuelService _duel;
        IArenaWatch _arenaWatch;

        // Chế độ Online: lời mời khiêu chiến ở Đấu Trường (game-server/docs/rules/arena.md). Trận mở bằng DuelStart qua
        // RemoteBattleSession (OnDuelOffered). Lời mời tới lúc màn ẩn thì bỏ: server tự hết hạn.
        void AttachDuel(IDuelService duel)
        {
            if (_duel == duel) return;
            if (_duel != null)
            {
                _duel.Invited -= _hud.DuelInvited;
                _duel.Refused -= _hud.DuelRefused;
            }
            _duel = duel;
            _hud.DuelService = duel;
            if (_duel == null)
            {
                _hud.CloseDuelDialogs();
                return;
            }
            _duel.Invited += _hud.DuelInvited;
            _duel.Refused += _hud.DuelRefused;
        }

        // Chế độ Online: cửa sổ "Trận đang diễn ra" (game-server/docs/rules/arena.md#xem-trận). Trận xem mở bằng WatchStart qua
        // RemoteBattleSession (OnWatchOffered). Màn ẩn thì đóng cửa sổ và báo server; server chỉ mở cửa sổ khi nói chuyện với Lôi Đài Quan.
        void AttachArenaWatch(IArenaWatch watch)
        {
            if (_arenaWatch == watch) return;
            if (_arenaWatch != null)
            {
                // Màn ẩn hay đổi dịch vụ: cửa sổ đang mở thì đóng và báo server thôi gửi WatchMatch (WatchList 1).
                _hud.CloseArenaMatches();
                _arenaWatch.Listed -= _hud.ArenaMatchesListed;
                _arenaWatch.Changed -= _hud.ArenaMatchChanged;
                _arenaWatch.Removed -= _hud.ArenaMatchRemoved;
            }
            _arenaWatch = watch;
            _hud.ArenaWatch = watch;
            if (_arenaWatch == null) return;
            _arenaWatch.Listed += _hud.ArenaMatchesListed;
            _arenaWatch.Changed += _hud.ArenaMatchChanged;
            _arenaWatch.Removed += _hud.ArenaMatchRemoved;
        }
    }
}
