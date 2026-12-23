using System.Collections.Generic;

namespace Games.Core.Map
{
    // docs/app/quest-pathfind.md#thuật-toán-tìm-đường (REA 05/12, captures/evidence-questpath-0512/algo/REPORT.md)
    public static class PathPlannerSpec
    {
        // sql.a 0x1aa21d8: so bộ đếm với 0x1770 sau phép thử đích và lối tắt gần đích của nút vừa lấy.
        public const int MaxNodes = 6000;

        // Khoá nút sql.a(sqw) 0x1a9cae8: (đáy / ô) << 16 | max(0, giữa) / ô, ô = sqjp.b() = 48 (tỉ lệ Android) = MapSpec.ClientTile.
        public const int KeyRowShift = 16;
        public const int KeyColMask = 0xffff;

        // Bảng giữ hướng của NHẢY (clinit 0x1ac8dc8): 99 = giữ tới khi chạm đất.
        public static readonly IReadOnlyList<int> JumpHolds = new[] { 2, 5, 8, 12, 99 };
        public const int HoldUntilLanded = 99;

        // Chi phí: NHẢY = số tick + 10 (0x1ac2eec); ĐI = ceil(|dx| / tốc độ chạy) (0x1abac74).
        public const int JumpExtraCost = 10;

        // Bộ chạy bước squ 0x1ace4d8: ĐI hỏng sau 8 tick x, y không đổi; NHẢY hỏng sau 240 tick (sqt.f); LEO hỏng khi 5 tick
        // chưa bám thang.
        public const int WalkStillTicks = 8;
        public const int ActionMaxTicks = 240;
        public const int ClimbGrabTicks = 5;

        // Lối tắt gần đích sql.a7 0x1aa54c0: |dx| ≤ 96 + dung sai x và |dy| ≤ 96 + dung sai y thì thử ĐI thẳng tới đích.
        public const int NearGoal = 96;

        // Chỗ nhún sau đoạn chạy lấy đà (sql.a(sqw, sqt) 0x1aab6ac): nhảy phải lấy đà từ mép trái ô + 12, nhảy trái từ mép phải
        // ô − 1 − 12 (luật đọc ở ô 32 px; ở ô 48 px khớp mẫu chỗ nhún 51 / chi phí 40 của costs_78_480.out, còn mở).
        public const int TakeoffInset = 12;

        // Bộ đi theo so khoá chạm đất (sqy.a(II) 0x1b3f16c): cùng hàng và lệch cột không quá 1.
        public const int LandColSlack = 1;

        // docs/app/quest-pathfind.md#bay-khi-đeo-cánh (bản làm lại): giá trị Rise của bước BAY nghĩa là đáp xuống nền ngay dưới.
        public const int FlyLand = 2;

        // docs/app/quest-pathfind.md#bay-liền-không-khựng (bản làm lại): bước BAY đổi hàng (lên, xuống, chéo) tốn thêm chừng này, để
        // giữa hai đường cùng số tick thì chọn đường bay thẳng, không lượn lên xuống.
        public const int FlyRiseExtraCost = 1;
    }
}
