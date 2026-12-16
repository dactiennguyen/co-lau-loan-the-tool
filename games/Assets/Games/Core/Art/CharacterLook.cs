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
        /// <summary>Mã tấm cải trang (<see cref="CostumeSpec"/>), 0 = không mặc.</summary>
        public int Costume;

        public bool Costumed => Costume > CostumeSpec.None;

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

        /// <summary>Mã tấm của 5 lớp (thân, mặt, tóc/nón, áo, vũ khí). Có cải trang: thân, mặt, tóc/nón là 0 (không vẽ), áo là tấm
        /// cải trang, vũ khí như cũ (<c>sqbh.a</c> 1.2.1, docs/app/character-sprites.md#cải-trang).</summary>
        public int[] Layers() => Costumed
            ? new[] { 0, 0, 0, Costume, Weapon >= 1 ? Weapon : DefaultFor(4) }
            : new[]
        {
            LookSpec.Body,
            Face,
            Hat >= 1 && !HideHat ? Hat : Hair,
            Clothing >= 1 ? Clothing : DefaultFor(3),
            Weapon >= 1 ? Weapon : DefaultFor(4),
        };

        /// <summary>Tấm thay cho lớp <paramref name="slot"/> khi tấm của lớp không có; có cải trang thì lớp thân, mặt, tóc/nón không có
        /// tấm thay.</summary>
        public int DefaultFor(int slot) => Costumed && slot < CostumeSpec.Layer ? 0 : slot switch
        {
            0 => LookSpec.Body,
            2 => Hair,
            3 => Gender == 1 ? LookSpec.FemaleClothing : LookSpec.MaleClothing,
            4 => LookSpec.WoodenSword,
            _ => 0,
        };
    }
}
