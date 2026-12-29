using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Skills;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Self = Games.UI.Specs.HudSelfSpec;
using Tab = Games.UI.Specs.HudSkillTabSpec;
using TreeLine = Games.Core.Skills.SkillTreeSpec.Line;

namespace Games.Tests
{
    public class SkillTabWindowTests
    {
        [Test]
        public void Skill_focus_crops_12_of_28()
        {
            Assert.AreEqual(12f, HudSkillTabSpec.FocusSrc, "t_bv2.py: 24 × 24 px của tệp 56 px");
        }

        static SkillTree _tree;

        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        List<OwnedSkill> _current;

        static void Near(float want, float got, string what) => Assert.AreEqual(want, got, 0.01f, what);

        static void Near(Rect want, Rect got, string what)
        {
            Near(want.x, got.x, what + " x");
            Near(want.y, got.y, what + " y");
            Near(want.width, got.width, what + " w");
            Near(want.height, got.height, what + " h");
        }

        static int[] Levels(params int[] v) => v;

        static int[] Tops(SkillDef d, int level, List<SkillDef> t) => SkillRules.DetailTops(SkillRules.DetailLines(d, level, t), null, out _);

        [SetUp]
        public void Begin() => _current = MockSkills.Current;

        [TearDown]
        public void End() => MockSkills.Current = _current;

        [Test]
        public void Slots_follow_the_sqfb_f_table()
        {
            float[] xs = { 383.00f, 383.00f, 383.00f, 292.93f, 292.93f, 292.93f, 472.09f, 472.09f, 472.09f };
            float[] ys = { 90.15f, 212.89f, 282.17f, 178.24f, 248.52f, 317.80f, 178.24f, 248.52f, 317.80f };
            for (int i = 0; i < 9; i++)
            {
                Rect r = Tab.SlotOnPage(i);
                Near(xs[i], r.x, "slot " + i);
                Near(ys[i], r.y, "slot " + i);
                Near(41.57f, r.width, "slot " + i);
                Near(41.57f, r.height, "slot " + i);
            }
        }

        [Test]
        public void Frame_background_text_and_button_boxes_match_the_live_tree()
        {
            Near(new Rect(276.11f, 73.32f, 255.37f, 349.40f), HudSelfSpec.Skills.Tree, "tree frame");
            Rect bg = new Rect(Tab.View.x + Tab.Background.x, Tab.View.y + Tab.Background.y, Tab.Background.width, Tab.Background.height);
            Near(new Rect(289.97f, 87.18f, 227.66f, 274.18f), bg, "skill_tree_bg");
            Near(new Rect(550.29f, 111.92f, 281.11f, 296.94f), Tab.Text, "detail text");
            Near(new Rect(706.6f, 426.7f, 138.57f, 41.57f), Tab.Upgrade, "upgrade button");
            Assert.AreEqual(Tab.Upgrade, HudSelfSpec.Bag.SortButton, "same widget sqff on tab 0");
            Assert.AreEqual(new Vector4(14, 14, 14, 14), HudFrameSpec.Panel.Slice, "panel_list NinePatch sqk.aB");
            Assert.AreEqual(new Vector4(14, 14, 14, 14), HudFrameSpec.Button.Slice, "btn_blue NinePatch sqk.ab");
            Near(new Rect(0, 24 * Tab.BatchScale, 41 * Tab.BatchScale, 17 * Tab.BatchScale), Tab.Level, "level number box");
        }

        [Test]
        public void Focus_corners_jump_out_3_every_5_ticks()
        {
            Assert.AreEqual(0, SelfWindow.SkillFocus.Offset(0));
            Assert.AreEqual(0, SelfWindow.SkillFocus.Offset(4));
            Near(-3 * Tab.BatchScale, SelfWindow.SkillFocus.Offset(5), "tick 5");
            Near(-3 * Tab.BatchScale, SelfWindow.SkillFocus.Offset(9), "tick 9");
            Assert.AreEqual(0, SelfWindow.SkillFocus.Offset(10));
        }

