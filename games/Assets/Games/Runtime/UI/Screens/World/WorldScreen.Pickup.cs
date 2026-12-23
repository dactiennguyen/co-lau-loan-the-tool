using System;
using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Snow;
using UnityEngine;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.UI.Screens
{
    // docs/app/map-entities.md#tự-nhặt-sau-trận
    /// <summary>
    /// Tự nhặt rương sau trận của mình (Cài đặt › NHẶT ĐỒ), phần thêm của bản làm lại: chạy theo trận, không theo tự động, nên tự động
    /// đang chạy, tạm dừng, vừa dừng hay chưa bật đều nhặt như nhau. <see cref="WorldAuto"/> chờ <see cref="Tick"/> xong mới đi tiếp.
    /// </summary>
    sealed class WorldPickup
    {
        /// <summary>Một lần xin nhặt: lúc nào, và số ô túi còn trống ít nhất từ lúc đó.</summary>
        struct Asked
        {
            public long AtMs;
            public int FreeSlots;
        }

        /// <summary>Rương đã xin nhặt mà còn nằm trên đất. Server từ chối (túi đầy, quá trần tiền) thì không xin lại cho tới khi túi rộng ra.</summary>
        readonly Dictionary<string, Asked> _asked = new Dictionary<string, Asked>();
        /// <summary>Lúc ra trận, vào lại game hay xin nhặt gần nhất; −1: không nhặt.</summary>
        long _since = -1;

        public WorldPickup(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        /// <summary>Vừa ra khỏi trận của mình (không phải xem).</summary>
        internal void BattleLeft(long now) => _since = now;

        /// <summary>Vừa tự nối lại và vào lại bản đồ: rương của mình có thể còn trên đất, và lần xin trước lúc đứt có thể chưa tới server.</summary>
        internal void Rejoined(long now)
        {
            _asked.Clear();
            _since = now;
        }

        /// <summary>Một tick: xin nhặt tối đa một rương; thôi sau <see cref="FarmLoop.PickMs"/> không có rương nào để nhặt (rương về muộn).
        /// True khi còn việc: vừa xin nhặt, hay đang chờ server trả lời.</summary>
        internal bool Tick(long now)
        {
            // Đang vào trận mới: server từ chối nhặt trong trận; ra trận đó sẽ nhặt tiếp.
            if (_since < 0 || Host._view == null || Host.Transition != null || Host._view.Fighting >= 0) return false;
            AutoState auto = Host._hud.State.Auto;
            if (auto.PickChest)
            {
                IReadOnlyList<GroundDrop> drops = Host._view.Drops;
                int free = FreeSlots;
                Forget(drops);
                if (AskNext(drops, auto, free, now))
                {
                    _since = now;
                    return true;
                }
                // Túi đầy thì rương còn lại là rương bị từ chối: không chờ.
                if (free > 0 && Waiting(now)) return true;
            }
            if (now - _since >= FarmLoop.PickMs) _since = -1;
            return false;
        }

        /// <summary>Rương của mình ở bất kỳ đâu trên bản đồ (server cho nhặt ở đâu cũng được; trận rơi nhiều món, đứng lơ lửng lúc thách
        /// đấu), rương khác thì trong tầm quanh chân; chỉ các món Cài đặt › NHẶT ĐỒ cho nhặt (<see cref="Wanted"/>).</summary>
        bool AskNext(IReadOnlyList<GroundDrop> drops, AutoState auto, int free, long now)
        {
            foreach (GroundDrop d in drops)
            {
                if (d.Gone || !Wanted(d, auto)) continue;
                if (!InRange(d) && !Host.IsMyDrop(d)) continue;
                if (!Host.MayAutoPick(d) || Refused(d.Uid, free)) continue;
                if (!Host.Pick(d)) return false;
                _asked[d.Uid] = new Asked { AtMs = now, FreeSlots = free };
                return true;
            }
            return false;
        }

        /// <summary>Loại đang tích, và với trang bị thì cả phẩm chất và giới (đồ nam, đồ nữ) đang tích. Nguyên liệu của sự kiện đang mở
        /// thì luôn nhặt (<see cref="SnowBoard.Collects"/>).</summary>
        bool Wanted(GroundDrop d, AutoState auto)
        {
            if (SnowBoard.Collects(Host.SnowNow, ServerItemIds.ServerItemId(d.ItemId))) return true;
            if (!AutoPickKinds.Allows(auto.PickKinds, d.ItemId)) return false;
            ItemDef item = ItemArt.Catalog.Get(d.ItemId);
            return AutoPickGear.AllowsGender(auto.PickGenders, item) && AutoPickGear.AllowsQuality(auto.PickQualities, item, Host.DropQuality(d));
        }

        bool Refused(string uid, int free)
        {
            if (!_asked.TryGetValue(uid, out Asked a)) return false;
            if (free > a.FreeSlots) return false;
            a.FreeSlots = free;
            _asked[uid] = a;
            return true;
        }

        bool Waiting(long now)
        {
            foreach (Asked a in _asked.Values)
                if (now - a.AtMs < FarmLoop.PickWaitMs) return true;
            return false;
        }

        /// <summary>Quên các rương đã mất khỏi đất (nhặt được, hết hạn, sang bản đồ khác).</summary>
        void Forget(IReadOnlyList<GroundDrop> drops)
        {
            if (_asked.Count == 0) return;
            var gone = new List<string>(_asked.Keys);
            foreach (GroundDrop d in drops)
                if (!d.Gone) gone.Remove(d.Uid);
            foreach (string uid in gone) _asked.Remove(uid);
        }

        /// <summary>Số ô túi còn trống; chưa biết túi (Offline, chưa nhận gói Bag) thì coi như còn.</summary>
        int FreeSlots
        {
            get
            {
                RemoteCharacter c = Host._character;
                return c == null || c.Capacity == 0 ? int.MaxValue : Math.Max(0, c.Capacity - c.BagCount);
            }
        }

        /// <summary>Trong tầm nhặt quanh chân (±<see cref="FarmLoop.PickRangeX"/> × ±<see cref="FarmLoop.PickRangeY"/>).</summary>
        bool InRange(GroundDrop d)
        {
            Vector2 feet = Host._view.Feet;
            return Mathf.Abs(d.X - feet.x) <= FarmLoop.PickRangeX && Mathf.Abs(d.Y - feet.y) <= FarmLoop.PickRangeY;
        }
    }
}
