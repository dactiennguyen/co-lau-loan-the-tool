using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hình của màn tạo nhân vật. Mỗi lớp nhân vật là một tấm ảnh kèm file <c>.meta</c> (toạ độ khung, có cả số tấm) và
    /// có thể kèm mặt nạ đổi màu <c>mN.png</c> (docs/app/character-sprites.md). Mảng .meta và mặt nạ cùng thứ tự với mảng tấm;
    /// tóc và mặt gồm cả hai giới, màn chọn tấm theo số tấm của lựa chọn.
    /// </summary>
    public sealed class CharacterCreateArt : ScriptableObject
    {
        [Header("Giao diện")]
        [Tooltip("Nền lobby0 (2100 × 1200), game kéo phủ cả stage")]
        public Sprite background;
        [Tooltip("Dải 18+ ui/x1/age_banner ở góc trên-trái")]
        public Sprite ageBanner;
        /// <summary>Khung có thanh tiêu đề xanh (ui/x1/panel_dialog_white).</summary>
        public Sprite panel;
        public Sprite close, input, button;
        [Tooltip("Mũi tên bộ chọn: dải ảnh động pointer_arrow (11 khung xếp dọc)")]
        public Sprite arrow;
        public Font buttonFont, bodyFont;

        [Header("Nhân vật")]
        [Tooltip("Bệ đá nhân vật đứng (unclassified/stone)")]
        public Sprite stone;
        // Nhân vật mới không mặc gì (ô mũ, áo, vũ khí đều 0 ở người chơi cấp 1–4, bản ghi s2c/1167); khi ô trống game
        // vẽ đồ mặc định, không phải vật phẩm: áo nam 79800 (áo xanh lá, quần nâu), áo nữ 79900 (yếm cam, quần đen),
        // kiếm gỗ 89900 cho cả hai (docs/app/character-sprites.md#đồ-mặc-định).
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
