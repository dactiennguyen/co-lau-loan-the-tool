using Games.Core.Art;
using Games.Core.Map;
using Games.Core.Players;
using Games.UI.Screens;

namespace Games.Dev
{
    // docs/app/map-entities.md#npc-sqkv
    public static class MapPoses
    {
        public static bool QuestTarget(WorldScreen screen, long placeId, int ticks)
        {
            MapEntityLayer layer = screen.View?.Entities;
            if (layer == null) return false;
            layer.QuestTarget = placeId;
            for (int i = 0; i < ticks; i++) layer.Tick();
            screen.View.Layout();
            return true;
        }

        public static bool LadderPlayer(WorldScreen screen, int col, int row, int ticks)
        {
            MapView view = screen.View;
            if (view?.Players == null) return false;
            foreach (PlayerView v in view.Players.Players.Values)
            {
                long now = (long)(GameClock.UnscaledTimeAsDouble * 1000);
                float tile = MapSpec.ClientTile;
                int x = (int)((col * tile + (int)(tile - PhysicsSpec.Width) / 2) / MapSpec.ClientPerServer);
                int y = (int)((row * tile) / MapSpec.ClientPerServer);
                v.Push(new PlayerMove { Id = v.Id, X = x, Y = y, State = PlayerTrackSpec.LadderMove, FacingRight = true, TimeMs = now - MockPlayersSpec.MoveEveryMs * 10 });
                view.Players.StepPlayers(1 + ticks, now);
                view.Layout();
                return true;
            }
            return false;
        }
    }
}
