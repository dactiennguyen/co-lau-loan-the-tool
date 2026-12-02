using System.Collections.Generic;
using Games.Core.Specs;
using C = Games.Core.Specs.SkillTreeSpec.Check;
using T = Games.Core.Specs.SkillTreeSpec.Detail;
using A = Games.Core.Specs.SkillTreeSpec.Auto;
using L = Games.Core.Specs.SkillTreeSpec.Line;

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
            if (tree == null || levels == null || slot < 0 || slot >= tree.Count || slot >= levels.Length) return C.BadSlot;
            SkillDef d = tree[slot];
            int f = levels[slot];
            if (f == 0 && d.Prerequisite != SkillTreeSpec.NoPrerequisite)
            {
                int pre = IndexOf(tree, d.Prerequisite);
                if (pre < 0 || pre >= levels.Length) return C.BadSlot;
                if (levels[pre] == 0) return C.NeedPrerequisite;
            }
            if (f >= d.Levels.Count) return C.Maxed;
            SkillLevel next = d.Levels[f];
            if (charLevel < next.CharLevel) return C.NeedLevel;
            if (points < next.Points) return C.NeedPoints;
            return C.Ok;
        }

        public static string Message(int code, IReadOnlyList<SkillDef> tree, int[] levels, int slot)
        {
            if (code == C.Ok || code == C.BadSlot || tree == null || slot < 0 || slot >= tree.Count) return null;
            SkillDef d = tree[slot];
            int f = levels != null && slot < levels.Length ? levels[slot] : 0;
            SkillLevel next = f < d.Levels.Count ? d.Levels[f] : null;
            switch (code)
            {
                case C.Maxed: return C.MaxedText;
                case C.NeedPrerequisite:
                    int pre = IndexOf(tree, d.Prerequisite);
                    return C.PrerequisiteHead + (pre >= 0 ? tree[pre].Name : "") + C.PrerequisiteTail;
                case C.NeedLevel: return C.LevelHead + (next != null ? next.CharLevel : 0);
                case C.NeedPoints: return C.PointsHead + (next != null ? next.Points : 0) + C.PointsTail;
            }
            return null;
        }

        public static int IndexOf(IReadOnlyList<SkillDef> tree, int id)
        {
            for (int i = 0; i < tree.Count; i++)
                if (tree[i].Id == id) return i;
            return -1;
        }

        static string Mana(SkillLevel l) => T.ManaHead + l.Mana / BattleSkillSpec.ManaPerStep + T.ManaTail;

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static List<string> Detail(SkillDef d, int level, IReadOnlyList<SkillDef> tree) =>
            DetailLines(d, level, tree).ConvertAll(l => l.Text);

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        public static List<DetailLine> DetailLines(SkillDef d, int level, IReadOnlyList<SkillDef> tree)
        {
            SkillLevel now = d.At(level), next = d.At(level + 1);
            var lines = new List<DetailLine>
            {
                new DetailLine(d.Name, L.Regular18, now != null ? L.Learned : L.Red),
                new DetailLine(T.MaxLevel + d.Levels.Count, L.Regular16, L.Black),
            };
            if (now != null)
            {
                lines.Add(next == null ? new DetailLine(T.Maxed, L.Regular16, L.Forest, L.CurrentGap)
                    : new DetailLine(T.Current + level, L.Regular16, L.Blue, L.CurrentGap));
                lines.Add(new DetailLine(now.Description, L.Regular14, L.Black));
                lines.Add(new DetailLine(Mana(now), L.Regular14, L.Black));
            }
            if (next == null) return lines;
            lines.Add(now != null ? new DetailLine(T.Next + next.Level, L.Regular16, L.Red, L.NextGap) : new DetailLine(T.NotLearned, L.Regular16, L.Red));
            lines.Add(new DetailLine(next.Description, L.Regular14, L.Black));
            lines.Add(new DetailLine(Mana(next), L.Regular14, L.Black));
            lines.Add(new DetailLine(T.Conditions, L.Regular16, L.Red, L.NextGap));
            lines.Add(new DetailLine(T.NeedLevel + next.CharLevel, L.Regular16, L.Red));
            int pre = d.Prerequisite == SkillTreeSpec.NoPrerequisite || tree == null ? -1 : IndexOf(tree, d.Prerequisite);
            if (now == null && pre >= 0) lines.Add(new DetailLine(T.NeedSkill + tree[pre].Name, L.Regular16, L.Red));
            lines.Add(new DetailLine(T.NeedPointsHead + next.Points + T.NeedPointsTail, L.Regular16, L.Red));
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

        public static int Toggle(int current, int id) => current == id ? A.None : id;

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        public static string Note(IReadOnlyList<OwnedSkill> owned, SkillTree tree, int selected)
        {
            OwnedSkill o = null;
            if (selected >= 0 && owned != null)
                foreach (OwnedSkill x in owned)
                    if (x.Id == selected) { o = x; break; }
            if (o == null) return A.NotUsed;
            SkillDef d = tree?.Get(o.Id);
            string name = d != null ? d.Name : BattleSkillSpec.Name(o.Id);
            SkillLevel at = d?.At(o.Level);
            int mana = at != null ? at.Mana : o.Mana;
            return mana < 1 ? A.Picked + name + A.End : A.Picked + name + A.NeedHead + mana / BattleSkillSpec.ManaPerStep + A.NeedTail;
        }
    }
}
