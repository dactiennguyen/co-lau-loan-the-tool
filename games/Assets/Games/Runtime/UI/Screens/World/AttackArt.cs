using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Ảnh của nút chém trên bản đồ (Resources/AttackArt.asset): dấu <c>iconfocus</c> (com.mh.q.sqh.q, tam giác đỏ viền vàng) vẽ trên nhãn con quái đang chọn (sqlp.I; docs/app/map-entities.md#quái).
    /// </summary>
    public sealed class AttackArt : ScriptableObject
    {
        public Sprite focus;

        /// <summary>
        /// Cỡ vẽ của iconfocus (đơn vị stage): ảnh 65 × 47 là bản ×2 như các ảnh unclassified/, nên 32,5 × 23,5. Ảnh điện thoại 30/11
        /// (captures/atk1-2026-11-30/s11.png) đo ~67 × 45 điểm ảnh = 31 × 21 đơn vị. Bảng ảnh sqh ghi iconfocus:18x13 (cỡ bản x1, không
        /// khớp ảnh đang vẽ). [Đo ảnh]
        /// </summary>
        public static readonly Vector2 FocusSize = new Vector2(32.5f, 23.5f);
        /// <summary>Khoảng từ đỉnh nhọn tới đỉnh hộp nhãn: s11 đo 19 điểm ảnh ≈ 9 đơn vị (dấu nhấp nhô, s0 là 17). [Đo ảnh, một thời điểm]</summary>
        public const float FocusGap = 9;

        static AttackArt loaded;
        public static AttackArt Load() => loaded != null ? loaded : loaded = Resources.Load<AttackArt>("AttackArt");
    }
}
