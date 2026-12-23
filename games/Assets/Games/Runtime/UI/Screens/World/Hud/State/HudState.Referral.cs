using Games.Core.Referral;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        /// <summary>Tab Giới thiệu của Phúc lợi (docs/app/hud-windows.md#tab-giới-thiệu).</summary>
        public ReferralState Referral { get; } = new ReferralState();
    }

    public sealed class ReferralState
    {
        public bool On { get; private set; }

        /// <summary>null khi chưa có trả lời của server.</summary>
        public ReferralInfo Info { get; private set; }

        /// <summary>Tăng mỗi lần <see cref="Set"/>: cửa sổ đang mở biết có trả lời mới.</summary>
        public int Version { get; private set; }

        public void Set(bool on, ReferralInfo info)
        {
            On = on;
            Info = info;
            Version++;
        }
    }
}
