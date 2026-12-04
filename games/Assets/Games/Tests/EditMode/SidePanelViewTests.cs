using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class SidePanelViewTests
    {
        [Test]
        public void HpFillIsThreeSliceWithSixUnitCaps()
        {
            Assert.AreEqual(new Vector4(6, 0, 6, 0), BattleViewSpec.Side.HpSlice);
            CollectionAssert.AreEqual(new[] { "hud_bar_fill_hp", "bhud_hp_fill_bonus1", "bhud_hp_fill_bonus2", "bhud_hp_fill_bonus3", "bhud_hp_fill_bonus4" },
                BattleViewSpec.Side.HpFills);
        }
    }
}
