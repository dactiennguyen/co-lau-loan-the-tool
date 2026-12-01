using Games.Core.Specs;
using A = Games.Core.Specs.AttributeSpec;

namespace Games.Core.Auth
{
    // docs/app/hud-windows.md#cộng-điểm-tiềm-năng-comgesqa
    public static class AttributeRules
    {
        public static int Main(int element)
        {
            if (element < 0) return A.None;
            int i = element / A.ElementDivisor;
            return i < A.MainByElementHalf.Length ? A.MainByElementHalf[i] : A.None;
        }

        public static bool IsMain(int element, int stat) => stat >= 0 && Main(element) == stat;

        public static string Description(int element, int stat) => (element, stat) switch
        {
            (WeaponFxSpec.ElementFire, 0) or (WeaponFxSpec.ElementLightning, 0) => A.Strength,
            (WeaponFxSpec.ElementFire, 1) or (WeaponFxSpec.ElementLightning, 1) => A.NoInner,
            (WeaponFxSpec.ElementFire, 2) or (WeaponFxSpec.ElementFrost, 2) => A.AgilityGuard,
            (WeaponFxSpec.ElementLightning, 2) => A.AgilityAttack,
            (WeaponFxSpec.ElementFrost, 0) => A.NoStrength,
            (WeaponFxSpec.ElementFrost, 1) => A.Inner,
            (WeaponFxSpec.ElementFire, 3) or (WeaponFxSpec.ElementLightning, 3) or (WeaponFxSpec.ElementFrost, 3) => A.Vitality,
            _ => "",
        };

        public static bool CanAdd(int potential) => potential >= A.AddOneAmount;

        public static string ManyError(string text, int potential, out int amount)
        {
            amount = 0;
            if (string.IsNullOrEmpty(text)) return A.BadAmount;
            if (!int.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out amount))
                return A.BadAmount;
            return amount < A.AddOneAmount || amount > potential ? A.BadAmount : null;
        }
    }
}
