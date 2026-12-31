using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Lucky;
using Games.Core.Net;
using Games.Core.Trials;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Thập Nhị Ải: nút nào gửi lệnh nào ở từng trạng thái của lượt leo; phần trận ải khác trận thường.</summary>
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

            public void Refresh() => Add("refresh");
            public string Start() => Add("start");
            public string Enter() => Add("enter");
            public string Pick(int offer, int drop) => Add($"pick {offer} {drop}");
            public string Camp(bool risk) => Add(risk ? "risk" : "rest");
            public string GiveUp() => Add("give up");
            public string Continue(int kim) => Add("continue " + kim);
            public string Claim() => Add("claim");
        }

        GameObject _canvas;
        WorldHud _hud;
        Handler _sent;

        [SetUp]
        public void SetUp()
        {
            (_claimed, _dayLeft) = (false, 7322);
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
            PacketWriter Blow(PacketWriter w, string name, TrialTrick trick, byte value) => w.Str(name).U8(55).U8(3).U8(5).U8(0).U8(0).U8(0).U8((byte)trick).U8(value).U8(7).U8(6);
            var gate = new TrialGate(new PacketReader(Blow(new PacketWriter().Str("Sứ quân").U32(101060).U8(1).U32(300).U8(0).U8(4).U8(1), "Chiêu", TrialTrick.Heal, 30).ToArray()));
            PacketWriter two = Blow(new PacketWriter().Str("Sứ quân cao").U32(101060).U8(1).U32(300).U8(35).U8(3).U8(2), "Chiêu một", TrialTrick.None, 0);
            var high = new TrialGate(new PacketReader(Blow(two, "Chiêu hai", TrialTrick.Crush, 0).ToArray()));
            var rules = new List<TrialCardRule>();
            var stone = new TrialPick(new LuckyCard(415, "Đá cấp 5", 2, true), 1, 5000);
            var got = new List<TrialGot>();
            for (int g = 1; g <= (state == TrialState.Lost && cleared > 1 ? cleared - 1 : cleared); g++) got.Add(new TrialGot(g, stone.Item));
            for (int id = 1; id <= 6; id++) rules.Add(new TrialCardRule(id, 25, 37, 30));
            _hud.State.Trials.Info = new TrialInfo
            {
                State = state, Hp = 640, Cleared = cleared, Hand = hand, Offer = offer, HandMax = 3, CampHeal = 30, RiskPercent = 25,
                OpenPercent = 100, Gates = new[] { gate, gate, high }, Cards = rules, Replays = 1, Got = got, Claimed = _claimed, DayLeft = _dayLeft, ReceivedMs = GameClock.UtcNowMs, MobHp = 430, Continues = 2,
                Gifts = new[] { new TrialGift(1, new[] { stone }), new TrialGift(2, new[] { stone, stone }) },
            };
            if (_hud.TrialsOpen) _hud.TrialsUpdated();
            else _hud.Open("trials");
        }

        /// <summary>Đã nhận quà, cho lần <see cref="Open"/> kế.</summary>
        bool _claimed;
        int _dayLeft = 7322;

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
            Assert.IsNotNull(Find("Gift 1"), "chưa leo thì thấy quà từng tầng");
            Assert.IsNull(Find("Hero"));
            Click("Bắt đầu");
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Click("Vào tầng 1");
            Open(TrialState.Camp, 1, new[] { Card(TrialCards.Vigor) });
            Click("Tile 0");
            Click("Tile 1");
            CollectionAssert.AreEqual(new[] { "start", "enter", "rest", "risk" }, _sent.Sent);
            Open(TrialState.Lost, 0, new TrialCard[0]);
            Assert.IsNull(Find("Bắt đầu"), "mỗi ngày một lượt");
            Assert.IsNotNull(Find("Done"));
        }

        [Test]
        public void Passing_a_gate_asks_to_stop_or_climb_before_the_cards()
        {
            Open(TrialState.Cards, 1, new TrialCard[0], Card(TrialCards.Vigor));
            Assert.IsNotNull(Find("Won"), "thấy ngay món vừa được");
            Assert.IsNotNull(Find("Nhận hết quà"));
            Assert.IsNull(Find("Không lấy"));
            Click("Tiếp tục");
            Assert.IsNotNull(Find("Không lấy"));
            Open(TrialState.Cards, 2, new TrialCard[0], Card(TrialCards.Vigor));
            Assert.IsNotNull(Find("Tiếp tục"), "ải sau hỏi lại");
            Click("Tiếp tục");
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Open(TrialState.Cards, 2, new TrialCard[0], Card(TrialCards.Vigor));
            Assert.IsNotNull(Find("Tiếp tục"), "lượt sau qua đúng bấy nhiêu ải cũng hỏi");
            Assert.IsEmpty(_sent.Sent);
        }

        [Test]
        public void A_reconnect_closes_the_window()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            Assert.IsTrue(_hud.TrialsOpen);
            _hud.State.Trials.Info = null;
            _hud.TrialsUpdated();
            Assert.IsFalse(_hud.TrialsOpen);
        }

        [Test]
        public void A_loss_asks_before_spending_kim()
        {
            Open(TrialState.Fallen, 1, new TrialCard[0]);
            Click("Đánh tiếp: 300 Kim");
            Assert.IsEmpty(_sent.Sent, "hỏi lại trước khi trừ Kim");
            Assert.IsNotNull(Find("Kết thúc"));
            Assert.IsNull(Find("Vào tầng 2"));
        }

        string AskPrice(int secondsLeft)
        {
            _dayLeft = secondsLeft;
            Open(TrialState.Fallen, 1, new TrialCard[0]);
            Click("Đánh tiếp: 300 Kim");
            Transform ask = null;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>())
                if (t.name == "Ask") ask = t;
            string body = ask.Find("Body").GetComponent<Text>().text;
            Object.DestroyImmediate(ask.gameObject);
            return body;
        }

        [Test]
        public void Paying_close_to_midnight_warns_that_the_run_is_about_to_end()
        {
            StringAssert.DoesNotContain("0:00", AskPrice(901));
            StringAssert.Contains("0:00", AskPrice(899));
        }

        [Test]
        public void A_tower_fight_names_the_floor_and_hides_the_level_of_the_boss()
        {
            var me = new CharacterRecord { name = "A", element = (int)Element.Fire, level = 100 };
            string[] Lines(BattleTarget target)
            {
                var host = new GameObject("Vs", typeof(RectTransform));
                host.transform.SetParent(_canvas.transform, false);
                new VsDialogView(host.transform, 1068, 500, me, null, target);
                var lines = new List<string>();
                foreach (Text t in host.transform.Find("Combat Dialog/Bottom Content").GetComponentsInChildren<Text>()) lines.Add(t.text);
                Object.DestroyImmediate(host);
                return lines.ToArray();
            }
            BattleTarget Boss(int floor) => new BattleTarget { Name = "Sứ quân", Level = 187, Button = true, Floor = floor };
            CollectionAssert.Contains(Lines(Boss(4)), "Tầng 4");
            Assert.IsFalse(System.Array.Exists(Lines(Boss(4)), t => t.Contains("187") || t.StartsWith(BattleVsSpec.Iq)));
            Assert.IsTrue(System.Array.Exists(Lines(Boss(0)), t => t.Contains("187")), "quái thường vẫn ghi cấp");

            bool Level(bool show)
            {
                var host = new GameObject("Panel", typeof(RectTransform));
                host.transform.SetParent(_canvas.transform, false);
                new SidePanelView(host.transform, 0, 0, true, new Fighter { Name = "a", Level = 187, Hp = 1, HpMax = 1, ManaMax = 1, IsMob = true }, false, show);
                bool shown = System.Array.Exists(host.GetComponentsInChildren<Text>(), t => t.enabled && t.text.Contains("187"));
                Object.DestroyImmediate(host);
                return shown;
            }
            Assert.IsTrue(Level(true));
            Assert.IsFalse(Level(false));
        }

        [Test]
        public void Gifts_of_a_finished_run_are_claimed_once_in_the_window()
        {
            Open(TrialState.Lost, 2, new TrialCard[0]);
            Assert.IsNotNull(Find("Gift 0").Find("Got"));
            Assert.IsNotNull(Find("Gift 1").Find("Lost"), "thua ải 3 thì mất quà ải 2");
            Assert.IsNotNull(Find("Claim Hint"), "nhắc hạn nhận");
            Click("Nhận hết quà");
            CollectionAssert.AreEqual(new[] { "claim" }, _sent.Sent);
            _claimed = true;
            Open(TrialState.Lost, 2, new TrialCard[0]);
            Assert.IsNull(Find("Nhận hết quà"));
            Assert.IsNotNull(Find("Done"));
        }

        [Test]
        public void The_clock_counts_down_to_the_next_day()
        {
            string Time() => Find("Time").GetComponent<Text>().text;
            Open(TrialState.None, 0, new TrialCard[0]);
            StringAssert.StartsWith("Còn 2:02:0", Time());
            Open(TrialState.Lost, 1, new TrialCard[0]);
            StringAssert.StartsWith("Còn ", Time(), "còn quà chưa nhận");
            _claimed = true;
            Open(TrialState.Lost, 1, new TrialCard[0]);
            StringAssert.StartsWith("Lượt mới: ", Time());
            _dayLeft = 0;
            Open(TrialState.Lost, 1, new TrialCard[0]);
            Assert.AreEqual("Lượt mới: 0:00", Time());
            Assert.IsEmpty(_sent.Sent, "gói đã hết giờ sẵn thì không hỏi lại mãi");
        }

        [Test]
        public void The_status_tells_the_floor_of_today()
        {
            string Status() => Find("Status").GetComponent<Text>().text;
            Open(TrialState.None, 0, new TrialCard[0]);
            Assert.AreEqual("Hôm nay chưa leo", Status());
            Open(TrialState.Cards, 1, new TrialCard[0], Card(TrialCards.Vigor));
            Assert.AreEqual("Hôm nay đã qua 1/3 tầng", Status());
            Open(TrialState.Lost, 2, new TrialCard[0]);
            Assert.AreEqual("Hôm nay đã qua 2/3 tầng", Status());
        }

        [Test]
        public void A_full_hand_asks_which_card_to_drop_but_an_upgrade_does_not()
        {
            TrialCard[] full = { Card(TrialCards.Vigor), Card(TrialCards.Breaker), Card(TrialCards.Nourish) };
            Open(TrialState.Cards, 1, full, Card(TrialCards.Chain), Card(TrialCards.Vigor, 2), Card(TrialCards.FireAttack));
            Click("Tiếp tục");
            Click("Tile 1");
            CollectionAssert.AreEqual(new[] { "pick 1 -1" }, _sent.Sent, "lên bậc thì lấy luôn");
            Click("Tile 0");
            Assert.AreEqual(1, _sent.Sent.Count, "thẻ mới, tay đầy: hỏi bỏ thẻ nào");
            Click("Tile 2");
            CollectionAssert.AreEqual(new[] { "pick 1 -1", "pick 0 2" }, _sent.Sent);
        }

        [Test]
        public void Giving_up_is_asked_first()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            Click("Nhận hết quà");
            Assert.IsEmpty(_sent.Sent, "chưa trả lời thì chưa bỏ");
        }

        void Help(int floor) => Find("Floor " + (floor - 1)).Find("Floor Help").GetComponent<Button>().onClick.Invoke();

        [Test]
        public void The_question_mark_only_tells_about_a_floor()
        {
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Help(1);
            Transform guide = Find("Floor Guide");
            Assert.IsNotNull(guide);
            Assert.IsNotNull(Find("Gift 0"));
            Assert.IsNotEmpty(Find("Trick").GetComponent<Text>().text);
            StringAssert.StartsWith("Mẹo: ", Find("Tip").GetComponent<Text>().text);
            Assert.AreEqual("Cách phá tuyệt chiêu", Find("Part Name").GetComponent<Text>().text);
            foreach (Button b in guide.GetComponentsInChildren<Button>())
                Assert.IsTrue(b.name == "Floor Guide" || b.name == "Close" || b.name.EndsWith(" Hit"), "bảng chỉ dẫn không có nút vào tầng: " + b.name);
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Assert.IsNotNull(Find("Floor Guide"), "gói cùng bước thì bảng ở yên");
            Find("Floor Guide").Find("Box/Frame/Close").GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(Find("Floor Guide"));
            Assert.IsEmpty(_sent.Sent);
            Help(2);
            Open(TrialState.Cards, 1, new TrialCard[0], Card(TrialCards.Vigor));
            Assert.IsNull(Find("Floor Guide"), "sang bước mới thì về việc phải làm");
        }

        [Test]
        public void No_floor_can_be_chosen()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            foreach (Button b in Find("Gates").GetComponentsInChildren<Button>())
                Assert.IsTrue(b.name == "Floor Help" || b.name == "Hướng dẫn" || b.name == "Won Hit", b.name);
            Assert.IsNotNull(Find("Vào tầng 2"));
            Assert.IsNull(Find("Vào tầng 1"));
        }

        [Test]
        public void The_guide_covers_the_whole_mode()
        {
            Open(TrialState.None, 0, new TrialCard[0]);
            Click("Hướng dẫn");
            string all = "";
            foreach (Text t in Find("Tower Guide").GetComponentsInChildren<Text>()) all += t.text + "\n";
            foreach (string word in new[] { "lần lượt từ tầng 1", "Đỡ: ", "Phản: ", "Khí Thịnh: ", "Nhận hết quà", "trả Kim", "Đánh hộ" }) StringAssert.Contains(word, all);
            Assert.IsEmpty(_sent.Sent);
        }

        [Test]
        public void Every_gate_has_a_row()
        {
            Open(TrialState.Ready, 1, new TrialCard[0]);
            Assert.IsNotNull(Find("Gate 0"));
            Assert.IsNotNull(Find("Gate 1"));
            Assert.IsNull(Find("Gate 3"));
            Assert.IsNotNull(Find("Floor 11"), "tháp luôn đủ 12 tầng");
            Assert.AreEqual("Sắp mở", Find("Floor 3").Find("Soon").GetComponent<Text>().text);
        }

        [Test]
        public void A_floor_ahead_tells_its_blows()
        {
            Open(TrialState.Ready, 2, new TrialCard[0]);
            Assert.AreEqual("Hôm nay đang ở tầng 3/3", Find("Status").GetComponent<Text>().text);
            Help(3);
            StringAssert.Contains("35", Find("Fury").GetComponent<Text>().text);
            Assert.IsNotNull(Find("Gifts Later"));
            Assert.AreEqual("1. Chiêu một", Find("Blow 0").Find("Blow Name").GetComponent<Text>().text);
            Assert.IsNull(Find("Blow 0").Find("Trick"), "chiêu thường không có phần riêng");
            Assert.AreEqual("2. Chiêu hai", Find("Blow 1").Find("Blow Name").GetComponent<Text>().text);
            Assert.IsNotNull(Find("Blow 1").Find("Trick"));
        }

        [Test]
        public void Every_trick_has_its_words()
        {
            foreach (TrialTrick t in System.Enum.GetValues(typeof(TrialTrick)))
                Assert.AreEqual(t == TrialTrick.None, Games.UI.Specs.TrialTrickText.Short(t, 3, 0, 2).Length == 0, t.ToString());
            StringAssert.Contains("2", Games.UI.Specs.TrialTrickText.Short(TrialTrick.None, 0, 2, 3), "sắp đổi viên");
        }

        [Test]
        public void Every_card_has_its_pictures_and_its_words_fit()
        {
            HudArt art = HudArt.Load();
            for (int id = 1; id <= 6; id++)
            {
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Picture(id)), "tranh thẻ " + id);
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Icon(id)), "hình nhỏ thẻ " + id);
            }
            var over = new List<string>();
            foreach (int level in new[] { 1, 2 })
            {
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Frame(level)), "khung bậc " + level);
                foreach (int first in new[] { 1, 4 })
                {
                    Open(TrialState.Ready, 0, new[] { Card(first, level), Card(first + 1, level), Card(first + 2, level) });
                    for (int c = 0; c < 3; c++)
                    {
                        Text name = Find("Card " + c).Find("Name").GetComponent<Text>(), about = Find("Card " + c).Find("About").GetComponent<Text>();
                        if (name.preferredWidth / HudStageSpec.Scale > HudTrialsSpec.CardArt.Plate.width) over.Add(name.text);
                        if (UiKit.TextHeight(about) > HudTrialsSpec.CardArt.About.height) over.Add(about.text);
                        if (name.preferredWidth / HudStageSpec.Scale > BattleTrialSpec.CardW - HudTrialsSpec.CardArt.IconSize - 6) over.Add("trong trận: " + name.text);
                    }
                }
            }
            Assert.IsEmpty(over, string.Join("\n", over));
        }

        [Test]
        public void Cards_stay_in_one_row_inside_the_window()
        {
            foreach (HudTrialsSpec.Layout lay in new[] { HudTrialsSpec.Layout.Landscape, HudTrialsSpec.Layout.Portrait })
                for (int count = 1; count <= 3; count++)
                {
                    Assert.GreaterOrEqual(HudTrialsSpec.CardArt.Place(0, count, lay.Run.width).x, 0);
                    Assert.LessOrEqual(HudTrialsSpec.CardArt.Place(count - 1, count, lay.Run.width).xMax, lay.Run.width);
                    Assert.LessOrEqual(HudTrialsSpec.CardArt.Place(0, count, lay.Run.width).yMax, HudTrialsSpec.HandY);
                }
        }

        [Test]
        public void Every_line_of_the_blow_panel_fits_its_width()
        {
            const int most = 88;
            var lines = new List<string>
            {
                BattleTrialSpec.HarmText(9, most), BattleTrialSpec.HarmText(0, most), BattleTrialSpec.Stolen(most), BattleTrialSpec.Clawed(most),
                BattleTrialSpec.KeepGuard, BattleTrialSpec.Resting(9), BattleTrialSpec.Resting(0), BattleTrialSpec.OpenText(100), TrialTrickText.Short(TrialTrick.None, 0, 2, 3),
            };
            foreach (TrialTrick t in System.Enum.GetValues(typeof(TrialTrick))) lines.Add(TrialTrickText.Short(t, most, 0, 2));
            Open(TrialState.Ready, 0, new TrialCard[0]);
            Text line = UiKit.Txt(Find("Status").parent, "Line", "", TextStyle.Heading(BattleTrialSpec.SmallSize, Color.white, TextAnchor.MiddleLeft), BattleTrialSpec.Harm);
            var wide = new List<string>();
            foreach (string s in lines)
            {
                line.text = s;
                float w = line.preferredWidth / HudStageSpec.Scale;
                if (w > BattleTrialSpec.Harm.width) wide.Add(s + ": " + w);
            }
            Assert.IsEmpty(wide, string.Join("\n", wide));
        }
    }
}
