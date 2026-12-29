using System.Collections.Generic;
using TreeCheck = Games.Core.Skills.SkillTreeSpec.Check;
using TreeDetail = Games.Core.Skills.SkillTreeSpec.Detail;
using TreeAuto = Games.Core.Skills.SkillTreeSpec.Auto;
using TreeLine = Games.Core.Skills.SkillTreeSpec.Line;

namespace Games.Core.Skills
{
    public static class SkillRules
    {
        public static int Level(IReadOnlyList<OwnedSkill> owned, int id)
        {
            if (owned == null) return 0;
            foreach (OwnedSkill o in owned)
                if (o.Id == id) return o.Level;
            return 0;
        }

        public static int[] Levels(IReadOnlyList<SkillDef> tree, IReadOnlyList<OwnedSkill> owned)
        {
            var levels = new int[tree.Count];
            for (int i = 0; i < tree.Count; i++) levels[i] = Level(owned, tree[i].Id);
            return levels;
        }

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        public static int Check(IReadOnlyList<SkillDef> tree, int[] levels, int slot, int charLevel, int points)
        {
            if (tree == null || levels == null || slot < 0 || slot >= tree.Count || slot >= levels.Length) return TreeCheck.BadSlot;
            SkillDef d = tree[slot];
            int f = levels[slot];
            if (f == 0 && d.Prerequisite != SkillTreeSpec.NoPrerequisite)
            {
                int pre = IndexOf(tree, d.Prerequisite);
                if (pre < 0 || pre >= levels.Length) return TreeCheck.BadSlot;
                if (levels[pre] == 0) return TreeCheck.NeedPrerequisite;
            }
            if (f >= d.Levels.Count) return TreeCheck.Maxed;
            SkillLevel next = d.Levels[f];
            if (charLevel < next.CharLevel) return TreeCheck.NeedLevel;
            if (points < next.Points) return TreeCheck.NeedPoints;
            return TreeCheck.Ok;
        }

        /// <summary>Nâng cấp ô này sẽ được ngay (<see cref="Check"/> trả Ok).</summary>
        public static bool CanUpgrade(IReadOnlyList<SkillDef> tree, int[] levels, int slot, int charLevel, int points) =>
            Check(tree, levels, slot, charLevel, points) == TreeCheck.Ok;

        public static string? Message(int code, IReadOnlyList<SkillDef> tree, int[] levels, int slot)
        {
            if (code == TreeCheck.Ok || code == TreeCheck.BadSlot || tree == null || slot < 0 || slot >= tree.Count) return null;
            SkillDef d = tree[slot];
            int f = levels != null && slot < levels.Length ? levels[slot] : 0;
            SkillLevel? next = f < d.Levels.Count ? d.Levels[f] : null;
            switch (code)
            {
                case TreeCheck.Maxed: return TreeCheck.MaxedText;
                case TreeCheck.NeedPrerequisite:
                    int pre = IndexOf(tree, d.Prerequisite);
                    return TreeCheck.PrerequisiteHead + (pre >= 0 ? tree[pre].Name : "") + TreeCheck.PrerequisiteTail;
                case TreeCheck.NeedLevel: return TreeCheck.LevelHead + (next != null ? next.CharLevel : 0);
                case TreeCheck.NeedPoints: return TreeCheck.PointsHead + (next != null ? next.Points : 0) + TreeCheck.PointsTail;
            }
            return null;
        }

        public static int IndexOf(IReadOnlyList<SkillDef> tree, int id)
        {
            for (int i = 0; i < tree.Count; i++)
                if (tree[i].Id == id) return i;
            return -1;
        }

