using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Map;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-trên-bản-đồ
    /// <summary>Đồ rơi (hỏi nhặt, nhặt), qua cổng và chat giả trên bản đồ.</summary>
    sealed class WorldMapEvents
    {
        readonly List<GroundDropRecord> _pendingDrops = new List<GroundDropRecord>();
        readonly List<(int player, string text)> _chatLines = new List<(int player, string text)>();
        GroundDrop _asking;
        /// <summary>Cảnh đã nghe sự kiện hòm và cổng: cảnh dùng lại sau trận thì không nghe thêm lần nữa.</summary>
        MapView _hooked;

        public WorldMapEvents(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        /// <summary>Đồ rơi giả của trận vừa xong (Offline), thả lên bản đồ lúc mở lại.</summary>
        internal List<GroundDropRecord> PendingDrops => _pendingDrops;

        internal void Hook()
        {
            MapView view = Host._view;
            if (view != _hooked)
            {
                _hooked = view;
                view.DropTapped += AskPickup;
                view.DropGone += d => { if (d == _asking) { _asking = null; Host._hud.ClosePickup(); } };
                view.GateEntered += EnterGate;
            }
            foreach (GroundDropRecord r in _pendingDrops) view.AddDrop(r, Random.value < 0.5f ? -1 : 1);
            _pendingDrops.Clear();
            Host.SyncGround();
        }

        void AskPickup(GroundDrop drop)
        {
            _asking = drop;
            Host._hud.ShowPickup(new ItemStack { ItemId = drop.ItemId, Quantity = 1, Uid = drop.Uid }, () =>
            {
                _asking = null;
                Pick(drop);
            });
        }

        /// <summary>Trả true khi đã nhặt (Offline) hay đã gửi lời xin nhặt (Online).</summary>
        internal bool Pick(GroundDrop drop)
        {
            if (Host._view == null || drop == null || drop.Gone) return false;
            // Online: món của server, chỉ mất khi server trả GroundRemove.
            if (Host._players != null) return Host.PickOnline(drop);
            IMapEventSource events = Host.MapEventSource;
            if (events == null || !events.Pick(Host._view.Map, drop.Uid)) return false;
            Host._view.RemoveDrop(drop.Uid);
            return true;
        }

        // docs/app/events/06-map-mobs.md#qua-cổng
        void EnterGate(MapPlace gate)
        {
            if (Host._remote != null)
            {
                Host.EnterServerGate(gate);
                return;
            }
            MapData to = Host.MapEventSource?.EnterGate(Host._view?.Map, gate);
            if (to == null) return;
            Host.TravelTo(MapPacket.Write(to));
        }

        internal void PollChat()
        {
            IMapEventSource events = Host.MapEventSource;
            if (Host._view == null || events == null || Host._players != null) return; // Online: chỉ người thật nói (tin server)
            _chatLines.Clear();
            events.Chat(Host._view.Map, (long)(GameClock.UnscaledTimeAsDouble * DropSpec.MillisPerSecond), _chatLines);
            foreach ((int player, string text) in _chatLines) Host._view.Say(player, text);
        }
    }
}
