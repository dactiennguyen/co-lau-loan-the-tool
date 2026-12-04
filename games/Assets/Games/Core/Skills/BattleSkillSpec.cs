using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Text;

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
        new TextList(
            "skill.name.hoa_cau_thuat", "skill.name.hoa_kiem_thuat", "skill.name.dai_luc_cong", "skill.name.liet_hoa_chi_kiem",
            "skill.name.phich_lich_hoa_su", "skill.name.hoa_long_chuong", "skill.name.thien_hoa_kich",
            "skill.name.dung_nham_dia_nguc", "skill.name.hoa_phung_lieu_nguyen", "skill.name.xich_loi_cong",
            "skill.name.kim_cang_ho_the", "skill.name.loi_than_nhap_the", "skill.name.loi_tien_cong",
            "skill.name.chan_loi_ma_cong", "skill.name.huyet_loi_loan_tram", "skill.name.bach_loi_uy_vu",
            "skill.name.thien_loi_oanh_kich", "skill.name.lien_hoan_loi_cau", "skill.name.bang_tien_thuat",
            "skill.name.han_luu_thanh_thuy", "skill.name.doc_thuy_am_thuat", "skill.name.bang_dao_kich",
            "skill.name.nghich_thuy_han_kiem", "skill.name.bang_long_chuong", "skill.name.tuyet_son_ap_dinh",
            "skill.name.bach_bang_chi_kiem", "skill.name.mua_sao_bang");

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
            public static string CostPrefix => L.T("skill.battle.cost_prefix");
            public static string CostSuffix => L.T("skill.battle.cost_suffix");
            public static string Title => L.T("skill.battle.title");
            public const int PaneW = 300, PaneH = 222;
            public const string Focus = "slot-focus", IconPrefix = "skill", GreySuffix = "grey";
            public const int DescFont = 16;
            public const uint DescColor = 0x000000;
        }

        // docs/app/checklist/05-skill-select-logic.md#c-trong-trận-nút-và-hộp-kỹ-năng-hành-vi
        public static class Kind
        {
            public const int NoSkills = 9;
            public static string NoSkillsText => L.T("skill.battle.no_skills");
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
