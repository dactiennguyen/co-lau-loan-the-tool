using System.Collections.Generic;
using System.Globalization;
using Games.Core.Specs;

namespace Games.Core.Skills
{
    public sealed class SkillLevel
    {
        public int Level, Points, CharLevel, Mana;
        public string Description = "";
    }

    public sealed class SkillDef
    {
        public int Id, Prerequisite = SkillTreeSpec.NoPrerequisite;
        public string Name = "";
        public readonly List<SkillLevel> Levels = new List<SkillLevel>();

        public int Element => Id / BattleSkillSpec.Stride;
        public int Index => Id % BattleSkillSpec.Stride;
        public SkillLevel At(int level) => level >= 1 && level <= Levels.Count ? Levels[level - 1] : null;
    }

    public sealed class OwnedSkill
    {
        public int Id, Level, Mana;

        public OwnedSkill(int id, int level, int mana)
        {
            Id = id; Level = level; Mana = mana;
        }
    }

    public sealed class SkillTree
    {
        readonly Dictionary<int, SkillDef> _defs = new Dictionary<int, SkillDef>();

        public int Count => _defs.Count;

        public SkillDef Get(int id) => _defs.TryGetValue(id, out SkillDef d) ? d : null;

        public List<SkillDef> Tree(int element)
        {
            var list = new List<SkillDef>();
            for (int i = 0; i < SkillTreeSpec.Slots; i++)
                if (Get(element * BattleSkillSpec.Stride + i) is SkillDef d) list.Add(d);
            return list;
        }

        public string Name(int id) => Get(id)?.Name ?? BattleSkillSpec.Name(id);

        public string Description(int id, int level) => Get(id)?.At(level)?.Description ?? "";

        public static SkillTree Parse(string text)
        {
            var t = new SkillTree();
            if (string.IsNullOrEmpty(text)) return t;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('\t');
                if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)) continue;
                int index = id % BattleSkillSpec.Stride;
                if (index < 0 || index >= SkillTreeSpec.Slots) continue;
                if (p[0] == "S")
                {
                    int pre = SkillTreeSpec.Prerequisite[index];
                    t._defs[id] = new SkillDef
                    {
                        Id = id, Name = p[2],
                        Prerequisite = pre < 0 ? SkillTreeSpec.NoPrerequisite : id - index + pre,
                    };
                }
                else if (p[0] == "L" && p.Length >= 4 && t.Get(id) is SkillDef d &&
                         int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
                    d.Levels.Add(new SkillLevel
                    {
                        Level = level, Description = p[3],
                        Points = SkillTreeSpec.Points(index, level), CharLevel = SkillTreeSpec.CharLevel(index, level),
                        Mana = BattleSkillSpec.CostByIndex[index],
                    });
            }
            return t;
        }
    }
}
