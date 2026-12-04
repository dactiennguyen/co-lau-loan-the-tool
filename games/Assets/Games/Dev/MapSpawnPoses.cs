using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Players;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
    public static class MapSpawnPoses
    {
        public static bool Ticks(WorldScreen screen, int ticks)
        {
            MapView view = screen.View;
            if (view?.Body == null) return false;
            screen.Unfollow();
            for (int i = 0; i < ticks; i++)
            {
                view.Move(PhysicsSpec.Tick, 0, 0, false, false);
                view.Follow();
            }
            view.Follow();
            return true;
        }

        public static GroundDrop DropNearHero(WorldScreen screen, int dx, int ticks, bool select, long ageMs = 0)
        {
            MapView view = screen.View;
            if (view?.Body == null) return null;
            int x = (int)(view.Body.X + dx), y = (int)view.Body.Y;
            GroundDrop d = view.AddDrop(new GroundDropRecord { Uid = "mock-drop-pose", ItemId = MockMapEventsSpec.DropItem, Seconds = MockMapEventsSpec.DropSeconds, X = x, Y = y }, 1, ageMs);
            if (select) view.SelectDrop(d);
            Ticks(screen, ticks);
            return d;
        }

        public static async Task<bool> Stage(WorldScreen screen, HudState state, CharacterRecord hero, string kind, Dictionary<string, float> keys)
        {
            int Key(string k, int fallback) => keys.TryGetValue(k, out float v) ? (int)v : fallback;
            screen.Unfollow();
            if (kind == "mock" && keys.TryGetValue("wing", out float wing) && wing == 0) MockWing.Undress(state, hero);
            if (screen.View == null) return false;
            screen.Enter(MapPacket.Write(screen.View.Map));
            MapView view = screen.View;
            if (view == null) return false;
            switch (kind)
            {
                case "spawn":
                case "mock":
                    Ticks(screen, Key("ticks", 0));
                    break;
                case "drop":
                    Ticks(screen, Key("settle", 40));
                    DropNearHero(screen, Key("dx", 60), Key("dropticks", 0), Key("select", 0) != 0, Key("age", 0));
                    break;
                case "pickup":
                {
                    Ticks(screen, Key("settle", 40));
                    GroundDrop d = DropNearHero(screen, Key("dx", 60), Key("dropticks", 20), true);
                    view.TapDrop(d);
                    break;
                }
                case "chat":
                {
                    Ticks(screen, Key("settle", 40));
                    view.Layout();
                    await Task.Delay(100);
                    view.Layout();
                    view.Say(MapView.HeroSpeaker, MockMapEventsSpec.HeroLine);
                    int first = Key("speaker", MockPlayersSpec.FirstId);
                    if (Key("clan", 0) != 0 && view.Roster?.Find(first) is MapPlayer p && p.Look != null)
                        p.Look.clan = new Games.Core.Common.ClanTag { id = hero?.clan?.id ?? 1, name = hero?.clan?.name ?? "" };
                    if (!view.Say(first, MockMapEventsSpec.OtherLine)) throw new InvalidOperationException("fix07 chat: không thấy người chơi " + first);
                    Ticks(screen, 1);
                    break;
                }
                default:
                    return false;
            }
            view.Layout();
            return true;
        }
    }
}
