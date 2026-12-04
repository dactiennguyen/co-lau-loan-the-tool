using Games.Core.Arena;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        IDuelService _duel;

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
    }
}
