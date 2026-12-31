using System.Collections.Generic;
using Games.Core.Map;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly Dictionary<string, (int type, uint id, string name, int x, int y)[]> MorePlaces = new Dictionary<string, (int, uint, string, int, int)[]>
        {
            {
                "M15", new[]
                {
                    (MapPlace.Vortex, 1000u, "Luyện Ngục 1", 241, 201), (MapPlace.Vortex, 1001u, "Luyện Ngục 2", 433, 201),
                    (MapPlace.Vortex, 1002u, "Luyện Ngục 3", 625, 201), (MapPlace.Vortex, 1003u, "Luyện Ngục 4", 881, 328),
                    (MapPlace.Vortex, 1006u, "Hang Bạch Hổ", 145, 457),
                    // Luyện Ngục 5, 6: cổng bản làm lại trên hai bệ trống (world.toml 100415, 100515; 12/12).
                    (MapPlace.Vortex, 1004u, "Luyện Ngục 5", 337, 457), (MapPlace.Vortex, 1005u, "Luyện Ngục 6", 529, 457),
                }
            },
            // Cổng ra của Luyện Ngục 5, 6 về M15 (world.toml 2122, 2223; game gốc đóng, bản làm lại mở 12/12).
            { "M22", new[] { (MapPlace.Vortex, 21u, "Cổng Luyện Ngục", 113, 232) } },
            { "M23", new[] { (MapPlace.Vortex, 22u, "Cổng Luyện Ngục", 113, 232) } },
            // Chiến Trường Tranh Bá: NPC rời 189 (world.toml, hình của Người Dẫn Đường 170 ở Đấu Trường).
            { "M32", new[] { (MapPlace.Npc, 189u, "Người Dẫn Đường", 96, 512) } },
            // Vạn Độc Trạch: NPC 190–194, chỗ chân như server gửi (world.toml x + 16, y + 32).
            {
                "M33", new[]
                {
                    (MapPlace.Npc, 190u, "Già Bản Mộc Thủy", 176, 768), (MapPlace.Npc, 191u, "Lang Y Tô Diệp", 688, 672),
                    (MapPlace.Npc, 192u, "Thủ Miếu Lão Xà", 2608, 704), (MapPlace.Npc, 193u, "Kiếm Khách Rừng Tre", 4400, 768),
                    (MapPlace.Npc, 194u, "Thủy Trại Chủ Hắc Ngạc", 4496, 768),
                }
            },
            // Bích Hải Đảo: NPC 195–199, chỗ chân như server gửi (world.toml x + 16, y + 32).
            {
                "M34", new[]
                {
                    (MapPlace.Npc, 195u, "Lão Ngư Ông Hải", 304, 768), (MapPlace.Npc, 196u, "Chị Lái Đò Sương", 1456, 800),
                    (MapPlace.Npc, 197u, "Bà Từ Lăng Ông", 3344, 704), (MapPlace.Npc, 198u, "Nữ Hiệp Sóng Bạc", 4400, 672),
                    (MapPlace.Npc, 199u, "Hải Khấu Râu Đỏ", 4496, 672),
                }
            },
        };

        // mobs=1: quái server gửi khi vào bản đồ (world.toml [[spawn]] của map đó), để xem chỗ đứng và hình trên map.
        static readonly Dictionary<string, MobInfo[]> MoreMobs = new Dictionary<string, MobInfo[]>
        {
            {
                "M33", new[]
                {
                    Mob(793, 339, "Độc Thiềm", 232, 4, 102440, 896, 672), Mob(794, 339, "Độc Thiềm", 232, 4, 102440, 480, 224),
                    Mob(795, 340, "Xích Hoàn Xà", 234, 1, 102450, 1280, 768), Mob(796, 340, "Xích Hoàn Xà", 234, 1, 102450, 1568, 768),
                    Mob(797, 341, "Ngạc Đầm Lầy", 236, 4, 102460, 1888, 832), Mob(798, 341, "Ngạc Đầm Lầy", 236, 4, 102460, 2176, 832),
                    Mob(799, 342, "Nấm Độc Yêu", 239, 2, 102470, 3168, 800), Mob(800, 342, "Nấm Độc Yêu", 239, 2, 102470, 3456, 800),
                    Mob(801, 343, "Độc Phong", 241, 2, 102480, 3968, 672), Mob(802, 343, "Độc Phong", 241, 2, 102480, 3776, 640),
                    Mob(803, 344, "Cổ Độc Sư", 244, 1, 102490, 2560, 416), Mob(804, 344, "Cổ Độc Sư", 244, 1, 102490, 2944, 224),
                    Mob(805, 345, "Nê Thủy Quái", 247, 4, 102500, 2016, 160), Mob(806, 345, "Nê Thủy Quái", 247, 4, 102500, 2304, 160),
                    Mob(807, 345, "Nê Thủy Quái", 247, 4, 102500, 2592, 160),
                    new MobInfo { Spawn = 820, MobId = 346, Name = "Vạn Độc Xà Vương", Level = 248, Element = 2, Sprite = 102510, Boss = true, X = 2336, Y = 160 },
                }
            },
            {
                "M34", new[]
                {
                    Mob(821, 349, "Hải Âu Tặc", 252, 2, 102520, 704, 704), Mob(822, 349, "Hải Âu Tặc", 252, 2, 102520, 992, 704),
                    Mob(823, 350, "Rái Cá Xiên Cá", 254, 4, 102530, 1984, 672), Mob(824, 350, "Rái Cá Xiên Cá", 254, 4, 102530, 2176, 672),
                    Mob(825, 351, "Bạch Tuộc Mực", 256, 4, 102540, 2656, 800), Mob(826, 351, "Bạch Tuộc Mực", 256, 4, 102540, 2944, 800),
                    Mob(827, 352, "Sứa Điện", 259, 2, 102550, 3904, 768), Mob(828, 352, "Sứa Điện", 259, 2, 102550, 4128, 768),
                    Mob(829, 353, "Cá Nóc Gai", 261, 1, 102560, 2624, 384), Mob(830, 353, "Cá Nóc Gai", 261, 1, 102560, 2752, 512),
                    Mob(831, 354, "Sa Ngư Đao Khách", 264, 1, 102570, 3648, 416), Mob(832, 354, "Sa Ngư Đao Khách", 264, 1, 102570, 4160, 608),
                    Mob(833, 355, "Dạ Xoa Long Cung", 267, 2, 102580, 2016, 160), Mob(834, 355, "Dạ Xoa Long Cung", 267, 2, 102580, 2304, 160),
                    Mob(835, 355, "Dạ Xoa Long Cung", 267, 2, 102580, 2592, 160),
                    new MobInfo { Spawn = 840, MobId = 356, Name = "Ngư Long Vương", Level = 268, Element = 4, Sprite = 102590, Boss = true, X = 2336, Y = 160 },
                }
            },
        };

        static MobInfo Mob(uint spawn, uint id, string name, int level, int element, int sprite, int x, int y) =>
            new MobInfo { Spawn = spawn, MobId = id, Name = name, Level = level, Element = element, Sprite = sprite, X = x, Y = y };

        static void AddMorePlaces(string code, MapData map)
        {
            if (!MorePlaces.TryGetValue(code, out var list)) return;
            foreach ((int type, uint id, string name, int x, int y) p in list) map.places.Add(new MapPlace { type = p.type, id = p.id, name = p.name, x = p.x, y = p.y });
        }

        static void MapExtras(WorldScreen screen, Dictionary<string, float> values)
        {
            if (values.TryGetValue("quest", out float quest))
                Games.Dev.MapPoses.QuestTarget(screen, (long)quest, values.TryGetValue("questticks", out float qt) ? (int)qt : 0);
            if (values.TryGetValue("ladcol", out float col) && values.TryGetValue("ladrow", out float row))
                Games.Dev.MapPoses.LadderPlayer(screen, (int)col, (int)row, values.TryGetValue("ladticks", out float lt) ? (int)lt : 0);
        }
    }
}
