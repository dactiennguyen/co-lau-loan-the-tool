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

        // Hộp đích quanh quái, sqa.a22 0x1a48c0c: (j.a + j.c/2, j.b + j.d) ± (max(1, n.c + m.c/2 + w/2 − 12), sqjp.b()/2 = 24);
        // n.c = 39 trên máy (c = 59 với quái rộng 40, a22_mobbox.out).
        public const int MobReach = 39, MobBoxInset = 12, MobBoxDy = 24;

        // Hộp chặng cổng, sqa.a(sqi, sqlp) 0x1a40cbc: c = max(1, (jn.f + rộng)/2 − 6), d = max(1, (jn.g + cao)/2 − 6); 6 = sqa.g.
        public const int GateBoxInset = 6;

        // Trong hộp cổng mà chưa chạm bản ghi (0x1a5a9a4, cmp w8, 0x33 ở 0x1a5d64c): w ≤ 50 thì nhích, w = 51 thì q++.
        public const int GateNudgeTicks = 50;

        // Vòng xoáy: nhích phải khi trái + 12 < a (arrive_edge.out: trái 38 → 8, 39 → 4 với a = 51).
        public const int VortexNudgeInset = 12;

        // Đã bấm "Vào" (sqa.t): cùng cảnh mà x > 375 (cmp 0x178, khoảng 15 s) thì dừng im (0x1a3a150).
        public const int GateWaitTicks = 375;
    }
}
