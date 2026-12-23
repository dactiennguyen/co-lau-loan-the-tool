using Games.Core.Stash;

namespace Games.UI.Screens
{
    // Kho đồ của NPC Ngọc Nga (docs/app/hud-windows.md#kho-đồ): server gửi Stash bảo mở sau dòng "Kho đồ" của hộp thoại, rồi NpcClose.
    public sealed partial class WorldScreen
    {
        RemoteStash _stash;
        RemoteStashHandler _stashHandler;
        bool _stashDirty;

        void AttachStash(RemoteStash stash)
        {
            if (_stash == stash) return;
            if (_stash != null)
            {
                _stash.Changed -= MarkStash;
                _stash.Opened -= OnStashOpen;
            }
            _stash = stash;
            _stashHandler = stash != null ? new RemoteStashHandler(stash) : null;
            _hud.StashHandler = _stashHandler;
            if (_stash == null) return;
            _stash.Changed += MarkStash;
            _stash.Opened += OnStashOpen;
            _stashDirty = true;
        }

        void MarkStash() => _stashDirty = true;

        void OnStashOpen()
        {
            ApplyStash();
            WorldElder.OpenFromNpc(_view?.Entities, _hud.Open, "stash");
        }

        void ApplyStash()
        {
            if (!_stashDirty || _stashHandler == null) return;
            _stashDirty = false;
            _stashHandler.Apply(_hud.State);
            _hud.StashUpdated();
        }
    }
}
