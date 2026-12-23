using Games.Core.Common;
using Games.Core.Profile;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>Đổi tên, Ngoại hình (Online); null: Offline, hai cửa sổ báo chưa nối máy chủ.</summary>
        public IProfileService Profile;

        /// <summary>Có giá mới (ProfileInfo): cửa sổ Đổi tên / Ngoại hình đang mở vẽ lại phần giá và nút.</summary>
        public void ProfileUpdated() => _windows.ProfileUpdated();

        /// <summary>
        /// Server đã đổi tên hay ngoại hình của mình: sửa nhân vật đang chơi rồi vẽ lại HUD, cửa sổ đang mở và hình trên bản đồ; đóng cửa sổ
        /// vừa dùng. Câu báo (nếu có) là Notice của server. Người khác thấy tên, hình mới qua gói người chơi của server.
        /// </summary>
        public void ProfileChanged(ProfileDone done)
        {
            CharacterRecord c = Character;
            if (c != null)
            {
                c.name = done.Name;
                c.appearance = done.ToAppearance();
            }
            _windows.ProfileDone(done.Action);
            ServerUpdated();
        }
    }
}
