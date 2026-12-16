using Games.Core.Spend;

namespace Games.UI.Screens
{
    // Tab Quà tri ân của Phúc lợi (docs/app/hud-windows.md#tab-quà-tri-ân).
    public sealed partial class WorldScreen
    {
        RemoteSpend _spend;
        bool _spendDirty;

        void AttachSpend(RemoteSpend spend)
        {
            if (_spend == spend) return;
            if (_spend != null) _spend.Changed -= MarkSpend;
            _spend = spend;
            _hud.SpendHandler = null;
            if (_spend == null) return;
            _spend.Changed += MarkSpend;
            _hud.SpendHandler = id => spend.Claim(id) ? "" : RemoteWorldSource.Lost;
            _spendDirty = true; // gói lúc vào game tới trước khi màn bản đồ nghe
        }

        void MarkSpend() => _spendDirty = true;

        void ApplySpend()
        {
            if (!_spendDirty || _spend == null) return;
            _spendDirty = false;
            _hud.State.Welfare.Box.Answered(WelfareBoxPart);
            _hud.State.Spend.Set(_spend.Info);
            if (_view != null) _hud.WelfareUpdated();
        }

        const int WelfareBoxPart = Games.Core.Welfare.WelfareBox.SpendPart;
    }
}