        static string Mana(SkillLevel l) => TreeDetail.ManaHead + l.Mana / BattleSkillSpec.ManaPerStep + TreeDetail.ManaTail;

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static List<string> Detail(SkillDef d, int level, IReadOnlyList<SkillDef> tree) =>
            DetailLines(d, level, tree).ConvertAll(l => l.Text);

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static List<DetailLine> DetailLines(SkillDef d, int level, IReadOnlyList<SkillDef> tree)
        {
            SkillLevel? now = d.At(level), next = d.At(level + 1);
            var lines = new List<DetailLine>
            {
                new DetailLine(d.Name, TreeLine.Regular18, now != null ? TreeLine.Learned : TreeLine.Red),
                new DetailLine(TreeDetail.MaxLevel + d.Levels.Count, TreeLine.Regular16, TreeLine.Black),
            };
            if (now != null)
            {
                lines.Add(next == null ? new DetailLine(TreeDetail.Maxed, TreeLine.Regular16, TreeLine.Forest, TreeLine.CurrentGap)
                    : new DetailLine(TreeDetail.Current + level, TreeLine.Regular16, TreeLine.Blue, TreeLine.CurrentGap));
                lines.Add(new DetailLine(now.Description, TreeLine.Regular14, TreeLine.Black));
                lines.Add(new DetailLine(Mana(now), TreeLine.Regular14, TreeLine.Black));
            }
            if (next == null) return lines;
            lines.Add(now != null ? new DetailLine(TreeDetail.Next + next.Level, TreeLine.Regular16, TreeLine.Red, TreeLine.NextGap) : new DetailLine(TreeDetail.NotLearned, TreeLine.Regular16, TreeLine.Red));
            lines.Add(new DetailLine(next.Description, TreeLine.Regular14, TreeLine.Black));
            lines.Add(new DetailLine(Mana(next), TreeLine.Regular14, TreeLine.Black));
            lines.Add(new DetailLine(TreeDetail.Conditions, TreeLine.Regular16, TreeLine.Red, TreeLine.NextGap));
            lines.Add(new DetailLine(TreeDetail.NeedLevel + next.CharLevel, TreeLine.Regular16, TreeLine.Red));
            int pre = d.Prerequisite == SkillTreeSpec.NoPrerequisite || tree == null ? -1 : IndexOf(tree, d.Prerequisite);
            if (now == null && pre >= 0) lines.Add(new DetailLine(TreeDetail.NeedSkill + tree![pre].Name, TreeLine.Regular16, TreeLine.Red));
            lines.Add(new DetailLine(TreeDetail.NeedPointsHead + next.Points + TreeDetail.NeedPointsTail, TreeLine.Regular16, TreeLine.Red));
            return lines;
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static int[] DetailTops(IReadOnlyList<DetailLine> lines, IReadOnlyList<int> wrapped, out int bottom)
        {
            var tops = new int[lines.Count];
            int y = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                y += lines[i].Gap;
                tops[i] = y;
                int n = wrapped != null && i < wrapped.Count && wrapped[i] > 0 ? wrapped[i] : 1;
                y += lines[i].Height * n;
            }
            bottom = y;
            return tops;
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static bool ShowUpgrade(int slot, IReadOnlyList<SkillDef> tree, int[] levels) =>
            tree != null && levels != null && slot >= 0 && slot < tree.Count && slot < levels.Length && levels[slot] < tree[slot].Levels.Count;

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static bool AcceptTap(bool dragging, bool flinging) => !dragging && !flinging;

        public static List<OwnedSkill> AutoList(IReadOnlyList<OwnedSkill> owned)
        {
            var list = new List<OwnedSkill>();
            if (owned == null) return list;
            foreach (OwnedSkill o in owned)
                if (o.Level >= 1) list.Add(o);
            return list;
        }

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        public static string Note(IReadOnlyList<OwnedSkill> owned, SkillTree tree, int selected)
        {
            OwnedSkill? o = null;
            if (selected >= 0 && owned != null)
                foreach (OwnedSkill x in owned)
                    if (x.Id == selected) { o = x; break; }
            if (o == null) return TreeAuto.NotUsed;
            SkillDef? d = tree?.Get(o.Id);
            string name = d != null ? d.Name : BattleSkillSpec.Name(o.Id);
            SkillLevel? at = d?.At(o.Level);
            int mana = at != null ? at.Mana : o.Mana;
            return mana < 1 ? TreeAuto.Picked + name + TreeAuto.End : TreeAuto.Picked + name + TreeAuto.NeedHead + mana / BattleSkillSpec.ManaPerStep + TreeAuto.NeedTail;
        }
    }
}
