using Games.Core.Spend;

namespace Games.UI.Screens
{
    // Tab Mốc tiêu và Mốc nạp của Phúc lợi (docs/app/hud-windows.md#tab-mốc-tiêu, #tab-mốc-nạp): cùng cách nối, khác gói.
    public sealed partial class WorldScreen
    {
        /// <summary>Nối một <see cref="RemoteSpend"/> với tab của nó trên HUD.</summary>
        sealed class SpendLink
        {
            readonly SpendKind _kind;
            RemoteSpend _remote;
            bool _dirty;

            public SpendLink(SpendKind kind) => _kind = kind;

            public void Attach(WorldHud hud, RemoteSpend remote)
            {
                if (_remote == remote) return;
                if (_remote != null) _remote.Changed -= Mark;
                _remote = remote;
                hud.SetMilestoneHandler(_kind, null);
                if (remote == null) return;
                remote.Changed += Mark;
                hud.SetMilestoneHandler(_kind, id => remote.Claim(id) ? "" : RemoteWorldSource.Lost);
                _dirty = true; // gói lúc vào game tới trước khi màn bản đồ nghe
            }

            void Mark() => _dirty = true;

            /// <summary>Có gói mới: hết chờ trả lời, đặt vào HudState; true khi đã đổi.</summary>
            public bool Apply(HudState state)
            {
                if (!_dirty || _remote == null) return false;
                _dirty = false;
                state.Welfare.Box.Answered(_kind.Part);
                state.Milestones(_kind).Set(_remote.Info);
                return true;
            }
        }

        readonly SpendLink _spend = new SpendLink(SpendKind.Spend), _topup = new SpendLink(SpendKind.Topup);

        void AttachSpend(RemoteSpend spend, RemoteSpend topup)
        {
            _spend.Attach(_hud, spend);
            _topup.Attach(_hud, topup);
        }

        void ApplySpend()
        {
            bool spend = _spend.Apply(_hud.State), topup = _topup.Apply(_hud.State);
            if ((spend || topup) && _view != null) _hud.WelfareUpdated();
        }
    }
}
