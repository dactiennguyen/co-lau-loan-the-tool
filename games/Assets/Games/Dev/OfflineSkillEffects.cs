using System.Text.RegularExpressions;
using Games.Core.Skills;
using T = Games.Dev.OfflineBattleSpec.Text;

namespace Games.Dev
{
    public static class OfflineSkillEffects
    {
        static int Int(Group g) => int.Parse(g.Value, System.Globalization.CultureInfo.InvariantCulture);

        public static (int min, int max) Count(string description)
        {
            Match m = Regex.Match(description ?? "", T.Range);
            if (m.Success) return (Int(m.Groups[1]), Int(m.Groups[2]));
            m = Regex.Match(description ?? "", T.Count);
            return m.Success ? (Int(m.Groups[1]), Int(m.Groups[1])) : (0, 0);
        }

        public static int ExtraChance(string description)
        {
            Match m = Regex.Match(description ?? "", T.Chance);
            if (m.Success) return Int(m.Groups[1]);
            return (description ?? "").Contains(T.Always) ? OfflineBattleSpec.Percent : 0;
        }

        public static int HealPercent(string description)
        {
            Match m = Regex.Match(description ?? "", T.Heal);
            return m.Success ? Int(m.Groups[1]) : 0;
        }

        public static bool Damages(string description) => (description ?? "").Contains(T.Damage);

        public static int FlatDamage(string description)
        {
            Match m = Regex.Match(description ?? "", T.FlatDamage);
            return m.Success ? Int(m.Groups[1]) : 0;
        }

        public static string Description(SkillTree tree, int id, int level) => tree?.Description(id, level < 1 ? 1 : level) ?? "";
    }
}
