using System.Linq;
using Games.Core.Donate;
using Games.Core.Text;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Donate trong game (docs/app/hud-windows.md#nút-donate): hỏi server, chọn tiền, mã QR, quản trị đổi lúc đang mở.</summary>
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
            Bank = "MB Bank", Bin = "970422", AccountNumber = "0123456789", AccountName = "NGUYEN VAN A", Memo = "AHLT tester_01",
            Min = 10_000, Step = 1_000, Max = 1_000_000_000, Presets = presets,
        };

        Transform At(string path) => _root.transform.Find("Windows/Donate/Frame/Content/" + path) ?? Deep(path);

        Transform Deep(string path) => _root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Content" && t.parent.name == "Frame")
            .Select(t => t.Find(path)).LastOrDefault(t => t != null);

        [Test]
        public void The_menu_shows_donate_in_place_of_topup_only_while_the_server_allows_it()
        {
            _hud.Windows.Menu();
            Assert.IsNull(Tile("menu.item.topup"));
            Transform tile = Tile("menu.item.donate");
            Assert.IsNotNull(tile);
            tile.GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, _asked, "bấm mở cửa sổ Donate");

            _hud.State.DonateButton = false;
            _hud.Windows.Menu();
            Assert.IsNull(Tile("menu.item.donate"));
            Assert.IsNotNull(Tile("menu.item.ranking"));
        }

        Transform Tile(string key) => _hud.Windows.CurrentRoot.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == L.T(key));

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

        [Test]
        public void Says_donating_is_voluntary_and_what_the_money_is_for()
        {
            _hud.Open("donate");
            Answer(Info(20_000));
            string note = At("Note/Text").GetComponent<Text>().text;
            StringAssert.Contains("tự nguyện", note);
            StringAssert.Contains("Cảm ơn", note);
            StringAssert.Contains("phát triển game lâu dài", note);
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
            Assert.AreEqual("donate-anh-hung-loan-the-50000.png", name);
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
                Assert.AreEqual("AHLT tester_01", GUIUtility.systemCopyBuffer);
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
            Assert.IsFalse(_hud.WindowOpen, "server trả lời là donate đang đóng");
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
