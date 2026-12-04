using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using UnityEngine;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#đồ-rơi-online
    /// <summary>
    /// Đồ trên đất chế độ Online: vẽ theo <see cref="RemotePlayers.Ground"/> (GroundList, GroundAdd, GroundRemove), nhặt bằng
    /// <see cref="RemotePlayers.PickUp"/>. Món chỉ mất khỏi bản đồ khi server gửi GroundRemove (nhặt được, hết hạn, người khác nhặt).
    /// </summary>
    public sealed partial class WorldScreen
    {
        /// <summary>Lúc client thấy món lần đầu (ms) và còn bao lâu nó giữ riêng cho người làm rơi lúc đó.</summary>
        readonly Dictionary<ulong, (long seenMs, uint protectMs)> _groundSeen = new Dictionary<ulong, (long, uint)>();
        /// <summary>Các món đã nằm trên đất lúc mình vào trận: món giữ riêng không có ở đây là đồ trận mình vừa rơi.</summary>
        readonly HashSet<ulong> _groundBeforeFight = new HashSet<ulong>();

        static long GroundNowMs => (long)(GameClock.UnscaledTimeAsDouble * DropSpec.MillisPerSecond);

        /// <summary>Cho các món trên bản đồ khớp danh sách của server: thêm món mới, bỏ món server đã xoá.</summary>
        void SyncGround()
        {
            if (_view == null || _players == null) return;
            IReadOnlyDictionary<ulong, GroundItemInfo> ground = _players.Ground;
            long now = GroundNowMs;
            var shown = new HashSet<string>();
            foreach (GroundDrop d in _view.Drops) shown.Add(d.Uid);
            foreach (KeyValuePair<ulong, GroundItemInfo> e in ground)
            {
                GroundItemInfo it = e.Value;
                if (!_groundSeen.ContainsKey(e.Key)) _groundSeen[e.Key] = (now, it.ProtectMs);
                if (shown.Contains(ServerGround.Uid(e.Key))) continue;
                // Hướng ±1 ngẫu nhiên như sqir.a71 (sqtf.a(2)).
                _view.AddDrop(ServerGround.Record(e.Key, it), Random.value < 0.5f ? -1 : 1);
            }
            foreach (GroundDrop d in _view.Drops)
                if (ServerGround.TryId(d.Uid, out ulong id) && !ground.ContainsKey(id))
                    _view.RemoveDrop(d.Uid);
            var gone = new List<ulong>();
            foreach (ulong id in _groundSeen.Keys)
                if (!ground.ContainsKey(id)) gone.Add(id);
            foreach (ulong id in gone) _groundSeen.Remove(id);
        }

        /// <summary>Nhặt Online: gửi PickUp; món mất khi server trả GroundRemove. Trả false khi không phải món của server.</summary>
        bool PickOnline(GroundDrop drop)
        {
            if (_players == null || !ServerGround.TryId(drop.Uid, out ulong id)) return false;
            _players.PickUp(id);
            return true;
        }

        void RememberGroundBeforeFight()
        {
            _groundBeforeFight.Clear();
            if (_players != null)
                foreach (ulong id in _players.Ground.Keys) _groundBeforeFight.Add(id);
        }

        /// <summary>Tự nhặt có nên thử món này (<see cref="ServerGround.MayAutoPick"/>); Offline luôn được.</summary>
        bool MayAutoPick(GroundDrop drop)
        {
            if (_players == null || !ServerGround.TryId(drop.Uid, out ulong id) || !_groundSeen.TryGetValue(id, out var seen)) return true;
            return ServerGround.MayAutoPick(seen.protectMs, seen.seenMs, GroundNowMs, _groundBeforeFight.Contains(id));
        }
    }
}
