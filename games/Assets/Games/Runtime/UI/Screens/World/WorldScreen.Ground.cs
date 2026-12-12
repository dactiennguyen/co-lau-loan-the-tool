using System.Collections.Generic;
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
        /// <summary>Các món đã nằm trên đất lúc mình vào trận: món giữ riêng không có ở đây là đồ trận mình vừa rơi.</summary>
        readonly HashSet<ulong> _groundBeforeFight = new HashSet<ulong>();
        /// <summary>Mã người làm rơi của mình (<see cref="ServerGround.SoleOwner"/>), học được cho nhân vật <see cref="_selfName"/>; 0: chưa biết.</summary>
        ulong _selfOwner;
        string _selfName;
        /// <summary>Chỗ mình đứng lúc vào trận (đơn vị server), ở bản đồ và khu nào; null: chưa vào trận nào.</summary>
        (int x, int y, int map, int zone)? _fightSpot;
        /// <summary>Trận gần nhất thua (thua thì không rơi đồ, không học mã từ đồ quanh chỗ đánh).</summary>
        bool _fightLost;
        /// <summary>Đếm số trận đã vào; mã người làm rơi khác mã đã biết phải thấy ở hai trận khác nhau mới đổi.</summary>
        int _fight;
        ulong _candidate;
        int _candidateFight = -1;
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

        /// <summary>Nhặt Online: gửi PickUp; món mất khi server trả GroundRemove. Trả false khi không phải món của server.</summary>
        internal bool PickOnline(GroundDrop drop)
        {
            if (Host._players == null || !ServerGround.TryId(drop.Uid, out ulong id)) return false;
            Host._players.PickUp(id);
            return true;
        }

        /// <summary>Lúc vào trận: các món đang trên đất, và chỗ mình đứng (đơn vị server, như Move vừa gửi) là nơi server sẽ thả đồ
        /// trận này.</summary>
        internal void RememberBeforeFight()
        {
            _groundBeforeFight.Clear();
            if (Host._players != null)
                foreach (ulong id in Host._players.Ground.Keys) _groundBeforeFight.Add(id);
            _fight++;
            _fightLost = false;
            _fightSpot = Host._view?.Map != null
                ? (RemoteWorld.ToServer(Host._view.Feet.x), RemoteWorld.ToServer(Host._view.Feet.y), Host._view.Map.id, Zone)
                : ((int, int, int, int)?)null;
        }

        /// <summary>Ra khỏi trận: thua thì trận không rơi đồ.</summary>
        internal void RememberFightResult(bool lost) => _fightLost = lost;

        int Zone => Host._hud != null ? Host._hud.State.Zone.Current : 0;

        /// <summary>Tự nhặt có nên thử món này (<see cref="ServerGround.MayAutoPick"/>); Offline luôn được.</summary>
        internal bool MayAutoPick(GroundDrop drop)
        {
            if (Host._players == null || !ServerGround.TryId(drop.Uid, out ulong id) || !_groundSeen.TryGetValue(id, out var seen)) return true;
            bool mine = Host._players.Ground.TryGetValue(id, out GroundItemInfo it) && IsSelf(it.Owner);
            return ServerGround.MayAutoPick(seen.protectMs, seen.seenMs, GroundNowMs, _groundBeforeFight.Contains(id), mine);
        }

        string SelfName => Host.Game?.Character?.name;

        bool IsSelf(ulong owner) => _selfOwner != 0 && owner == _selfOwner && _selfName == SelfName;

        /// <summary>Món mới rơi (không có lúc vào trận), còn giữ riêng, nằm ở chỗ server thả đồ trận mình (<see cref="ServerGround.AtFightSpot"/>).</summary>
        bool FightDrop(GroundDrop d, out GroundItemInfo it)
        {
            it = null;
            // Đổi bản đồ hay khu sau trận thì chỗ đánh cũ không còn nghĩa.
            return Host._players != null && _fightSpot is (int x, int y, int map, int zone) && Host._view?.Map != null && Host._view.Map.id == map
                && Zone == zone && ServerGround.TryId(d.Uid, out ulong id) && !_groundBeforeFight.Contains(id)
                && Host._players.Ground.TryGetValue(id, out it) && it.ProtectMs > 0 && ServerGround.AtFightSpot(it, x, y);
        }

        /// <summary>Đồ trận mình vừa đánh (<see cref="FightDrop"/>; đã biết mã của mình thì người làm rơi phải là mình): tự nhặt lấy bất
        /// kể khoảng cách. Trận thua không rơi đồ: không có món nào là của trận mình.</summary>
        internal bool FromMyFight(GroundDrop d) => !_fightLost && FightDrop(d, out GroundItemInfo it) && (_selfOwner == 0 || _selfName != SelfName || IsSelf(it.Owner));

        /// <summary>Sau trận thắng: đồ trận mình (<see cref="FightDrop"/>) cho biết mã người làm rơi của mình
        /// (<see cref="ServerGround.SoleOwner"/>). Trận mình có thể không rơi gì mà đồ người khác lại rơi quanh chỗ đánh, nên mã khác mã đã
        /// biết phải thấy ở hai trận khác nhau mới đổi. Trả true khi đã xét xong trận này (thua, hay đã thấy một mã); false khi chưa có
        /// món nào (rương về muộn): gọi lại tick sau.</summary>
        internal bool LearnSelf()
        {
            if (_fightLost) return true;
            if (Host._view == null) return false;
            var owners = new List<ulong>();
            foreach (GroundDrop d in Host._view.Drops)
                if (!d.Gone && FightDrop(d, out GroundItemInfo it)) owners.Add(it.Owner);
            ulong owner = ServerGround.SoleOwner(owners);
            if (owner == 0) return false;
            bool known = _selfOwner != 0 && _selfName == SelfName;
            if (known && owner != _selfOwner && !(owner == _candidate && _candidateFight != _fight))
            {
                _candidate = owner;
                _candidateFight = _fight;
                return true;
            }
            _selfOwner = owner;
            _selfName = SelfName;
            _candidate = 0;
            _candidateFight = -1;
            return true;
        }
    }
}
