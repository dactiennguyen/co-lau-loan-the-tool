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
            s.Quest.Steps = new List<QuestState.QuestStep>
            {
                new QuestState.QuestStep { Place = 100 }, new QuestState.QuestStep { Place = 101 }, new QuestState.QuestStep(),
            };
            s.Quest.StepIndex = 1;
            Assert.AreEqual(101, s.Quest.Target);
            s.Quest.StepIndex = 2;
            Assert.AreEqual(-1, s.Quest.Target);
            s.Quest.StepIndex = 3;
            Assert.AreEqual(-1, s.Quest.Target, "sqmj.a() is -1 past the last step");
            s.Quest.Steps.Clear();
            s.Quest.StepIndex = 0;
            Assert.AreEqual(-1, s.Quest.Target);
        }
    }
}
