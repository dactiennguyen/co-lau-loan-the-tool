using System.Linq;
using Games.Core.Donate;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Nạp Kim trong game (docs/app/hud-windows.md#nút-nạp-kim): hỏi server, chọn tiền, số Kim, mã QR, quản trị đổi lúc đang mở.</summary>
    public class DonateWindowTests
    {
        GameObject _root;
        WorldHud _hud;
        int _asked;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Hud", typeof(RectTransform));
            _hud = new WorldHud((RectTransform)_root.transform, null);
            _asked = 0;
            _hud.DonateAsk = () => { _asked++; return true; };
            _hud.State.DonateButton = true;
        }

        [TearDown]
        public void TearDown()
        {
            _hud.CloseAll();
            Object.DestroyImmediate(_root);
        }

        static DonateInfo Info(params long[] presets) => new DonateInfo
        {
            Bank = "MB Bank", Bin = "970422", AccountNumber = "0123456789", AccountName = "NGUYEN VAN A", Memo = "TNSQ tester_01",
            Min = 10_000, Step = 1_000, Max = 1_000_000_000, Presets = presets,
        };

        Transform At(string path) => _root.transform.Find("Windows/Donate/Frame/Content/" + path) ?? Deep(path);

        Transform Deep(string path) => _root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Content" && t.parent.name == "Frame")
            .Select(t => t.Find(path)).LastOrDefault(t => t != null);

        [Test]
        public void The_menu_shows_donate_in_place_of_topup_only_while_the_server_allows_it()
        {
            _hud.State.TopUp.Enabled = true;
            _hud.Windows.Menu();
            Assert.AreEqual(1, Tiles("menu.item.donate"), "Nạp Kim bằng mã QR thay chỗ Nạp Kim trong ứng dụng, không hiện hai ô cùng tên");
            Tile("menu.item.donate").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, _asked, "bấm mở cửa sổ Nạp Kim bằng mã QR");

            _hud.State.DonateButton = false;
            _hud.Windows.Menu();
            Assert.AreEqual(1, Tiles("menu.item.topup"), "server tắt nút Nạp Kim bằng mã QR: Nạp Kim trong ứng dụng hiện lại");

            _hud.State.TopUp.Enabled = false;
            _hud.Windows.Menu();
            Assert.IsNull(Tile("menu.item.donate"));
            Assert.IsNotNull(Tile("menu.item.ranking"));
        }

        Transform Tile(string key) => _hud.Windows.CurrentRoot.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == L.T(key));

        int Tiles(string key) => _hud.Windows.CurrentRoot.GetComponentsInChildren<Transform>().Count(t => t.name == L.T(key));

        void Answer(DonateInfo info)
        {
            _hud.State.Donate = info;
            _hud.DonateArrived();
        }

        string Amount => At("Amount").GetComponent<Text>().text;
        bool Code => At("QrCard/Code").gameObject.activeSelf;

        [Test]
        public void Opening_asks_the_server_and_shows_the_first_preset()
        {
            Assert.IsTrue(_hud.Open("donate"));
            Assert.AreEqual(1, _asked);
            Assert.IsNotNull(At("Loading"));
            Answer(Info(20_000, 50_000));
            Assert.AreEqual("20.000 đ", Amount);
            Assert.IsTrue(Code);
            At("Pick/Preset 1").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("50.000 đ", Amount);
        }

        [Test]
        public void Typed_amounts_need_the_min_and_the_step()
        {
            _hud.Open("donate");
            Answer(Info(20_000));
            InputField field = At("Pick/Custom").GetComponent<InputField>();
            field.text = "5000";
            Assert.IsFalse(Code, "dưới mức tối thiểu: không có mã");
            Assert.AreEqual("", Amount);
            field.text = "35000";
            Assert.IsTrue(Code);
            Assert.AreEqual("35.000 đ", Amount);
            // Quản trị lưu cấu hình khi đang mở: hỏi lại, giữ số đang gõ.
            _hud.DonateUpdated();
            Assert.AreEqual(2, _asked);
            Answer(Info(20_000, 100_000));
            Assert.AreEqual("35.000 đ", Amount);
            Assert.AreEqual("35000", At("Pick/Custom").GetComponent<InputField>().text);
        }

        /// <summary>Server mới: 2 Kim mỗi 1.000 đ, bậc 100.000 đ thêm 10 %; <paramref name="promo"/> % của đợt "Tết" (0: không có).</summary>
        static DonateInfo WithKim(int promo, params long[] presets)
        {
            DonateInfo info = Info(presets);
            info.HasKim = true;
            info.KimPerThousand = 2;
            info.Bonus = new[] { (100_000L, 10) };
            info.PromoPercent = promo;
            info.PromoName = promo > 0 ? "Tết" : "";
            return info;
        }

        /// <summary>Một hàng chữ + icon Kim + chữ, đọc thành "Nhận 220 [Kim] (tặng 10%)"; "" khi không vẽ gì.</summary>
        string KimLine(string path)
        {
            Transform t = At(path);
            if (t == null || t.Find("Lead").GetComponent<Text>().text.Length == 0) return "";
            Transform tail = t.Find("Tail");
            Assert.IsTrue(t.Find("Icon").gameObject.activeSelf);
            return t.Find("Lead").GetComponent<Text>().text + " [Kim]" + (tail.gameObject.activeSelf ? " " + tail.GetComponent<Text>().text : "");
        }

        string Kim => KimLine("Kim");
        string Typed => KimLine("Pick/Typed");
        string Note => At("Note/Text").GetComponent<Text>().text;
        string Tag(int preset) => At($"Pick/Preset {preset}/Bonus/Text")?.GetComponent<Text>().text;

        [Test]
        public void Every_amount_says_how_much_kim_it_gives()
        {
            _hud.Open("donate");
            Answer(WithKim(0, 20_000, 100_000));
            Assert.AreEqual("40 [Kim]", KimLine("Pick/Preset 0/Kim"));
            Assert.AreEqual("220 [Kim]", KimLine("Pick/Preset 1/Kim"), "100.000 đ: 200 Kim + bậc 10 %");
            Assert.IsNull(Tag(0), "mức không có thưởng: không nhãn");
            Assert.AreEqual("+10%", Tag(1));
            Assert.AreEqual("Nhận 40 [Kim]", Kim);
            At("Pick/Preset 1").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("Nhận 220 [Kim] (tặng 10%)", Kim);
            Assert.AreEqual("", Typed, "chọn mức có sẵn: dưới ô nhập là dòng mức tối thiểu");
            Assert.IsTrue(At("Pick/Rule").gameObject.activeSelf);
            At("Pick/Custom").GetComponent<InputField>().text = "35000";
            Assert.AreEqual("Nhận 70 [Kim]", Kim);
            Assert.AreEqual("Nhận 70 [Kim]", Typed, "tự nhập: số Kim hiện ngay dưới ô nhập");
            Assert.IsFalse(At("Pick/Rule").gameObject.activeSelf);
            At("Pick/Custom").GetComponent<InputField>().text = "150000";
            Assert.AreEqual("Nhận 330 [Kim] (tặng 10%)", Typed);
            At("Pick/Custom").GetComponent<InputField>().text = "5000";
            Assert.AreEqual("", Kim, "số tiền không hợp lệ: không ghi Kim");
            Assert.AreEqual("", Typed);
            Assert.IsTrue(At("Pick/Rule").gameObject.activeSelf, "số sai: dòng mức tối thiểu hiện lại, màu đỏ");
            StringAssert.Contains("Kim tự cộng", Note);
            StringAssert.Contains("1.000 đ = 2 Kim", Note);
            StringAssert.Contains("Nạp từ 100.000 đ tặng thêm 10%", Note, "bậc thưởng của quản trị ghi ở lời trên cùng");
        }

        [Test]
        public void A_running_promo_beats_a_smaller_tier_and_is_named_at_the_top()
        {
            _hud.Open("donate");
            Answer(WithKim(50, 20_000, 100_000));
            StringAssert.Contains("Khuyến mại Tết: tặng thêm 50% Kim", Note);
            StringAssert.DoesNotContain("Nạp từ", Note, "bậc 10 % kém đợt 50 %: không ghi");
            Assert.AreEqual("60 [Kim]", KimLine("Pick/Preset 0/Kim"));
            Assert.AreEqual("+50%", Tag(0));
            Assert.AreEqual("Nhận 60 [Kim] (tặng 50%)", Kim);
            At("Pick/Preset 1").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("Nhận 300 [Kim] (tặng 50%)", Kim, "không cộng dồn với bậc 10 %");
        }

        [Test]
        public void Tiers_better_than_the_promo_are_listed_from_low_to_high()
        {
            _hud.Open("donate");
            DonateInfo info = WithKim(15, 20_000, 500_000);
            info.Bonus = new[] { (500_000L, 20), (100_000L, 10) };
            Answer(info);
            StringAssert.Contains("Khuyến mại Tết: tặng thêm 15% Kim", Note);
            StringAssert.EndsWith("Nạp từ 500.000 đ tặng thêm 20%", Note, "chỉ bậc 20 % còn lợi hơn đợt 15 %");
            Assert.AreEqual("+15%", Tag(0));
            Assert.AreEqual("+20%", Tag(1));
        }

        [Test]
        public void Long_tier_lists_break_by_width_and_the_note_grows()
        {
            _hud.Open("donate");
            DonateInfo info = WithKim(0, 20_000);
            info.Bonus = new[] { (1_000_000L, 10), (2_000_000L, 20), (5_000_000L, 30), (10_000_000L, 40) };
            Answer(info);
            string[] lines = Note.Split('\n');
            Assert.Greater(lines.Length, 3, "4 bậc số tiền dài không vừa một dòng");
            StringAssert.StartsWith("Nạp từ 1.000.000 đ tặng thêm 10%", lines[2]);
            StringAssert.EndsWith("từ 10.000.000 đ tặng 40%", Note);
            float w = StageMode.Portrait ? HudDonateSpec.Portrait.W : HudDonateSpec.Landscape.W;
            float room = (w - 2 * HudPortraitDialogSpec.PadX - 2 * HudDonateSpec.RowPadX) * HudDonateSpec.NoteFill;
            foreach (string l in lines.Skip(2))
                Assert.LessOrEqual(TextMeasure.Width(l, UiArt.Heading ?? UiKit.Font, HudDonateSpec.TextSize), room, "mỗi dòng bậc thưởng vừa thẻ lời: " + l);
        }

        [Test]
        public void A_tall_window_shrinks_to_fit_the_landscape_stage()
        {
            Assert.AreEqual(1f, HudDonateSpec.Landscape.FitScale(HudDonateSpec.BoxH(6, false, 2)), "6 mức, lời 2 dòng: vừa, không thu");
            float tall = HudDonateSpec.BoxH(12, false, 3);
            Assert.Greater(tall, HudStageSpec.Height, "12 mức và lời 3 dòng cao hơn sân khấu ngang");
            Assert.LessOrEqual(tall * HudDonateSpec.Landscape.FitScale(tall), HudStageSpec.Height - 2 * HudDonateSpec.Landscape.FitMargin + 0.01f);

            _hud.Open("donate");
            Answer(WithKim(0, 20_000, 50_000));
            Assert.Greater(At("Note").parent.parent.localScale.x, 0.97f, "ít mức: cửa sổ gần như giữ cỡ");
            Answer(WithKim(30, 10_000, 20_000, 30_000, 50_000, 100_000, 200_000, 300_000, 500_000, 1_000_000, 2_000_000, 5_000_000, 10_000_000));
            Transform frame = At("Note").parent.parent;
            Assert.AreEqual("Frame", frame.name);
            Assert.Less(frame.localScale.x, 1f, "12 mức và lời có đợt khuyến mại: thu lại cho bảng tên và nút đóng nằm trong màn");
        }

        [Test]
        public void An_old_server_without_rates_shows_no_kim()
        {
            _hud.Open("donate");
            Answer(Info(20_000));
            Assert.AreEqual("", Kim);
            Assert.IsNull(At("Pick/Preset 0/Kim"));
            Assert.IsNull(Tag(0));
            Assert.AreEqual(L.T("donate.note"), Note);
            At("Pick/Custom").GetComponent<InputField>().text = "35000";
            Assert.AreEqual("", Typed);
            Assert.IsTrue(At("Pick/Rule").gameObject.activeSelf);
        }

        [Test]
        public void Saves_the_shown_code_as_a_png()
        {
            byte[] png = null;
            string name = null;
            _hud.SaveImage = (bytes, file, done) =>
            {
                png = bytes;
                name = file;
                done(true);
            };
            _hud.Open("donate");
            Answer(Info(50_000));
            string save = Games.Core.Text.L.T("donate.save");
            At(save).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("nap-kim-thap-nhi-su-quan-50000.png", name);
            var t = new Texture2D(2, 2);
            Assert.IsTrue(t.LoadImage(png));
            Assert.AreEqual(636, t.width, "mã cỡ 7: 45 ô + 8 ô viền trắng, mỗi ô 12 điểm");
            Object.DestroyImmediate(t);
            At("Pick/Custom").GetComponent<InputField>().text = "5000";
            Assert.IsFalse(At(save).gameObject.activeSelf, "không có mã thì không có nút lưu");
        }

        [Test]
        public void Copy_buttons_take_the_number_and_the_memo()
        {
            string before = GUIUtility.systemCopyBuffer;
            try
            {
                _hud.Open("donate");
                Answer(Info(20_000));
                At("Account/Row 1").GetComponentInChildren<Button>().onClick.Invoke();
                Assert.AreEqual("0123456789", GUIUtility.systemCopyBuffer);
                At("Account/Row 3").GetComponentInChildren<Button>().onClick.Invoke();
                Assert.AreEqual("TNSQ tester_01", GUIUtility.systemCopyBuffer);
            }
            finally
            {
                GUIUtility.systemCopyBuffer = before;
            }
        }

        [Test]
        public void Closes_when_the_admin_turns_it_off()
        {
            _hud.Open("donate");
            Answer(Info(20_000));
            _hud.State.DonateButton = false;
            _hud.DonateUpdated();
            Assert.AreEqual(1, _asked, "đã tắt thì không hỏi nữa");
            Assert.IsFalse(_hud.WindowOpen);
            _hud.State.DonateButton = true;
            _hud.Open("donate");
            Answer(null);
            Assert.IsFalse(_hud.WindowOpen, "server trả lời là Nạp Kim đang đóng");
        }

        [Test]
        public void Nothing_opens_without_a_connection()
        {
            _hud.DonateAsk = () => false;
            _hud.Open("donate");
            Assert.IsFalse(_hud.WindowOpen);
        }
    }
}