        [Test]
        public void Tap_after_a_drag_or_during_a_fling_is_dropped()
        {
            Assert.IsTrue(SkillRules.AcceptTap(false, false));
            Assert.IsFalse(SkillRules.AcceptTap(true, false));
            Assert.IsFalse(SkillRules.AcceptTap(false, true));
            var go = new GameObject("icon", typeof(RectTransform), typeof(Image));
            try
            {
                int taps = 0;
                SelfWindow.SkillTap t = SelfWindow.SkillTap.On(go.GetComponent<Image>(), null, () => taps++);
                t.OnPointerClick(new PointerEventData(null) { dragging = true });
                Assert.AreEqual(0, taps, "released after a drag");
                t.OnPointerClick(new PointerEventData(null) { dragging = false });
                Assert.AreEqual(1, taps, "plain tap");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Marker_and_detail_use_the_same_slot_for_every_index()
        {
            const int element = 2;
            List<SkillDef> t = Tree.Tree(element);
            var root = new GameObject("view", typeof(RectTransform));
            var probe = new GameObject("probe", typeof(RectTransform));
            try
            {
                int picked = -1;
                var view = new SelfWindow.SkillTreeView(root.transform, t, element, null, k => picked = k);
                for (int i = 0; i < 9; i++)
                {
                    int id = element * BattleSkillSpec.Stride + i;
                    int k = SkillRules.IndexOf(t, id);
                    Image icon = view.Icon(k);
                    Assert.AreEqual("Icon " + id, icon.name);
                    picked = -1;
                    icon.GetComponent<SelfWindow.SkillTap>().OnPointerClick(new PointerEventData(null));
                    Assert.AreEqual(id, t[picked].Id, "detail source for sqfb.f index " + i);
                    Assert.AreEqual(Tree.Name(id), SkillRules.DetailLines(t[picked], 0, t)[0].Text, "detail name for index " + i);
                    var marker = (RectTransform)view.Focus.transform;
                    Assert.IsTrue(marker.gameObject.activeSelf, "marker shown for index " + i);
                    UiKit.Put((RectTransform)probe.transform, Tab.SlotRect(i));
                    var want = (RectTransform)probe.transform;
                    Assert.AreEqual(want.anchoredPosition, marker.anchoredPosition, "marker box = sqfb.f slot " + i);
                    Assert.AreEqual(want.sizeDelta, marker.sizeDelta, "marker size for index " + i);
                    Assert.AreEqual(want.anchoredPosition, icon.rectTransform.anchoredPosition, "icon box = sqfb.f slot " + i);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(probe);
            }
        }

        [Test]
        public void Green_plus_sits_top_right_on_upgradable_skills_only_hidden_when_selected()
        {
            const int element = 2;
            List<SkillDef> t = Tree.Tree(element);
            var root = new GameObject("view", typeof(RectTransform));
            try
            {
                var view = new SelfWindow.SkillTreeView(root.transform, t, element, null, null);
                var levels = new int[t.Count];
                var up = new bool[t.Count];
                up[0] = true;
                view.Draw(levels, up);
                GameObject Plus(int k) => view.Plus(k).gameObject;
                Assert.IsTrue(Plus(0).activeSelf);
                Assert.IsFalse(view.Plus(0).raycastTarget, "không chặn chạm vào ô");
                int slot0 = t[0].Id - element * BattleSkillSpec.Stride;
                Rect s0 = Tab.SlotRect(slot0);
                var probe = new GameObject("probe", typeof(RectTransform));
                UiKit.Put((RectTransform)probe.transform, new Rect(s0.x + Tab.PlusBox.x, s0.y + Tab.PlusBox.y, Tab.PlusBox.width, Tab.PlusBox.height));
                Assert.AreEqual(((RectTransform)probe.transform).anchoredPosition, ((RectTransform)Plus(0).transform).anchoredPosition, "góc trên-phải ô");
                Object.DestroyImmediate(probe);
                Assert.LessOrEqual(Tab.PlusBox.xMax, Tab.Slot, "không chìa ra mép phải ô");
                Assert.GreaterOrEqual(Tab.PlusBox.y, 0f, "không chìa lên mép trên ô");
                const float FrameBand = 3;
                Assert.Less(Tab.PlusBox.y, FrameBand * Tab.BatchScale, "nằm trên viền ngoài, không lùi sâu vào tranh");
                for (int k = 1; k < t.Count; k++) Assert.IsFalse(Plus(k).activeSelf, "ô " + k);
                view.Select(0);
                Assert.IsFalse(Plus(0).activeSelf, "ô đang chọn thì ẩn");
                view.Draw(levels, up);
                Assert.IsFalse(Plus(0).activeSelf, "vẽ lại vẫn ẩn ở ô đang chọn");
                view.Select(1);
                Assert.IsTrue(Plus(0).activeSelf, "chọn ô khác thì hiện lại");
                view.Select(0);
                view.Unselect();
                Assert.IsTrue(Plus(0).activeSelf, "bỏ chọn thì hiện lại");
                view.Draw(levels, null);
                Assert.IsFalse(Plus(0).activeSelf, "không truyền thì không ô nào");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Upgrade_button_shows_only_for_a_picked_skill_below_max()
        {
            List<SkillDef> t = Tree.Tree(2);
            int[] levels = Levels(3, 0, 0, 0, 0, 0, 20, 0, 0);
            Assert.IsFalse(SkillRules.ShowUpgrade(-1, t, levels), "nothing picked");
            Assert.IsTrue(SkillRules.ShowUpgrade(0, t, levels), "learned, below max");
            Assert.IsTrue(SkillRules.ShowUpgrade(1, t, levels), "not learned");
            Assert.IsFalse(SkillRules.ShowUpgrade(6, t, levels), "20/20");
            Assert.IsFalse(SkillRules.ShowUpgrade(9, t, levels), "out of range");
        }

        [Test]
        public void Selection_survives_a_level_change_and_resets_on_enter()
        {
            List<SkillDef> t = Tree.Tree(2);
            var s = new HudState { Skills = MockSkills.Build(2, new[] { 19, 0, 0, 0, 0, 0, 0, 0, 0 }, Tree), Character = { SkillPoints = 99 } };
            var state = new SkillTabState();
            Assert.AreEqual(-1, state.Selected, "new window starts with nothing picked");
            Assert.IsFalse(state.UpgradeShown);
            state.Pick(0, t, SkillRules.Levels(t, s.Skills));
            Assert.AreEqual(0, state.Selected);
            Assert.IsTrue(state.UpgradeShown);
            MockSkills.Upgrade(s, 2000, Tree);
            int[] after = SkillRules.Levels(t, s.Skills);
            Assert.AreEqual(20, after[0]);
            Assert.IsFalse(SkillRules.ShowUpgrade(0, t, after), "the rule would hide it now");
            Assert.AreEqual(0, state.Selected, "com.f.sqa.a(sqon[]) only swaps sqin.f.L");
            Assert.IsTrue(state.UpgradeShown, "sqik.j() is not run again after the reply");
            state.Enter();
            Assert.AreEqual(-1, state.Selected, "sqik.reset on entering the tab");
            Assert.IsFalse(state.UpgradeShown);
        }

        [Test]
        public void Detail_lines_have_the_fonts_colours_and_tops_of_sqm_a2()
        {
            List<SkillDef> t = Tree.Tree(2);
            CollectionAssert.AreEqual(new[] { 0, 22, 42, 62, 79, 100, 120, 140, 160 }, Tops(t[4], 0, t), "not learned, with prerequisite");
            CollectionAssert.AreEqual(new[] { 0, 22, 53, 73, 90, 111, 131, 148, 169, 189, 209 }, Tops(t[0], 3, t), "learned");
            CollectionAssert.AreEqual(new[] { 0, 22, 53, 73, 90 }, Tops(t[6], 20, t), "maxed");

            List<DetailLine> learned = SkillRules.DetailLines(t[0], 3, t);
            CollectionAssert.AreEqual(new[] { TreeLine.Regular18, TreeLine.Regular16, TreeLine.Regular16, TreeLine.Regular14, TreeLine.Regular14, TreeLine.Regular16, TreeLine.Regular14, TreeLine.Regular14,
                TreeLine.Regular16, TreeLine.Regular16, TreeLine.Regular16 }, learned.Select(l => l.Font).ToArray());
            CollectionAssert.AreEqual(new[] { TreeLine.Learned, TreeLine.Black, TreeLine.Blue, TreeLine.Black, TreeLine.Black, TreeLine.Red, TreeLine.Black, TreeLine.Black, TreeLine.Red, TreeLine.Red, TreeLine.Red },
                learned.Select(l => l.Color).ToArray());

            List<DetailLine> fresh = SkillRules.DetailLines(t[4], 0, t);
            Assert.AreEqual(TreeLine.Red, fresh[0].Color, "name of an unlearned skill");
            Assert.AreEqual("Chưa học", fresh[2].Text);
            Assert.AreEqual(0, fresh[2].Gap);
            Assert.IsTrue(fresh.Skip(5).All(l => l.Color == TreeLine.Red), "conditions stay red");

            List<DetailLine> maxed = SkillRules.DetailLines(t[6], 20, t);
            Assert.AreEqual("Đã đạt cấp tối đa", maxed[2].Text);
            Assert.AreEqual(TreeLine.Forest, maxed[2].Color);
            Assert.AreEqual(TreeLine.CurrentGap, maxed[2].Gap);
            Assert.IsFalse(maxed.Any(l => l.Text.StartsWith(SkillTreeSpec.Detail.Current)), "replaces Cấp hiện tại");

            int[] wrapped = Enumerable.Repeat(1, learned.Count).ToArray();
            wrapped[3] = 2;
            int[] tops = SkillRules.DetailTops(learned, wrapped, out int bottom);
            Assert.AreEqual(90 + 17, tops[4], "a block is b() × wrapped lines high");
            Assert.AreEqual(209 + 17 + 20, bottom);
        }

        [Test]
        public void Waiting_box_opens_first_then_the_upgrade_goes_through_the_source()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                var s = new HudState { Skills = MockSkills.Build(2, new[] { 3, 0, 0, 0, 0, 0, 0, 0, 0 }, Tree), Character = { SkillPoints = 9 } };
                string got = null;
                SelfWindow.SkillWait w = SelfWindow.SkillWait.Open(root.transform, () => MockSkills.Upgrade(s, 2000, Tree), r => got = r);
                Assert.IsNotNull(root.GetComponentInChildren<UiModal>(), "modal sqjk");
                Assert.AreEqual(SkillTreeSpec.Detail.Waiting, root.GetComponentsInChildren<Text>().First().text);
                Assert.AreEqual(3, SkillRules.Level(s.Skills, 2000), "nothing changes before the reply");
                Assert.IsFalse(w.Done);
                w.Step();
                Assert.AreEqual(4, SkillRules.Level(s.Skills, 2000));
                Assert.AreEqual("", got, "no toast on success");
                Assert.IsNull(root.GetComponentInChildren<UiModal>(), "closed with the reply");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Waiting_box_closes_even_when_the_upgrade_throws()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                bool replied = false;
                SelfWindow.SkillWait w = SelfWindow.SkillWait.Open(root.transform, () => throw new System.InvalidOperationException("boom"), r => replied = true);
                Assert.Throws<System.InvalidOperationException>(w.Step);
                Assert.IsNull(root.GetComponentInChildren<UiModal>(), "hộp chờ không giữ màn hình");
                Assert.IsFalse(replied);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Prerequisite_line_shows_only_while_the_skill_is_unlearned()
        {
            List<SkillDef> t = Tree.Tree(1);
            Assert.IsTrue(SkillRules.Detail(Tree.Get(1004), 0, t).Contains("+ Phải học: Liệt Hỏa Chi Kiếm"), "cấp 0");
            foreach (int level in new[] { 1, 2, 4 })
                Assert.IsFalse(SkillRules.Detail(Tree.Get(1004), level, t).Exists(l => l.StartsWith("+ Phải học")), "sqm.a2: cấp " + level);
        }

        public class FocusCorners
        {
            static void Near(float want, float got, string what) => Assert.AreEqual(want, got, 0.05f, what);

            [Test]
            public void Focus_corners_bounce_outward_and_clamp_to_the_widget()
            {
                const float s = HudSkillTabSpec.FocusSize, off = -HudSkillTabSpec.FocusBounce, cell = Self.Bag.Cell;
                var box = new Rect(10, 20, cell, cell);
                var open = Rect.MinMaxRect(-1000, -1000, 1000, 1000);
                Rect still = SelfWindow.SkillFocus.Corners(box, open, 0, s);
                Assert.AreEqual(new Rect(10, 20, cell - s, cell - s), still);
                Rect out3 = SelfWindow.SkillFocus.Corners(box, open, off, s);
                Near(10 + off, out3.xMin, "trái ra 3");
                Near(10 + cell - s - off, out3.xMax, "phải ra 3");
                Rect clipped = SelfWindow.SkillFocus.Corners(box, new Rect(0, 20, 1000, 1000), off, s);
                Near(20, clipped.yMin, "kẹp trên = mép widget");
            }
        }
    }
}
