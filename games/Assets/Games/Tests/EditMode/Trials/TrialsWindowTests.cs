using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Trials;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Thập Nhị Ải: nút nào gửi lệnh nào ở từng trạng thái của lượt leo.</summary>
    public class TrialsWindowTests
    {
        sealed class Handler : ITrialsHandler
        {
            public readonly List<string> Sent = new List<string>();
            public bool Waiting => false;

            string Add(string what)
            {
                Sent.Add(what);
                return "";
            }

            public string Start() => Add("start");
            public string Enter() => Add("enter");
            public string Pick(int offer, int drop) => Add($"pick {offer} {drop}");
            public string Camp(bool risk) => Add(risk ? "risk" : "rest");
            public string GiveUp() => Add("give up");
            public void Climb(bool on) => Add("climb " + on);
        }

        GameObject _canvas;
        WorldHud _hud;
        Handler _sent;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt, Destroy trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 100 }, null);
            _hud.TrialsHandler = _sent = new Handler();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas);
            LogAssert.ignoreFailingMessages = false;
        }

        static TrialCard Card(int id, int level = 1) => new TrialCard(id, level);

        void Open(TrialState state, int cleared, TrialCard[] hand, params TrialCard[] offer)
        {
            var gate = new TrialGate(new PacketReader(new PacketWriter().Str("Sứ quân").U32(101060).U8(1).Str("Chiêu").U8(55).U8(3).U8(5).U8(0).U8(0).U8(0).ToArray()));
            var rules = new List<TrialCardRule>();
            for (int id = 1; id <= 6; id++) rules.Add(new TrialCardRule(id, 25, 37, 30));
            _hud.State.Trials.Info = new TrialInfo
            {
                State = state, Hp = 640, Cleared = cleared, Hand = hand, Offer = offer, HandMax = 3, CampHeal = 30, RiskPercent = 25, ChargeTurns = 4,
                GuardNeed = 7, CounterNeed = 6, OpenPercent = 100, Gates = new[] { gate, gate }, Cards = rules,
            };
            if (_hud.TrialsOpen) _hud.TrialsUpdated();
            else _hud.Open("trials");
        }

        Transform Find(string name)
        {
            foreach (Transform t in _hud.Windows.CurrentRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void Click(string text)
        {
            foreach (Button b in _hud.Windows.CurrentRoot.GetComponentsInChildren<Button>())
            {
                bool hit = b.name == text;
                foreach (Text t in b.GetComponentsInChildren<Text>()) hit |= t.text == text;
                if (!hit) continue;
                b.onClick.Invoke();
                return;
            }
            Assert.Fail("không thấy nút " + text);
        }

        [Test]
        public void Each_state_offers_its_own_actions()
        {
            Open(TrialState.None, 0, new TrialCard[0]);
            Click("Xuất trận");
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Click("Vào ải 1");
            Open(TrialState.Camp, 1, new[] { Card(TrialCards.Vigor) });
            Click("Tile 0");
            Click("Tile 1");
            Open(TrialState.Lost, 1, new TrialCard[0]);
            Click("Xuất trận");
            CollectionAssert.AreEqual(new[] { "start", "enter", "rest", "risk", "start" }, _sent.Sent);
        }

        [Test]
        public void A_full_hand_asks_which_card_to_drop_but_an_upgrade_does_not()
        {
            TrialCard[] full = { Card(TrialCards.Vigor), Card(TrialCards.Breaker), Card(TrialCards.Nourish) };
            Open(TrialState.Cards, 1, full, Card(TrialCards.Chain), Card(TrialCards.Vigor, 2), Card(TrialCards.FireAttack));
            Click("Tile 1");
            CollectionAssert.AreEqual(new[] { "pick 1 -1" }, _sent.Sent, "lên bậc thì lấy luôn");
            Click("Tile 0");
            Assert.AreEqual(1, _sent.Sent.Count, "thẻ mới, tay đầy: hỏi bỏ thẻ nào");
            Click("Tile 2");
            CollectionAssert.AreEqual(new[] { "pick 1 -1", "pick 0 2" }, _sent.Sent);
        }

        [Test]
        public void Asking_to_give_up_stops_the_climb_first()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            Click("Bỏ lượt");
            CollectionAssert.AreEqual(new[] { "climb False" }, _sent.Sent, "chưa trả lời thì chưa bỏ, nhưng không tự vào ải kế");
        }

        [Test]
        public void Every_gate_has_a_row()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            Assert.IsNotNull(Find("Gate 0"));
            Assert.IsNotNull(Find("Gate 1"));
            Assert.IsNull(Find("Gate 2"));
        }
    }
}
