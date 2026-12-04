using System;
using System.Collections.Generic;
using Games.Core.World;
using UnityEngine;

namespace Games.Dev
{
    // docs/app/map-entities.md#đồ-rơi-trong-bản-offline
    public sealed class MockMapEvents : IMapEventSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.MapEvents = new MockMapEvents();

        public static bool Talk = true;
        public static Func<MapData> GateTarget = OfflineMap;

        int _drops;
        long _lastChat = long.MinValue;
        int _line;

        static MapData OfflineMap() =>
            Resources.Load<TextAsset>(Games.UI.Specs.WorldScreenSpec.OfflineMap) is TextAsset t ? MapPacket.Read(t.bytes) : null;

        public MapData EnterGate(MapData from, MapPlace gate)
        {
            if (from == null || gate == null) return null;
            MapData to = GateTarget?.Invoke();
            if (to == null) return null;
            to.x = MockMapEventsSpec.GateSpawnX;
            to.y = MockMapEventsSpec.GateSpawnY;
            return to;
        }

        public void AfterFight(MapData map, int x, int y, List<GroundDropRecord> drops)
        {
            if (map == null || drops == null) return;
            _drops++;
            drops.Add(new GroundDropRecord { Uid = "mock-drop-" + _drops, ItemId = MockMapEventsSpec.DropItem, Seconds = MockMapEventsSpec.DropSeconds, X = x, Y = y });
        }

        public bool Pick(MapData map, string uid) => !string.IsNullOrEmpty(uid);

        public void Chat(MapData map, long nowMs, List<(int player, string text)> lines)
        {
            if (!Talk || MockPlayers.Count <= 0 || lines == null) return;
            if (_lastChat == long.MinValue) { _lastChat = nowMs; return; }
            if (nowMs - _lastChat < MockMapEventsSpec.ChatEveryMs) return;
            _lastChat = nowMs;
            int who = _line % Math.Min(MockPlayers.Count, MockPlayersSpec.Names.Length);
            lines.Add((MockPlayersSpec.FirstId + who, MockMapEventsSpec.Lines[_line % MockMapEventsSpec.Lines.Length]));
            _line++;
        }
    }
}
