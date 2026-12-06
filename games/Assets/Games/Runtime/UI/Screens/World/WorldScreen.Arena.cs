using Games.Core.Arena;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        IArenaRanked _arenaRanked;

        /// <summary>
        /// Chế độ Online: Đấu Trường xếp hạng (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng). ArenaStatus vẽ tab "Đấu" của bảng nhiệm
        /// vụ. ArenaMatchFound do phiên trận lấy lúc DuelStart tới (<see cref="Games.Core.Battle.Net.RemoteBattleSession.UseArena"/>).
        /// </summary>
        void AttachArenaRanked(IArenaRanked arena)
        {
            if (_arenaRanked == arena) return;
            if (_arenaRanked != null) _arenaRanked.StatusChanged -= OnArenaStatus;
            _arenaRanked = arena;
            _hud.State.Arena.Status = arena?.Status;
            if (arena != null) arena.StatusChanged += OnArenaStatus;
            _hud.ArenaUpdated();
        }

        void OnArenaStatus(ArenaStatus s)
        {
            _hud.State.Arena.Status = s;
            _hud.ArenaUpdated();
        }

        /// <summary>Vừa vào M29: xin trạng thái như <c>sqeb.h()</c> → <c>com.g.m.sqe.b()</c> (tab "Đấu" hiện "Đang tải..." tới khi có). Bản đồ
        /// khác: quên ArenaMatchFound còn giữ (trận xếp hạng chỉ mở ở M29) [Suy luận].</summary>
        void RequestArenaStatus()
        {
            if (_arenaRanked == null) return;
            if (!_hud.State.Arena.InArena)
            {
                _arenaRanked.ForgetMatch();
                return;
            }
            // Bỏ trạng thái cũ trước khi gửi: ArenaStatus trả về (kể cả trả ngay trong lúc gửi) không bị xoá sau đó. Không gửi được (mất
            // kết nối): trả lại trạng thái cũ, báo chưa kết nối, không để tab treo "Đang tải..." [Suy luận].
            ArenaStatus old = _hud.State.Arena.Status;
            _hud.State.Arena.Status = null;
            if (!_arenaRanked.RequestStatus())
            {
                _hud.State.Arena.Status = old;
                Toast(WorldHud.NotConnected);
            }
        }

        /// <summary>Nút Báo danh của tab "Đấu": ArenaSignup (game gốc gửi <c>c2s/57 (0, "M29", 168)</c> thẳng từ tab, không cần đứng cạnh NPC).</summary>
        void ArenaSignup()
        {
            if (_arenaRanked == null || !_arenaRanked.Signup()) Toast(WorldHud.NotConnected);
        }

        void ArenaLeave()
        {
            if (_arenaRanked == null || !_arenaRanked.LeaveQueue()) Toast(WorldHud.NotConnected);
        }
    }
}
