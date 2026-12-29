using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Art;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Skills;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using FarmWindow = Games.Core.AutoFarm.AutoFarmSpec.Window;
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
            "cllt.auto_hp_min", "cllt.auto_hp_max", "cllt.auto_mp_min", "cllt.auto_mp_max", "cllt.auto_mp_raised", "cllt.auto_fast_farm",
            "cllt.auto_pick_kinds", "cllt.auto_pick_kinds_2", "cllt.auto_pick_qualities", "cllt.auto_pick_genders", "cllt.auto_ring", "cllt.auto_ring_unlocked",
        };
        readonly string[] _kept = new string[Keys.Length];

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                _kept[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetString(Keys[i]) : null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < Keys.Length; i++)
                if (_kept[i] != null) PlayerPrefs.SetString(Keys[i], _kept[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
        }

        [Test]
        public void Pick_kinds_saved_before_materials_split_follow_the_item_box()
        {
            PlayerPrefs.SetString("cllt.auto_pick_kinds", "13");
            Assert.AreEqual(29, HudPrefs.AutoPickKinds, "bản cũ bỏ Đá, có Đồ: thêm Nguyên liệu");
            PlayerPrefs.SetString("cllt.auto_pick_kinds", "14");
            Assert.AreEqual(14, HudPrefs.AutoPickKinds, "bản cũ bỏ Đồ: Nguyên liệu cũng bỏ");
            HudPrefs.AutoPickKinds = 15;
            Assert.AreEqual(15, HudPrefs.AutoPickKinds, "bản mới chỉ bỏ Nguyên liệu: giữ nguyên, không suy từ ô Đồ");
        }

        [Test]
        public void Default_piece_order_puts_star_before_drop_like_sqs_h()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 5, 4, 6 }, AutoPlaySpec.DefaultPieceOrder, "sqs.h = 0,1,2,3,5,4,70");
            CollectionAssert.AreEqual(AutoPlaySpec.DefaultPieceOrder, new AutoSettings().PieceOrder);
            CollectionAssert.AreEqual(AutoPlaySpec.DefaultPieceOrder, new AutoPlayConfig().PieceOrder);
            int[] a = AutoPieces.Default();
            a[0] = 6;
            Assert.AreEqual(0, AutoPlaySpec.DefaultPieceOrder[0], "bản chép, không sửa mảng của spec");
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
            CollectionAssert.AreEqual(AutoPlaySpec.DefaultPieceOrder, o);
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
            CollectionAssert.AreEqual(AutoPlaySpec.DefaultPieceOrder, o);
            Assert.AreEqual((false, true), (e, h), "ui/prefs2.out: 'e=0' → k 0, l 1");
            Assert.IsFalse(AutoPieces.Read("o=1,1,2;e=1", o, out e, out h));
            CollectionAssert.AreEqual(AutoPlaySpec.DefaultPieceOrder, o);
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
            Assert.AreEqual(50, AutoPieces.PotionPct("", AutoFarmSpec.Window.HpEmpty), "ô bình máu rỗng → 50");
            Assert.AreEqual((50, 30), (new AutoSettings().PotionPct, new AutoPlayConfig().MpPotionPct), "mặc định: máu 50, mana 30");
            Assert.AreEqual((1, 3), AutoPieces.PotionCount("", null), "số bình rỗng → 1 và 3");
            Assert.AreEqual((1, 10), AutoPieces.PotionCount("", null, AutoPlaySpec.PotionCount.DefaultManaMax), "bình mana rỗng → 1 và 10");
            Assert.AreEqual((2, 5), AutoPieces.PotionCount(" 2 ", "5"));
            Assert.AreEqual((0, 1), AutoPieces.PotionCount("0", "0"), "tối thiểu 0 được, tối đa ít nhất 1");
            Assert.AreEqual((4, 4), AutoPieces.PotionCount("4", "2"), "tối đa nhỏ hơn tối thiểu: lấy bằng tối thiểu");
        }

        [Test]
        public void Pick_repair_and_pieces_are_saved_on_every_change()
        {
            var s = new HudState();
            Assert.IsTrue(s.Auto.PickChest, "chưa có tệp auto_pick → bật (chủ game chọn, game gốc tắt)");
            Assert.IsFalse(s.Auto.Repair);
            Assert.AreEqual(127, s.Auto.RepairMask);
            s.Auto.PickChest = false;
            s.Auto.RepairMask = 5;
            var t = new HudState();
            Assert.IsFalse(t.Auto.PickChest);
            Assert.AreEqual(5, t.Auto.RepairMask);
            Assert.AreEqual("off", PlayerPrefs.GetString("cllt.auto_pick"));

            s.Auto.Config.PieceOrder = new[] { 6, 5, 4, 3, 2, 1, 0 };
            s.Auto.Rows45 = false;
            s.Auto.Rows45BeforeSkill = true;
            s.Auto.SavePieces();
            CollectionAssert.AreEqual(AutoPieces.Default(), t.Auto.Config.PieceOrder);
            t.Auto.LoadPieces();
            CollectionAssert.AreEqual(new[] { 6, 5, 4, 3, 2, 1, 0 }, t.Auto.Config.PieceOrder);
            Assert.AreEqual((false, true), (t.Auto.Rows45, t.Auto.HeartWhenLow));
            Assert.IsTrue(t.Auto.Rows45BeforeSkill);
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

        static List<OwnedSkill> Learnt(params int[] ids)
        {
            var list = new List<OwnedSkill>();
            foreach (int id in ids) list.Add(new OwnedSkill(id, 1, BattleSkillSpec.Cost(id)));
            return list;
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
        public void Window_has_potions_and_repair_but_no_level_or_pieces()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow();
            try
            {
                foreach (string gone in new[] { "PieceTitle", "Pieces", "PieceState", "Rows45Note", "BeforeSkillNote" })
                    Assert.IsFalse(Exists(root, gone), gone + ": người dùng bỏ mục thứ tự ăn quân");
                Assert.IsTrue(Exists(root, "NoSkill"), "chưa học kỹ năng: chữ Chưa học kỹ năng nào thay dải chưởng ưu tiên");
                Assert.IsFalse(Exists(root, "< Trước") || Exists(root, "Mặc định"));
                Assert.IsFalse(Exists(root, "Check HP thấp thì ưu tiên ăn tim"));

                Assert.IsFalse(Exists(root, "LevelTitle") || Exists(root, "LevelCheck 0"), "không còn chọn mức: luôn Thông minh");

                Assert.IsTrue(hud.State.Auto.Potion, "bình máu mặc định bật");
                Assert.IsTrue(Find<InputField>(root, "HpMin").gameObject.activeInHierarchy, "nên hàng số bình máu hiện sẵn");
                Assert.AreEqual(("1", "3"), (Find<InputField>(root, "HpMin").text, Find<InputField>(root, "HpMax").text));
                Press(root, "CheckLabel " + AutoSpec.Potions.Hp);
                Settle(root);
                Assert.IsFalse(hud.State.Auto.Potion, "ô bình máu vẫn là AutoConfig.Potion");
                Assert.IsFalse(Find<InputField>(root, "HpMin").gameObject.activeInHierarchy, "bỏ tích thì ẩn");
                Assert.IsFalse(hud.State.Auto.MpPotion, "bình mana mặc định tắt");
                Assert.IsFalse(Find<InputField>(root, "MpMin").gameObject.activeInHierarchy, "chưa tích ô mana: ẩn hàng số bình mỗi trận");
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Settle(root);
                Assert.IsTrue(hud.State.Auto.MpPotion);
                foreach ((string name, string value) in new[] { ("MpMin", "1"), ("MpMax", "10") })
                {
                    InputField count = Find<InputField>(root, name);
                    Assert.IsTrue(count.gameObject.activeInHierarchy, name + ": tích thì hiện");
                    Assert.AreEqual(value, count.text, name);
                    Assert.AreEqual(AutoSpec.Potions.CountChars, count.characterLimit, name);
                }
                Assert.AreEqual("on", PlayerPrefs.GetString("cllt.auto_mp_potion"), "lưu ngay");
                Sprite on = Find<Image>(root, "Check " + AutoSpec.Potions.Mp).sprite; // vừa tích ở trên
                Assert.IsNotNull(on);
                bool Ticked(string label) => Find<Image>(root, "Check " + label).sprite == on;
                Assert.AreEqual((true, false), (Ticked(AutoSpec.Timed.Smart), Ticked(AutoSpec.Timed.Fast)), "Luyện Ngục mặc định Thông minh");
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Press(root, "CheckLabel " + AutoSpec.Timed.Fast);
                Assert.AreEqual((false, true), (Ticked(AutoSpec.Timed.Smart), Ticked(AutoSpec.Timed.Fast)), "chọn một");
                Assert.IsTrue(hud.State.Auto.MpPotion && Ticked(AutoSpec.Potions.Mp), "Farm nhanh thì tích luôn ô bình mana");
                Assert.IsTrue(hud.State.Auto.Config.FastFarm, "đưa ngay vào tự đánh");
                Assert.AreEqual(("10", "10"), (Find<InputField>(root, "HpMax").text, Find<InputField>(root, "MpMax").text), "ô tối đa hiện số mới");
                Find<InputField>(root, "MpMax").text = "7";
                Find<InputField>(root, "MpMax").onEndEdit.Invoke("7");
                Assert.AreEqual((1, 7), hud.State.Auto.MpPotionCount, "gõ xong là lưu, không cần bấm Bắt đầu");
                Assert.AreEqual("on", PlayerPrefs.GetString("cllt.auto_fast_farm"));
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Assert.AreEqual((true, false), (Ticked(AutoSpec.Timed.Smart), Ticked(AutoSpec.Timed.Fast)), "bỏ ô bình mana thì về Thông minh");
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Press(root, "CheckLabel " + AutoSpec.Timed.Smart);
                Assert.IsFalse(hud.State.Auto.FastFarm);
                Settle(root);
                Assert.AreEqual(30, hud.State.Auto.MpPotionPct, "mặc định 30");
                foreach (string name in new[] { "Percent", "MpPercent" })
                {
                    InputField f = Find<InputField>(root, name);
                    Assert.AreEqual(name == "Percent" ? "50" : "30", f.text);
                    Assert.AreEqual('\0', f.onValidateInput("", 0, '-'), name);
                    Assert.AreEqual('5', f.onValidateInput("", 0, '5'), name);
                    Assert.AreEqual(AutoSpec.PercentMax, f.characterLimit, name);
                }

                Image nonBox = Find<Image>(root, "Check Nón");
                Assert.IsFalse(nonBox.gameObject.activeInHierarchy, "Tự sửa tắt: 7 ô ẩn hẳn (không mờ)");
                Assert.IsFalse(Exists(root, "Check Tự nhặt rương rơi trong tầm"), "nhặt rương ở Cài đặt › NHẶT ĐỒ");
                Assert.IsFalse(Exists(root, "Check Đá"));
                Press(root, "CheckLabel Tự sửa đồ hỏng trước khi đánh");
                Settle(root);
                Assert.IsTrue(nonBox.gameObject.activeInHierarchy);
                Assert.AreEqual(1, nonBox.color.a, 1e-4f);
                Assert.AreEqual(AutoPickKinds.All, hud.State.Auto.PickKinds, "mặc định nhặt mọi loại");
                Assert.IsFalse(HasText(root, "Chỉ tự dừng khi hết giờ tự động."), "ô thua thay dòng này");
                InputField loss = Find<InputField>(root, "LossLimit");
                Assert.AreEqual("10", loss.text, "mặc định thua 10 trận thì dừng");
                Assert.AreEqual('\0', loss.onValidateInput("", 0, 'a'));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
        [Test]
        public void Settings_gear_filters_slide_under_the_item_box_and_are_saved()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow();
            try
            {
                Assert.IsTrue(hud.Open("settings"));
                AutoState auto = hud.State.Auto;
                Assert.AreEqual(15, auto.PickQualities, "mặc định nhặt cả bốn phẩm chất");
                Assert.AreEqual(3, auto.PickGenders, "mặc định nhặt cả đồ nam lẫn đồ nữ");
                var boxes = new List<Image>();
                foreach (string name in new[] { "Đồ nam", "Đồ nữ", "Thường", "Hiếm", "Quý", "Sử Thi" }) boxes.Add(Find<Image>(root, "Check " + name));
                Image item = Find<Image>(root, "Check Đồ"), material = Find<Image>(root, "Check Nguyên liệu");
                float Y(Image i) => i.transform.position.y;
                float step = Y(boxes[0]) - Y(boxes[2]);
                Assert.Greater(step, 0);
                foreach (Image b in boxes)
                {
                    Assert.IsTrue(b.gameObject.activeInHierarchy, "có ô Đồ: mở sẵn");
                    Assert.Greater(b.transform.position.x, item.transform.position.x, "lùi vào trong ô Đồ: " + b.name);
                    Assert.Less(Y(b), Y(item));
                    Assert.Greater(Y(b), Y(material), b.name + " nằm giữa Đồ và Nguyên liệu");
                }
                float open = Y(material), sound = Find<Text>(root, "ÂM THANH").transform.position.y;

                Press(root, "Check Đồ");
                Settle(root);
                foreach (Image b in boxes) Assert.IsFalse(b.gameObject.activeInHierarchy, "bỏ ô Đồ thì thu lại: " + b.name);
                Assert.AreEqual(2 * step, Y(material) - open, step * 0.01f, "các dòng dưới dời lên hai hàng");
                Assert.AreEqual(2 * step, Find<Text>(root, "ÂM THANH").transform.position.y - sound, step * 0.01f);
                Press(root, "Check Đồ");
                Settle(root);
                Assert.IsTrue(boxes[0].gameObject.activeInHierarchy);
                Assert.AreEqual(open, Y(material), step * 0.01f);

                Press(root, "Check Tự nhặt rương rơi trong tầm sau trận");
                foreach (Image b in boxes) Assert.Less(b.color.a, 1, "tắt Tự nhặt: mờ như các loại đồ");
                Press(root, "Check Đồ nữ");
                Press(root, "Check Thường");
                Press(root, "Check Hiếm");
                var again = new HudState();
                Assert.AreEqual(1, again.Auto.PickGenders, "lưu ngay, còn Đồ nam");
                Assert.AreEqual(12, again.Auto.PickQualities, "còn Quý và Sử Thi");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục
        [Test]
        public void Ring_swap_boxes_start_off_say_same_tier_only_and_are_saved()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow();
            try
            {
                Assert.IsFalse(hud.State.Auto.SwapRing);
                Assert.IsFalse(hud.State.Auto.SwapUnlockedRing);
                Assert.IsTrue(HasText(root, "Chỉ đổi sang nhẫn Luyện Ngục cùng cấp có trong túi."));
                Image unlocked = Find<Image>(root, "Check Dùng cả nhẫn chưa khóa (đeo vào sẽ bị khóa)");
                Assert.IsFalse(unlocked.gameObject.activeInHierarchy);
                Press(root, "CheckLabel Tự đổi nhẫn Luyện Ngục khi hỏng");
                Settle(root);
                Assert.IsTrue(unlocked.gameObject.activeInHierarchy);
                Press(root, "CheckLabel Dùng cả nhẫn chưa khóa (đeo vào sẽ bị khóa)");
                var again = new HudState();
                Assert.IsTrue(again.Auto.SwapRing && again.Auto.SwapUnlockedRing, "lưu ngay");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động: chưởng tự đánh dùng tích nhiều (chủ game 11/12), chạm lại thì bỏ, ghi thẳng vào
        // AutoPlayConfig.Skills theo thứ tự đã học.
        [Test]
        public void Skill_strip_picks_many_in_learnt_order_and_toggles_off()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow(before: h =>
            {
                h.State.Skills = Learnt(4000, 4001, 4005);
                h.State.Skills.Add(new OwnedSkill(4002, 0, 50));
                h.State.Auto.PickedSkills.Clear();
            });
            try
            {
                Assert.IsFalse(Exists(root, "Skill 4002"), "kỹ năng chưa học không có trong dải");
                Assert.AreEqual(AutoSpec.Skill.None, Find<Text>(root, "SkillNote").text);
                Find<Button>(root, "Skill 4005").onClick.Invoke();
                CollectionAssert.AreEqual(new[] { 4005 }, hud.State.Auto.Config.Skills, "tự đánh đọc AutoPlayConfig.Skills");
                StringAssert.StartsWith(SkillTreeSpec.Auto.Picked, Find<Text>(root, "SkillNote").text, "một chưởng: tên và nội lực cần");
                Find<Button>(root, "SkillCheck 4000").onClick.Invoke();
                CollectionAssert.AreEqual(new[] { 4000, 4005 }, hud.State.Auto.PickedSkills, "tích thêm, giữ thứ tự đã học");
                Assert.AreEqual(AutoSpec.Skill.Many(2), Find<Text>(root, "SkillNote").text);
                Find<Button>(root, "SkillCheck 4000").onClick.Invoke();
                CollectionAssert.AreEqual(new[] { 4005 }, hud.State.Auto.PickedSkills, "chạm lại thì bỏ");
                Find<Button>(root, "Skill 4005").onClick.Invoke();
                CollectionAssert.IsEmpty(hud.State.Auto.PickedSkills);
                Assert.AreEqual(AutoSpec.Skill.None, Find<Text>(root, "SkillNote").text);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_warns_when_only_support_skills_are_ticked()
        {
            LogAssert.ignoreFailingMessages = true;
            int saved = 0;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow(before: h =>
            {
                h.State.Skills = Learnt(1001, 1003, 2001);
                h.State.Auto.PickedSkills.Clear();
                h.State.Auto.SkillsPicked = () => saved++;
            });
            try
            {
                string Note() => Find<Text>(root, "SkillNote").text;
                Find<Button>(root, "Skill 2001").onClick.Invoke();
                Assert.AreEqual(1, saved, "tích là lưu ngay");
                Assert.AreNotEqual(AutoSpec.Skill.NoPump, Note(), "Thông minh: không báo");
                Press(root, "CheckLabel " + AutoSpec.Timed.Fast);
                Assert.AreEqual(AutoSpec.Skill.NoPump, Note());
                foreach (int pump in new[] { 1001, 1003 })
                {
                    Find<Button>(root, "Skill " + pump).onClick.Invoke();
                    Assert.AreEqual(AutoSpec.Skill.Many(2), Note(), "thêm chưởng đánh hay Hỏa Kiếm Thuật thì hết báo");
                    Find<Button>(root, "Skill " + pump).onClick.Invoke();
                }
                Press(root, "CheckLabel " + AutoSpec.Timed.Smart);
                Assert.AreNotEqual(AutoSpec.Skill.NoPump, Note(), "về Thông minh thì hết báo");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        // Tẩy điểm kỹ năng: chưởng đã tích mà không còn học thì bỏ tích lúc mở cửa sổ (ghi chú đếm đúng, học lại không tự tích).
        [Test]
        public void Skill_strip_drops_picks_that_are_no_longer_learnt()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow(before: h =>
            {
                h.State.Skills = Learnt(4000, 4005);
                h.State.Auto.PickedSkills.Clear();
                h.State.Auto.PickedSkills.AddRange(new[] { 4000, 4001, 4005 });
            });
            try
            {
                CollectionAssert.AreEqual(new[] { 4000, 4005 }, hud.State.Auto.PickedSkills);
                Assert.AreEqual(AutoSpec.Skill.Many(2), Find<Text>(root, "SkillNote").text);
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
            Assert.IsFalse(s.Auto.MpPotion);
            Assert.AreEqual(30, s.Auto.MpPotionPct);
            s.Auto.MpPotion = true;
            s.Auto.MpPotionPct = 45;
            var t = new HudState();
            Assert.IsTrue(t.Auto.MpPotion);
            Assert.AreEqual(45, t.Auto.MpPotionPct);
            Assert.AreEqual("45", PlayerPrefs.GetString("cllt.auto_mp_pct"));
            Assert.AreEqual(((1, 3), (1, 10)), (t.Auto.PotionCount, t.Auto.MpPotionCount), "số bình mỗi trận mặc định");
            t.Auto.PotionCount = (0, 2);
            Assert.AreEqual((0, 2), (t.Auto.Config.PotionMin, t.Auto.Config.PotionMax));
            t.Auto.FastFarm = true;
            Assert.AreEqual(((0, 10), (1, 10)), (t.Auto.PotionCount, t.Auto.MpPotionCount), "chọn Farm nhanh thì tối đa lên ít nhất 10 bình, tối thiểu giữ nguyên");
            t.Auto.MpPotionCount = (2, 12);
            t.Auto.FastFarm = true;
            Assert.AreEqual((2, 12), t.Auto.MpPotionCount, "đang cao hơn thì giữ");
            t.Auto.PotionCount = (0, 2);
            t.Auto.MpPotionCount = (2, 6);
            Assert.AreEqual((2, 6), (t.Auto.Config.MpPotionMin, t.Auto.Config.MpPotionMax), "đưa ngay vào tự đánh");
            var play = new AutoPlayConfig();
            HudPrefs.ApplyPotions(play);
            Assert.AreEqual((true, 45, 2, 6), (play.MpPotion, play.MpPotionPct, play.MpPotionMin, play.MpPotionMax), "vào trận đọc lại prefs");
            Assert.AreEqual((0, 2), (play.PotionMin, play.PotionMax));
            Assert.IsTrue(play.FastFarm);
            var copy = new AutoPlayConfig();
            copy.Set(play);
            Assert.AreEqual((0, 2, 2, 6), (copy.PotionMin, copy.PotionMax, copy.MpPotionMin, copy.MpPotionMax));
            Assert.IsTrue(copy.FastFarm);
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: thứ tự mục Giờ → Quái đánh → Chưởng → Bình máu, mana →
        // Nhặt rương, sửa đồ; hàng padTop rồi cao hàng như các mục 1.2.0.
        [Test]
        public void Window_rows_follow_the_custom_layout()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow(before: h => h.State.Skills = Learnt(4000, 4001, 4005));
            try
            {
                RectTransform t = Content(root);
                float Y(string name) => Placed(t, Find<RectTransform>(t, name));
                float X(string name) => Find<RectTransform>(t, name).anchoredPosition.x / HudStageSpec.Scale;
                Assert.AreEqual(10 + TextDy.Status, Y("Status"), 0.01f);
                Assert.AreEqual(30 + TextDy.Hint, Y("Second"), 0.01f);
                Assert.AreEqual(55, Y("LossLimit"), 0.01f, "hàng thua: padTop 10, cao 36");
                const float d = 29; // hàng thua (10 + 36) thay dòng "Chỉ tự dừng…" (2 + 15)
                Assert.AreEqual(76 + d + TextDy.Header, Y("MobsTitle"), 0.01f);
                Assert.AreEqual(99 + d, Y("MobsTitle Rule"), 0.01f, "gạch: nhãn 20 + padTop 3");
                Assert.AreEqual(105 + d + TextDy.Hint, Y("MobsHint"), 0.01f);
                Assert.AreEqual(124 + d, Y("Mobs"), 0.01f);
                float skills = 318 + d;
                Assert.AreEqual(skills + TextDy.Header, Y("SkillTitle"), 0.01f);
                Assert.AreEqual(skills + 29 + TextDy.Hint, Y("SkillHint"), 0.01f, "tiêu đề 25 + padTop 4");
                Assert.AreEqual(skills + 63, Y("Skill 4000"), 0.01f, "gợi ý hai dòng 30 + padTop 4");
                Assert.AreEqual(104, X("Skill 4005"), 0.01f, "icon thứ ba: bước 52");
                Assert.AreEqual(skills + 63 + 46, Y("SkillCheck 4001"), 0.01f, "ô tích dưới icon 42 cách 4");
                Assert.AreEqual(52 + 9, X("SkillCheck 4001"), 0.01f, "ô 24 giữa icon 42");
                Assert.AreEqual(skills + 135 + TextDy.Hint, Y("SkillNote"), 0.01f, "dải 70 + padTop 2");
                float potions = skills + 150 + 14;
                Assert.AreEqual(potions + TextDy.Header, Y("PotionTitle"), 0.01f);
                Assert.AreEqual(potions + 29, Y("Percent"), 0.01f, "tiêu đề 25 + padTop 4");
                Assert.AreEqual(potions + 69, Y("HpMin"), 0.01f, "hàng số bình máu: hàng 36 + padTop 4");
                Assert.AreEqual(potions + 109, Y("MpPercent"), 0.01f, "hàng 36 + padTop 4");
                Assert.AreEqual(AutoSpec.Potions.X, X("Percent"), 0.01f);
                Assert.AreEqual(AutoSpec.Potions.X, X("MpPercent"), 0.01f, "hai ô số thẳng cột");
                float timed = potions + 109 + 36 + 14;
                Assert.AreEqual(timed + TextDy.Header, Y("TimedTitle"), 0.01f, "mục Luyện Ngục");
                Assert.AreEqual(timed + 29 + TextDy.Hint, Y("TimedNote"), 0.01f);
                Assert.AreEqual(timed + 48, Y("Check " + AutoSpec.Timed.Smart), 0.01f, "lời chú một dòng 15 + padTop 4");
                Assert.AreEqual(timed + 82 + TextDy.Hint, Y("SmartNote"), 0.01f, "ô 32 + padTop 2");
                Assert.AreEqual(timed + 101, Y("Check " + AutoSpec.Timed.Fast), 0.01f);
                Assert.AreEqual(timed + 135 + TextDy.Hint, Y("FastNote"), 0.01f);
                const string ring = "Check Tự đổi nhẫn Luyện Ngục khi hỏng";
                float ringY = timed + 135 + AutoSpec.Line.Hint(AutoSpec.Timed.FastNoteLines) + AutoSpec.Timed.RingPad;
                Assert.AreEqual(ringY, Y(ring), 0.01f, "đổi nhẫn nằm trong mục Luyện Ngục");
                Assert.AreEqual(ringY + 34 + TextDy.Hint, Y("RingNote"), 0.01f);
                float repair = ringY + 49 + 14;
                Assert.AreEqual(repair + TextDy.Header, Y("RepairTitle"), 0.01f);
                Assert.AreEqual(repair + 29 + TextDy.Hint, Y("RepairNote"), 0.01f);
                Assert.AreEqual(repair + 48, Y("Check Tự sửa đồ hỏng trước khi đánh"), 0.01f, "nhặt rương đã sang Cài đặt");
                Assert.AreEqual(repair + 80, t.sizeDelta.y / HudStageSpec.Scale, 0.01f, "chưa tích ô nào: không có 7 ô, không có ô nhẫn chưa khoá");
                Press(root, "CheckLabel Tự sửa đồ hỏng trước khi đánh");
                Settle(root);
                Assert.AreEqual(repair + 84, Y("Check Nón"), 0.01f);
                Assert.AreEqual(103, X("Check Áo"), 0.01f, "cột thứ hai");
                Assert.AreEqual(repair + 120, Y("Check Cánh"), 0.01f);
                Assert.AreEqual(repair + 156, t.sizeDelta.y / HudStageSpec.Scale, 0.01f);
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Settle(root);
                Assert.AreEqual(potions + 149, Y("MpMin"), 0.01f, "hàng số bình: 36 + padTop 4");
                Assert.AreEqual(ringY + 40, Y(ring), 0.01f, "các hàng dưới dời xuống 40");
                Assert.LessOrEqual(X("MpMax") + AutoSpec.Potions.CountW, AutoSpec.W, "vừa chiều ngang cửa sổ");
                Press(root, "CheckLabel " + AutoSpec.Potions.Mp);
                Settle(root);
                Press(root, "CheckLabel Tự đổi nhẫn Luyện Ngục khi hỏng");
                Settle(root);
                Assert.AreEqual(ringY + 53, Y("Check Dùng cả nhẫn chưa khóa (đeo vào sẽ bị khóa)"), 0.01f);
                Assert.AreEqual(repair + 36 + TextDy.Header, Y("RepairTitle"), 0.01f, "mục Sửa đồ dời xuống dưới ô nhẫn chưa khoá");
                Assert.AreEqual(repair + 36 + 156, t.sizeDelta.y / HudStageSpec.Scale, 0.01f);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Header), Find<Text>(t, "PotionTitle").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Hint), Find<Text>(t, "MobsHint").color);
                Assert.AreEqual(UiColor.Of(Palette.Green), Find<Text>(t, "Status").color);
                Assert.AreEqual(UiColor.Of(Palette.Auto.Rule), Find<Image>(t, "SkillTitle Rule").color);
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
                h.State.Auto.Mobs = new List<AutoState.AutoMob>();
                for (int i = 0; i < names.Length; i++)
                    h.State.Auto.Mobs.Add(new AutoState.AutoMob { Name = names[i], Level = 51 + i, Id = i + 1, Element = elements[i], Sprite = 100440 });
            });
            try
            {
                RectTransform view = Find<RectTransform>(root, "MobList");
                Assert.IsNotNull(view.GetComponent<RectMask2D>(), "dòng thừa bị cắt khi cuộn");
                Assert.AreEqual(12, AutoSpec.MobRow.Pad, 0.01f, "lề trên, dưới bằng nhau");
                Assert.AreEqual(124 + 29 + 12, -view.anchoredPosition.y / HudStageSpec.Scale, 0.01f, "hàng Thua N trận (10 + 36) thay dòng Chỉ tự dừng (2 + 15): +29");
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
                Assert.IsTrue(hud.State.Auto.Mobs[1].Selected, "chạm đâu trên dòng cũng tích");
                bao.onClick.Invoke();
                Assert.IsFalse(hud.State.Auto.Mobs[1].Selected, "chạm lại thì bỏ");
                Assert.IsFalse(hud.State.Auto.Mobs[0].Selected);
                bao.onClick.Invoke();
                Find<Button>(content, "MobRow Hổ Vằn (Lv.51)").onClick.Invoke();
                Find<Button>(content, "MobRow Voi Mập (Lv.53)").onClick.Invoke();
                Assert.IsTrue(hud.State.Auto.Mobs[2].Selected, "loại chạm sau cùng được chọn");
                Assert.IsFalse(hud.State.Auto.Mobs[0].Selected || hud.State.Auto.Mobs[1].Selected, "chỉ chọn một loại: loại khác tự bỏ");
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
                h.State.Auto.Mobs = new List<AutoState.AutoMob>
                {
                    new AutoState.AutoMob { Name = "Gà Điên", Level = 1, Id = 1, Element = 4 },
                    new AutoState.AutoMob { Name = "Heo Mọi", Level = 7, Id = 2, Element = 2 },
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

        // Ô loại đồ và ô sửa đồ trượt xuống / thu lên: sau khi trượt xong, chỗ mọi hàng phải đúng như cửa sổ mở sẵn ở trạng thái đó.
        [Test]
        public void Sliding_open_or_shut_ends_where_a_freshly_opened_window_puts_every_row()
        {
            LogAssert.ignoreFailingMessages = true;
            string[] rows = { "Check Tự sửa đồ hỏng trước khi đánh", "Check Nón", "Check Dây chuyền" };
            (float[] y, bool[] on, float h) Shot(Transform root)
            {
                RectTransform t = Content(root);
                var y = new float[rows.Length];
                var on = new bool[rows.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    RectTransform r = Find<RectTransform>(t, rows[i]);
                    on[i] = r.gameObject.activeInHierarchy;
                    y[i] = on[i] ? Placed(t, r) : -1;
                }
                return (y, on, t.sizeDelta.y / HudStageSpec.Scale);
            }
            (float[] y, bool[] on, float h) Fresh(bool repair)
            {
                new HudState { Auto = { Repair = repair } };
                (GameObject c, Transform r, _) = OpenWindow();
                try { return Shot(r); }
                finally { UnityEngine.Object.DestroyImmediate(c); }
            }
            void Same((float[] y, bool[] on, float h) a, (float[] y, bool[] on, float h) b, string what)
            {
                CollectionAssert.AreEqual(a.on, b.on, what + ": hàng hiện / ẩn");
                for (int i = 0; i < rows.Length; i++) Assert.AreEqual(a.y[i], b.y[i], 0.01f, what + ": " + rows[i]);
                Assert.AreEqual(a.h, b.h, 0.01f, what + ": cao cột");
            }
            try
            {
                var open = Fresh(true);
                var shut = Fresh(false);
                (GameObject canvas, Transform root, _) = OpenWindow();
                try
                {
                    Same(shut, Shot(root), "mở cửa sổ khi chưa tích: hiện ngay, không trượt");
                    Press(root, "CheckLabel Tự sửa đồ hỏng trước khi đánh");
                    Settle(root);
                    Same(open, Shot(root), "trượt xuống xong");
                    Press(root, "CheckLabel Tự sửa đồ hỏng trước khi đánh");
                    Settle(root);
                    Same(shut, Shot(root), "thu lên xong");
                }
                finally { UnityEngine.Object.DestroyImmediate(canvas); }
            }
            finally { LogAssert.ignoreFailingMessages = false; }
        }

        [Test]
        public void Slide_eases_out_and_snaps_when_the_clock_is_frozen()
        {
            var s = new UiSlide(false);
            Assert.IsFalse(s.Step(false, 1, 0.18f, false), "đã đóng");
            Assert.IsTrue(s.Step(true, 0.09f, 0.18f, false));
            Assert.AreEqual(UiSlide.EaseOut(0.5f), s.Open, 1e-5f);
            Assert.Greater(s.Open, 0.5f, "chậm dần cuối: nửa thời gian đã quá nửa đường");
            Assert.IsTrue(s.Step(false, 0.01f, 0.18f, false), "đổi hướng giữa chừng");
            Assert.Less(s.Open, UiSlide.EaseOut(0.5f));
            Assert.IsTrue(s.Step(false, 0, 0.18f, true));
            Assert.AreEqual(0, s.Open, "đồng hồ đứng (mock): tới cuối ngay");
            Assert.IsFalse(s.Moving);
            Assert.AreEqual(1, new UiSlide(true).Open, "mở cửa sổ khi đã tích: mở sẵn");
        }

        [Test]
        public void Unlimited_time_hides_the_clock_rows_and_the_buy_line()
        {
            LogAssert.ignoreFailingMessages = true;
            (GameObject canvas, Transform root, WorldHud hud) = OpenWindow("auto", h => h.AutoFarm.Clock.Set(false, 0, 0, 0, 10, 0, true));
            try
            {
                Settle(root);
                RectTransform t = Content(root);
                Assert.IsFalse(Find<RectTransform>(t, "Status").gameObject.activeInHierarchy);
                Assert.IsFalse(Find<RectTransform>(t, "Second").gameObject.activeInHierarchy);
                Assert.AreEqual(10, Placed(t, Find<RectTransform>(t, "LossLimit")), 0.01f, "hàng thua lên đầu");
                foreach (Text x in t.GetComponentsInChildren<Text>(false))
                    StringAssert.DoesNotContain("iễn phí", x.text, "người dùng: không ghi miễn phí");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Cột cuộn của cửa sổ (cha của các khối hàng).</summary>
        static RectTransform Content(Transform root) => (RectTransform)Find<RectTransform>(root, "MainRows").parent;

        /// <summary>Đỉnh của <paramref name="r"/> trong cột (đơn vị stage, y xuống), cộng chỗ của khối và phần trượt.</summary>
        static float Placed(RectTransform content, RectTransform r)
        {
            float y = 0;
            for (Transform x = r; x != null && x != content; x = x.parent)
                y -= ((RectTransform)x).anchoredPosition.y / HudStageSpec.Scale;
            return y;
        }

        /// <summary>Cho cửa sổ trượt xong (đồng hồ đứng yên như mock: tới cuối ngay), gọi Update của AutoWindowTick một lần.</summary>
        static void Settle(Transform root)
        {
            GameClock.Freeze(0);
            try
            {
                foreach (MonoBehaviour m in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (m.GetType().Name == "AutoWindowTick" || m.GetType().Name == "SettingsWindowTick") m.SendMessage("Update");
            }
            finally { GameClock.Unfreeze(); }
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

        // Gà Điên (M1) là quái 0 của server: mã 0 vẫn là mã thật, không đổi sang tấm hình (server báo "Quái đã chọn không có ở bản đồ này").
        [Test]
        public void Server_mob_id_zero_is_kept_and_offline_kinds_use_the_sprite()
        {
            Assert.AreEqual(0, WorldAuto.MobId(new MapEntityArt.Mob { id = 0, sprite = 100100, fromServer = true }));
            Assert.AreEqual(210, WorldAuto.MobId(new MapEntityArt.Mob { id = 210, sprite = 100440, fromServer = true }));
            Assert.AreEqual(100100, WorldAuto.MobId(new MapEntityArt.Mob { sprite = 100100 }), "Offline: không có mã");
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
