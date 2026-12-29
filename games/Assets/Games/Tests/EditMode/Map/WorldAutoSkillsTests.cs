using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Net;
using Games.Core.Skills;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Games.Tests
{
    // docs/app/auto-fight-levels.md#cửa-sổ-tự-động
    /// <summary>Chưởng tích ở cửa sổ Tự động lưu ngay cho từng nhân vật ở từng bản đồ; Đánh hộ, mở lại cửa sổ và lần chạy đang tạm dừng dùng đúng bộ đó.</summary>
    public class WorldAutoSkillsTests
    {
        const ulong Me = 100_000_001, Other = 100_000_002;
        const int Hell = 18, Field = 2;

        static readonly string[] Keys =
        {
            "cllt.auto_skills_100000001_18", "cllt.auto_skills_100000001_2", "cllt.auto_skills_100000002_18", "cllt.auto_map_18", "cllt.auto_map_2",
            "cllt.auto_fast_farm", "cllt.auto_mp_raised", "cllt.auto_mp_potion", "cllt.auto_mp_min", "cllt.auto_mp_max", "cllt.auto_hp_min", "cllt.auto_hp_max",
        };

        readonly Dictionary<string, string> _kept = new Dictionary<string, string>();
        GameObject _host;
        WorldScreen _world;

        [SetUp]
        public void Open()
        {
            _kept.Clear();
            foreach (string key in Keys)
            {
                _kept[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.DeleteKey(key);
            }
            Enter(Me);
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(_host);
            foreach (string key in Keys)
                if (_kept[key] == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, _kept[key]);
        }

        /// <summary>Vào game bằng nhân vật <paramref name="self"/> (0: chưa nhận gói SelfId), đứng ở Luyện Ngục 1.</summary>
        void Enter(ulong self)
        {
            if (_host != null) Object.DestroyImmediate(_host);
            _host = new GameObject("Host", typeof(RectTransform));
            _world = new WorldScreen();
            _world.Create(null, _host.transform);
            _world.Root.gameObject.SetActive(true);
            _world.Enter(Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap).bytes);
            var router = new PacketRouter();
            _world._character = new RemoteCharacter(router, (op, payload) => true);
            if (self != 0) router.Dispatch(new Frame(Opcodes.S2C.SelfId, CharacterMessages.SelfId(self)));
            _world.AttachAuto(new RemoteAuto(router, (op, payload) => true));
            _world.AutoFarm.OnStatus(new AutoStatus { Kind = AutoMessages.Open, Code = AutoMessages.Ok, Unlimited = true, LeftMs = long.MaxValue, Level = 0 }, _world.AutoNow);
            _world.View.Map.id = Hell;
            AutoState.PickedSkills.Clear();
        }

        AutoState AutoState => _world.Hud.State.Auto;

        /// <summary>Bấm "Đánh hộ": các chưởng trận này dùng.</summary>
        List<int> Assist()
        {
            Assert.IsTrue(_world.AutoAssistBattle().on);
            return _world.AutoFarm.Play.Skills;
        }

        [Test]
        public void Ticks_are_kept_per_character_and_map_without_pressing_start()
        {
            AutoState.PickSkill(1003);
            AutoState.PickSkill(1000);
            CollectionAssert.AreEquivalent(new[] { 1000, 1003 }, HudPrefs.AutoSkills(Me, Hell));

            Enter(Me);
            CollectionAssert.AreEquivalent(new[] { 1000, 1003 }, Assist(), "đăng nhập lại: Đánh hộ dùng đúng các chưởng đã tích");
            _world.View.Map.id = Field;
            Assert.IsNull(HudPrefs.AutoSkills(Me, Field), "bản đồ khác có bộ riêng");

            Enter(Other);
            CollectionAssert.IsEmpty(Assist(), "nhân vật khác không dính chưởng của nhân vật này");
        }

        [Test]
        public void Unticking_everything_is_remembered()
        {
            HudPrefs.SaveAutoSettings(Hell, new AutoSettings { Mobs = new List<int> { 1 }, Skills = new List<int> { 1003 } }.Write());
            CollectionAssert.AreEqual(new[] { 1003 }, Assist(), "chưa tích lần nào ở bản này: theo cài đặt cũ của bản đồ");
            AutoState.PickSkill(1003);
            Enter(Me);
            CollectionAssert.IsEmpty(Assist(), "đã bỏ tích hết: không quay về cài đặt cũ");
        }

        [Test]
        public void A_paused_run_takes_the_new_ticks()
        {
            _world.AutoFarm.Map = Hell;
            _world.AutoFarm.Running = new AutoSettings { Mobs = new List<int> { 1 }, Skills = new List<int> { 1000 } };
            _world.AutoFarm.Phase = AutoFarmPhase.Paused;
            CollectionAssert.AreEqual(new[] { 1000 }, Assist());
            AutoState.PickSkill(1003);
            CollectionAssert.AreEquivalent(new[] { 1000, 1003 }, _world.AutoFarm.Running.Skills);
            CollectionAssert.AreEquivalent(new[] { 1000, 1003 }, Assist());
        }

        // docs/app/auto-power-saver.md#vuốt-home-không-tạm-dừng
        [Test]
        public void Pressing_the_quest_panel_pauses_the_run_before_finding_the_way()
        {
            _world.AutoFarm.Map = Hell;
            _world.AutoFarm.Running = new AutoSettings { Mobs = new List<int> { 1 } };
            _world.AutoFarm.Phase = AutoFarmPhase.Seeking;
            _world.OnQuestPathFind();
            Assert.IsTrue(_world.AutoFarm.Paused);
        }

        [Test]
        public void The_stick_lets_go_when_the_app_loses_focus()
        {
            Games.Controls.VirtualJoystick stick = _world.Root.GetComponentInChildren<Games.Controls.VirtualJoystick>(true);
            Assert.IsNotNull(stick);
            var down = new UnityEngine.EventSystems.PointerEventData(null) { pointerId = 0, position = new Vector2(5000, 5000) };
            stick.OnPointerDown(down);
            stick.OnDrag(down);
            Assert.AreNotEqual(Vector2.zero, Games.Controls.GameInput.Move);
            stick.OnApplicationFocus(true);
            Assert.AreNotEqual(Vector2.zero, Games.Controls.GameInput.Move);
            stick.OnApplicationFocus(false);
            Assert.AreEqual(Vector2.zero, Games.Controls.GameInput.Move);
            stick.OnPointerDown(down);
            stick.OnDrag(down);
            Assert.AreNotEqual(Vector2.zero, Games.Controls.GameInput.Move, "quay lại vẫn cầm được cần");
            stick.OnPointerUp(down);
        }

        [Test]
        public void Before_the_character_id_arrives_nothing_is_saved_for_a_character()
        {
            Enter(0);
            AutoState.PickSkill(1003);
            Assert.IsNull(HudPrefs.AutoSkills(0, Hell));
            CollectionAssert.AreEqual(new[] { 1003 }, Assist());
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        [Test]
        public void The_old_default_of_three_mana_potions_becomes_ten_once()
        {
            foreach (bool fast in new[] { true, false })
            {
                PlayerPrefs.DeleteKey("cllt.auto_mp_raised");
                HudPrefs.AutoFastFarm = fast;
                HudPrefs.AutoMpPotion = true;
                HudPrefs.AutoHpCount = HudPrefs.AutoMpCount = (1, 3);
                Enter(Me);
                Assist();
                AutoPlayConfig play = _world.AutoFarm.Play;
                Assert.AreEqual((fast, 10, 3), (play.FastFarm, play.MpPotionMax, play.PotionMax), "chỉ bình mana lên 10");
                AutoState.MpPotionCount = (1, 3);
                Enter(Me);
                Assist();
                Assert.AreEqual(3, _world.AutoFarm.Play.MpPotionMax, $"nhanh {fast}: sau đó tự sửa thấp xuống thì giữ");
            }
        }

        [Test]
        public void A_mana_limit_the_player_typed_is_left_alone()
        {
            HudPrefs.AutoMpPotion = true;
            HudPrefs.AutoMpCount = (1, 5);
            Enter(Me);
            Assert.AreEqual((1, 5), HudPrefs.AutoMpCount);
        }
    }
}
