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

        public static bool Mipmaps(string assetPath) =>
            assetPath.StartsWith(Root, StringComparison.Ordinal) &&
            MipmapFolders.Any(p => assetPath.Substring(Root.Length).StartsWith(p, StringComparison.Ordinal));
    }
}
