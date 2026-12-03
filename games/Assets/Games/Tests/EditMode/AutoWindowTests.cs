using System.Collections.Generic;
using System.IO;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using W = Games.Core.Specs.AutoFarmSpec.Window;
using Dy = Games.UI.Specs.HudAutoSpec.TextDy;
using AutoSpec = Games.UI.Specs.HudAutoSpec;

namespace Games.Tests
{
    // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
    public sealed class AutoWindowTests
    {
        static readonly string[] Keys = { "cllt.auto_pick", "cllt.auto_repair", "cllt.auto_repair_slots", "cllt.auto_piece_priority" };
        readonly string[] _kept = new string[Keys.Length];
        int[] _order;

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                _kept[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetString(Keys[i]) : null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
            _order = (int[])AutoPlay.Settings.PieceOrder.Clone();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < Keys.Length; i++)
                if (_kept[i] != null) PlayerPrefs.SetString(Keys[i], _kept[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
            AutoPlay.Settings.PieceOrder = _order;
        }

        [Test]
        public void Default_piece_order_puts_star_before_drop_like_sqs_h()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 5, 4, 6 }, W.DefaultPieceOrder, "sqs.h = 0,1,2,3,5,4,70");
            CollectionAssert.AreEqual(W.DefaultPieceOrder, new AutoSettings().PieceOrder);
            CollectionAssert.AreEqual(W.DefaultPieceOrder, new AutoPlayConfig().PieceOrder);
            int[] a = AutoPieces.Default();
            a[0] = 6;
            Assert.AreEqual(0, W.DefaultPieceOrder[0], "bản chép, không sửa mảng của spec");
        }

        [Test]
        public void Tap_move_reset_and_state_line_follow_sqp()
        {
            Assert.AreEqual(3, AutoPieces.Tap(-1, 3));
            Assert.AreEqual(-1, AutoPieces.Tap(3, 3), "sqt 0x27d6644: chạm lại thì bỏ chọn");
            Assert.AreEqual(2, AutoPieces.Tap(3, 2));

            int[] o = AutoPieces.Default();
            Assert.AreEqual(-1, AutoPieces.Move(o, -1, 1), "chưa chọn: không đổi");
            Assert.AreEqual(0, AutoPieces.Move(o, 0, -1), "đầu: không đổi");
            Assert.AreEqual(6, AutoPieces.Move(o, 6, 1), "cuối: không đổi");
            CollectionAssert.AreEqual(W.DefaultPieceOrder, o);
            Assert.AreEqual(5, AutoPieces.Move(o, 4, 1));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, o);

            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            Assert.AreEqual(W.CustomOrderText, AutoPieces.State(o, -1, true, true, names));
            Assert.AreEqual("Đang chọn: Ngôi sao (hạng 6).", AutoPieces.State(o, 5, true, true, names));
            AutoPieces.Reset(o, out bool rows45, out bool heart);
            Assert.IsTrue(rows45 && heart, "sqs.reset 0x1a1771c: k = l = true");
            Assert.AreEqual(W.DefaultOrderText, AutoPieces.State(o, -1, true, true, names));
            Assert.AreEqual(W.CustomOrderText, AutoPieces.State(o, -1, false, true, names), "sqs.b: cần cả hai ô");
            Assert.AreEqual(W.CustomOrderText, AutoPieces.State(o, -1, true, false, names));
            Assert.AreEqual(W.CustomOrderText, AutoPieces.State(o, -1, true, true, names, true), "1.2.0 sqt.b 0x1a8ead8: m tích thì không mặc định");
            AutoPieces.Reset(o, out rows45, out heart, out bool before);
            Assert.IsTrue(rows45 && heart && !before, "sqt.reset 0x1a8de78: k = l = true, m = false");
        }

        [Test]
        public void Piece_priority_string_reads_like_sqs_a()
        {
            int[] o = new int[7];
            Assert.AreEqual("o=0,1,2,3,5,4,6;e=1;h=1", AutoPieces.Write(AutoPieces.Default(), true, true));
            Assert.IsTrue(AutoPieces.Read("o=1,0,2,3,5,4,6;e=0;h=1", o, out bool e, out bool h));
            CollectionAssert.AreEqual(new[] { 1, 0, 2, 3, 5, 4, 6 }, o);
            Assert.AreEqual((false, true), (e, h));
            Assert.IsFalse(AutoPieces.Read("e=0", o, out e, out h));
            CollectionAssert.AreEqual(W.DefaultPieceOrder, o);
            Assert.AreEqual((false, true), (e, h), "ui/prefs2.out: 'e=0' → k 0, l 1");
            Assert.IsFalse(AutoPieces.Read("o=1,1,2;e=1", o, out e, out h));
            CollectionAssert.AreEqual(W.DefaultPieceOrder, o);
            Assert.AreEqual((true, true), (e, h));
            Assert.IsFalse(AutoPieces.Read("o=0,1,2,3,5,4,99;e=1;h=0", o, out e, out h));
            Assert.AreEqual((true, false), (e, h));
            Assert.IsFalse(AutoPieces.Read("zzz", o, out e, out h));
            Assert.AreEqual((true, true), (e, h));
            Assert.IsFalse(AutoPieces.Read("", o, out e, out h));

            Assert.AreEqual("o=0,1,2,3,5,4,6;e=1;h=1;s=0", AutoPieces.Write(AutoPieces.Default(), true, true, false), "sqt.d 0x1a907bc thêm ;s=");
            Assert.IsTrue(AutoPieces.Read("o=0,1,2,3,5,4,6;e=1;h=1;s=1", o, out e, out h, out bool before));
            Assert.IsTrue(before);
            AutoPieces.Read("o=0,1,2,3,5,4,6;e=1;h=1", o, out e, out h, out before);
            Assert.IsFalse(before, "chuỗi 1.1.2 không có s= → tắt");
        }

        [Test]
        public void Potion_percent_is_digits_only_and_clamped_on_start()
        {
            Assert.IsTrue(AutoPieces.PotionChar('7'));
            Assert.IsFalse(AutoPieces.PotionChar('-'), "sqb.acceptChar 0x27948b8: chỉ 0–9");
            Assert.IsFalse(AutoPieces.PotionChar('a'));
            Assert.AreEqual(30, AutoPieces.PotionPct(""), "rỗng → 30");
            Assert.AreEqual(30, AutoPieces.PotionPct("  "));
            Assert.AreEqual(30, AutoPieces.PotionPct(null));
            Assert.AreEqual(1, AutoPieces.PotionPct("0"));
            Assert.AreEqual(100, AutoPieces.PotionPct("250"));
            Assert.AreEqual(7, AutoPieces.PotionPct("007"));
            Assert.AreEqual(45, AutoPieces.PotionPct(" 45 "));
        }

        [Test]
        public void Pick_repair_and_pieces_are_saved_on_every_change()
        {
            var s = new HudState();
            Assert.IsFalse(s.AutoPickChest, "sqlr.n(): chưa có tệp auto_pick → tắt");
            Assert.IsFalse(s.AutoRepair);
            Assert.AreEqual(127, s.AutoRepairMask);
            s.AutoPickChest = true;
            s.AutoRepairMask = 5;
            var t = new HudState();
            Assert.IsTrue(t.AutoPickChest);
            Assert.AreEqual(5, t.AutoRepairMask);
            Assert.AreEqual("on", PlayerPrefs.GetString("cllt.auto_pick"));

            AutoPlay.Settings.PieceOrder = new[] { 6, 5, 4, 3, 2, 1, 0 };
            s.AutoRows45 = false;
            s.AutoRows45BeforeSkill = true;
            s.SaveAutoPieces();
            AutoPlay.Settings.PieceOrder = AutoPieces.Default();
            t.LoadAutoPieces();
            CollectionAssert.AreEqual(new[] { 6, 5, 4, 3, 2, 1, 0 }, AutoPlay.Settings.PieceOrder);
            Assert.AreEqual((false, true), (t.AutoRows45, t.AutoHeartWhenLow));
            Assert.IsTrue(t.AutoRows45BeforeSkill);
        }

        static readonly (string m, string n, int w, int x)[] BarCases =
        {
            ("Đang tự động - còn 1:02:03", "Dừng", 274, 397),
            ("Tạm dừng - còn 0:59:59", "Tiếp tục", 269, 400),
            ("Tự động", "", 102, 483),
        };

        [Test]
        public void Bar_width_truncates_glyph_layout_like_sqg_b()
        {
            string path = Path.Combine(Application.dataPath, "GameAssets/fonts/msdf/chelthm.fnt.bytes");
            Assume.That(File.Exists(path), path);
            BmFontWidth f = BmFontWidth.Parse(File.ReadAllText(path));
            Assert.AreEqual(48, f.Size);
            Assert.AreEqual(177, (int)f.Width("Đang tự động - còn 1:02:03", 14), "ui/fontw.out 177,625");
            Assert.AreEqual(33, (int)f.Width("Dừng", 14));
            Assert.AreEqual(154, (int)f.Width("Tạm dừng - còn 0:59:59", 14));
            Assert.AreEqual(51, (int)f.Width("Tiếp tục", 14));
            Assert.AreEqual(52, (int)f.Width("Tự động", 14));
            Assert.AreEqual(0, f.Width("", 14));
        }

        [Test]
        public void Bar_layout_uses_the_game_font_and_half_up_x()
        {
            Assume.That(HudArt.Load() != null && HudArt.Load().HeadingWidth != null, "HudArt.headingMetrics");
            foreach ((string m, string n, int w, int x) in BarCases)
            {
                (float o, float bw, float bx) = AutoBar.Layout(m, n, HudStageSpec.Width);
                Assert.AreEqual(w, bw, m);
                Assert.AreEqual(x, bx, m);
            }
            Assert.AreEqual(221, AutoBar.Layout("Đang tự động - còn 1:02:03", "Dừng", 1068).o, "o = 177 + 44");
            Assert.AreEqual(483, AutoBar.Layout("Tự động", "", 1067).x, "(1067 − 102) / 2 = 482,5 → 483 (Math.round nửa lên, không về chẵn)");
        }

        [Test]
        public void Window_controls_toggle_toast_and_disable_like_the_binary()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                AutoPlay.Settings.PieceOrder = AutoPieces.Default();
                hud.State.LoadAutoPieces();
                Assert.IsTrue(hud.Open("auto"));
                Text state = Find<Text>(root.transform, "PieceState");
                Assert.AreEqual(W.DefaultOrderText, state.text);

                Press(root.transform, "Sau >");
                Assert.IsTrue(HasText(canvas.transform, W.PickPieceFirst), "squ 0x27d77fc: toast khi chưa chọn");

                Transform pieces = Find<Transform>(root.transform, "Pieces");
                Find<Button>(pieces, "Ngôi sao").onClick.Invoke();
                Assert.AreEqual("Đang chọn: Ngôi sao (hạng 5).", state.text);
                Find<Button>(pieces, "Ngôi sao").onClick.Invoke();
                Assert.AreEqual(W.DefaultOrderText, state.text, "chạm lại thì bỏ chọn");

                Press(root.transform, "CheckLabel HP thấp thì ưu tiên ăn tim");
                Assert.IsFalse(hud.State.AutoHeartWhenLow);
                Assert.AreEqual(W.CustomOrderText, state.text, "bỏ một ô: không còn mặc định, vẽ lại ngay");
                Assert.AreEqual("o=0,1,2,3,5,4,6;e=1;h=0;s=0", PlayerPrefs.GetString("cllt.auto_piece_priority"), "lưu ngay");
                Press(root.transform, "Mặc định");
                Assert.IsTrue(hud.State.AutoHeartWhenLow, "Mặc định tích lại hai ô");
                Assert.AreEqual(W.DefaultOrderText, state.text);

                Assert.IsFalse(hud.State.AutoRows45BeforeSkill, "1.2.0: ô mới mặc định tắt");
                Press(root.transform, "CheckLabel Ăn hàng 4, 5 trước khi dùng kỹ năng");
                Assert.IsTrue(hud.State.AutoRows45BeforeSkill);
                Assert.AreEqual(W.CustomOrderText, state.text, "sqt.b: m tích → tự đặt");
                Assert.AreEqual("o=0,1,2,3,5,4,6;e=1;h=1;s=1", PlayerPrefs.GetString("cllt.auto_piece_priority"));
                Press(root.transform, "Mặc định");
                Assert.IsFalse(hud.State.AutoRows45BeforeSkill, "sqt.reset: m = false");
                Assert.AreEqual(W.DefaultOrderText, state.text);

                Image nonBox = Find<Image>(root.transform, "Check Nón");
                Text nonLabel = Find<Text>(root.transform, "CheckLabel Nón");
                Assert.IsFalse(nonBox.raycastTarget || nonLabel.raycastTarget, "Tự sửa tắt: 7 ô không bấm được");
                Assert.AreEqual(HudColorSpec.DisabledAlpha, nonBox.color.a, 1e-4f);
                Assert.AreEqual(HudColorSpec.DisabledAlpha * HudColorSpec.DisabledAlpha, nonLabel.color.a, 1e-4f, "mờ cả chữ (hai lần, đo ảnh)");
                Press(root.transform, "CheckLabel Tự sửa đồ hỏng sau trận");
                Assert.IsTrue(nonBox.raycastTarget && nonLabel.raycastTarget);
                Assert.AreEqual(1, nonLabel.color.a, 1e-4f);

                InputField pct = Find<InputField>(root.transform, "Percent");
                Assert.AreEqual('\0', pct.onValidateInput("", 0, '-'));
                Assert.AreEqual('5', pct.onValidateInput("", 0, '5'));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động: bảng vị trí theo hàm dựng sqa / sqs / sqo và cỡ phông MSDF.
        [Test]
        public void Window_rows_follow_the_1_2_0_table_layout()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                AutoPlay.Settings.PieceOrder = AutoPieces.Default();
                hud.State.LoadAutoPieces();
                Assert.IsTrue(hud.Open("auto"));
                Transform t = Find<RectTransform>(root.transform, "MobsTitle Rule").parent;
                float Y(string name) => -Find<RectTransform>(t, name).anchoredPosition.y / HudStageSpec.Scale;
                float X(string name) => Find<RectTransform>(t, name).anchoredPosition.x / HudStageSpec.Scale;
                Assert.AreEqual(10 + Dy.Status, Y("Status"), 0.01f);
                Assert.AreEqual(30 + Dy.Hint, Y("Second"), 0.01f);
                Assert.AreEqual(47 + Dy.Hint, Y("StopNote"), 0.01f, "1.2.0: dòng dừng lên đầu cửa sổ");
                Assert.AreEqual(76 + Dy.Header, Y("MobsTitle"), 0.01f);
                Assert.AreEqual(99, Y("MobsTitle Rule"), 0.01f, "gạch: nhãn 20 + padTop 3");
                Assert.AreEqual(105 + Dy.Hint, Y("MobsHint"), 0.01f);
                Assert.AreEqual(124, Y("Mobs"), 0.01f);
                Assert.AreEqual(318 + Dy.Header, Y("SkillTitle"), 0.01f);
                Assert.AreEqual(347 + Dy.Hint, Y("SkillHint"), 0.01f);
                Assert.AreEqual(438 + Dy.Hint, Y("SkillNote"), 0.01f);
                Assert.AreEqual(459, Y("Percent"), 0.01f);
                Assert.AreEqual(251, X("Percent"), 0.01f);
                Assert.AreEqual(509 + Dy.Header, Y("PieceTitle"), 0.01f);
                Assert.AreEqual(538 + Dy.Hint, Y("PieceHelp"), 0.01f);
                Assert.AreEqual(572, Y("Pieces"), 0.01f);
                Assert.AreEqual(634 + Dy.Hint, Y("PieceState"), 0.01f);
                Assert.AreEqual(655, Y("< Trước"), 0.01f);
                Assert.AreEqual(701, Y("Check Ưu tiên ăn hàng 4, 5 (được thêm lượt)"), 0.01f);
                Assert.AreEqual(735 + Dy.Hint, Y("Rows45Note"), 0.01f);
                Assert.AreEqual(775, Y("Check HP thấp thì ưu tiên ăn tim"), 0.01f);
                Assert.AreEqual(817, Y("Check Ăn hàng 4, 5 trước khi dùng kỹ năng"), 0.01f);
                Assert.AreEqual(851 + Dy.Hint, Y("BeforeSkillNote"), 0.01f);
                Assert.AreEqual(36, X("BeforeSkillNote"), 0.01f);
                Assert.AreEqual(895 + Dy.Header, Y("PickTitle"), 0.01f, "như sqa(): mục nhặt / sửa ngay sau khối thứ tự quân");
                Assert.IsNull(t.Find("LevelTitle"), "không còn hàng Mức tự đánh của bản làm lại");
                Assert.AreEqual(924 + Dy.Hint, Y("PickNote"), 0.01f);
                Assert.AreEqual(943, Y("Check Tự nhặt rương rơi trong tầm"), 0.01f);
                Assert.AreEqual(979, Y("Check Tự sửa đồ hỏng sau trận"), 0.01f);
                Assert.AreEqual(1015, Y("Check Nón"), 0.01f);
                Assert.AreEqual(1051, Y("Check Cánh"), 0.01f);
                Assert.AreEqual(1087, ((RectTransform)t).sizeDelta.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Header), Find<Text>(t, "MobsTitle").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Hint), Find<Text>(t, "MobsHint").color);
                Assert.AreEqual(UiColor.Of(Palette.Green), Find<Text>(t, "Status").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Rule), Find<Image>(t, "MobsTitle Rule").color);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động: danh sách quái là ScrollPane riêng cao 180 (cắt 14 trên, dưới).
        [Test]
        public void Mob_list_is_one_checkbox_per_mob_in_its_own_clipped_scroll()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                string[] names = { "Báo Đốm", "Heo Tím", "Hổ Vằn", "Voi Mập", "Tiểu Yêu Dê" };
                hud.AutoOpened += () =>
                {
                    hud.State.AutoMobs = new List<HudState.AutoMob>();
                    for (int i = 0; i < names.Length; i++) hud.State.AutoMobs.Add(new HudState.AutoMob { Name = names[i], Level = 51 + i, Id = i + 1 });
                };
                Assert.IsTrue(hud.Open("auto"));
                RectTransform view = Find<RectTransform>(root.transform, "MobList");
                Assert.IsNotNull(view.GetComponent<RectMask2D>(), "dòng thừa bị cắt");
                Assert.IsNotNull(view.GetComponent<ScrollRect>(), "cuộn riêng trong khung");
                Assert.AreEqual(124 + AutoSpec.MobsClip, -view.anchoredPosition.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(AutoSpec.MobsH - 2 * AutoSpec.MobsClip, view.sizeDelta.y / HudStageSpec.Scale, 0.01f);
                RectTransform content = view.GetComponent<ScrollRect>().content;
                Assert.AreEqual(34 * names.Length, content.sizeDelta.y / HudStageSpec.Scale, 0.01f, "mỗi dòng 34");
                for (int i = 0; i < names.Length; i++)
                {
                    RectTransform box = Find<RectTransform>(content, $"Check {names[i]} (Lv.{51 + i})");
                    Assert.AreEqual(AutoSpec.MobDy - AutoSpec.MobsClip + 34 * i, -box.anchoredPosition.y / HudStageSpec.Scale, 0.01f, names[i]);
                    Assert.AreEqual(AutoSpec.MobX, box.anchoredPosition.x / HudStageSpec.Scale, 0.01f);
                }
                Press(content, "CheckLabel Heo Tím (Lv.52)");
                Assert.IsTrue(hud.State.AutoMobs[1].Selected, "chạm chữ cũng tích, như CheckBox của scene2d");
                Press(content, "Check Heo Tím (Lv.52)");
                Assert.IsFalse(hud.State.AutoMobs[1].Selected, "chạm lại thì bỏ");
                Assert.IsFalse(hud.State.AutoMobs[0].Selected);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Palette_auto_colours_are_sql_clinit_values()
        {
            Assert.AreEqual(0xA0520Cu, Palette.Auto.Header, "sql.a = new Color(0xa0520cff)");
            Assert.AreEqual(0xE2C38Au, Palette.Auto.Rule, "sql.b");
            Assert.AreEqual(0x6B7280u, Palette.Auto.Hint, "sql.c");
            Assert.AreEqual(0x0F7A24u, Palette.Green, "sql.d");
            Assert.AreEqual(25, HudAutoSpec.Header.H);
            Assert.AreEqual(15, HudAutoSpec.Line.Hint(1));
            Assert.AreEqual(30, HudAutoSpec.Line.Hint(2));
            Assert.AreEqual(59, HudAutoSpec.Line.Hint(4));
        }

        static void Press(Transform root, string nameOrLabel)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                Text t = b.GetComponentInChildren<Text>(true);
                if (b.name == nameOrLabel || t != null && t.text == nameOrLabel)
                {
                    b.onClick.Invoke();
                    return;
                }
            }
            Assert.Fail("không thấy nút " + nameOrLabel);
        }

        static T Find<T>(Transform root, string name) where T : Component
        {
            foreach (T c in root.GetComponentsInChildren<T>(true))
                if (c.name == name) return c;
            Assert.Fail("không thấy " + name);
            return null;
        }

        static bool HasText(Transform root, string text)
        {
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
                if (t.text == text) return true;
            return false;
        }
    }
}
