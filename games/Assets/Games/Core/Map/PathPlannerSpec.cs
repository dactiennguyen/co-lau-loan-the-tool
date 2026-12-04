namespace Games.Core.Map
{
    // docs/app/quest-pathfind.md
    public static class PathPlannerSpec
    {
        // Bộ tìm đường của remake (không phải của game gốc, docs/app/quest-pathfind.md#còn-mở).
        public const int MaxNodes = 6000;
        public const int SettleTicks = 120;
        public const int CellSize = 10;
        public const int HeuristicDiv = 13;

        // Tìm đường chia qua nhiều tick (PathSearch.Step): mỗi tick logic chạy tối đa ngần này mili giây rồi để nhân vật đứng
        // chờ; quá MaxNodes chỗ nghỉ thì báo NoRoute (remake, không phải của game gốc).
        public const double SearchBudgetMs = 4;
    }
}
