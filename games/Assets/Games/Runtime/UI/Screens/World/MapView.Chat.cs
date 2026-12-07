using System.Collections.Generic;
using Games.Core.Chat;
using Games.Core.Players;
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

        public const int HeroSpeaker = ChatMessage.HeroSpeaker;

        public ChatBubbleView HeroBubble => _heroBubble;

        internal ChatBubbleView PlayerBubble(int player) => _playerBubbles.TryGetValue(player, out ChatBubbleView v) ? v : null;

        public bool Say(int player, string text)
        {
            ChatBubbleView v = Bubble(player);
            if (v == null) return false;
            v.Bubble.Say(text);
            PetHearsChat(player);
            return true;
        }

        /// <summary>Người nói của một tin server cho bóng chat; luật ở <see cref="ChatMessage.Speaker"/> (Core, để test Net chạy
        /// được ngoài Unity).</summary>
        internal static int? ChatSpeaker(ChatMessage m, IReadOnlyDictionary<ulong, PlayerInfo> others, string heroName) =>
            ChatMessage.Speaker(m, others, heroName);

        /// <summary>Online: tin chat server gửi tới lúc đang ở bản đồ → bóng trên đầu người nói (sqaf.run 0x24a2d1c → sqir.a(int,String)
        /// 0xf9d0c0). Trả true khi đã hiện bóng.</summary>
        internal static bool SayFromServer(MapView view, RemotePlayers players, string heroName, ChatMessage m)
        {
            if (view == null || players == null) return false;
            int? who = ChatSpeaker(m, players.Players, heroName);
            return who.HasValue && view.Say(who.Value, m.Text);
        }

        /// <summary>Bỏ bóng chat đang hiện trên đầu người chơi <paramref name="player"/> (vừa bị chặn chat).</summary>
        public void Hush(int player)
        {
            if (!_playerBubbles.TryGetValue(player, out ChatBubbleView v)) return;
            _playerBubbles.Remove(player);
            if (v.Root != null) UnityEngine.Object.Destroy(v.Root.gameObject);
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
