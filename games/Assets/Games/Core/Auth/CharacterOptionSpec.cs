using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Auth
{
    // docs/app/character-creation-options.md
    public static class CharacterOptionSpec
    {
        public static readonly IReadOnlyList<string> Titles = new TextList(
            "character.option.title.gender", "character.option.title.face", "character.option.title.hair",
            "character.option.title.skin", "character.option.title.hair_color", "character.option.title.element");

        public static readonly IReadOnlyList<int> ElementIds = new int[] { 1, 2, 4 };
        public static readonly IReadOnlyList<string> ElementNames = new TextList(
            "common.element.fire", "common.element.thunder", "common.element.water");
        public static readonly IReadOnlyList<string> GenderNames = new TextList(
            "character.option.gender.male", "character.option.gender.female");

        public static readonly IReadOnlyList<uint> HairKeep =
            new uint[] { 0xFF525252, 0xFFBFBFBF, 0xFFFFFFFF, 0xFFA8A8A8, 0xFFBDC3FF, 0xFF3A3B59, 0xFF262640, 0xFF56566C, 0xFF77778D };
        public static readonly IReadOnlyList<uint> SkinKeep = new uint[] { 0xFFF2F2F2, 0xFFFED3BA, 0xFF963903, 0xFFFB650E, 0xFFFC9255 };
        public const uint HairKeepSwatch = 0xFF4E4C63;
        public const uint SkinKeepSwatch = 0xFFFFCCB1;

        public static readonly IReadOnlyList<int> MaleHair = new int[] { 50100, 50400, 50500 }, FemaleHair = new int[] { 50000, 50200, 50300 };
        public static readonly IReadOnlyList<int> MaleFaces = new int[] { 60300, 60400, 60500, 60600, 60700 }, FemaleFaces = new int[] { 60000, 60100, 60200, 60800, 60900 };
        public static readonly IReadOnlyList<string> MaleHairNames = new TextList(
            "character.option.hair.ngo", "character.option.hair.nhim", "character.option.hair.thu_sinh");
        public static readonly IReadOnlyList<string> FemaleHairNames = new TextList(
            "character.option.hair.duoi_ga", "character.option.hair.ngan", "character.option.hair.bui");
        public static readonly IReadOnlyList<string> MaleFaceNames = new TextList(
            "character.option.face.khoi_ngo", "character.option.face.vui_ve", "character.option.face.chat_phac",
            "character.option.face.da_nghi", "character.option.face.kien_dinh");
        public static readonly IReadOnlyList<string> FemaleFaceNames = new TextList(
            "character.option.face.de_thuong", "character.option.face.chat_phac", "character.option.face.vui_ve",
            "character.option.face.kien_dinh", "character.option.face.ngay_tho");

        public static readonly IReadOnlyList<string> HairColorNames =
        new TextList(
            "character.option.hair_color.den", "character.option.hair_color.bac", "character.option.hair_color.xam",
            "character.option.hair_color.do", "character.option.hair_color.cam", "character.option.hair_color.vang",
            "character.option.hair_color.hong", "character.option.hair_color.nau", "character.option.hair_color.xanh_duong",
            "character.option.hair_color.xanh_da_troi", "character.option.hair_color.xanh_xam",
            "character.option.hair_color.xanh_ngoc_lam", "character.option.hair_color.xanh_la",
            "character.option.hair_color.xanh_neon", "character.option.hair_color.tim");
        public static readonly IReadOnlyList<string> SkinColorNames = new TextList(
            "character.option.skin_color.vang", "character.option.skin_color.trang", "character.option.skin_color.den",
            "character.option.skin_color.tai", "character.option.skin_color.do");

        public static readonly IReadOnlyList<uint> HairColors =
        new uint[] {
            0, 0xFFD1F9FF, 0xFF82817E, 0xFFCA1C19, 0xFFD35616, 0xFFD8CE27, 0xFFEA2783, 0xFF7D2909,
            0xFF335AA3, 0xFF49D2FF, 0xFF355C52, 0xFF3BB4B2, 0xFF278821, 0xFF43D540, 0xFFB934B7,
        };
        public static readonly IReadOnlyList<uint> SkinColors = new uint[] { 0, 0xFFFFE9D4, 0xFFA27A4B, 0xFFE2E1E6, 0xFFFF925C };
    }
}
