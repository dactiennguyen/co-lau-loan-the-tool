using Games.Core.Art;

namespace Games.Core.Auth
{
    // docs/app/hud-windows.md#cộng-điểm-tiềm-năng-comgesqa
    public static class AttributeRules
    {
        public static int Main(int element)
        {
            if (element < 0) return AttributeSpec.None;
            int i = element / AttributeSpec.ElementDivisor;
            return i < AttributeSpec.MainByElementHalf.Count ? AttributeSpec.MainByElementHalf[i] : AttributeSpec.None;
        }

        public static bool IsMain(int element, int stat) => stat >= 0 && Main(element) == stat;

        public static string Description(int element, int stat) => (element, stat) switch
        {
            (WeaponFxSpec.ElementFire, 0) or (WeaponFxSpec.ElementLightning, 0) => AttributeSpec.Strength,
            (WeaponFxSpec.ElementFire, 1) or (WeaponFxSpec.ElementLightning, 1) => AttributeSpec.NoInner,
            (WeaponFxSpec.ElementFire, 2) or (WeaponFxSpec.ElementFrost, 2) => AttributeSpec.AgilityGuard,
            (WeaponFxSpec.ElementLightning, 2) => AttributeSpec.AgilityAttack,
            (WeaponFxSpec.ElementFrost, 0) => AttributeSpec.NoStrength,
            (WeaponFxSpec.ElementFrost, 1) => AttributeSpec.Inner,
            (WeaponFxSpec.ElementFire, 3) or (WeaponFxSpec.ElementLightning, 3) or (WeaponFxSpec.ElementFrost, 3) => AttributeSpec.Vitality,
            _ => "",
        };

        public static bool CanAdd(int potential) => potential >= AttributeSpec.AddOneAmount;

        /// <summary>Số trong hộp "Cộng nhiều" (<c>sqe.run</c>): <see cref="AttributeError.None"/> và <paramref name="amount"/> khi dùng được.</summary>
        public static AttributeError ManyError(string text, int potential, out int amount)
        {
            amount = 0;
            if (string.IsNullOrEmpty(text)) return AttributeError.BadAmount;
            if (!int.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out amount))
                return AttributeError.BadAmount;
            return amount < AttributeSpec.AddOneAmount || amount > potential ? AttributeError.BadAmount : AttributeError.None;
        }
    }
}
