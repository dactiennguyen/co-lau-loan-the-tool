using Games.Core.Referral;

namespace Games.UI.Screens
{
    // Tab Giới thiệu của Phúc lợi (docs/app/hud-windows.md#tab-giới-thiệu).
    public sealed partial class WorldScreen
    {
        RemoteReferral _referral;
        bool _referralDirty;

        void AttachReferral(RemoteReferral referral)
        {
            if (_referral == referral) return;
            if (_referral != null) _referral.Changed -= MarkReferral;
            _referral = referral;
            _hud.ReferralHandler = null;
            if (_referral == null) return;
            _referral.Changed += MarkReferral;
            _hud.ReferralHandler = code => (code == null ? referral.Ask() : referral.Enter(code)) ? "" : RemoteWorldSource.Lost;
            _referralDirty = true; // gói lúc vào game tới trước khi màn bản đồ nghe
        }

        void MarkReferral() => _referralDirty = true;

        void ApplyReferral()
        {
            if (!_referralDirty || _referral == null) return;
            _referralDirty = false;
            _hud.State.Referral.Set(_referral.On, _referral.Info);
            if (_view != null) _hud.WelfareUpdated();
        }
    }
}
