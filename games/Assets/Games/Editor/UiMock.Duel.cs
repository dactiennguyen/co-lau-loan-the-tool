using Games.Core.Arena;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Hai hộp Khiêu chiến (game-server/docs/rules/arena.md): <c>hud-duel-invite</c> hộp gửi lời mời mặc định (Cho xem bật, Không dùng
        /// kỹ năng tắt), <c>hud-duel-incoming</c> hộp lời mời tới có dòng Cho xem, còn 19 giây (như ảnh DT2 <c>kc-gui</c>, <c>kc-nhan</c>).
        /// </summary>
        static void DuelAt(WorldHud hud, string part)
        {
            if (part == "duel-invite") hud.DuelInvite("NguoiChoiB", 105);
            else
                hud.DuelInvited(new DuelInvitation
                {
                    Id = 1, From = 2, Name = "NguoiChoiB", Level = 105, Wins = 0, Losses = 0, Flags = new DuelFlags(true, false), Seconds = 19,
                });
        }
    }
}
