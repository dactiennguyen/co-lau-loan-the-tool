using Games.Core.Specs;

namespace Games.Core.Art
{
    public struct CharacterLook
    {
        public const int MaleClothing = LookSpec.MaleClothing, FemaleClothing = LookSpec.FemaleClothing;

        public int gender;
        public bool hideHat;
        public int hat, clothing, weapon;
        public int hair, face;
        public int weaponLevel, weaponElement;

        public int FxCode(bool enabled = true) => WeaponFx.Code(weaponLevel, weaponElement, enabled);

        public static int RecolorChannel(int slot) => slot < 2 ? 1 : slot == 2 ? 2 : 0;

        public int[] Layers() => new[]
        {
            LookSpec.Body,
            face,
            hat >= 1 && !hideHat ? hat : hair,
            clothing >= 1 ? clothing : DefaultFor(3),
            weapon >= 1 ? weapon : DefaultFor(4),
        };

        public int DefaultFor(int slot) => slot switch
        {
            0 => LookSpec.Body,
            2 => hair,
            3 => gender == 1 ? LookSpec.FemaleClothing : LookSpec.MaleClothing,
            4 => LookSpec.WoodenSword,
            _ => 0,
        };
    }
}
