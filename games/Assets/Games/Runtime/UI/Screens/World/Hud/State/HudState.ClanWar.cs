using System;
using Games.Core.ClanWar;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public ClanWarPanelState ClanWar { get; } = new ClanWarPanelState();
    }

    /// <summary>
    /// Khung Tranh Bá trên bản đồ và cửa sổ xếp hạng (docs/remake/clan-war-plan.md mục 9): chỉ có ở chiến trường M32, vẽ theo ClanWarState gần
    /// nhất và giờ máy lúc vẽ (đồng hồ tự đếm, server chỉ gửi lại khi số đổi).
    /// </summary>
    public sealed class ClanWarPanelState
    {
        /// <summary>Đang đứng ở chiến trường Tranh Bá: khung hiện.</summary>
        public bool OnField;
        /// <summary>ClanWarState gần nhất; null là đang tải.</summary>
        public ClanWarStatus Status;
        /// <summary>Hai bảng xếp hạng theo <see cref="ClanWarBoardKind"/>; null là chưa có (đang tải).</summary>
        public readonly ClanWarBoard[] Boards = new ClanWarBoard[2];
        /// <summary>Tab đang xem của cửa sổ xếp hạng.</summary>
        public ClanWarBoardKind Tab;
        /// <summary>Giờ máy (ms Unix) lúc vẽ; mock đặt giờ của ảnh chụp.</summary>
        public Func<long> Clock = () => GameClock.UtcNowMs;

        /// <summary>Giai đoạn lúc này (<see cref="ClanWarRules.PhaseAt"/> theo <see cref="Clock"/>; Closed khi chưa có trạng thái).</summary>
        public ClanWarPhase Phase => Status != null ? ClanWarRules.PhaseAt(Status, Clock()) : ClanWarPhase.Closed;

        /// <summary>Giai đoạn để bật, tắt nút Khiêu chiến (<see cref="ClanWarRules.ActionPhaseAt"/>).</summary>
        public ClanWarPhase ActionPhase => Status != null ? ClanWarRules.ActionPhaseAt(Status, Clock()) : ClanWarPhase.Closed;

        public ClanWarBoard Board(ClanWarBoardKind k) => Boards[(int)k];
    }
}
