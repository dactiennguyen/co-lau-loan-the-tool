using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Games.Tests.NetPlayersTests;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    // docs/app/map-entities.md#tự-nhặt-sau-trận
    /// <summary>Tự nhặt sau trận trên màn bản đồ thật, với server giả theo game-server/docs/rules/drops.md: giữ riêng 15 s, mất sau 20 s,
    /// từ chối món của người khác và món không vừa túi.</summary>
    public class WorldPickupTests
    {
        const ulong Me = 5, Other = 99;
        const long TickMs = 40, ProtectMs = 15_000, ExpireMs = 20_000;
        const uint Xu = 41, Leather = 592, Gear = 100, MaleHat = 48, FemaleShoes = 672;

        static readonly string[] Keys = { "cllt.auto_pick", "cllt.auto_pick_kinds", "cllt.auto_pick_kinds_2", "cllt.auto_pick_qualities", "cllt.auto_pick_genders", "cllt.auto_repair" };
        readonly Dictionary<string, string> _kept = new Dictionary<string, string>();
        GameObject _host;
        WorldScreen _world;
        RemotePlayers _players;
        PacketRouter _router;
        List<(int op, byte[] payload)> _sent;
        long _now;
        int _read, _x, _y, _map;
        readonly Dictionary<ulong, long> _born = new Dictionary<ulong, long>();
        readonly HashSet<ulong> _noRoom = new HashSet<ulong>();
        readonly List<ulong> _picked = new List<ulong>(), _refused = new List<ulong>(), _expired = new List<ulong>();

        [SetUp]
        public void Open()
        {
            _kept.Clear();
            foreach (string key in Keys)
            {
                _kept[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.DeleteKey(key);
            }
            _now = 0;
            _read = 0;
            _born.Clear();
            _noRoom.Clear();
            _picked.Clear();
            _refused.Clear();
            _expired.Clear();
            SetClock();
            _host = new GameObject("Host", typeof(RectTransform));
            _world = new WorldScreen();
            _world.Create(null, _host.transform);
            _world.Root.gameObject.SetActive(true);
            _world.Enter(Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap).bytes);
            _map = _world.View.Map.id;
            (_players, _router, _sent) = Make();
            EnterMap();
            _world._players = _players;
            _players.GroundChanged += _world.SyncGround;
            var characterRouter = new PacketRouter();
            _world._character = new RemoteCharacter(characterRouter, (op, payload) => true);
            characterRouter.Dispatch(new Frame(Opcodes.S2C.SelfId, CharacterMessages.SelfId(100_000_000 + Me)));
            _world.Hud.State.Auto.PickChest = true;
            _world.Hud.State.Auto.Repair = false;
            _x = RemoteWorld.ToServer(_world.View.Feet.x);
            _y = RemoteWorld.ToServer(_world.View.Feet.y);
            _world.AutoFarm.Map = _map;
            _world.AutoFarm.Zone = 0;
            _world.AutoFarm.Running = new AutoSettings();
        }

        [TearDown]
        public void Close()
        {
            GameClock.Unfreeze();
            ResultDialogView.CloseShown(); // hộp đang mở là biến tĩnh: để lại thì bài kiểm tra sau đóng nhầm
            Object.DestroyImmediate(_host);
            foreach (string key in Keys)
                if (_kept[key] == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, _kept[key]);
        }

        /// <summary>Destroy trong EditMode báo lỗi ra log (đóng hộp kết quả, bỏ rương khỏi bản đồ). Cờ đặt ở SetUp không sang được thân test.</summary>
        static void AllowDestroyLog() => LogAssert.ignoreFailingMessages = true;

        void SetClock() => GameClock.Freeze(100 + _now / 1000.0, 1_700_000_000_000 + _now);

        void EnterMap()
        {
            _router.Dispatch(new Frame(Opcodes.S2C.Map, new byte[] { 1 }));
            _router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(_map, 0, 10)));
        }

        GroundItemInfo Drop(ulong id, ulong owner, int dx = 0, uint item = Xu)
        {
            if (!_born.ContainsKey(id)) _born[id] = _now;
            long age = _now - _born[id];
            return new GroundItemInfo
            {
                Id = id, ItemId = item, Name = "x", Quantity = 1, X = _x + dx, Y = _y, Owner = owner,
                ProtectMs = (uint)Math.Max(0, ProtectMs - age), ExpireMs = (uint)Math.Max(0, ExpireMs - age),
            };
        }

        void Send(int op, params GroundItemInfo[] drops) => _router.Dispatch(new Frame(op, GroundMessages.Items(_map, drops)));

        void Remove(ulong id, byte reason) => _router.Dispatch(new Frame(Opcodes.S2C.GroundRemove, GroundMessages.Remove(_map, id, reason)));

        void Run(long ms)
        {
            AllowDestroyLog();
            for (long end = _now + ms; _now < end;)
            {
                _now += TickMs;
                SetClock();
                _world.TickAuto();
                for (; _read < _sent.Count; _read++)
                    if (_sent[_read].op == Opcodes.C2S.PickUp) Answer(new PacketReader(_sent[_read].payload).U64());
                foreach (ulong id in _players.Ground.Keys.Where(id => _now - _born[id] >= ExpireMs).ToArray())
                {
                    _expired.Add(id);
                    Remove(id, 1);
                }
            }
        }

        void Answer(ulong id)
        {
            if (!_players.Ground.TryGetValue(id, out GroundItemInfo it)) return;
            if ((it.Owner != Me && _now - _born[id] < ProtectMs) || _noRoom.Contains(id))
            {
                _refused.Add(id);
                return;
            }
            _picked.Add(id);
            Remove(id, 0);
        }

        /// <summary>Đánh một trận rồi về bản đồ: server thả đồ lúc hết trận, màn bản đồ hiện lại ngay sau.</summary>
        void Fight(bool auto, params GroundItemInfo[] drops)
        {
            AllowDestroyLog();
            if (auto) _world.AutoFarm.Phase = AutoFarmPhase.Battle;
            if (drops.Length > 0) Send(Opcodes.S2C.GroundAdd, drops);
            _world.AutoFarm.LeftBattle(false, _world.AutoNow);
            _world.OwnBattleLeft();
        }

        /// <summary>Chạy tới khi tự động về tìm quái; trả số ms.</summary>
        long RunUntilSeeking()
        {
            long from = _now;
            while (_world.AutoFarm.Phase == AutoFarmPhase.AfterBattle && _now - from < ExpireMs) Run(TickMs);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase, "nhặt xong thì về tìm quái");
            return _now - from;
        }

        void SetBag(int capacity, int used)
        {
            var router = new PacketRouter();
            _world._character = new RemoteCharacter(router, (op, payload) => true);
            router.Dispatch(new Frame(Opcodes.S2C.SelfId, CharacterMessages.SelfId(100_000_000 + Me)));
            List<ItemRow> rows = Enumerable.Range(0, used).Select(i => new ItemRow { Slot = i, ItemId = 100, Name = "x", Quantity = 1 }).ToList();
            router.Dispatch(new Frame(Opcodes.S2C.Bag, CharacterMessages.Bag(capacity, rows)));
        }

        [Test]
        public void An_auto_fight_picks_every_drop_then_seeks([Values(1, 2, 12)] int count)
        {
            Fight(true, Enumerable.Range(0, count).Select(i => Drop((ulong)(i + 1), Me, 32 * i)).ToArray());
            RunUntilSeeking();
            Assert.AreEqual(count, _picked.Count, "cả món nằm ngoài tầm quanh chân");
            Assert.IsEmpty(_refused);
        }

        [Test]
        public void A_fight_by_hand_picks_too_even_when_the_drop_is_late()
        {
            Fight(false);
            Run(4000);
            Send(Opcodes.S2C.GroundAdd, Drop(1, Me));
            Run(1000);
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
        }

        [Test]
        public void Only_the_ticked_kinds_are_picked()
        {
            _world.Hud.State.Auto.PickKinds = 1 << (int)AutoPickKind.Material;
            Fight(true, Drop(1, Me), Drop(2, Me, 32, Leather), Drop(3, Me, 64, Gear));
            RunUntilSeeking();
            CollectionAssert.AreEqual(new[] { 2ul }, _picked);
        }

        GroundItemInfo GearDrop(ulong id, int dx, uint item, Quality quality)
        {
            GroundItemInfo d = Drop(id, Me, dx, item);
            d.Quality = quality;
            return d;
        }

        [Test]
        public void Only_gear_of_the_ticked_qualities_is_picked()
        {
            _world.Hud.State.Auto.PickQualities = AutoPickGear.Bit(Quality.Precious) | AutoPickGear.Bit(Quality.Epic);
            Fight(true, GearDrop(1, 0, MaleHat, Quality.Common), GearDrop(2, 32, MaleHat, Quality.Rare), GearDrop(3, 64, MaleHat, Quality.Precious),
                GearDrop(4, 96, FemaleShoes, Quality.Epic), Drop(5, Me, 128), Drop(6, Me, 160, Leather));
            RunUntilSeeking();
            CollectionAssert.AreEquivalent(new[] { 3ul, 4ul, 5ul, 6ul }, _picked, "Xu, nguyên liệu không có phẩm chất vẫn nhặt");
            Assert.IsEmpty(_refused);
        }

        [Test]
        public void Only_gear_of_the_ticked_genders_is_picked([Values(0, 1, 2, 3)] int mask)
        {
            _world.Hud.State.Auto.PickGenders = mask;
            Fight(true, GearDrop(1, 0, MaleHat, Quality.Epic), GearDrop(2, 32, FemaleShoes, Quality.Epic), Drop(3, Me, 64));
            RunUntilSeeking();
            var want = new List<ulong> { 3ul };
            if ((mask & 1) != 0) want.Add(1ul);
            if ((mask & 2) != 0) want.Add(2ul);
            CollectionAssert.AreEquivalent(want, _picked);
        }

        [Test]
        public void Nothing_is_picked_when_auto_pick_is_off()
        {
            _world.Hud.State.Auto.PickChest = false;
            Fight(true, Drop(1, Me));
            RunUntilSeeking();
            Run(6000);
            Assert.IsEmpty(_picked);
        }

        [Test]
        public void Pausing_right_after_an_auto_fight_still_picks()
        {
            Fight(true, Drop(1, Me), Drop(2, Me, 32));
            Assert.IsTrue(_world.AutoFarm.Pause(), "chạm màn hình, kể cả nút Đóng của hộp kết quả");
            Run(1000);
            CollectionAssert.AreEquivalent(new[] { 1ul, 2ul }, _picked);
            Assert.IsTrue(_world.AutoFarm.Paused, "nhặt không làm tự động chạy lại");
        }

        [Test]
        public void Stopping_right_after_an_auto_fight_still_picks([Values(false, true)] bool byPlayer)
        {
            Fight(true, Drop(1, Me), Drop(2, Me, 32));
            if (byPlayer) _world.AutoFarm.UserStop(_world.AutoNow);
            else _world.AutoFarm.Stop(_world.AutoNow);
            Run(1000);
            CollectionAssert.AreEquivalent(new[] { 1ul, 2ul }, _picked);
        }

        [Test]
        public void Resuming_before_the_drops_arrive_still_picks_them()
        {
            Fight(true);
            _world.AutoFarm.Pause();
            Run(400);
            _world.AutoFarm.Phase = AutoFarmPhase.Seeking;
            Send(Opcodes.S2C.GroundAdd, Drop(1, Me));
            Run(400);
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
        }

        [Test]
        public void Picking_does_not_wait_for_the_result_box()
        {
            _world.ShowResult(new BattleReward());
            Fight(true, Drop(1, Me));
            Run(200);
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _world.AutoFarm.Phase, "hộp kết quả vẫn hiện đủ lâu");
        }

        [Test]
        public void After_reconnecting_my_drops_are_picked([Values(false, true)] bool askedBeforeTheCut)
        {
            Fight(true, Drop(1, Me), Drop(2, Me, 200));
            if (askedBeforeTheCut)
            {
                _world.TickAuto(); // đã xin nhặt nhưng kết nối chết, server không nhận được
                _read = _sent.Count;
            }
            AutoResume resume = _world.AutoFarm.Suspend(_world.AutoNow);
            _players.Reset();
            _now += 8000;
            SetClock();
            EnterMap();
            Send(Opcodes.S2C.GroundList, Drop(1, Me), Drop(2, Me, 200));
            _world.PickupRejoined(_world.AutoNow);
            _world.AutoFarm.Restore(resume, _map, 0);
            _world.AutoFarm.Phase = AutoFarmPhase.Seeking;
            Run(1000);
            CollectionAssert.AreEquivalent(new[] { 1ul, 2ul }, _picked);
        }

        [Test]
        public void Another_players_protected_drop_is_left_alone_and_costs_no_time()
        {
            Fight(true, Drop(1, Me));
            long alone = RunUntilSeeking();
            Fight(true, Drop(2, Me), Drop(3, Other, -40), Drop(4, Other, 10));
            Assert.AreEqual(alone, RunUntilSeeking(), "không chờ rương của người khác");
            CollectionAssert.AreEqual(new[] { 1ul, 2ul }, _picked);
            Assert.IsEmpty(_refused, "không có câu \"Không thể nhặt vật phẩm của người khác\"");
        }

        [Test]
        public void Another_players_drop_is_picked_once_its_protection_is_over()
        {
            Send(Opcodes.S2C.GroundAdd, Drop(1, Other, -40));
            Run(ProtectMs);
            Fight(true);
            RunUntilSeeking();
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
        }

        [Test]
        public void Another_players_drop_at_my_spot_does_not_hide_my_next_drops()
        {
            Fight(true, Drop(1, Other, 10));
            RunUntilSeeking();
            Fight(true, Drop(2, Me), Drop(3, Me, 400));
            RunUntilSeeking();
            CollectionAssert.AreEqual(new[] { 2ul, 3ul }, _picked);
        }

        [Test]
        public void With_a_full_bag_each_drop_is_tried_once_and_auto_does_not_wait()
        {
            Fight(true);
            long empty = RunUntilSeeking();
            SetBag(2, 2);
            _noRoom.Add(1);
            Fight(true, Drop(1, Me, 0, Gear), Drop(2, Me, 32));
            Assert.LessOrEqual(RunUntilSeeking(), empty + 2 * TickMs);
            Fight(true, Drop(3, Me));
            RunUntilSeeking();
            CollectionAssert.AreEqual(new[] { 1ul }, _refused, "rương bị từ chối không xin lại ở trận sau");
            CollectionAssert.AreEqual(new[] { 2ul, 3ul }, _picked, "tiền vẫn nhặt được khi túi đầy");
        }

        [Test]
        public void A_refused_drop_is_tried_again_once_the_bag_has_room()
        {
            SetBag(2, 2);
            _noRoom.Add(1);
            Fight(true, Drop(1, Me, 0, Gear));
            RunUntilSeeking();
            _noRoom.Clear();
            SetBag(2, 1);
            Run(200);
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
        }

        [Test]
        public void Without_my_id_from_the_server_nearby_drops_are_still_tried()
        {
            _world._character = null;
            Fight(true, Drop(1, Me));
            RunUntilSeeking();
            CollectionAssert.AreEqual(new[] { 1ul }, _picked);
        }
    }
}
