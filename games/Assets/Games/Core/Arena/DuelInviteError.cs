using Games.Core.Text;

namespace Games.Core.Arena
{
    /// <summary>Lý do client không gửi lời mời khiêu chiến (client gốc kiểm trước khi gửi, theo thứ tự này). Lỗi của server tới bằng
    /// Notice.</summary>
    public enum DuelInviteError
    {
        None,
        /// <summary>"Không thể khiêu chiến chính mình."</summary>
        SelfTarget,
        /// <summary>"Cần đạt cấp 10 để khiêu chiến".</summary>
        LowLevel,
        /// <summary>"Người chơi này chưa đạt cấp 10".</summary>
        TargetLowLevel,
    }

    /// <summary>Chữ của <see cref="DuelInviteError"/>: chỗ duy nhất đổi lỗi thành câu (khoá <c>arena.error.&lt;tên&gt;</c>).</summary>
    public static class DuelInviteErrorText
    {
        /// <summary>Câu báo người chơi; <see cref="DuelInviteError.None"/> là null.</summary>
        public static string? Of(DuelInviteError error) => error switch
        {
            DuelInviteError.None => null,
            DuelInviteError.SelfTarget => L.T("arena.error.self_target"),
            DuelInviteError.LowLevel => L.F("arena.error.low_level", ("level", ArenaSpec.DuelLevel)),
            DuelInviteError.TargetLowLevel => L.F("arena.error.target_low_level", ("level", ArenaSpec.DuelLevel)),
            _ => "",
        };
    }

    /// <summary>Kiểm một lời mời trước khi gửi (luật thuần).</summary>
    public static class DuelInviteRules
    {
        /// <param name="targetLevel">cấp người được mời; &lt; 0 khi không biết (server kiểm lại).</param>
        public static DuelInviteError Check(string myName, int myLevel, string targetName, int targetLevel)
        {
            if (!string.IsNullOrEmpty(myName) && myName == targetName) return DuelInviteError.SelfTarget;
            if (myLevel < ArenaSpec.DuelLevel) return DuelInviteError.LowLevel;
            if (targetLevel >= 0 && targetLevel < ArenaSpec.DuelLevel) return DuelInviteError.TargetLowLevel;
            return DuelInviteError.None;
        }
    }
}
