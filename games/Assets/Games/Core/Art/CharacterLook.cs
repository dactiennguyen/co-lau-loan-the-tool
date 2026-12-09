using System.Collections.Generic;

namespace Games.Core.Art
{
    public struct CharacterLook
    {
        public int Gender;
        public bool HideHat;
        public int Hat, Clothing, Weapon;
        public int Hair, Face;
        public int WeaponLevel, WeaponElement;
        public int Wing, Aura;

        /// <summary>Đang đeo cánh (<c>sqcc.ak</c>): đổi hình thân (<see cref="WingPose"/>) kể cả khi không vẽ cánh (chân dung HUD, hộp VS).</summary>
        public bool Winged;

        public int WingMeta => Wing != WingSpec.None ? Wing + WingSpec.MetaOffset : 0;

        public int[] AuraMetas()
        {
            IReadOnlyList<int> parts = AuraSpec.Parts(Aura);
            var metas = new int[parts.Count];
            for (int i = 0; i < parts.Count; i++) metas[i] = AuraSpec.MetaBase + parts[i];
            return metas;
        }

        public int FxCode(bool enabled = true) => WeaponFx.Code(WeaponLevel, WeaponElement, enabled);

        public static int RecolorChannel(int slot) => slot < 2 ? 1 : slot == 2 ? 2 : 0;

        public int[] Layers() => new[]
        {
            LookSpec.Body,
            Face,
            Hat >= 1 && !HideHat ? Hat : Hair,
            Clothing >= 1 ? Clothing : DefaultFor(3),
            Weapon >= 1 ? Weapon : DefaultFor(4),
        };

        public int DefaultFor(int slot) => slot switch
        {
            0 => LookSpec.Body,
            2 => Hair,
            3 => Gender == 1 ? LookSpec.FemaleClothing : LookSpec.MaleClothing,
            4 => LookSpec.WoodenSword,
            _ => 0,
        };
    }
}
