using System;
using Games.Core.ClanWar;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        readonly HudClanWarFrame _clanWar;

        /// <summary>Cửa sổ xếp hạng Tranh Bá vừa mở: xin bảng (Online; một gói cho cả hai tab, bảng về thì <see cref="ClanWarBoardArrived"/>).</summary>
        public event Action ClanWarBoardWanted;

        /// <summary>Khung Tranh Bá trên bản đồ (test, mock).</summary>
        internal HudClanWarFrame ClanWarFrame => _clanWar;

        internal void WantClanWarBoard() => ClanWarBoardWanted?.Invoke();

        /// <summary>Nút Xếp hạng của khung: cửa sổ xếp hạng ở bảng đang đếm (boss trước Tàn Sát, PK từ Tàn Sát).</summary>
        public void OpenClanWarRanking() => _windows.ClanWarRanking(ClanWarRules.Counting(State.ClanWar.Phase));

        /// <summary><see cref="HudState.ClanWar"/> vừa đổi (ClanWarState mới, vào hay rời chiến trường): vẽ lại khung.</summary>
        public void ClanWarUpdated() => _clanWar.Show(State.ClanWar, PlayVisible);

        readonly ClanWarChallengeGate _challengeGate = new ClanWarChallengeGate();
        PlayerMenuTarget _playerMenuTarget;
        Func<bool> _playerMenuStill;
        ClanWarPhase _playerMenuPhase;

        /// <summary>Mỗi khung hình: đồng hồ của khung tự đếm; menu người chơi mở ở chiến trường dựng lại khi sang giai đoạn khác (nút
        /// Khiêu chiến sáng đúng lúc Tàn Sát bắt đầu, xám khi hết giờ).</summary>
        public void TickClanWar()
        {
            ClanWarUpdated();
            PlayerMenuTarget t = _playerMenuTarget;
            if (_playerMenu?.Open == true && t != null && ClanWarRules.OnField(t.MapId) && State.ClanWar.ActionPhase != _playerMenuPhase)
                OpenPlayerMenu(t, _playerMenuStill);
        }

        /// <summary>Khiêu chiến ở Tàn Sát có kết quả (DuelStart tới, server từ chối bằng Notice): bấm lại được.</summary>
        public void ClanWarChallengeSettled() => _challengeGate.Settle();

        /// <summary>Bảng xếp hạng Tranh Bá vừa tới (<see cref="ClanWarPanelState.Boards"/>): vẽ lại cửa sổ đang mở.</summary>
        public void ClanWarBoardArrived() => _windows.ClanWarRankingChanged();

        /// <summary>
        /// Khiêu chiến ở chiến trường Tranh Bá giai đoạn Tàn Sát: gửi lời mời như Đấu Trường nhưng không mở hộp gửi; server mở trận ngay
        /// (DuelStart) hay từ chối bằng Notice (cùng sứ quân, đang trong trận, đang được bảo vệ).
        /// </summary>
        void ChallengeNow(PlayerMenuTarget t)
        {
            if (!_challengeGate.TryStart(GameClock.UtcNowMs)) return; // lần bấm trước còn chờ DuelStart hay Notice
            if (DuelService != null && DuelService.Invite(t.Name, default)) return;
            _challengeGate.Settle();
            UiKit.Toast(_root, NotConnected);
        }
    }
}
