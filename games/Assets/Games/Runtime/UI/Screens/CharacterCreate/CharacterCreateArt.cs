using UnityEngine;

namespace Games.UI.Screens
{
    public sealed class CharacterCreateArt : ScriptableObject
    {
        [Header("Giao diện")]
        [Tooltip("Nền lobby0 (2100 × 1200), game kéo phủ cả stage")]
        public Sprite background;
        [Tooltip("Dải 18+ ui/x1/age_banner ở góc trên-trái")]
        public Sprite ageBanner;
        public Sprite panel;
        public Sprite close, input, button;
        [Tooltip("Mũi tên bộ chọn: dải ảnh động pointer_arrow (11 khung xếp dọc)")]
        public Sprite arrow;
        public Font buttonFont, bodyFont;

        [Header("Nhân vật")]
        [Tooltip("Bệ đá nhân vật đứng (unclassified/stone)")]
        public Sprite stone;
        [Tooltip("Vũ khí mặc định khi ô vũ khí trống: kiếm gỗ 89900, vẽ sau thân")]
        public Sprite weapon;
        public TextAsset weaponFrames;
        public Sprite body;
        public TextAsset bodyFrames;
        public Texture2D bodyMask;
        [Tooltip("Áo mặc định của nam khi ô áo trống: 79800")]
        public Sprite clothing;
        public TextAsset clothingFrames;
        [Tooltip("Áo mặc định của nữ khi ô áo trống: 79900 (yếm)")]
        public Sprite clothingFemale;
        public TextAsset clothingFemaleFrames;
        public Sprite[] hair, faces;
        public TextAsset[] hairFrames, faceFrames;
        public Texture2D[] hairMasks, faceMasks;
        [Tooltip("Games/UI Recolor: đổi màu tóc và da theo mặt nạ")]
        public Shader recolor;
    }
}
