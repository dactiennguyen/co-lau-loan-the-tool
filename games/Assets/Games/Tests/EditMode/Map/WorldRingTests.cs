using System.Collections.Generic;
using System.Linq;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Net;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;
using FarmText = Games.Core.AutoFarm.AutoFarmSpec.Text;

namespace Games.Tests
{
    // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục
    /// <summary>Tự đổi nhẫn Luyện Ngục trên màn bản đồ thật, với server giả theo game-server: Equip đổi nhẫn ở đúng ô túi (nhẫn cũ vào ô đó),
    /// gói bắt đầu bị từ chối khi nhẫn không đủ tầng hay hết độ bền.</summary>
    public class WorldRingTests
    {
        const long TickMs = 40;
        const int Hell1 = 18, Hell2 = 19;
        const uint Ring1 = 375, Ring2 = 402, PlainRing = 100;

        static readonly string[] Keys = { "cllt.auto_pick", "cllt.auto_repair", "cllt.auto_repair_slots", "cllt.auto_ring", "cllt.auto_ring_unlocked" };

        sealed class Ring
        {
            public uint Item;
            public uint Left;
            public bool Locked = true;
        }

        readonly Dictionary<string, string> _kept = new Dictionary<string, string>();
        readonly SortedDictionary<int, Ring> _bag = new SortedDictionary<int, Ring>();
        readonly List<string> _log = new List<string>();
        Ring _worn;
        GameObject _host;
        WorldScreen _world;
        PacketRouter _router;
        long _now;
        bool _online, _answers;
        int _map;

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
            _online = _answers = true;
            _bag.Clear();
            _log.Clear();
            SetClock();
            _host = new GameObject("Host", typeof(RectTransform));
            _world = new WorldScreen();
            _world.Create(null, _host.transform);
            _world.Root.gameObject.SetActive(true);
            _world.Enter(Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap).bytes);
            _router = new PacketRouter();
            _world._character = new RemoteCharacter(_router, Receive);
            _world.AttachAuto(new RemoteAuto(_router, Receive));
            _world.Hud.State.Auto.SwapRing = true;
            At(Hell1);
            _worn = new Ring { Item = Ring1 };
        }

        [TearDown]
        public void Close()
        {
            GameClock.Unfreeze();
            Object.DestroyImmediate(_host);
            foreach (string key in Keys)
                if (_kept[key] == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, _kept[key]);
        }

        void SetClock() => GameClock.Freeze(100 + _now / 1000.0, 1_700_000_000_000 + _now);

        void At(int map) => _world.View.Map.id = _map = map;

        // ---- Server giả ----

        bool Receive(int op, byte[] payload)
        {
            if (!_online) return false;
            if (op == Opcodes.C2S.Equip)
            {
                int slot = new PacketReader(payload).U8();
                _log.Add("equip " + slot);
                if (_answers) Equip(slot);
            }
            else if (op == Opcodes.C2S.Repair) _log.Add("repair");
            else if (op == Opcodes.C2S.Auto && AutoMessages.IsBegin(payload))
            {
                bool ok = _worn != null && _worn.Left > 0 && AutoTier(_worn.Item) >= AutoRing.Floor(_map);
                _log.Add(ok ? "start" : "start refused");
                _router.Dispatch(new Frame(Opcodes.S2C.AutoStatus, AutoMessages.Status(new AutoStatus
                {
                    Kind = AutoMessages.Start, Code = ok ? AutoMessages.Ok : 6, Running = ok, LeftMs = long.MaxValue, Unlimited = true, Level = 1,
                })));
            }
            return true;
        }

        static int AutoTier(uint item) => item == Ring1 ? 1 : item == Ring2 ? 2 : 0;

        void Equip(int slot)
        {
            Ring old = _worn;
            _worn = _bag[slot];
            _worn.Locked = true;
            if (old == null) _bag.Remove(slot);
            else _bag[slot] = old;
            SendCharacter();
        }

        void SendCharacter()
        {
            ItemRow Row(int slot, Ring r) => new ItemRow { Slot = slot, ItemId = r.Item, Name = "x", Quantity = 1, Locked = r.Locked };
            _router.Dispatch(new Frame(Opcodes.S2C.Bag, CharacterMessages.Bag(20, _bag.Select(b => Row(b.Key, b.Value)).ToList())));
            var worn = new List<ItemRow>();
            var left = _bag.Select(b => new DurabilityRow(DurabilityRow.Bag, b.Key, b.Value.Left, 60)).ToList();
            if (_worn != null)
            {
                worn.Add(Row(AutoRing.EquipSlot, _worn));
                left.Add(new DurabilityRow(DurabilityRow.Worn, AutoRing.EquipSlot, _worn.Left, 60));
            }
            _router.Dispatch(new Frame(Opcodes.S2C.Equipment, CharacterMessages.Equipment(worn)));
            _router.Dispatch(new Frame(Opcodes.S2C.Durability, CharacterMessages.Durability(left)));
        }

        // ---- Chạy ----

        void Seeking()
        {
            SendCharacter();
            _world.AutoFarm.Map = _map;
            _world.AutoFarm.Zone = 0;
            _world.AutoFarm.Running = new AutoSettings { Mobs = new List<int> { 1 } };
            _world.AutoFarm.Phase = AutoFarmPhase.Seeking;
        }

        void Run(long ms)
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi ra log
            for (long end = _now + ms; _now < end;)
            {
                _now += TickMs;
                SetClock();
                _world.TickAuto();
            }
        }

        void Start()
        {
            LogAssert.ignoreFailingMessages = true;
            SendCharacter();
            _world.AutoFarm.Begin(new AutoSettings { Mobs = new List<int> { 1 } }, _map, 0);
        }

        static Ring New(uint item, uint left = 60, bool locked = true) => new Ring { Item = item, Left = left, Locked = locked };

        void Stopped(string why)
        {
            Assert.AreEqual(AutoFarmPhase.Off, _world.AutoFarm.Phase);
            Assert.AreEqual(why, _world.AutoFarm.StopReason);
        }

        // ---- Trường hợp ----

        [Test]
        public void A_broken_ring_is_replaced_once_and_auto_goes_on()
        {
            _bag[3] = New(Ring1);
            Seeking();
            Run(FarmLoop.RingWaitMs + 1000);
            CollectionAssert.AreEqual(new[] { "equip 3" }, _log);
            Assert.AreEqual(60, _worn.Left);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase);
        }

        [Test]
        public void Only_a_ring_of_the_same_tier_is_used()
        {
            _bag[2] = New(Ring2);
            _bag[5] = New(PlainRing);
            _bag[7] = New(Ring1, 0);
            Seeking();
            Run(200);
            Assert.IsEmpty(_log, "nhẫn tầng 2 dùng được ở tầng 1 nhưng không lấy; nhẫn tầng 1 trong túi thì đã hỏng");
            Stopped(FarmText.NoRing(1));
        }

        [Test]
        public void A_higher_ring_worn_on_a_low_floor_takes_its_own_tier()
        {
            _worn = New(Ring2, 0);
            _bag[2] = New(Ring1);
            _bag[4] = New(Ring2);
            Seeking();
            Run(200);
            CollectionAssert.AreEqual(new[] { "equip 4" }, _log);
        }

        [Test]
        public void Used_and_locked_rings_go_first([Values(false, true)] bool unlocked)
        {
            _world.Hud.State.Auto.SwapUnlockedRing = unlocked;
            _bag[1] = New(Ring1, 10, locked: false);
            _bag[2] = New(Ring1);
            _bag[3] = New(Ring1, 12);
            _bag[4] = New(Ring1, 30);
            Seeking();
            Run(200);
            CollectionAssert.AreEqual(new[] { "equip 3" }, _log);
        }

        [Test]
        public void An_unlocked_ring_needs_its_own_box()
        {
            _bag[1] = New(Ring1, 60, locked: false);
            Seeking();
            Run(200);
            Assert.IsEmpty(_log);
            Stopped(FarmText.OnlyUnlockedRing(1));

            _world.Hud.State.Auto.SwapUnlockedRing = true;
            Seeking();
            Run(200);
            CollectionAssert.AreEqual(new[] { "equip 1" }, _log);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase);
        }

        [Test]
        public void Nothing_happens_when_it_is_not_needed([Values("off", "left", "map", "plain", "low")] string why)
        {
            _bag[3] = New(_worn.Item);
            if (why == "off") _world.Hud.State.Auto.SwapRing = false;
            if (why == "left") _worn.Left = 1;
            if (why == "map") At(1);
            if (why == "plain") _worn = New(PlainRing, 0);
            if (why == "low") At(Hell2);
            Seeking();
            Run(FarmLoop.RingWaitMs + 1000);
            Assert.IsEmpty(_log);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase);
        }

        [Test]
        public void Starting_with_a_broken_ring_swaps_before_the_start_packet()
        {
            _bag[3] = New(Ring1);
            Start();
            Run(200);
            CollectionAssert.AreEqual(new[] { "equip 3", "start" }, _log);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase);
        }

        [Test]
        public void Resuming_after_a_pause_swaps_too()
        {
            _worn = New(Ring1);
            _bag[3] = New(Ring1);
            Start();
            _world.AutoFarm.Pause();
            _worn.Left = 0;
            SendCharacter();
            _log.Clear();
            _world.AutoFarm.Resume(_map, 0, _world.AutoNow);
            CollectionAssert.AreEqual(new[] { "equip 3", "start" }, _log);
        }

        [Test]
        public void Starting_without_a_spare_leaves_the_refusal_to_the_server()
        {
            Start();
            CollectionAssert.AreEqual(new[] { "start refused" }, _log);
            Assert.AreEqual(AutoFarmPhase.Off, _world.AutoFarm.Phase);
        }

        [Test]
        public void A_slow_server_gets_one_request_so_the_broken_ring_is_not_put_back()
        {
            _answers = false;
            _bag[3] = New(Ring1);
            Seeking();
            Run(FarmLoop.RingWaitMs - 1000);
            Equip(3);
            Run(1000);
            CollectionAssert.AreEqual(new[] { "equip 3" }, _log);
            Assert.AreEqual(60, _worn.Left);
            Assert.AreEqual(AutoFarmPhase.Seeking, _world.AutoFarm.Phase);
        }

        [Test]
        public void No_answer_stops_auto_with_a_reason()
        {
            _answers = false;
            _bag[3] = New(Ring1);
            Seeking();
            Run(FarmLoop.RingWaitMs + 200);
            CollectionAssert.AreEqual(new[] { "equip 3" }, _log);
            Stopped(FarmText.RingNotSwapped);
        }

        [Test]
        public void A_lost_connection_does_not_stop_auto()
        {
            _online = false;
            _bag[3] = New(Ring1);
            Seeking();
            Run(FarmLoop.RingWaitMs + 1000);
            Assert.IsNotNull(_world.AutoFarm.Suspend(_world.AutoNow), "còn chạy để chạy lại sau khi nối lại");
        }

        [Test]
        public void Auto_repair_skips_the_broken_hell_ring([Values(Ring1, PlainRing)] uint item)
        {
            AutoState auto = _world.Hud.State.Auto;
            auto.SwapRing = false;
            auto.Repair = true;
            _worn = New(item, 0);
            Seeking();
            _world.AutoFarm.Phase = AutoFarmPhase.AfterBattle;
            Run(1000);
            CollectionAssert.AreEqual(item == Ring1 ? new string[0] : new[] { "repair" }, _log, "server không cho sửa nhẫn Luyện Ngục");
        }
    }
}
