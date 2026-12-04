using System.Collections.Generic;
using Games.Core.Common;

namespace Games.Core.Skills
{
    // docs/app/battle-skills.md#kỹ-năng--hiệu-ứng
    public static class BattleSkillSpec
    {
        public const int Stride = 1000;
        public const int SheetSuffix = 99;
        public const int ManaPerStep = 25;
        public static readonly IReadOnlyList<int> CostByIndex = new int[] { 25, 50, 75, 50, 75, 100, 50, 75, 100 };
        public const int FireSkill = 1001;
        public static readonly IReadOnlyList<Element> Elements = new[] { Common.Element.Fire, Common.Element.Thunder, Common.Element.Water };

        public static readonly IReadOnlyList<int> Ids =
        new int[] {
            1000, 1001, 1002, 1003, 1004, 1005, 1006, 1007, 1008,
            2000, 2001, 2002, 2003, 2004, 2005, 2006, 2007, 2008,
            4000, 4001, 4002, 4003, 4004, 4005, 4006, 4007, 4008,
        };

        public static readonly IReadOnlyList<string> Names =
        new string[] {
            "Hỏa Cầu Thuật", "Hỏa Kiếm Thuật", "Đại Lực Công", "Liệt Hỏa Chi Kiếm", "Phích Lịch Hỏa Sư", "Hỏa Long Chưởng", "Thiên Hỏa Kích", "Dung Nham Địa Ngục", "Hỏa Phụng Liêu Nguyên",
            "Xích Lôi Công", "Kim Cang Hộ Thể", "Lôi Thần Nhập Thể", "Lôi Tiễn Công", "Chấn Lôi Ma Công", "Huyết Lôi Loạn Trảm", "Bách Lôi Uy Vũ", "Thiên Lôi Oanh Kích", "Liên Hoàn Lôi Cầu",
            "Băng Tiễn Thuật", "Hàn Lưu Thánh Thủy", "Độc Thủy Ám Thuật", "Băng Đao Kích", "Nghịch Thủy Hàn Kiếm", "Băng Long Chưởng", "Tuyết Sơn Áp Đỉnh", "Bách Băng Chi Kiếm", "Mưa Sao Băng",
        };

        // docs/app/battle-skills.md#giải-phẫu-từng-hiệu-ứng
        public const int Flight = 10;
        public const int PalmBack = 60, PalmFlip = 50;
        public const int LionOffset = 20, LionBurstTick = 11;
        public const int Bursts = 3, BurstRow = 25, BurstSpread = 10, BurstJitterX = 5, BurstJitterY = 10, BurstDelay = 6;
        public const int LionRowFirst = -10, PalmRowFirst = 30;
        public const int AnchorBottomLeft = 36, AnchorBottomRight = 40;

        // docs/app/battle-skills.md#sqns-1001-hỏa-kiếm-thuật
        public static class Morph
        {
            public const int First = 15, Step = 4;
        }

        // docs/app/battle-skills.md#nút-và-hộp-kỹ-năng
        public static class Dialog
        {
            public const int MaxColumns = 5, Cell = 42, Pitch = 47, ExtraHeight = 62, Strip = 9;
            public const int NameFont = 18, InfoFont = 16;
            public const uint NameColor = 0x0b1b59, InfoColor = 0x416cae;
            public const string CostPrefix = "Tiêu hao nội lực: ", CostSuffix = " thành nội lực";
            public const string Title = "Kỹ năng";
            public const int PaneW = 300, PaneH = 222;
            public const string Focus = "slot-focus", IconPrefix = "skill", GreySuffix = "grey";
            public const int DescFont = 16;
            public const uint DescColor = 0x000000;
        }

        // docs/app/checklist/05-skill-select-logic.md#c-trong-trận-nút-và-hộp-kỹ-năng-hành-vi
        public static class Kind
        {
            public const int NoSkills = 9;
            public const string NoSkillsText = "Kiểu quyết đấu: Không chơi Tuyệt Chiêu";
        }

        // docs/app/battle-skills.md#còn-mở
        public static class Open
        {
            public const int NameGap = 8, LineH = 22;
        }

        public static int Index(int id) => id % Stride;
        public static int Element(int id) => id / Stride;
        public static int Cost(int id) => CostByIndex[System.Math.Max(0, System.Math.Min(CostByIndex.Count - 1, Index(id)))];

        public static string Name(int id)
        {
            int i = Ids.IndexOf(id);
            return i < 0 ? id.ToString() : Names[i];
        }
    }
}
