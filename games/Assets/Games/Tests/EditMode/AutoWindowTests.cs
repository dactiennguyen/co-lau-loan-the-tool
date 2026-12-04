using System;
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
using FarmWindow = Games.Core.Specs.AutoFarmSpec.Window;
using TextDy = Games.UI.Specs.HudAutoSpec.TextDy;
using AutoSpec = Games.UI.Specs.HudAutoSpec;

namespace Games.Tests
{
    // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
    public sealed class AutoWindowTests
    {
        static readonly string[] Keys =
        {
            "cllt.auto_pick", "cllt.auto_repair", "cllt.auto_repair_slots", "cllt.auto_piece_priority", "cllt.auto_mp_potion", "cllt.auto_mp_pct",
        };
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
            _level = AutoPlay.Settings.Level;
            _potion = AutoPlay.Settings.Potion;
        }

        int _level;
        bool _potion;

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < Keys.Length; i++)
                if (_kept[i] != null) PlayerPrefs.SetString(Keys[i], _kept[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
            AutoPlay.Settings.PieceOrder = _order;
            AutoPlay.Settings.Level = _level;
            AutoPlay.Settings.Potion = _potion;
        }

        [Test]
        public void Default_piece_order_puts_star_before_drop_like_sqs_h()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 5, 4, 6 }, FarmWindow.DefaultPieceOrder, "sqs.h = 0,1,2,3,5,4,70");
            CollectionAssert.AreEqual(FarmWindow.DefaultPieceOrder, new AutoSettings().PieceOrder);
            CollectionAssert.AreEqual(FarmWindow.DefaultPieceOrder, new AutoPlayConfig().PieceOrder);
            int[] a = AutoPieces.Default();
            a[0] = 6;
            Assert.AreEqual(0, FarmWindow.DefaultPieceOrder[0], "bản chép, không sửa mảng của spec");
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
            CollectionAssert.AreEqual(FarmWindow.DefaultPieceOrder, o);
            Assert.AreEqual(5, AutoPieces.Move(o, 4, 1));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, o);

            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            Assert.AreEqual(FarmWindow.CustomOrderText, AutoPieces.State(o, -1, true, true, names));
            Assert.AreEqual("Đang chọn: Ngôi sao (hạng 6).", AutoPieces.State(o, 5, true, true, names));
            AutoPieces.Reset(o, out bool rows45, out bool heart);
            Assert.IsTrue(rows45 && heart, "sqs.reset 0x1a1771c: k = l = true");
            Assert.AreEqual(FarmWindow.DefaultOrderText, AutoPieces.State(o, -1, true, true, names));
            Assert.AreEqual(FarmWindow.CustomOrderText, AutoPieces.State(o, -1, false, true, names), "sqs.b: cần cả hai ô");
            Assert.AreEqual(FarmWindow.CustomOrderText, AutoPieces.State(o, -1, true, false, names));
            Assert.AreEqual(FarmWindow.CustomOrderText, AutoPieces.State(o, -1, true, true, names, true), "1.2.0 sqt.b 0x1a8ead8: m tích thì không mặc định");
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
            CollectionAssert.AreEqual(FarmWindow.DefaultPieceOrder, o);
            Assert.AreEqual((false, true), (e, h), "ui/prefs2.out: 'e=0' → k 0, l 1");
            Assert.IsFalse(AutoPieces.Read("o=1,1,2;e=1", o, out e, out h));
            CollectionAssert.AreEqual(FarmWindow.DefaultPieceOrder, o);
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

        static (GameObject canvas, Transform root, WorldHud hud) OpenWindow(string what = "auto", Action<WorldHud> before = null)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            var hud = new WorldHud((RectTransform)root.transform, null);
            before?.Invoke(hud);
            Assert.IsTrue(hud.Open(what));
            return (canvas, root.transform, hud);
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        [Test]
        public void Window_has_level_potions_and_repair_but_no_skills_or_pieces()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow();
            try
            {
                foreach (string gone in new[] { "SkillTitle", "SkillCheck 0", "SkillNote", "PieceTitle", "Pieces", "PieceState", "Rows45Note", "BeforeSkillNote" })
                    Assert.IsFalse(Exists(root, gone), gone + ": người dùng bỏ dải kỹ năng và mục thứ tự ăn quân");
                Assert.IsFalse(Exists(root, "< Trước") || Exists(root, "Mặc định"));
                Assert.IsFalse(Exists(root, "Check HP thấp thì ưu tiên ăn tim"));

                hud.State.AutoLevel = 1;
                Find<Button>(root, "LevelLabel 0").onClick.Invoke();
                Assert.AreEqual(0, hud.State.AutoLevel, "Thường");
                Find<Button>(root, "LevelCheck 1").onClick.Invoke();
                Assert.AreEqual(1, hud.State.AutoLevel, "Thông minh");

                bool hp = hud.State.AutoPotion;
                Press(root, "CheckLabel " + AutoSpec.Potions.Hp);
                Assert.AreEqual(!hp, hud.State.AutoPotion, "ô bình máu vẫn là AutoPlay.Settings.Potion");
                Assert.IsFalse(hud.State.AutoMpPotion, "bình mana mặc định tắt");
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Assert.IsTrue(hud.State.AutoMpPotion);
                Assert.AreEqual("on", PlayerPrefs.GetString("cllt.auto_mp_potion"), "lưu ngay");
                Assert.AreEqual(30, hud.State.AutoMpPotionPct, "mặc định 30");
                foreach (string name in new[] { "Percent", "MpPercent" })
                {
                    InputField f = Find<InputField>(root, name);
                    Assert.AreEqual("30", f.text);
                    Assert.AreEqual('\0', f.onValidateInput("", 0, '-'), name);
                    Assert.AreEqual('5', f.onValidateInput("", 0, '5'), name);
                    Assert.AreEqual(AutoSpec.PercentMax, f.characterLimit, name);
                }

                Image nonBox = Find<Image>(root, "Check Nón");
                Text nonLabel = Find<Text>(root, "CheckLabel Nón");
                Assert.IsFalse(nonBox.raycastTarget || nonLabel.raycastTarget, "Tự sửa tắt: 7 ô không bấm được");
                Assert.AreEqual(HudColorSpec.DisabledAlpha, nonBox.color.a, 1e-4f);
                Assert.AreEqual(HudColorSpec.DisabledAlpha * HudColorSpec.DisabledAlpha, nonLabel.color.a, 1e-4f, "mờ cả chữ (hai lần, đo ảnh)");
                Press(root, "CheckLabel Tự sửa đồ hỏng sau trận");
                Assert.IsTrue(nonBox.raycastTarget && nonLabel.raycastTarget);
                Assert.AreEqual(1, nonLabel.color.a, 1e-4f);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Mana_potion_prefs_round_trip_and_default_to_30()
        {
            var s = new HudState();
            Assert.IsFalse(s.AutoMpPotion);
            Assert.AreEqual(30, s.AutoMpPotionPct);
            s.AutoMpPotion = true;
            s.AutoMpPotionPct = 45;
            var t = new HudState();
            Assert.IsTrue(t.AutoMpPotion);
            Assert.AreEqual(45, t.AutoMpPotionPct);
            Assert.AreEqual("45", PlayerPrefs.GetString("cllt.auto_mp_pct"));
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: thứ tự mục Giờ → Quái đánh → Mức tự đánh → Bình máu, mana →
        // Nhặt rương, sửa đồ; hàng padTop rồi cao hàng như các mục 1.2.0.
        [Test]
        public void Window_rows_follow_the_custom_layout()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow();
            try
            {
                Transform t = Find<RectTransform>(root, "MobsTitle Rule").parent;
                float Y(string name) => -Find<RectTransform>(t, name).anchoredPosition.y / HudStageSpec.Scale;
                float X(string name) => Find<RectTransform>(t, name).anchoredPosition.x / HudStageSpec.Scale;
                Assert.AreEqual(10 + TextDy.Status, Y("Status"), 0.01f);
                Assert.AreEqual(30 + TextDy.Hint, Y("Second"), 0.01f);
                Assert.AreEqual(47 + TextDy.Hint, Y("StopNote"), 0.01f);
                Assert.AreEqual(76 + TextDy.Header, Y("MobsTitle"), 0.01f);
                Assert.AreEqual(99, Y("MobsTitle Rule"), 0.01f, "gạch: nhãn 20 + padTop 3");
                Assert.AreEqual(105 + TextDy.Hint, Y("MobsHint"), 0.01f);
                Assert.AreEqual(124, Y("Mobs"), 0.01f);
                Assert.AreEqual(318 + TextDy.Header, Y("LevelTitle"), 0.01f);
                Assert.AreEqual(347, Y("LevelCheck 0"), 0.01f);
                Assert.AreEqual(140, X("LevelCheck 1"), 0.01f);
                Assert.AreEqual(381 + TextDy.Hint, Y("LevelHelp"), 0.01f);
                float potions = 381 + AutoSpec.Line.Hint(AutoSpec.Level.HelpLines) + 14;
                Assert.AreEqual(potions + TextDy.Header, Y("PotionTitle"), 0.01f);
                Assert.AreEqual(potions + 29, Y("Percent"), 0.01f, "tiêu đề 25 + padTop 4");
                Assert.AreEqual(potions + 69, Y("MpPercent"), 0.01f, "hàng 36 + padTop 4");
                Assert.AreEqual(AutoSpec.Potions.X, X("Percent"), 0.01f);
                Assert.AreEqual(AutoSpec.Potions.X, X("MpPercent"), 0.01f, "hai ô số thẳng cột");
                float pick = potions + 69 + 36 + 14;
                Assert.AreEqual(pick + TextDy.Header, Y("PickTitle"), 0.01f);
                Assert.AreEqual(pick + 29 + TextDy.Hint, Y("PickNote"), 0.01f);
                Assert.AreEqual(pick + 48, Y("Check Tự nhặt rương rơi trong tầm"), 0.01f);
                Assert.AreEqual(pick + 84, Y("Check Tự sửa đồ hỏng sau trận"), 0.01f);
                Assert.AreEqual(pick + 120, Y("Check Nón"), 0.01f);
                Assert.AreEqual(pick + 156, Y("Check Cánh"), 0.01f);
                Assert.AreEqual(pick + 192, ((RectTransform)t).sizeDelta.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Header), Find<Text>(t, "PotionTitle").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Hint), Find<Text>(t, "MobsHint").color);
                Assert.AreEqual(UiColor.Of(Palette.Green), Find<Text>(t, "Status").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Rule), Find<Image>(t, "LevelTitle Rule").color);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: dòng [ô tích][icon hệ][hình quái][tên], bước 40, cả dòng là nút.
        [Test]
        public void Mob_rows_show_element_image_and_name_and_toggle_anywhere()
        {
            LogAssert.ignoreFailingMessages = true;
            string[] names = { "Hổ Vằn", "Báo Đốm", "Voi Mập", "Tiểu Yêu Dê", "Heo Tím" };
            int[] elements = { 0, 2, 4, 2, 2 };
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow("auto", h => h.AutoOpened += () =>
            {
                h.State.AutoMobs = new List<HudState.AutoMob>();
                for (int i = 0; i < names.Length; i++)
                    h.State.AutoMobs.Add(new HudState.AutoMob { Name = names[i], Level = 51 + i, Id = i + 1, Element = elements[i], Sprite = 100440 });
            });
            try
            {
                RectTransform view = Find<RectTransform>(root, "MobList");
                Assert.IsNotNull(view.GetComponent<RectMask2D>(), "dòng thừa bị cắt khi cuộn");
                Assert.AreEqual(12, AutoSpec.MobRow.Pad, 0.01f, "lề trên, dưới bằng nhau");
                Assert.AreEqual(124 + 12, -view.anchoredPosition.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(156, view.sizeDelta.y / HudStageSpec.Scale, 0.01f, "vừa đúng 4 dòng 36 cách 4: không dòng nào bị cắt nửa lúc đứng yên");
                RectTransform content = view.GetComponent<ScrollRect>().content;
                Assert.AreEqual(40 * names.Length - 4, content.sizeDelta.y / HudStageSpec.Scale, 0.01f,
                    "năm dòng vượt khung: cuộn, cuộn hết thì dòng cuối sát đáy vùng nhìn (lề 12)");
                for (int i = 0; i < names.Length; i++)
                {
                    RectTransform row = Find<RectTransform>(content, $"MobRow {names[i]} (Lv.{51 + i})");
                    Assert.AreEqual(40 * i, -row.anchoredPosition.y / HudStageSpec.Scale, 0.01f, names[i]);
                    Assert.AreEqual(AutoSpec.MobX, row.anchoredPosition.x / HudStageSpec.Scale, 0.01f);
                    var order = new List<string>();
                    foreach (Transform ch in row) order.Add(ch.name);
                    CollectionAssert.AreEqual(new[] { $"Check {names[i]} (Lv.{51 + i})", "Element", "MobImage", "Name" }, order,
                        "ô tích, icon hệ, hình quái, tên");
                    float Cx(string n) => ((RectTransform)row.Find(n)).anchoredPosition.x / HudStageSpec.Scale;
                    Assert.Less(Cx("Element"), Cx("MobImage"));
                    Assert.Less(Cx("MobImage"), Cx("Name"));
                    Assert.AreEqual($"{names[i]} (Lv.{51 + i})", row.Find("Name").GetComponent<Text>().text);
                    float Cy(string n)
                    {
                        var r = (RectTransform)row.Find(n);
                        return (-r.anchoredPosition.y + r.sizeDelta.y / 2) / HudStageSpec.Scale;
                    }
                    foreach (string n in new[] { "Element", "MobImage" })
                        Assert.AreEqual(AutoSpec.MobRow.H / 2, Cy(n), 0.01f, n + ": cùng đường giữa dọc của dòng");
                    Assert.AreEqual(AutoSpec.MobRow.H / 2 + AutoSpec.MobRow.CheckArtDy, Cy($"Check {names[i]} (Lv.{51 + i})"), 0.01f,
                        "ô thấy của checkbox-0 (8…60 / 64) giữa dòng");
                }
                Button bao = Find<Button>(content, "MobRow Báo Đốm (Lv.52)");
                bao.onClick.Invoke();
                Assert.IsTrue(hud.State.AutoMobs[1].Selected, "chạm đâu trên dòng cũng tích");
                bao.onClick.Invoke();
                Assert.IsFalse(hud.State.AutoMobs[1].Selected, "chạm lại thì bỏ");
                Assert.IsFalse(hud.State.AutoMobs[0].Selected);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Few_mob_rows_sit_centred_in_the_panel()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow("auto", h => h.AutoOpened += () =>
            {
                h.State.AutoMobs = new List<HudState.AutoMob>
                {
                    new HudState.AutoMob { Name = "Gà Điên", Level = 1, Id = 1, Element = 4 },
                    new HudState.AutoMob { Name = "Heo Mọi", Level = 7, Id = 2, Element = 2 },
                };
            });
            try
            {
                RectTransform content = Find<RectTransform>(root, "MobList").GetComponent<ScrollRect>().content;
                float Top(string n) => -Find<RectTransform>(content, n).anchoredPosition.y / HudStageSpec.Scale;
                float first = Top("MobRow Gà Điên (Lv.1)"), last = Top("MobRow Heo Mọi (Lv.7)") + AutoSpec.MobRow.H;
                Assert.AreEqual(156 - last, first, 0.01f, "hai dòng: khoảng trên bằng khoảng dưới");
                Assert.AreEqual(40, first, 0.01f, "2 · 40 − 4 = 76, (156 − 76) / 2 = 40");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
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

        static bool Exists(Transform root, string name)
        {
            foreach (Transform c in root.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return true;
            return false;
        }

        static bool HasText(Transform root, string text)
        {
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
                if (t.text == text) return true;
            return false;
        }
    }
}
