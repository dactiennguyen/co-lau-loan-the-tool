using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class MobNameColorTests
    {
        [Test]
        public void Name_colour_is_g_1_red_g_2_gold_else_cyan_from_five_levels_up()
        {
            Assert.AreEqual(MobSpec.NameColor.Red, MobNameColor.Of(1, 1, 99), "g 1 (bản ghi s2c/43 byte d)");
            Assert.AreEqual(MobSpec.NameColor.Gold, MobNameColor.Of(2, 1, 99), "g 2: Chỉ Huy Sơn Tặc");
            foreach (int g in new[] { 0, 3 })
            {
                Assert.AreEqual(MobSpec.NameColor.Cyan, MobNameColor.Of(g, 15, 10));
                Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(g, 14, 10));
                Assert.AreEqual(MobSpec.NameColor.White, MobNameColor.Of(g, 1, 40));
            }
        }
    }
}
