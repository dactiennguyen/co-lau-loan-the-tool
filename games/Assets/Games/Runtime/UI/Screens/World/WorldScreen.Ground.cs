using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-online
    /// <summary>
    /// Đồ trên đất chế độ Online: vẽ theo <see cref="RemotePlayers.Ground"/> (GroundList, GroundAdd, GroundRemove), nhặt bằng
    /// <see cref="RemotePlayers.PickUp"/>. Món chỉ mất khỏi bản đồ khi server gửi GroundRemove (nhặt được, hết hạn, người khác nhặt).
    /// </summary>
    sealed class WorldGround
    {
        /// <summary>Lúc client thấy món lần đầu (ms) và còn bao lâu nó giữ riêng cho người làm rơi lúc đó.</summary>
        readonly Dictionary<ulong, (long seenMs, uint protectMs)> _groundSeen = new Dictionary<ulong, (long, uint)>();
        /// <summary>
        /// Món client đã bỏ vì hết giờ (<see cref="GroundDrop.Expired"/>) mà server chưa gửi GroundRemove: Sync không vẽ lại (không thì
        /// hòm hiện lại với giờ mới ở lần GroundChanged kế tiếp). Bỏ khỏi đây khi món không còn trong danh sách của server.
        /// </summary>
        readonly HashSet<ulong> _expired = new HashSet<ulong>();
        readonly List<ulong> _gone = new List<ulong>();
        /// <summary>Màn bản đồ đã nghe <see cref="MapView.DropGone"/>.</summary>
        MapView _hooked;

        public WorldGround(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        static long GroundNowMs => (long)(GameClock.UnscaledTimeAsDouble * DropSpec.MillisPerSecond);

        /// <summary>Cho các món trên bản đồ khớp danh sách của server: thêm món mới, bỏ món server đã xoá.</summary>
        internal void Sync()
        {
            MapView view = Host._view;
            if (view == null || Host._players == null) return;
            if (view != _hooked)
            {
                _hooked = view;
                view.DropGone += OnDropGone;
            }
            IReadOnlyDictionary<ulong, GroundItemInfo> ground = Host._players.Ground;
            long now = GroundNowMs;
            var shown = new HashSet<string>();
            foreach (GroundDrop d in view.Drops) shown.Add(d.Uid);
            foreach (KeyValuePair<ulong, GroundItemInfo> e in ground)
            {
                GroundItemInfo it = e.Value;
                if (!_groundSeen.ContainsKey(e.Key)) _groundSeen[e.Key] = (now, it.ProtectMs);
                if (_expired.Contains(e.Key) || shown.Contains(ServerGround.Uid(e.Key))) continue;
                // Hướng ±1 ngẫu nhiên như sqir.a71 (sqtf.a(2)).
                view.AddDrop(ServerGround.Record(e.Key, it), Random.value < 0.5f ? -1 : 1);
            }
            foreach (GroundDrop d in view.Drops)
                if (ServerGround.TryId(d.Uid, out ulong id) && !ground.ContainsKey(id))
                    view.RemoveDrop(d.Uid);
            _gone.Clear();
            foreach (ulong id in _groundSeen.Keys)
                if (!ground.ContainsKey(id)) _gone.Add(id);
            foreach (ulong id in _gone) _groundSeen.Remove(id);
            _gone.Clear();
            foreach (ulong id in _expired)
                if (!ground.ContainsKey(id)) _gone.Add(id);
            foreach (ulong id in _gone) _expired.Remove(id);
        }

        /// <summary>Món của server hết giờ trên client: nhớ để Sync không vẽ lại cho tới khi server bỏ nó.</summary>
        void OnDropGone(GroundDrop d)
        {
            if (d.Expired && ServerGround.TryId(d.Uid, out ulong id)) _expired.Add(id);
        }

        /// <summary>Nhặt Online: gửi PickUp; món mất khi server trả GroundRemove. Trả false khi không phải món của server hay không gửi được.</summary>
        internal bool PickOnline(GroundDrop drop)
        {
            if (Host._players == null || !ServerGround.TryId(drop.Uid, out ulong id)) return false;
            return Host._players.PickUp(id);
        }

        /// <summary>ID nhân vật của mình (gói SelfId); 0 khi chưa nhận.</summary>
        ulong SelfId => Host._character?.SelfId ?? 0;

        /// <summary>Món trong danh sách của server; null khi Offline hay server đã bỏ món.</summary>
        GroundItemInfo Info(GroundDrop drop) =>
            Host._players != null && ServerGround.TryId(drop.Uid, out ulong id) && Host._players.Ground.TryGetValue(id, out GroundItemInfo it) ? it : null;

        /// <summary>Món do mình làm rơi (<see cref="ServerGround.DroppedBy"/>).</summary>
        internal bool IsMine(GroundDrop drop) => Info(drop) is GroundItemInfo it && ServerGround.DroppedBy(it.Owner, SelfId);

        /// <summary>Phẩm chất server gửi kèm món trên đất; <see cref="Quality.None"/> khi không biết.</summary>
        internal Quality QualityOf(GroundDrop drop) => Info(drop)?.Quality ?? Quality.None;

        /// <summary>Tự nhặt có nên thử món này (<see cref="ServerGround.MayAutoPick"/>); Offline luôn được. Chưa biết ID của mình thì cứ
        /// thử, server từ chối món của người khác.</summary>
        internal bool MayAutoPick(GroundDrop drop)
        {
            if (Host._players == null || SelfId == 0) return true;
            if (!ServerGround.TryId(drop.Uid, out ulong id) || !_groundSeen.TryGetValue(id, out var seen)) return true;
            return ServerGround.MayAutoPick(seen.protectMs, seen.seenMs, GroundNowMs, IsMine(drop));
        }
    }
}
