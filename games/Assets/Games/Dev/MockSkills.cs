using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.UI;
using Games.UI.Screens;

namespace Games.Dev
{
    public static class MockSkills
    {
        public static List<OwnedSkill> Current { get; set; } = new List<OwnedSkill>();

        public static int Element(CharacterRecord c) =>
            c != null && Array.IndexOf(BattleSkillSpec.Elements, c.element) >= 0 ? c.element : BattleSkillSpec.Elements[0];

        public static List<OwnedSkill> Build(int element, int[] levels, SkillTree tree)
        {
            var list = new List<OwnedSkill>();
            for (int i = 0; i < SkillTreeSpec.Slots; i++)
            {
                int id = element * BattleSkillSpec.Stride + i, level = i < levels.Length ? levels[i] : 0;
                list.Add(new OwnedSkill(id, level, level >= 1 ? tree?.Get(id)?.At(level)?.Mana ?? BattleSkillSpec.Cost(id) : 0));
            }
            return list;
        }

        public static void Fill(HudState s, CharacterRecord c)
        {
            if (!MockWorld.Enabled || s == null) return;
            int element = Element(c);
            if (s.Skills.Count != SkillTreeSpec.Slots || s.Skills[0].Id / BattleSkillSpec.Stride != element)
                s.Skills = Build(element, OfflineBattleSpec.Learned.Levels, SkillTreeData.Tree);
            Current = s.Skills;
        }

        public static (int skill, int amount)? LastUpgrade { get; private set; }

        public static string Upgrade(HudState s, int skill, int amount) => Upgrade(s, skill, SkillTreeData.Tree, amount);

        public static string Upgrade(HudState s, int skill, SkillTree tree, int amount = SkillTreeSpec.Check.UpgradeCount)
        {
            LastUpgrade = (skill, amount);
            OwnedSkill o = s?.Skills.Find(x => x.Id == skill);
            SkillLevel next = o != null ? tree?.Get(skill)?.At(o.Level + amount) : null;
            if (next == null) return "";
            o.Level = next.Level;
            o.Mana = next.Mana;
            s.SkillPoints -= next.Points;
            Current = s.Skills;
            return "";
        }
    }
}
