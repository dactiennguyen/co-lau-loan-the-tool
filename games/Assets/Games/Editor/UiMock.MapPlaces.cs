using System.Collections.Generic;
using Games.Core.World;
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
                }
            },
        };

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
