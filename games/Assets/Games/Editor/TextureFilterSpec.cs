using System;
using System.Linq;
using UnityEngine;

namespace Games.EditorTools
{
    // docs/app/texture-filter.md#luật-nhập-ảnh-của-remake
    public static class TextureFilterSpec
    {
        public const string Root = "Assets/GameAssets/";

        public static readonly string[] PointFolders =
        {
            "characters/", "weapons/", "maps/", "unclassified/corner/", "unclassified/info/", "unclassified/play/", "ui/info/", "fonts/libgdx/",
        };

        public static readonly string[] LinearInPointFolders =
        {
            "characters/m", "characters/99099.", "maps/10052.", "maps/10053.", "maps/10054.", "maps/10056.",
            // cải trang của bản làm lại (16/12, khác gốc): màn 1080 phóng tấm 1,08 lần, lọc điểm nhân đôi hàng làm viền thành bậc
            "characters/140700.", "characters/140800.", "characters/140900.", "characters/141000.", "characters/141100.",
        };

        public static readonly string[] PointFiles =
        {
            "unclassified/magic_gate", "unclassified/fire_rage", "unclassified/fire_rage_ext", "unclassified/casting_ball", "unclassified/barrier",
            "unclassified/chess_piece_0", "unclassified/chess_piece_1", "unclassified/chess_piece_2", "unclassified/chess_piece_3",
            "unclassified/chess_piece_4", "unclassified/chess_piece_5", "unclassified/chess_piece_6", "unclassified/chess_piece_7",
            "unclassified/chess_piece_8", "unclassified/chess_crystal", "unclassified/star_blue", "unclassified/blood_throw",
            "unclassified/zoom_focus", "unclassified/font_black", "unclassified/font_caps", "unclassified/text_win", "unclassified/text_lose",
            "unclassified/blacksmith", "unclassified/blacksmith_effect", "unclassified/aura_1", "unclassified/aura_2", "unclassified/aura_3",
            "unclassified/mini_explosion_fire", "unclassified/mini_explosion_fire_b", "unclassified/mini_explosion_fire_p",
            "unclassified/broken_heart", "unclassified/slotlock", "unclassified/gate", "unclassified/_corner", "unclassified/monster",
            "unclassified/zap", "unclassified/ice", "unclassified/chess_focus_1", "unclassified/crystal_blue", "unclassified/notifygtmicon",
            "unclassified/tab", "unclassified/notificationnewsicon", "unclassified/questnotifyicon", "unclassified/focustab",
            "unclassified/push", "unclassified/avatardownloadscreen", "unclassified/200000", "skills/skill_icons_legacy", "skills/skill_stat_updown",
            "fonts/font_version",
        };

        public static readonly string[] MipmapFolders = { "fonts/msdf/" };

        public static FilterMode Filter(string assetPath)
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return FilterMode.Bilinear;
            string rel = assetPath.Substring(Root.Length);
            if (LinearInPointFolders.Any(p => rel.StartsWith(p, StringComparison.Ordinal))) return FilterMode.Bilinear;
            if (PointFolders.Any(p => rel.StartsWith(p, StringComparison.Ordinal))) return FilterMode.Point;
            int dot = rel.LastIndexOf('.');
            string name = dot > 0 ? rel.Substring(0, dot) : rel;
            return PointFiles.Contains(name) ? FilterMode.Point : FilterMode.Bilinear;
        }

        /// <summary>
        /// Tấm nhân vật không nén GPU (RGBA32 mọi nền tảng): đồ cấp 151 vẽ mới có nhiều chi tiết nhỏ trong mỗi ô 4×4, ASTC 4×4 chỉ giữ
        /// khoảng hai màu mỗi ô nên làm nhoè nét trên điện thoại (lệch màu mỗi ô 14–25 so với 7–8 của đồ gốc, docs/app/texture-filter.md).
        /// Gồm 6 vũ khí 151 và nón, áo nam nữ của 6 bộ 151; giày, nhẫn, dây chuyền không có tấm.
        /// </summary>
        public static readonly string[] UncompressedFiles =
        {
            "characters/88900", "characters/89400", "characters/89500", "characters/89600", "characters/89700", "characters/89800",
            "characters/94400", "characters/94700", "characters/94800", "characters/94900", "characters/95000", "characters/95100",
            "characters/98400", "characters/98700", "characters/98800", "characters/98900", "characters/99100", "characters/99200",
            "characters/74400", "characters/74700", "characters/74800", "characters/74900", "characters/75000", "characters/75200",
            "characters/78400", "characters/78700", "characters/78800", "characters/78900", "characters/79000", "characters/79100",
            // cải trang của bản làm lại (13/12): tấm cả người, nén ASTC làm nhoè viền
            "characters/140700", "characters/140800", "characters/140900", "characters/141000", "characters/141100",
        };

        public static bool Uncompressed(string assetPath)
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return false;
            string rel = assetPath.Substring(Root.Length);
            int dot = rel.LastIndexOf('.');
            return UncompressedFiles.Contains(dot > 0 ? rel.Substring(0, dot) : rel);
        }

        public static bool Mipmaps(string assetPath) =>
            assetPath.StartsWith(Root, StringComparison.Ordinal) &&
            MipmapFolders.Any(p => assetPath.Substring(Root.Length).StartsWith(p, StringComparison.Ordinal));
    }
}
