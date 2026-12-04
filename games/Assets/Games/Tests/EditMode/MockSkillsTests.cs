using System.Collections.Generic;
using System.IO;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class MockSkillsTests
    {
        static SkillTree _tree;

        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        [Test]
        public void Upgrade_skill_carries_the_id_and_amount_1()
        {
            List<OwnedSkill> before = MockSkills.Current;
            try
            {
                var s = new HudState { Skills = MockSkills.Build(1, new[] { 1 }, Tree), SkillPoints = 5 };
                MockSkills.Upgrade(s, 1000, Tree, SkillTreeSpec.Check.UpgradeCount);
                Assert.AreEqual((1000, 1), MockSkills.LastUpgrade.Value, "c2s/1191 [mã][1]");
                Assert.AreEqual(2, s.Skills.Find(x => x.Id == 1000).Level);
            }
            finally
            {
                MockSkills.Current = before;
            }
        }
    }
}
