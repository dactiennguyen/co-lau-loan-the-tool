using System.Text.RegularExpressions;
using Games.Core.Skills;
using OfflineText = Games.Dev.OfflineBattleSpec.Text;

namespace Games.Dev
{
    public static class OfflineSkillEffects
    {
        static int Int(Group g) => int.Parse(g.Value, System.Globalization.CultureInfo.InvariantCulture);

        public static (int min, int max) Count(string description)
        {
            Match m = Regex.Match(description ?? "", OfflineText.Range);
            if (m.Success) return (Int(m.Groups[1]), Int(m.Groups[2]));
            m = Regex.Match(description ?? "", OfflineText.Count);
            return m.Success ? (Int(m.Groups[1]), Int(m.Groups[1])) : (0, 0);
        }

        public static int ExtraChance(string description)
        {
            Match m = Regex.Match(description ?? "", OfflineText.Chance);
            if (m.Success) return Int(m.Groups[1]);
            return (description ?? "").Contains(OfflineText.Always) ? OfflineBattleSpec.Percent : 0;
        }

        public static int HealPercent(string description)
        {
            Match m = Regex.Match(description ?? "", OfflineText.Heal);
            return m.Success ? Int(m.Groups[1]) : 0;
        }

        public static bool Damages(string description) => (description ?? "").Contains(OfflineText.Damage);

        public static int FlatDamage(string description)
        {
            Match m = Regex.Match(description ?? "", OfflineText.FlatDamage);
            return m.Success ? Int(m.Groups[1]) : 0;
        }

        public static string Description(SkillTree tree, int id, int level) => tree?.Description(id, level < 1 ? 1 : level) ?? "";
    }
}
