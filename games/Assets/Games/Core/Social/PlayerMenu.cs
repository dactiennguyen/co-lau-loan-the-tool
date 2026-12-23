using System.Collections.Generic;
using Games.Core.ClanWar;

namespace Games.Core.Social
{
    /// <summary>Nút của menu người chơi; số là mã hành động của game gốc (<c>com.mh.p.sqt</c>, docs/app/player-menu-ui.md#danh-sách-nút).</summary>
    public enum PlayerAction
    {
        Challenge = 2001,
        AddFriend = 2002,
        ViewInfo = 2003,
        Report = 2009,
        BlockChat = 2010,
        UnblockChat = 2011,
    }

    /// <summary>Lý do một nút xám (<c>sql.a(int, sqlr)</c> 0x1d4ddac); <see cref="None"/>: bấm được.</summary>
    public enum PlayerMenuBlock
    {
        None,
        /// <summary>"Chỉ khiêu chiến được trong Đấu Trường".</summary>
        ArenaOnly,
        /// <summary>"Cần đạt cấp 10 để khiêu chiến".</summary>
        SelfLevel,
        /// <summary>"Người chơi này chưa đạt cấp 10".</summary>
        TargetLevel,
        /// <summary>Chiến trường Tranh Bá ngoài giai đoạn Tàn Sát: "Chưa tới giờ Tàn Sát" (câu của server, docs/remake/clan-war-plan.md mục 4).</summary>
        NotSlaughter,
        /// <summary>Chiến trường Tranh Bá, người cùng sứ quân: "Không thể khiêu chiến người cùng sứ quân" (mục 5).</summary>
        SameClan,
        /// <summary>Chiến trường Tranh Bá sau giờ kết thúc: "Tranh Bá Sứ Quân đã kết thúc".</summary>
        WarOver,
    }

    /// <summary>Những gì luật tắt nút cần biết lúc mở menu.</summary>
    public readonly struct PlayerMenuContext
    {
        public readonly int MapId, MyLevel, TargetLevel;
        public readonly bool Blocked;
        /// <summary>Giai đoạn Tranh Bá lúc mở menu (chỉ dùng ở chiến trường Tranh Bá).</summary>
        public readonly ClanWarPhase WarPhase;
        /// <summary>Người kia cùng sứ quân với mình (chỉ dùng ở chiến trường Tranh Bá).</summary>
        public readonly bool SameClan;

        public PlayerMenuContext(int mapId, int myLevel, int targetLevel, bool blocked, ClanWarPhase warPhase = ClanWarPhase.Closed, bool sameClan = false)
        {
            MapId = mapId;
            MyLevel = myLevel;
            TargetLevel = targetLevel;
            Blocked = blocked;
            WarPhase = warPhase;
            SameClan = sameClan;
        }
    }

    /// <summary>
    /// Luật menu người chơi (chạm khung mục tiêu) của game gốc, không phụ thuộc giao diện. Bản làm lại chưa có sứ quân, giao dịch
    /// và chặn khiêu chiến, nên chỉ còn danh sách <c>k</c> + Báo cáo + Chặn / Bỏ chặn chat và ba lý do khiêu chiến.
    /// </summary>
    public static class PlayerMenu
    {
        /// <summary>Đấu Trường: bản đồ thứ tự 28 của game gốc (<c>sqt.v</c>) là M29, mã 29 ở bản làm lại.</summary>
        public const int ArenaMapId = 29;

        /// <summary>Cấp tối thiểu để khiêu chiến (<c>sqt.w</c>).</summary>
        public const int ChallengeLevel = 10;

        /// <summary><c>sqt.a(z1 = false, z2 = đã chặn)</c> 0x1d71d48: k = {2001, 2002, 2003}, rồi 2009, rồi 2010 hay 2011.</summary>
        public static IReadOnlyList<PlayerAction> Items(bool blocked) => new[]
        {
            PlayerAction.Challenge, PlayerAction.AddFriend, PlayerAction.ViewInfo, PlayerAction.Report,
            blocked ? PlayerAction.UnblockChat : PlayerAction.BlockChat,
        };

        /// <summary>
        /// Lý do xám của nút; khiêu chiến kiểm theo thứ tự bản đồ, cấp mình, cấp người kia (<c>sqt.a(III)</c> 0x1d71200). Chiến trường Tranh
        /// Bá (bản làm lại) thay luật bản đồ: chỉ sáng trong giai đoạn Tàn Sát, với người khác sứ quân.
        /// </summary>
        public static PlayerMenuBlock Disabled(PlayerAction action, PlayerMenuContext c)
        {
            if (action != PlayerAction.Challenge) return PlayerMenuBlock.None;
            if (ClanWarRules.OnField(c.MapId))
            {
                if (c.WarPhase == ClanWarPhase.Over) return PlayerMenuBlock.WarOver;
                if (c.WarPhase != ClanWarPhase.Slaughter) return PlayerMenuBlock.NotSlaughter;
                if (c.SameClan) return PlayerMenuBlock.SameClan;
            }
            else if (c.MapId != ArenaMapId) return PlayerMenuBlock.ArenaOnly;
            if (c.MyLevel < ChallengeLevel) return PlayerMenuBlock.SelfLevel;
            if (c.TargetLevel < ChallengeLevel) return PlayerMenuBlock.TargetLevel;
            return PlayerMenuBlock.None;
        }
    }
}
