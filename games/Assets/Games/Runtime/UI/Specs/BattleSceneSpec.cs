using System.Linq;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/battle-screen.md#nền-theo-bản-đồ-remake
    /// <summary>
    /// Nền trận riêng từng bản đồ (remake, chủ game chọn 14/12; game gốc chỉ có nền thường và nền khán đài). Mỗi cảnh là một
    /// <c>BattleSceneArt</c> trong <see cref="ContentSpec.Folder"/>, tải sau như các bộ ảnh khác nhưng chỉ nạp cảnh của bản đồ đang đứng.
    /// </summary>
    public static class BattleSceneSpec
    {
        public const string Prefix = "BattleScene";

        public const string Village = Prefix + "Village", Coast = Prefix + "Coast", River = Prefix + "River", Lagoon = Prefix + "Lagoon",
            MoonLake = Prefix + "MoonLake", CloudPeaks = Prefix + "CloudPeaks", Waterfall = Prefix + "Waterfall", Camp = Prefix + "Camp",
            Stronghold = Prefix + "Stronghold", HeavenGate = Prefix + "HeavenGate", Highlands = Prefix + "Highlands", Snow = Prefix + "Snow",
            Volcano = Prefix + "Volcano", Hell = Prefix + "Hell", HellFire = Prefix + "HellFire", HellJade = Prefix + "HellJade",
            TigerLair = Prefix + "TigerLair", Arena = Prefix + "Arena", NinePeaks = Prefix + "NinePeaks", DarkLake = Prefix + "DarkLake",
            Swamp = Prefix + "Swamp";

        public static readonly string[] Addresses = new[]
        {
            Village, Coast, River, Lagoon, MoonLake, CloudPeaks, Waterfall, Camp, Stronghold, HeavenGate, Highlands, Snow, Volcano, Hell, HellFire,
            HellJade, TigerLair, Arena, NinePeaks, DarkLake, Swamp,
        }.Concat(Enumerable.Range(1, HudTrialsSpec.Tower.Floors).Select(ForTower)).ToArray();

        /// <summary>Căn phòng của một tầng tháp (trận Thập Nhị Ải), tầng từ 1.</summary>
        public static string ForTower(int floor) => Prefix + "Tower" + Mathf.Clamp(floor, 1, HudTrialsSpec.Tower.Floors);

        /// <summary>Cảnh trong hang, trong tháp: không nhuộm theo giờ (nhuộm đêm 0x4D619E lên ảnh vốn tối thì không còn thấy gì).</summary>
        static readonly string[] Untinted = { Hell, HellFire, HellJade, TigerLair };

        public static bool FollowsDayNight(string scene) => !Untinted.Contains(scene) && !scene.StartsWith(Prefix + "Tower", System.StringComparison.Ordinal);

        /// <summary>Màu thay nền khi cảnh nạp lỗi (màu đất tối, chữ và nhân vật vẫn rõ).</summary>
        public static readonly Color32 Missing = new Color32(0x3A, 0x4A, 0x3F, 0xFF);

        /// <summary>Cảnh của một bản đồ; bản đồ mới chưa khai cảnh (hay không biết, 0) thì dùng cảnh làng.</summary>
        public static string ForMap(int map) => map switch
        {
            3 or 34 => Coast, // Cổ Phong, Bích Hải Đảo
            4 or 25 => River, // Hồng Giang, Rìa Hồng Giang
            5 or 6 or 11 => Lagoon, // Lạc Cốc, Tân Trạch, Tiên Cốc
            7 => MoonLake, // Nguyệt Đàm
            8 or 13 => CloudPeaks, // Bạch Nham, Phong Nguyên
            9 or 12 => Waterfall, // Lam Lĩnh, Tam Khê
            10 => NinePeaks, // Cửu Phong
            14 => DarkLake, // Huyền Hồ
            15 or 18 or 19 or 20 or 21 => Hell, // Cổng Luyện Ngục, Luyện Ngục 1–4
            16 => HeavenGate, // Thiên Môn
            17 => Highlands, // Mẫu Sơn
            22 => HellFire, // Luyện Ngục 5
            23 => HellJade, // Luyện Ngục 6
            24 => TigerLair, // Hang Bạch Hổ
            26 => Camp, // Doanh Trại
            27 => Stronghold, // Sơn Trại
            29 or 32 => Arena, // Đấu Trường, Chiến Trường Tranh Bá
            30 => Snow, // Tuyết Lĩnh
            31 => Volcano, // Hỏa Diệm Sơn
            33 => Swamp, // Vạn Độc Trạch
            _ => Village, // M1 Làng Thanh Khê, M2 Trại Vân Sơn
        };
    }
}
