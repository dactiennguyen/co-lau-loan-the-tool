using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public string QuestTitle = "", QuestGoal = "";
        public string SideQuestTitle = "", SideQuestGoal = "";

        public sealed class QuestStep
        {
            public string Text = "";
            public int Required = 1;
            public long Place = -1;
            // docs/app/quest-pathfind.md#loại-đích
            public int Kind;
            public long Target = -1;
        }

        public int QuestId, QuestStepIndex, QuestProgress;
        public string QuestName = "";
        public string QuestDescription = "";
        public List<QuestStep> QuestSteps = new List<QuestStep>();

        public long QuestTarget => CurrentStep?.Place ?? -1;

        /// <summary>Bước đang làm (<c>com.g.t.sqea.b(sqmj)</c>), null khi ngoài mảng (chờ nhận thưởng).</summary>
        public QuestStep CurrentStep => QuestStepIndex >= 0 && QuestStepIndex < QuestSteps.Count ? QuestSteps[QuestStepIndex] : null;
    }
}
