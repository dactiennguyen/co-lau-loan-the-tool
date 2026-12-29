using System.Collections.Generic;
using System.Linq;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
using Games.UI;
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
    /// gói bắt đầu bị từ chối khi nhẫn không đủ tầng hay hết độ bền; Repair trừ búa trong túi. Cả "Tự sửa đồ hỏng trước khi đánh".</summary>
    public class WorldRingTests
    {
        const long TickMs = 40;
        const int Hell1 = 18, Hell2 = 19;
        const uint Ring1 = 375, Ring2 = 402, PlainRing = 100;
        const int Weapon = 0, Armor = 1, HammerSlot = 19;
        const uint Hammer = 10002;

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
        readonly SortedDictionary<int, Ring> _gear = new SortedDictionary<int, Ring>();
        int _hammers;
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
            _gear.Clear();
            _hammers = 0;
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
            else if (op == Opcodes.C2S.Repair)
            {
                var r = new PacketReader(payload);
                Assert.AreEqual(DurabilityRow.Worn, r.U8());
                int slot = r.U8();
                _log.Add("repair " + slot);
                if (_answers) Repair(slot);
            }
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

        void Repair(int slot)
        {
            if (!_gear.TryGetValue(slot, out Ring it) || _hammers < Need(it.Item)) return;
            _hammers -= Need(it.Item);
            it.Left = 60;
            SendCharacter();
        }

        static int Need(uint item) => ItemArt.Catalog.Get((int)item).hammers;

        void SendCharacter()
        {
            ItemRow Row(int slot, Ring r) => new ItemRow { Slot = slot, ItemId = r.Item, Name = "x", Quantity = 1, Locked = r.Locked };
            List<ItemRow> bag = _bag.Select(b => Row(b.Key, b.Value)).ToList();
            if (_hammers > 0) bag.Add(new ItemRow { Slot = HammerSlot, ItemId = Hammer, Name = "x", Quantity = _hammers });
            _router.Dispatch(new Frame(Opcodes.S2C.Bag, CharacterMessages.Bag(20, bag)));
            List<ItemRow> worn = _gear.Select(g => Row(g.Key, g.Value)).ToList();
            var left = _bag.Select(b => new DurabilityRow(DurabilityRow.Bag, b.Key, b.Value.Left, 60)).ToList();
            left.AddRange(_gear.Select(g => new DurabilityRow(DurabilityRow.Worn, g.Key, g.Value.Left, 60)));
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
            CollectionAssert.AreEqual(item == Ring1 ? new string[0] : new[] { "repair 4" }, _log, "server không cho sửa nhẫn Luyện Ngục");
        }

        // ---- Tự sửa đồ hỏng trước khi đánh ----

        static uint GearWith(int hammers)
        {
            for (int id = 5; id < 900; id++)
                if (ItemArt.Catalog.Get(id) is ItemDef d && d.durability > 0 && d.hammers == hammers) return (uint)id;
            throw new AssertionException("không có món cần " + hammers + " búa");
        }

        /// <summary>Đang đi tìm mọi loại quái của bản đồ; <see cref="Hunting"/> khi đã nhắm một con.</summary>
        void HuntAnyMob(bool repair = true)
        {
            _worn = null;
            At(1);
            _world.Hud.State.Auto.Repair = repair;
            Seeking();
            _world.AutoFarm.TargetMob = -1;
            _world.AutoFarm.Running = new AutoSettings { Mobs = _world.View.Entities.Mobs.Where(m => m.Kind != null).Select(m => WorldAuto.MobId(m.Kind)).Distinct().ToList() };
        }

        bool Hunting => _world.AutoFarm.TargetMob >= 0 || _world.AutoFarm.Phase == AutoFarmPhase.Challenging;

        [Test]
        public void Broken_gear_is_repaired_before_the_hunt()
        {
            _answers = false;
            _hammers = 6;
            _gear[Weapon] = New(GearWith(1), 0);
            _gear[Armor] = New(GearWith(5), 0);
            HuntAnyMob();
            Run(400);
            CollectionAssert.AreEquivalent(new[] { "repair 0", "repair 1" }, _log);
            Assert.IsFalse(Hunting, "chờ sửa xong cả hai món");

            Repair(Weapon);
            Run(200);
            Assert.IsFalse(Hunting, "còn món thứ hai");

            Repair(Armor);
            Run(200);
            Assert.IsTrue(Hunting);
            Assert.AreEqual(2, _log.Count, "mỗi món xin một lần");
        }

        [Test]
        public void Starting_with_broken_gear_repairs_it()
        {
            _hammers = 1;
            _gear[Weapon] = New(GearWith(1), 0);
            _world.Hud.State.Auto.Repair = true;
            _worn = New(Ring1);
            Start();
            Run(200);
            CollectionAssert.AreEqual(new[] { "start", "repair 0" }, _log);
            Assert.AreEqual(60, _gear[Weapon].Left);
        }

        [Test]
        public void Short_of_hammers_goes_on_and_asks_again_after_the_next_battle()
        {
            _hammers = 4;
            _gear[Weapon] = New(GearWith(5), 0);
            HuntAnyMob();
            Run(80);
            Assert.IsTrue(Hunting, "không đủ búa thì không chờ");
            CollectionAssert.AreEqual(new[] { "repair 0" }, _log);

            _world.OwnBattleLeft();
            _world.AutoFarm.Phase = AutoFarmPhase.AfterBattle;
            _hammers = 5;
            SendCharacter();
            Run(FarmLoop.PickMs + FarmLoop.SeekDelayMs + 500);
            CollectionAssert.AreEqual(new[] { "repair 0", "repair 0" }, _log);
            Assert.AreEqual(60, _gear[Weapon].Left);
        }

        [Test]
        public void Hammers_for_one_of_two_items_wait_only_for_that_one()
        {
            _answers = false;
            _hammers = 5;
            _gear[Weapon] = New(GearWith(1), 0);
            _gear[Armor] = New(GearWith(5), 0);
            HuntAnyMob();
            Run(200);
            CollectionAssert.AreEqual(new[] { "repair 1", "repair 0" }, _log);
            Assert.IsFalse(Hunting);

            Repair(Armor);
            Run(200);
            Assert.IsTrue(Hunting, "món thiếu búa thì không chờ");
        }

        [Test]
        public void A_lost_connection_holds_the_hunt_until_the_repair_is_sent()
        {
            _online = false;
            _hammers = 1;
            _gear[Weapon] = New(GearWith(1), 0);
            HuntAnyMob();
            Run(FarmLoop.RepairWaitMs + 200);
            Assert.IsFalse(Hunting);

            _online = true;
            Run(200);
            CollectionAssert.AreEqual(new[] { "repair 0" }, _log);
            Assert.IsTrue(Hunting);
        }

        [Test]
        public void Resuming_asks_again_for_a_repair_that_got_no_answer()
        {
            _answers = false;
            _hammers = 1;
            _gear[Weapon] = New(GearWith(1), 0);
            HuntAnyMob();
            _worn = New(PlainRing);
            Run(200);
            _world.AutoFarm.Pause();
            _answers = true;
            _world.AutoFarm.Resume(_map, 0, _world.AutoNow);
            Run(200);
            CollectionAssert.AreEqual(new[] { "repair 0", "start", "repair 0" }, _log);
            Assert.AreEqual(60, _gear[Weapon].Left);
        }

        [Test]
        public void Stopping_after_the_battle_still_repairs()
        {
            _hammers = 1;
            _gear[Weapon] = New(GearWith(1), 0);
            HuntAnyMob();
            _world.AutoFarm.Phase = AutoFarmPhase.Battle;
            Assert.AreEqual(AutoFarmController.BarTap.StopAfterBattle, _world.AutoFarm.TapBar(true, true, _map, 0, _world.AutoNow));
            _world.AutoFarm.LeftBattle(false, _world.AutoNow);
            Run(FarmLoop.PickMs + FarmLoop.SeekDelayMs + 500);
            CollectionAssert.AreEqual(new[] { "repair 0" }, _log);
            Assert.AreEqual(60, _gear[Weapon].Left);
            Assert.AreEqual(AutoFarmPhase.Off, _world.AutoFarm.Phase);
        }

        [Test]
        public void No_answer_to_a_repair_does_not_hold_auto()
        {
            _answers = false;
            _hammers = 9;
            _gear[Weapon] = New(GearWith(1), 0);
            HuntAnyMob();
            Run(FarmLoop.RepairWaitMs - 200);
            Assert.IsFalse(Hunting);
            Run(600);
            Assert.IsTrue(Hunting);
            CollectionAssert.AreEqual(new[] { "repair 0" }, _log);
        }

        [Test]
        public void Repair_leaves_alone_what_it_should([Values("off", "slot", "left")] string why)
        {
            _hammers = 9;
            _gear[Weapon] = New(GearWith(1), why == "left" ? 1u : 0u);
            HuntAnyMob(why != "off");
            if (why == "slot") _world.Hud.State.Auto.RepairMask = AutoFarmSpec.Window.RepairMaskDefault & ~(1 << 2);
            Run(80);
            Assert.IsEmpty(_log);
            Assert.IsTrue(Hunting);
        }
    }
}
