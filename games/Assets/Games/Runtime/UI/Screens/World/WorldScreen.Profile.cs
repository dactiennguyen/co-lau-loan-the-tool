using Games.Core.Character;
using Games.Core.Profile;

namespace Games.UI.Screens
{
    // Đổi tên, Ngoại hình (games/README.md#đổi-tên-ngoại-hình).
    public sealed partial class WorldScreen
    {
        RemoteProfile _profile;

        internal void AttachProfile(RemoteProfile profile)
        {
            if (_profile == profile) return;
            if (_profile != null)
            {
                _profile.InfoChanged -= OnProfileInfo;
                _profile.Done -= OnProfileDone;
            }
            _profile = profile;
            _hud.Profile = profile;
            if (_profile == null) return;
            _profile.InfoChanged += OnProfileInfo;
            _profile.Done += OnProfileDone;
        }

        void OnProfileInfo() => _hud.ProfileUpdated();

        /// <summary>Server đã đổi: sửa cả bản CharacterInfo đang giữ, để CharacterInfo đổ lại sau không đưa tên cũ về.</summary>
        void OnProfileDone(ProfileDone done)
        {
            CharacterInfo info = App != null ? App.Services.RemoteCharacter?.Info : null;
            if (info != null)
            {
                info.Character.Name = done.Name;
                info.Character.Appearance = (byte[])done.Appearance.Clone();
            }
            // Tên là thứ OwnHud dùng để nhận ra "nhân vật khác vừa vào": đổi tên giữa phiên không phải đổi nhân vật, không thì lần mở bản
            // đồ sau dựng HudState mới (mất chat, nút Donate, mục Bảo mật, trạng thái Khoá đồ). Thú cưng cũng không gọi lại.
            _filledFor = done.Name;
            _petWatch.Renamed(done.Name);
            _hud.ProfileChanged(done);
        }
    }
}
