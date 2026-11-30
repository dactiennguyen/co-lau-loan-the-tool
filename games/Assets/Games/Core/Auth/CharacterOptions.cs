using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Auth
{
    [Serializable]
    public sealed class CharacterChoice
    {
        public const int AnyGender = -1, Male = 0, Female = 1;

        public string name = "";
        public uint[] palette = new uint[0];
        public uint swatch;
        public int sheet;
        public int gender = AnyGender;

        public CharacterChoice() { }
        public CharacterChoice(string name, params uint[] palette)
        {
            this.name = name;
            this.palette = palette ?? new uint[0];
        }

        public uint MainColor => swatch != 0 ? swatch : palette.Length > 0 ? palette[0] : Palette.Opaque | Palette.White;

        public bool Recolors => palette.Length == 1;

        public bool FitsGender(int g) => gender == AnyGender || gender == g;
    }

    public sealed class CharacterOptionSet
    {
        public const int Gender = 0, Face = 1, Hair = 2, Skin = 3, HairColor = 4, Element = 5, Rows = 6;

        public static readonly string[] Titles = CharacterOptionSpec.Titles;

        public static readonly int[] DisplayOrder = { Gender, Element, Face, Hair, HairColor, Skin };

        public static readonly int[] ElementIds = CharacterOptionSpec.ElementIds;

        public readonly List<CharacterChoice>[] rows = new List<CharacterChoice>[Rows];

        public CharacterOptionSet()
        {
            for (int i = 0; i < Rows; i++) rows[i] = new List<CharacterChoice>();
        }

        public List<CharacterChoice> Choices(int row, int gender) => rows[row].FindAll(c => c.FitsGender(gender));

        public int Count(int row, int gender) => rows[row].FindAll(c => c.FitsGender(gender)).Count;

        public CharacterChoice Get(int row, int index, int gender)
        {
            List<CharacterChoice> list = Choices(row, gender);
            return list.Count == 0 ? new CharacterChoice() : list[Math.Max(0, Math.Min(index, list.Count - 1))];
        }

        public int Count(int row) => Count(row, CharacterChoice.Male);

        public CharacterChoice Get(int row, int index) => Get(row, index, CharacterChoice.Male);

        public static int GenderOf(Appearance a) => a.gender == 1 ? CharacterChoice.Female : CharacterChoice.Male;

        public static string ElementName(int elementId)
        {
            int i = Array.IndexOf(CharacterOptionSpec.ElementIds, elementId);
            return i < 0 ? "" : CharacterOptionSpec.ElementNames[i];
        }

        public string Check(Appearance a)
        {
            int gender = GenderOf(a);
            int[] picked = { a.gender, a.face, a.hair, a.skin, a.hairTint, a.element };
            for (int row = 0; row < Rows; row++)
                if (picked[row] < 0 || picked[row] >= Count(row, gender)) return $"Chưa chọn {CharacterOptionSpec.Titles[row]}";
            return null;
        }

        public static readonly int[] MaleHair = CharacterOptionSpec.MaleHair;
        public static readonly int[] FemaleFaces = CharacterOptionSpec.FemaleFaces;
        public static readonly uint[] HairColors = CharacterOptionSpec.HairColors;
        public static readonly uint[] SkinColors = CharacterOptionSpec.SkinColors;

        public static CharacterOptionSet Default()
        {
            var set = new CharacterOptionSet();
            foreach (string name in CharacterOptionSpec.GenderNames) set.rows[Gender].Add(new CharacterChoice(name));
            void Sheets(int row, int[] sheets, string[] names, int gender)
            {
                for (int i = 0; i < sheets.Length; i++)
                    set.rows[row].Add(new CharacterChoice(names[i]) { sheet = sheets[i], gender = gender });
            }
            Sheets(Face, CharacterOptionSpec.MaleFaces, CharacterOptionSpec.MaleFaceNames, CharacterChoice.Male);
            Sheets(Face, CharacterOptionSpec.FemaleFaces, CharacterOptionSpec.FemaleFaceNames, CharacterChoice.Female);
            Sheets(Hair, CharacterOptionSpec.MaleHair, CharacterOptionSpec.MaleHairNames, CharacterChoice.Male);
            Sheets(Hair, CharacterOptionSpec.FemaleHair, CharacterOptionSpec.FemaleHairNames, CharacterChoice.Female);
            for (int i = 0; i < CharacterOptionSpec.SkinColors.Length; i++)
                set.rows[Skin].Add(i == 0
                    ? new CharacterChoice(CharacterOptionSpec.SkinColorNames[0], CharacterOptionSpec.SkinKeep) { swatch = CharacterOptionSpec.SkinKeepSwatch }
                    : new CharacterChoice(CharacterOptionSpec.SkinColorNames[i], CharacterOptionSpec.SkinColors[i]));
            for (int i = 0; i < CharacterOptionSpec.HairColors.Length; i++)
                set.rows[HairColor].Add(i == 0
                    ? new CharacterChoice(CharacterOptionSpec.HairColorNames[0], CharacterOptionSpec.HairKeep) { swatch = CharacterOptionSpec.HairKeepSwatch }
                    : new CharacterChoice(CharacterOptionSpec.HairColorNames[i], CharacterOptionSpec.HairColors[i]));
            for (int i = 0; i < CharacterOptionSpec.ElementNames.Length; i++) set.rows[Element].Add(new CharacterChoice(CharacterOptionSpec.ElementNames[i]));
            return set;
        }
    }
}
