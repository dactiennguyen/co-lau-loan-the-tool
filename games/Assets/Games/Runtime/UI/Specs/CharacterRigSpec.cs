using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/character-sprites.md#công-thức-dựng-khung-sqci
    public static class CharacterRigSpec
    {
        public const string SheetsResource = "CharacterSheets";
        public const string FxArtResource = "CharacterFxArt";
        public const string ExtraArtResource = "CharacterExtraArt";

        public static readonly Vector2 BodyFoot = new Vector2(101, 164);
        public const int Stand = 0, Run = 1;

        public const int LayerCount = 5;
        public static readonly string[] LayerNames = { "Body", "Face", "Hair", "Clothing", "Weapon" };
        public const int WeaponSlot = 4;
        public const int HairChannel = 2;

        public const float SheetScale = 2;
        public const int MetaVersion = 3;
        public const int WeaponMetaOffset = 99;
        public const float SpritePixelsPerUnit = 100;
        public const int FxFrameKey = 1000;
        public const int MaxDecorTicks = 64;
        /// <summary>Số viền người (sét +19/+20) giữ lại, chung cho mọi nhân vật; đầy thì bỏ viền cũ nhất.</summary>
        public const int MaxOutlines = 512;

        public const string MaskProperty = "_MaskTex";
        public const string RampProperty = "_RampTex";
        // docs/app/texture-filter.md#ảnh-dựng-lúc-chạy
        public const FilterMode RampFilter = FilterMode.Point;
    }
}
