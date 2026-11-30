using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public string questTitle = "", questGoal = "";
        public string sideQuestTitle = "", sideQuestGoal = "";

        public sealed class QuestStep
        {
            public string text = "";
            public int required = 1;
        }

        public int questId, questStep, questProgress;
        public string questName = "";
        public string questDescription = "";
        public List<QuestStep> questSteps = new List<QuestStep>();
    }
}
