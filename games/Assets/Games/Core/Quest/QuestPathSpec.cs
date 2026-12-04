using Games.Core.Text;

namespace Games.Core.Quest
{
    // docs/app/quest-pathfind.md
    public static class QuestPathSpec
    {
        // com.mh.b.sqe (jadx): chuỗi toast của com.mh.b.sqa.
        public static string NoRoute => L.T("quest.error.no_route");
        public static string NotRoutable => L.T("quest.error.not_routable");
        public static string NoBoss => L.T("quest.path.no_boss");
        public static string Stuck => L.T("quest.error.stuck");

        // com.mh.b.sqz: loại đích của bước (sqpo.f).
        public const int KindNone = 0, KindNpc = 1, KindMob = 2, KindBoss = 3, KindMap = 4;

        // Hộp đích quanh NPC, sqa.a(sqkv, sqlp) 0x1a4470c: (jn.d + rộng/2, jn.e + cao) ± (sqe.a() = 48, sqe.b() = 34), so ≤
        // (sqe.a(IIIIII) 0x1a6b764) với (giữa hộp nhân vật, đáy hộp nhân vật).
        public const int GoalDx = 48, GoalDy = 34;

        // Tới NPC, sqa.a(sqir, sqlp, sqc) 0x1a5a9a4 → sqe.b(IIII) 0x1a6bf20: |trái − jn.d| ≤ 59 và |đỉnh − jn.e| < 40.
        public const int ArriveDx = 60, ArriveDy = 40;

        // sqe.a(I) 0x1a6bbe4 = q > 3: lần đi hỏng thứ tư thì dừng với Stuck.
        public const int StuckAfter = 3;
    }
}
