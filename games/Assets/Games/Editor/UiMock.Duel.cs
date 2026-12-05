using Games.Core.Arena;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Ba trận giả của cửa sổ "Trận đang diễn ra" (tên giả; trận đầu như ảnh DT1 <c>ldq-danh-sach-tran</c>: cấp 39 gặp cấp 35,
        /// 0 người xem, 02:04; trận hai tên dài bị cắt, có người xem; trận ba Không dùng kỹ năng).</summary>
        static readonly ArenaMatch[] MockMatches =
        {
            new ArenaMatch { Id = 1, AId = 11, AName = "akaito", ALevel = 39, BId = 12, BName = "NguoiChoiDaiTen22", BLevel = 35, Seconds = 124 },
            new ArenaMatch { Id = 2, AId = 13, AName = "mania4", ALevel = 121, BId = 14, BName = "NguoiChoiB", BLevel = 105, Seconds = 47, Viewers = 3 },
            new ArenaMatch { Id = 3, AId = 15, AName = "NguoiChoiC", ALevel = 60, BId = 16, BName = "NguoiChoiD", BLevel = 30, Seconds = 3605, Viewers = 12, NoSkills = true },
        };

        /// <summary>
        /// Hai hộp Khiêu chiến (game-server/docs/rules/arena.md): <c>hud-duel-invite</c> hộp gửi lời mời mặc định (Cho xem bật, Không dùng
        /// kỹ năng tắt), <c>hud-duel-incoming</c> hộp lời mời tới có dòng Cho xem, còn 19 giây (như ảnh DT2 <c>kc-gui</c>, <c>kc-nhan</c>).
        /// Cửa sổ "Trận đang diễn ra" (arena.md#xem-trận): <c>hud-duel-matches</c> ba trận, <c>hud-duel-matches-empty</c> chưa có trận (ảnh
        /// DT1 <c>ldq-danh-sach-tran</c>).
        /// </summary>
        static void DuelAt(WorldHud hud, string part)
        {
            if (part == "duel-invite") hud.DuelInvite("NguoiChoiB", 105);
            else if (part == "duel-matches") hud.ArenaMatchesListed(true, MockMatches);
            else if (part == "duel-matches-empty") hud.ArenaMatchesListed(true, new ArenaMatch[0]);
            else
                hud.DuelInvited(new DuelInvitation
                {
                    Id = 1, From = 2, Name = "NguoiChoiB", Level = 105, Wins = 0, Losses = 0, Flags = new DuelFlags(true, false), Seconds = 19,
                });
        }
    }
}
