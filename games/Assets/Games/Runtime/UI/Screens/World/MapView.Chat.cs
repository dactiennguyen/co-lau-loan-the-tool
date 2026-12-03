using System.Collections.Generic;
using Games.Core.Net;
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

        internal ChatBubbleView PlayerBubble(int player) => _playerBubbles.TryGetValue(player, out ChatBubbleView v) ? v : null;

        public bool Say(int player, string text)
        {
            ChatBubbleView v = Bubble(player);
            if (v == null) return false;
            v.Bubble.Say(text);
            return true;
        }

        /// <summary>Người nói của một tin server cho bóng chat: chỉ kênh bản đồ (Lân cận); mã có trong người khác thì là người đó,
        /// không có mà tên trùng tên mình thì là mình (server gửi lại cho người gửi, gói Players không có chính mình); null: không bóng.</summary>
        internal static int? ChatSpeaker(ChatMessage m, IReadOnlyDictionary<ulong, PlayerInfo> others, string heroName)
        {
            if (m == null || m.Channel != ChatMessage.Map || m.From == 0) return null;
            if (others != null && others.ContainsKey(m.From)) return (int)m.From;
            if (!string.IsNullOrEmpty(heroName) && m.Name == heroName) return HeroSpeaker;
            return (int)m.From;
        }

        /// <summary>Online: tin chat server gửi tới lúc đang ở bản đồ → bóng trên đầu người nói (sqaf.run 0x24a2d1c → sqir.a(int,String)
        /// 0xf9d0c0). Trả true khi đã hiện bóng.</summary>
        internal static bool SayFromServer(MapView view, RemotePlayers players, string heroName, ChatMessage m)
        {
            if (view == null || players == null) return false;
            int? who = ChatSpeaker(m, players.Players, heroName);
            return who.HasValue && view.Say(who.Value, m.Text);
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
