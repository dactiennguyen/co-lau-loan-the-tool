using Games.Core.Trials;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public TrialsState Trials { get; } = new TrialsState();
    }

    /// <summary>Cửa sổ Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md).</summary>
    public sealed class TrialsState
    {
        /// <summary>Lượt leo theo gói TrialInfo gần nhất; null khi chưa nhận.</summary>
        public TrialInfo Info;
        /// <summary>"Tự leo" đang bật.</summary>
        public bool Climbing;
    }
}
