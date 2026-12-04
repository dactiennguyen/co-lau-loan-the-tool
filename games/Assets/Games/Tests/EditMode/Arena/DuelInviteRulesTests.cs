using Games.Core.Arena;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Kiểm lời mời khiêu chiến trước khi gửi, theo thứ tự của client gốc (<c>com.mh.p.sqt</c>): chính mình, cấp mình, cấp người kia.</summary>
    public class DuelInviteRulesTests
    {
        [Test]
        public void Checks_self_then_own_level_then_target_level()
        {
            Assert.AreEqual(DuelInviteError.SelfTarget, DuelInviteRules.Check("An", 5, "An", 5));
            Assert.AreEqual(DuelInviteError.LowLevel, DuelInviteRules.Check("An", ArenaSpec.DuelLevel - 1, "Bình", 5));
            Assert.AreEqual(DuelInviteError.TargetLowLevel, DuelInviteRules.Check("An", ArenaSpec.DuelLevel, "Bình", ArenaSpec.DuelLevel - 1));
            Assert.AreEqual(DuelInviteError.None, DuelInviteRules.Check("An", ArenaSpec.DuelLevel, "Bình", ArenaSpec.DuelLevel));
            Assert.AreEqual(DuelInviteError.None, DuelInviteRules.Check("An", 50, "Bình", -1), "không biết cấp người kia: server kiểm");
        }

        [Test]
        public void Errors_have_the_original_sentences()
        {
            Assert.IsNull(DuelInviteErrorText.Of(DuelInviteError.None));
            Assert.AreEqual("Không thể khiêu chiến chính mình.", DuelInviteErrorText.Of(DuelInviteError.SelfTarget));
            Assert.AreEqual("Cần đạt cấp 10 để khiêu chiến", DuelInviteErrorText.Of(DuelInviteError.LowLevel));
            Assert.AreEqual("Người chơi này chưa đạt cấp 10", DuelInviteErrorText.Of(DuelInviteError.TargetLowLevel));
        }
    }
}
