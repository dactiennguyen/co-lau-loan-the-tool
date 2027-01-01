using System.Collections.Generic;
using System.Linq;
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
            public bool Waiting { get; set; }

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
            (_claimed, _dayLeft, _info) = (false, 7322, null);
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
            GameClock.Unfreeze();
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
            for (int id = 1; id <= 12; id++) rules.Add(new TrialCardRule(id, 25, 38, 50, 30));
            _hud.State.Trials.Info = new TrialInfo
            {
                State = state, Hp = 640, Cleared = cleared, Hand = hand, Offer = offer, HandMax = 3, CampHeal = 30, RiskPercent = 25,
                OpenPercent = 100, Gates = new[] { gate, gate, high }, Cards = rules, Replays = 1, Got = got, Claimed = _claimed, DayLeft = _dayLeft, ReceivedMs = GameClock.UtcNowMs, MobHp = state == TrialState.Fallen ? 430 : 1000, Continues = 2, CardEvery = 2, SpinPercent = 30,
                Gifts = new[] { new TrialGift(1, new[] { stone }), new TrialGift(2, new[] { stone, stone }) },
            };
            _info?.Invoke(_hud.State.Trials.Info);
            if (_hud.TrialsOpen) _hud.TrialsUpdated();
            else _hud.Open("trials");
        }

        /// <summary>Vừa qua ải <paramref name="cleared"/>: cửa sổ đã thấy bước trước (như lúc vào ải từ NPC, đánh xong mở lại) rồi gói mới tới.</summary>
        void Passed(TrialState state, int cleared, TrialCard[] hand, params TrialCard[] offer)
        {
            Open(TrialState.Ready, cleared - 1, hand);
            Open(state, cleared, hand, offer);
        }

        /// <summary>Đã nhận quà, cho lần <see cref="Open"/> kế.</summary>
        bool _claimed;
        int _dayLeft = 7322;
        /// <summary>Sửa thêm gói của lần <see cref="Open"/> kế.</summary>
        System.Action<TrialInfo> _info;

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
            Click("Tiếp tục");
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
        public void The_next_floor_shows_its_boss_and_its_gift_and_the_hand_opens_big()
        {
            Passed(TrialState.Ready, 1, new[] { Card(TrialCards.Vigor, 2) });
            Assert.AreEqual("Tiếp tục: gặp Sứ quân", Find("Tile 2").Find("Name").GetComponent<Text>().text);
            Click("Tiếp tục");
            string Text(string name) => Find(name).GetComponent<Text>().text;
            Assert.AreEqual(("Sứ quân", "Chiêu", "Tụ 4 lượt, trúng là mất 55% máu"), (Text("Next Name"), Text("Next Blow"), Text("Next Harm")));
            StringAssert.Contains("30%", Text("Next About"));
            Assert.IsNotNull(Find("Run").Find("Gift 1"), "quà có thể ra của tầng 2");
            Assert.AreEqual("Khí Thịnh", Text("Held Name 0"));
            Assert.IsNull(Find("Card 0"));
            Click("Hand Row");
            Assert.AreEqual(2, Level(Find("Card 0")));
            Assert.IsNull(Find("Vào tầng 2"), "đang xem thẻ thì nút Quay lại nằm ở chỗ đó");
            Click("Quay lại");
            Assert.IsNotNull(Find("Vào tầng 2"));
            Assert.IsEmpty(_sent.Sent);
            Open(TrialState.Ready, 2, new TrialCard[0]);
            Click("Tiếp tục");
            Assert.AreEqual(("Chiêu một, Chiêu hai", "Dưới 35% máu: nổi giận, tụ chiêu nhanh hơn"), (Text("Next Blow"), Text("Next About")));
            Assert.IsNotNull(Find("Next No Gift"));
        }

        [Test]
        public void Many_gifts_stay_in_one_row_above_the_hand()
        {
            var pick = new TrialPick(new LuckyCard(415, "Đá cấp 5", 2, true), 1, 500);
            _info = i => i.Gifts = new[] { new TrialGift(1, Enumerable.Repeat(pick, 20).ToArray()) };
            Open(TrialState.Ready, 0, new[] { Card(TrialCards.Vigor) });
            var row = (RectTransform)Find("Run").Find("Gift 0");
            Assert.LessOrEqual(HudTrialsSpec.NextFloor.GiftY + row.rect.height / HudStageSpec.Scale, HudTrialsSpec.NextFloor.HandY);
            int shown = row.Cast<Transform>().Count(t => t.name.StartsWith("Item ") && t.name.EndsWith(" Hit"));
            Assert.Greater(shown, 0);
            Assert.AreEqual("+" + (20 - shown), row.Find("More").GetComponent<Text>().text);
            foreach (Text t in row.GetComponentsInChildren<Text>(true)) StringAssert.DoesNotContain("%", t.text, "không cho người chơi biết tỉ lệ quà");
        }

        [Test]
        public void A_floor_without_cards_still_asks_to_stop_or_climb()
        {
            Passed(TrialState.Ready, 2, new[] { Card(TrialCards.Vigor) });
            Assert.IsNull(Find("Vào tầng 3"));
            Click("Tiếp tục");
            Click("Vào tầng 3");
            Open(TrialState.Ready, 2, new[] { Card(TrialCards.Vigor) });
            Assert.IsNull(Find("Tiếp tục"), "đã trả lời ở tầng này");
            CollectionAssert.AreEqual(new[] { "enter" }, _sent.Sent);
        }

        [Test]
        public void The_spin_runs_once_before_the_question_and_can_be_skipped()
        {
            _info = i => i.Spin = new TrialSpin(Card(TrialCards.Vigor, 2), true);
            string Name(int c) => Find("Card " + c).Find("Face/Name").GetComponent<Text>().text + " " + Level(Find("Card " + c));
            Passed(TrialState.Ready, 2, new[] { Card(TrialCards.Chain), Card(TrialCards.Vigor, 2) });
            Assert.IsNull(Find("Tiếp tục"));
            Assert.AreEqual(("Liên Hoàn 1", "Khí Thịnh 1"), (Name(0), Name(1)), "chưa dừng thì chưa lộ kết quả");
            Click("Bỏ qua");
            Assert.AreEqual("Khí Thịnh 2", Name(1));
            Assert.AreEqual("Trúng! Khí Thịnh II", Find("Spin Result").GetComponent<Text>().text);
            Click("Tiếp");
            Assert.IsNotNull(Find("Tiếp tục"));
            Open(TrialState.Ready, 2, new[] { Card(TrialCards.Chain), Card(TrialCards.Vigor, 2) });
            Assert.IsNull(Find("Bỏ qua"), "xem rồi thì thôi");
            _info = i => i.Spin = new TrialSpin(Card(TrialCards.Chain), false);
            Open(TrialState.Cards, 1, new[] { Card(TrialCards.Chain), Card(TrialCards.Vigor, 2) }, Card(TrialCards.Seize));
            // Bấm đúng khung vòng quay tự dừng: bản vẽ cũ gọi thêm một lần, kết quả vẫn phải hiện.
            Button.ButtonClickedEvent skip = _hud.Windows.CurrentRoot.GetComponentsInChildren<Button>().Single(b => b.GetComponentsInChildren<Text>().Any(t => t.text == "Bỏ qua")).onClick;
            skip.Invoke();
            skip.Invoke();
            Assert.AreEqual("Trượt rồi, thẻ giữ nguyên bậc.", Find("Spin Result").GetComponent<Text>().text);
            Assert.AreEqual("Liên Hoàn 1", Name(0));
            Assert.IsEmpty(_sent.Sent);
        }

        /// <summary>Mới mở app, mở cửa sổ ở Chờ vào ải: không biết vừa qua ải nào nên không diễn lại lần quay, không hỏi lại dừng hay leo.</summary>
        [Test]
        public void A_fresh_window_at_ready_does_not_replay_the_spin_or_the_question()
        {
            _info = i => i.Spin = new TrialSpin(Card(TrialCards.Vigor, 2), true);
            Open(TrialState.Ready, 1, new[] { Card(TrialCards.Chain), Card(TrialCards.Vigor, 2) });
            Assert.IsNull(Find("Bỏ qua"), "không quay lại");
            Assert.IsNull(Find("Tiếp tục"), "không hỏi lại");
            Assert.IsNotNull(Find("Vào tầng 2"));
            Open(TrialState.Cards, 2, new[] { Card(TrialCards.Chain), Card(TrialCards.Vigor, 2) }, Card(TrialCards.Seize));
            Assert.IsNotNull(Find("Bỏ qua"), "qua ải kế lúc cửa sổ đã thấy bước trước: quay như thường");
            Assert.IsEmpty(_sent.Sent);
        }

        /// <summary>Bấm Tiếp tục rồi chờ chia xong ba lá.</summary>
        void Deal()
        {
            Click("Tiếp tục");
            GameClock.Freeze(GameClock.UnscaledTimeAsDouble + HudTrialsSpec.CardMove.DealLength(3) + 0.1);
            _hud.TrialsUpdated();
        }

        /// <summary>Số sao sáng trên mặt lá.</summary>
        static int Level(Transform card)
        {
            int lit = 0;
            Sprite on = HudArt.Load().Get(HudGemSpec.StarOn);
            for (int s = 1; s <= TrialCards.LevelMax; s++) lit += card.Find("Face/Star " + s).GetComponent<Image>().sprite == on ? 1 : 0;
            return lit;
        }

        [Test]
        public void An_upgrade_is_told_from_a_new_card()
        {
            Open(TrialState.Cards, 1, new[] { Card(TrialCards.Vigor) }, Card(TrialCards.Vigor, 2), Card(TrialCards.Chain));
            Deal();
            string Text(int c, string at) => Find("Card " + c).Find(at).GetComponent<Text>().text;
            Assert.AreEqual(("Nâng cấp", "Thẻ mới"), (Text(0, "Tag/Text"), Text(1, "Tag/Text")));
            Assert.AreEqual((2, 1), (Level(Find("Card 0")), Level(Find("Card 1"))));
            StringAssert.Contains("25 > <color=#2F8F3A>38</color>", Text(0, "Face/About"), "ghi số cũ và số mới");
            StringAssert.DoesNotContain(">", Text(1, "Face/About"));
        }

        [Test]
        public void The_choice_is_sent_once_after_its_move()
        {
            Open(TrialState.Cards, 1, new[] { Card(TrialCards.Vigor) }, Card(TrialCards.Vigor, 2), Card(TrialCards.Chain));
            Deal();
            Click("Tile 0");
            Assert.IsEmpty(_sent.Sent, "còn đang diễn");
            Assert.AreEqual("Lên bậc: Khí Thịnh II", Find("Taken").GetComponent<Text>().text);
            Assert.IsNull(Find("Không lấy"), "đã chọn thì không đổi ý được");
            Click("Tile 0");
            Click("Tile 0");
            CollectionAssert.AreEqual(new[] { "pick 0 -1" }, _sent.Sent);
            _sent.Waiting = true;
            _hud.TrialsUpdated();
            Assert.IsNotNull(Find("Taken"), "đang chờ server thì giữ lá đã chọn");
            _sent.Waiting = false;
            _hud.TrialsUpdated();
            Assert.IsNotNull(Find("Không lấy"), "server không nhận thì chọn lại được");
        }

        /// <summary>Bấm đúp ở việc trước không được trúng nút của việc sau, vì các nút nằm cùng chỗ.</summary>
        [Test]
        public void A_new_step_takes_no_touch_at_once()
        {
            bool Live() => !Find("Run").TryGetComponent(out CanvasGroup g) || g.blocksRaycasts;
            void Wait(double s)
            {
                GameClock.Freeze(GameClock.UnscaledTimeAsDouble + s);
                _hud.TrialsUpdated();
            }
            var full = new[] { Card(TrialCards.Vigor), Card(TrialCards.Nourish), Card(TrialCards.Thrift) };
            GameClock.Freeze(100);
            Open(TrialState.Cards, 1, full, Card(TrialCards.Chain), Card(TrialCards.Seize), Card(TrialCards.Vigor, 2));
            Assert.IsFalse(Live());
            Wait(HudTrialsSpec.TouchWait + 0.1);
            Assert.IsTrue(Live());
            Click("Tiếp tục");
            Wait(HudTrialsSpec.TouchWait + 0.1);
            Assert.IsFalse(Live(), "đang chia bài thì chưa bấm được Không lấy");
            Wait(HudTrialsSpec.CardMove.DealLength(3));
            Assert.IsTrue(Live());
            Click("Tile 0");
            Assert.IsNotNull(Find("Quay lại"));
            Assert.IsFalse(Live(), "bấm đúp vào thẻ mới không được bỏ nhầm thẻ");
            _hud.TrialsUpdated();
            Assert.IsFalse(Live(), "vẽ lại giữa chừng không mở khoá sớm");
            Wait(HudTrialsSpec.TouchWait + 0.1);
            Assert.IsTrue(Live());
        }

        [Test]
        public void After_a_risk_the_next_floor_gives_cards()
        {
            _info = i => i.Risky = true;
            Passed(TrialState.Ready, 1, new TrialCard[0]);
            Click("Tiếp tục");
            Assert.AreEqual("Qua tầng 2 được chọn 1 trong 3 thẻ.", Find("No Cards").GetComponent<Text>().text);
        }

        [Test]
        public void The_light_ends_on_the_card_of_the_server()
        {
            for (int count = 1; count <= 3; count++)
                for (int target = 0; target < count; target++)
                {
                    Assert.AreEqual(target, HudTrialsSpec.Spin.Lit(HudTrialsSpec.Spin.Steps - 1, count, target));
                    for (int step = 0; step < HudTrialsSpec.Spin.Steps; step++) Assert.That(HudTrialsSpec.Spin.Lit(step, count, target), Is.InRange(count == 1 ? -1 : 0, count - 1));
                }
            float all = 0;
            for (int step = 0; step < HudTrialsSpec.Spin.Steps; step++) all += HudTrialsSpec.Spin.Hold(step);
            Assert.That(all, Is.InRange(1.5f, 3f), "đủ hồi hộp mà không phải chờ lâu");
            Assert.AreEqual((0, HudTrialsSpec.Spin.Steps), (HudTrialsSpec.Spin.StepAt(0), HudTrialsSpec.Spin.StepAt(all + 0.01f)));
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
            Deal();
            Click("Tile 1");
            Click("Tile 1");
            CollectionAssert.AreEqual(new[] { "pick 1 -1" }, _sent.Sent, "lên bậc thì lấy luôn");
            _hud.TrialsUpdated();
            Click("Tile 0");
            Assert.AreEqual(1, _sent.Sent.Count, "thẻ mới, tay đầy: hỏi bỏ thẻ nào");
            Click("Tile 2");
            Assert.AreEqual("Bỏ Dưỡng Quân, lấy Liên Hoàn", Find("Taken").GetComponent<Text>().text);
            Click("Tile 0");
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
            Passed(TrialState.Ready, 1, new TrialCard[0]);
            foreach (Button b in Find("Gates").GetComponentsInChildren<Button>())
                Assert.IsTrue(b.name == "Floor Help" || b.name == "Hướng dẫn" || b.name == "Won Hit", b.name);
            Click("Tiếp tục");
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
            foreach (string word in new[] { "lần lượt từ tầng 1", "Đỡ: ", "Phản: ", "Khí Thịnh: ", "Thừa Thế: ", "Bậc II: 38, bậc III: 50", "Qua tầng 1 thì", "30% trúng", "Nhận hết quà", "trả Kim", "Đánh hộ" }) StringAssert.Contains(word, all);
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
            Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Back), "mặt sau");
            for (int id = 1; id <= 12; id++)
            {
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Picture(id)), "tranh thẻ " + id);
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Icon(id)), "hình nhỏ thẻ " + id);
            }
            var over = new List<string>();
            foreach (int level in new[] { 1, 2, 3 })
            {
                Assert.IsNotNull(art.Get(HudTrialsSpec.CardArt.Frame(level)), "khung bậc " + level);
                foreach (int first in new[] { 1, 4, 7, 10 })
                {
                    Open(TrialState.Ready, 0, new[] { Card(first, level), Card(first + 1, level), Card(first + 2, level) });
                    if (Find("Card 0") == null) Click("Hand Row");
                    for (int c = 0; c < 3; c++)
                    {
                        Text name = Find("Card " + c).Find("Face/Name").GetComponent<Text>(), about = Find("Card " + c).Find("Face/About").GetComponent<Text>();
                        if (name.preferredWidth / HudStageSpec.Scale > HudTrialsSpec.CardArt.Plate.width) over.Add(name.text);
                        if (UiKit.TextHeight(about) > HudTrialsSpec.CardArt.About.height) over.Add(about.text);
                        if (level > 1) about.text = TrialCardText.About(Card(first + c, level), new TrialCardRule(first + c, 25, 38, 50, 30), level - 1);
                        if (UiKit.TextHeight(about) > HudTrialsSpec.CardArt.About.height) over.Add("nâng cấp: " + about.text);
                        name.text = TrialCardText.Name(Card(first + c, level));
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
