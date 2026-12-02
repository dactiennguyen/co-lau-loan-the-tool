using System.Collections.Generic;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-players.md#bóng-chat-trên-bản-đồ
    sealed partial class MapView
    {
        ChatBubbleView _heroBubble;
        readonly Dictionary<int, ChatBubbleView> _playerBubbles = new Dictionary<int, ChatBubbleView>();
        int _heroClan;

        public const int HeroSpeaker = -1;

        public ChatBubbleView HeroBubble => _heroBubble;

        public bool Say(int player, string text)
        {
            ChatBubbleView v = Bubble(player);
            if (v == null) return false;
            v.Bubble.Say(text);
            return true;
        }

        ChatBubbleView Bubble(int player)
        {
            if (player == HeroSpeaker)
            {
                if (_heroBubble == null && _stage != null) _heroBubble = new ChatBubbleView(_stage, HudStageSpec.Scale);
                return _heroBubble;
            }
            if (_playerBubbles.TryGetValue(player, out ChatBubbleView v) && v.Root != null) return v;
            if (Players == null || !Players.Players.TryGetValue(player, out PlayerView p)) return null;
            v = new ChatBubbleView(p.Stage, HudStageSpec.Scale);
            _playerBubbles[player] = v;
            return v;
        }

        void TickBubbles()
        {
            _heroBubble?.Bubble.Tick();
            var gone = new List<int>();
            foreach (KeyValuePair<int, ChatBubbleView> kv in _playerBubbles)
            {
                if (kv.Value.Root == null) { gone.Add(kv.Key); continue; }
                kv.Value.Bubble.Tick();
            }
            foreach (int id in gone) _playerBubbles.Remove(id);
        }

        void PlaceBubbles()
        {
            if (_heroBubble != null && _hero != null)
                _heroBubble.Place(_hero.FrameCenterX, ChatBubbleView.AnchorAbove(_hero), ChatBubble.Variant(true, _heroClan, 0));
            foreach (KeyValuePair<int, ChatBubbleView> kv in _playerBubbles)
            {
                if (kv.Value.Root == null || Players == null || !Players.Players.TryGetValue(kv.Key, out PlayerView p) || p.Rig == null) continue;
                int clan = Roster?.Find(kv.Key)?.Look?.clan?.id ?? 0;
                kv.Value.Place(p.Rig.FrameCenterX, ChatBubbleView.AnchorAbove(p.Rig), ChatBubble.Variant(false, _heroClan, clan));
            }
        }
    }
}
