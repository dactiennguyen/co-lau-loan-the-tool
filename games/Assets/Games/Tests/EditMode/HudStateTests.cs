using System.Collections.Generic;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class HudStateTests
    {
        [Test]
        public void Quest_target_is_the_current_step_place()
        {
            var s = new HudState();
            s.QuestSteps = new List<HudState.QuestStep>
            {
                new HudState.QuestStep { Place = 100 }, new HudState.QuestStep { Place = 101 }, new HudState.QuestStep(),
            };
            s.QuestStepIndex = 1;
            Assert.AreEqual(101, s.QuestTarget);
            s.QuestStepIndex = 2;
            Assert.AreEqual(-1, s.QuestTarget);
            s.QuestStepIndex = 3;
            Assert.AreEqual(-1, s.QuestTarget, "sqmj.a() is -1 past the last step");
            s.QuestSteps.Clear();
            s.QuestStepIndex = 0;
            Assert.AreEqual(-1, s.QuestTarget);
        }
    }
}
