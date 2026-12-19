using Games.Core.Arena;
using Games.Core.Net;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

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
        /// Phần thưởng (arena.md#phần-thưởng-khiêu-chiến): <c>hud-duel-prize</c> hộp gửi đã bật phần thưởng, <c>hud-duel-prize-help</c> hộp của
        /// nút "?", <c>hud-duel-prize-incoming</c> (Xu), <c>hud-duel-prize-incoming-ken</c> lời mời tới có phần thưởng; thêm <c>-noskill</c> vào tên
        /// hộp lời mời tới nào cũng được: người mời bật cả Không dùng kỹ năng.
        /// Cửa sổ "Trận đang diễn ra" (arena.md#xem-trận): <c>hud-duel-matches</c> ba trận, <c>hud-duel-matches-empty</c> chưa có trận (ảnh
        /// DT1 <c>ldq-danh-sach-tran</c>).
        /// </summary>
        static void DuelAt(WorldHud hud, string part)
        {
            if (part == "duel-prize" || part == "duel-prize-help") PrizeAt(hud, part == "duel-prize-help");
            else if (part == "duel-invite") hud.DuelInvite("NguoiChoiB", 105);
            else if (part == "duel-matches") hud.ArenaMatchesListed(true, MockMatches);
            else if (part == "duel-matches-empty") hud.ArenaMatchesListed(true, new ArenaMatch[0]);
            else
            {
                bool noSkills = part.EndsWith(NoSkillPart);
                if (noSkills) part = part.Substring(0, part.Length - NoSkillPart.Length);
                hud.DuelInvited(new DuelInvitation
                {
                    Id = 1, From = 2, Name = "NguoiChoiB", Level = 105, Wins = 0, Losses = 0, Flags = new DuelFlags(true, noSkills), Seconds = 19,
                    Prize = part == "duel-prize-incoming" ? MockPrize.Of(0, 10_000) : part == "duel-prize-incoming-ken" ? MockPrize.Of(2, 1_000) : (DuelPrize?)null,
                });
            }
        }

        const string NoSkillPart = "-noskill";

        static readonly DuelPrizeRules MockPrize = new DuelPrizeRules
        {
            Xu = true, Ken = true, FeePercent = 10, XuMin = 1_000, XuMax = 1_000_000, KenMin = 10, KenMax = 1_000, PerDay = 10,
        };

        static void PrizeAt(WorldHud hud, bool help)
        {
            var router = new PacketRouter();
            var duel = new RemoteDuel(router, (_, _) => true);
            router.Dispatch(new Frame(Opcodes.S2C.DuelPrizeRules,
                new PacketWriter().U8(3).U8(MockPrize.FeePercent).U64(MockPrize.XuMin).U64(MockPrize.XuMax).U64(MockPrize.KenMin).U64(MockPrize.KenMax)
                    .U16(MockPrize.PerDay).ToArray()));
            hud.DuelService = duel;
            hud.DuelInvite("NguoiChoiB", 105);
            Click(Find<Button>(hud.DuelDialogs.SendDialog.transform, "Check " + HudDuelSpec.Prize.Label));
            Transform send = hud.DuelDialogs.SendDialog.transform;
            Find<InputField>(send, "Stake").text = "10000";
            if (help) Click(Find<Button>(send, HudDuelSpec.Prize.HelpMark));
        }
    }
}
