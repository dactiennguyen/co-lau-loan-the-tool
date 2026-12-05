using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public QuestState Quest { get; } = new QuestState();
    }

    public sealed class QuestState
    {
        public string Title = "", Goal = "";
        public string SideTitle = "", SideGoal = "";

        public sealed class QuestStep
        {
            public string Text = "";
            public int Required = 1;
            public long Place = -1;
            // docs/app/quest-pathfind.md#loại-đích
            public int Kind;
            public long Target = -1;
            /// <summary>Các bản đồ có đích của bước (<c>sqpo.h</c>, gói QuestMaps); rỗng là không tự tìm đường được.</summary>
            public int[] Maps = System.Array.Empty<int>();
        }

        public int Id, StepIndex, Progress;
        public string Name = "";
        public string Description = "";
        public List<QuestStep> Steps = new List<QuestStep>();
        public bool PathFinding;

        public long Target => CurrentStep?.Place ?? -1;

        /// <summary>Bước đang làm (<c>com.g.t.sqea.b(sqmj)</c>), null khi ngoài mảng (chờ nhận thưởng).</summary>
        public QuestStep CurrentStep => StepIndex >= 0 && StepIndex < Steps.Count ? Steps[StepIndex] : null;
    }
}
