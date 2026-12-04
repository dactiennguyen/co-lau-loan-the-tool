using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Specs;
using Games.Core.World;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    public sealed partial class WorldScreen
    {
        readonly List<GroundDropRecord> _pendingDrops = new List<GroundDropRecord>();
        readonly List<(int player, string text)> _chatLines = new List<(int player, string text)>();
        (int x, int y) _fightAt;
        GroundDrop _asking;

        void HookMapEvents()
        {
            _view.DropTapped += AskPickup;
            _view.DropGone += d => { if (d == _asking) { _asking = null; _hud.ClosePickup(); } };
            _view.GateEntered += EnterGate;
            foreach (GroundDropRecord r in _pendingDrops) _view.AddDrop(r, Random.value < 0.5f ? -1 : 1);
            _pendingDrops.Clear();
            SyncGround();
        }

        void AskPickup(GroundDrop drop)
        {
            _asking = drop;
            _hud.ShowPickup(new ItemStack { ItemId = drop.ItemId, Quantity = 1, Uid = drop.Uid }, () => Pick(drop));
        }

        void Pick(GroundDrop drop)
        {
            _asking = null;
            if (_view == null || drop == null || drop.Gone) return;
            // Online: món của server, chỉ mất khi server trả GroundRemove.
            if (_players != null)
            {
                PickOnline(drop);
                return;
            }
            if (MapEvents.Source != null && MapEvents.Source.Pick(_view.Map, drop.Uid)) _view.RemoveDrop(drop.Uid);
        }

        // docs/app/events/06-map-mobs.md#qua-cổng
        void EnterGate(MapPlace gate)
        {
            if (_remote != null)
            {
                EnterServerGate(gate);
                return;
            }
            MapData to = MapEvents.Source?.EnterGate(_view?.Map, gate);
            if (to == null) return;
            _view = null;
            Enter(MapPacket.Write(to));
        }

        void PollChat()
        {
            if (_view == null || MapEvents.Source == null || _players != null) return; // Online: chỉ người thật nói (tin server)
            _chatLines.Clear();
            MapEvents.Source.Chat(_view.Map, (long)(GameClock.UnscaledTimeAsDouble * DropSpec.MillisPerSecond), _chatLines);
            foreach ((int player, string text) in _chatLines) _view.Say(player, text);
        }
    }
}
