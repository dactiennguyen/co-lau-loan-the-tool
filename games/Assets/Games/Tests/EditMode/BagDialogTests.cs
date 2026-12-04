using Games.UI.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class BagDialogTests
    {
        [Test]
        public void Battle_bag_focus_crops_12_of_28_like_the_skill_tab()
        {
            Assert.AreEqual((12f, 28f), (BattleUiSpec.Bag.FocusSrc, BattleUiSpec.Bag.FocusImage), "sqco.draw → sqbv.a(…, 48, …): 24 × 24 px của tệp 56 px (bv48.out)");
        }
    }
}
