using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Common;

namespace Games.Core.Privilege
{
    // docs/app/hud-windows.md#đặc-quyền-comgesqfn
    public static class PrivilegeRules
    {
        public static string RowTitle(long need) => GameText.Grouped(need, PrivilegeSpec.GroupSeparator) + PrivilegeSpec.RowSuffix;

        public static string Progress(long progress) =>
            PrivilegeSpec.ProgressPrefix + GameText.Grouped(progress, PrivilegeSpec.GroupSeparator) + PrivilegeSpec.ProgressSuffix;

        public static float Fraction(long value, long low, long high)
        {
            if (high <= low) return PrivilegeSpec.FullBar;
            float f = (float)(value - low) / (high - low);
            return f < 0 ? 0 : f > PrivilegeSpec.FullBar ? PrivilegeSpec.FullBar : f;
        }

        public static (float fill, string text) Bar(int progress, IReadOnlyList<int> needs)
        {
            int low = 0;
            for (int i = 0; i < needs.Count; i++)
            {
                if (needs[i] > progress)
                    return (Fraction(progress, low, needs[i]), progress.ToString(CultureInfo.InvariantCulture) + PrivilegeSpec.BarSlash +
                        needs[i].ToString(CultureInfo.InvariantCulture));
                low = Math.Max(low, needs[i]);
            }
            return (PrivilegeSpec.FullBar, PrivilegeSpec.BarMax);
        }

        public static bool AnyClaimable(IReadOnlyList<int> states)
        {
            for (int i = 0; i < states.Count; i++)
                if (states[i] == PrivilegeSpec.StateReady) return true;
            return false;
        }

        public static string Status(bool claimable) => claimable ? PrivilegeSpec.Claimable : PrivilegeSpec.NothingClaimable;

        public static string EndsAt(long ms) =>
            PrivilegeSpec.EndPrefix + DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(PrivilegeSpec.VietnamOffsetHours))
                .ToString(PrivilegeSpec.EndFormat, CultureInfo.InvariantCulture);
    }
}
