using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Skills;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.NewbieGuideSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hướng dẫn tân thủ (<c>com.g.u.sqa.a(sqk)</c> 0x3749284, chạy mỗi khung hình): chọn bước bằng <see cref="NewbieGuide.Pick"/>, rồi hiện
    /// lời chào, lớp phủ hay ẩn. Máy không lưu gì: bước luôn lấy từ nhiệm vụ server gửi; nhiệm vụ 1 xong bước khi server nhận gói
    /// OpenPanel (Cẩm nang, Bản thân, thẻ Chỉ số, thẻ Kỹ năng gửi lúc mở), nhiệm vụ 3 khi cộng điểm tiềm năng, nâng kỹ năng.
    /// docs/app/newbie-guide.md
    /// </summary>
    public sealed partial class WorldHud
    {
        readonly HudGuideOverlay _guide;
        int _guideReported, _guideIntro;
        bool _guideWelcomed;

        /// <summary>Bước đã chọn ở khung hình vừa rồi.</summary>
        public GuideStep GuideStep { get; private set; }

        internal HudGuideOverlay GuideOverlay => _guide;

        /// <summary>Nhân vật khác hay nguồn dữ liệu mới: hướng dẫn bắt đầu lại (<c>sqa.reset()</c>).</summary>
        void ResetGuide()
        {
            _guideReported = 0;
            _guideIntro = 0;
            _guideWelcomed = false;
            GuideStep = GuideStep.None;
            _guide?.Hide();
        }

        /// <summary>Mỗi khung hình của màn chơi. <paramref name="busy"/>: chưa có bản đồ, đang nói chuyện NPC hay đang vào trận
        /// (như <c>LatchInput</c>): ẩn hết.</summary>
        public void TickGuide(bool busy = false)
        {
            GuideFacts f = new GuideFacts
            {
                Enabled = State.QuestId > 0,
                Quest = State.QuestId,
                Step = State.QuestStepIndex,
                Reported = _guideReported,
                HudVisible = !busy && _root.gameObject.activeInHierarchy && _quest.Root.activeInHierarchy,
                Welcomed = _guideWelcomed,
                Intro = _guideIntro,
                MenuOpen = _windows.Current == "Menu",
                GuideOpen = _windows.Current == "Guide",
                SelfOpen = _windows.Current == "Self",
                Tab = _windows.SelfTab,
            };
            if (f.Enabled && f.Quest == Spec.Quest3) Quest3Facts(ref f);
            GuideStep step = NewbieGuide.Pick(f);
            bool restart = step != GuideStep;
            GuideStep = step;
            switch (step)
            {
                case GuideStep.None:
                    _guide.Hide();
                    return;
                case GuideStep.Complete:
                    // Game gốc gửi c2s/1194 ở đây; remake đã gửi OpenPanel lúc mở bảng.
                    _guideReported |= 1 << f.Step;
                    _guide.Hide();
                    return;
                case GuideStep.Welcome:
                    _guide.Hide();
                    if (HudFree() && !UiKit.ModalOpen(_root))
                    {
                        _guideWelcomed = true;
                        UiKit.Notice(_root, Spec.WelcomeTitle, Spec.Welcome, Spec.WelcomeClose);
                    }
                    return;
            }
            if (UiKit.ModalOpen(_root) || !(GuideTarget(step, restart) is Rect target))
            {
                _guide.Hide();
                return;
            }
            _guide.Show(NewbieGuide.Mode(step), target, NewbieGuide.Text(step, f.MainStat), restart, NewbieGuide.Side(step));
            _guide.Tick();
        }

        void GuideContinue() => _guideIntro++;

        /// <summary>Các trường l–q của <c>sqf</c> (quest3.md): chỉ tính cho nhiệm vụ 3.</summary>
        void Quest3Facts(ref GuideFacts f)
        {
            f.Potential = State.Potential;
            int element = Character != null ? Character.element : AttributeSpec.None;
            f.MainStat = AttributeRules.Main(element);
            f.AddPointOpen = _windows.AddPointOpen;
            f.AddPointStat = _windows.AddPointStat;
            f.SkillPick = -1;
            if (f.Step != Spec.SkillStep) return;
            List<SkillDef> tree = SkillTree();
            if (tree == null || tree.Count == 0) return;
            int[] levels = SkillRules.Levels(tree, State.Skills);
            f.FirstSkillReady = SkillRules.Check(tree, levels, 0, Character != null ? Character.level : 0, State.SkillPoints) == SkillTreeSpec.Check.Ok;
            int pick = _windows.SkillPickId;
            f.SkillPick = pick < 0 ? -1 : tree.FindIndex(d => d.Id == pick);
        }

        /// <summary>Cây kỹ năng của hệ nhân vật, như thẻ Kỹ năng (<c>sqio.j</c>).</summary>
        List<SkillDef> SkillTree()
        {
            int element = Character != null && BattleSkillSpec.Elements.IndexOf((Element)Character.element) >= 0 ? Character.element : (int)BattleSkillSpec.Elements[0];
            return SkillTreeData.Tree?.Tree(element);
        }

        /// <summary>Đích của bước (stage, y xuống), null khi đích bị che hay không có trên màn (<c>sqa.a(Actor, Rect)</c>, <c>sqa.b</c>).</summary>
        Rect? GuideTarget(GuideStep step, bool restart)
        {
            bool portrait = StageMode.Portrait;
            float w = StageWidth, h = portrait && _root.rect.height > 0 ? _root.rect.height / HudStageSpec.Scale : HudStageSpec.Height;
            switch (step)
            {
                case GuideStep.IntroControls:
                    if (!HudFree()) return null;
                    return new Rect(0, h - Spec.ControlsH, w, Spec.ControlsH);
                case GuideStep.IntroQuest:
                {
                    if (!HudFree()) return null;
                    _quest.Expand();
                    RectTransform backing = _quest.Backing;
                    if (backing == null) return null;
                    Rect b = StageRect(backing);
                    return new Rect(b.x - Spec.QuestBackingX, b.y, portrait ? Spec.Portrait.QuestW : Spec.QuestW, Spec.QuestH);
                }
                case GuideStep.IntroMenu:
                {
                    if (!HudFree()) return null;
                    if (!_cluster.Open) _cluster.SetOpen(true, false);
                    Rect r = new Rect(w - Spec.MenuAreaW, portrait ? Spec.Portrait.MenuAreaTop : 0, Spec.MenuAreaW, Spec.MenuAreaH);
                    foreach (string name in RoundButtons)
                        if (_cluster.Root.transform.Find(name) is RectTransform rt && rt.gameObject.activeInHierarchy) r = Union(r, StageRect(rt));
                    if (_cluster.Open) r = Union(r, Graphics(_cluster.QuickRow));
                    return Clip(r, w, h);
                }
                case GuideStep.FunctionButton:
                    if (!HudFree()) return null;
                    return _cluster.Root.transform.Find("Menu") is RectTransform menu ? StageRect(menu) : (Rect?)null;
                case GuideStep.HudGauge:
                    if (!HudFree()) return null;
                    return StageRect(_info.Root);
                case GuideStep.GuideTile:
                {
                    if (_windows.Current != "Menu" || !(Deep(_windows.CurrentRoot, L.T("menu.item.guide")) is RectTransform tile)) return null;
                    // Ảnh t05: bảng Menu cuộn xuống cho thấy ô Cẩm nang (nhóm Hệ thống, cuối danh sách; ai cuộn còn mở). Chỉ cuộn một lần
                    // lúc bước bắt đầu, để người chơi vẫn kéo được.
                    ScrollRect scroll = tile.GetComponentInParent<ScrollRect>();
                    if (restart && scroll != null && scroll.viewport != null && !Inside(StageRect(scroll.viewport), Tile(tile)))
                    {
                        scroll.verticalNormalizedPosition = 0;
                        Canvas.ForceUpdateCanvases();
                    }
                    return Tile(tile);
                }
                case GuideStep.TabStats:
                case GuideStep.TabSkills:
                case GuideStep.PotentialTab:
                case GuideStep.SkillTab:
                {
                    if (_windows.Current != "Self") return null;
                    string tab = step == GuideStep.TabStats || step == GuideStep.PotentialTab ? L.T("self.tab.stats") : L.T("self.tab.skills");
                    return Deep(_windows.CurrentRoot, tab, true) is RectTransform t ? StageRect(t) : (Rect?)null;
                }
                case GuideStep.PotentialPlus:
                {
                    // Nút "+" của chỉ số chính (sqax.a(m, Rect) 0x390689c, 24 × 24 ở game gốc).
                    int m = AttributeRules.Main(Character != null ? Character.element : AttributeSpec.None);
                    if (_windows.Current != "Self" || m < 0 || _windows.AddPointOpen) return null;
                    return Deep(_windows.CurrentRoot, AttributeSpec.Names[m] + " Plus") is RectTransform plus ? StageRect(plus) : (Rect?)null;
                }
                case GuideStep.PotentialAddOne:
                    // Nút id 1 "Cộng +1" của bảng (com.g.h.sqn.a(1, Rect)).
                    return AddPointChild(AttributeSpec.AddOne);
                case GuideStep.PotentialWrongStat:
                case GuideStep.PotentialClose:
                    // Nút "btn-close" của bảng (esqa.d()); remake: nút Close của ô AddPoint.
                    return AddPointChild("Close");
                case GuideStep.SkillFirst:
                {
                    // Ô kỹ năng 0 của cây (sqff.a(0, Rect)).
                    List<SkillDef> tree = SkillTree();
                    if (_windows.Current != "Self" || tree == null || tree.Count == 0) return null;
                    return Deep(_windows.CurrentRoot, "Icon " + tree[0].Id) is RectTransform cell ? StageRect(cell) : (Rect?)null;
                }
                case GuideStep.SkillUpgrade:
                    // Nút "Nâng cấp" (sqcb.g(), com.g.v.sqfj).
                    if (_windows.Current != "Self") return null;
                    return Deep(_windows.CurrentRoot, SkillTreeSpec.Detail.Upgrade, true) is RectTransform up ? StageRect(up) : (Rect?)null;
            }
            return null;
        }

        /// <summary>Con của khung bảng cộng điểm (ô <c>AddPoint</c> của Bản thân).</summary>
        Rect? AddPointChild(string name)
        {
            if (!_windows.AddPointOpen) return null;
            Transform frame = _windows.CurrentRoot.Find("AddPoint/Frame");
            return frame != null && frame.Find(name) is RectTransform rt && rt.gameObject.activeInHierarchy ? StageRect(rt) : (Rect?)null;
        }

        /// <summary>Ô Menu: ảnh và nhãn dưới nó.</summary>
        Rect Tile(RectTransform tile) => tile.Find("Label") is RectTransform label ? Union(StageRect(tile), StageRect(label)) : StageRect(tile);

        static readonly string[] RoundButtons = { "Mail", "Topup", "Menu", "Map" };

        /// <summary>Đích trên HUD: không có cửa sổ nào đè lên.</summary>
        bool HudFree() => _windows.Current == null && _logoutDialog == null;

        float StageWidth => _root.rect.width > 0 ? _root.rect.width / HudStageSpec.Scale : HudStageSpec.Width;

        readonly Vector3[] _corners = new Vector3[4];

        Rect StageRect(RectTransform rt)
        {
            Vector3[] c = _corners;
            rt.GetWorldCorners(c);
            Vector2 a = _root.InverseTransformPoint(c[0]), b = _root.InverseTransformPoint(c[2]);
            Rect r = _root.rect;
            const float k = HudStageSpec.Scale;
            return Rect.MinMaxRect((Mathf.Min(a.x, b.x) - r.xMin) / k, (r.yMax - Mathf.Max(a.y, b.y)) / k,
                (Mathf.Max(a.x, b.x) - r.xMin) / k, (r.yMax - Mathf.Min(a.y, b.y)) / k);
        }

        Rect Graphics(RectTransform node)
        {
            Rect? u = null;
            foreach (Graphic g in node.GetComponentsInChildren<Graphic>(false))
            {
                Rect r = StageRect(g.rectTransform);
                if (r.width <= 0 || r.height <= 0) continue;
                u = u is Rect v ? Union(v, r) : r;
            }
            return u ?? StageRect(node);
        }

        /// <summary>Con đang hiện tên <paramref name="name"/>; <paramref name="button"/>: chỉ lấy nút (thẻ Bản thân, khỏi trùng tên chữ trong trang).</summary>
        static Transform Deep(Transform t, string name, bool button = false)
        {
            if (t == null) return null;
            foreach (Transform c in t.GetComponentsInChildren<Transform>(false))
                if (c.name == name && (!button || c.GetComponent<Button>() != null)) return c;
            return null;
        }

        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        static Rect Clip(Rect r, float w, float h) => Rect.MinMaxRect(Mathf.Max(0, r.xMin), Mathf.Max(0, r.yMin), Mathf.Min(w, r.xMax), Mathf.Min(h, r.yMax));

        static bool Inside(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 0.5f && inner.yMin >= outer.yMin - 0.5f
            && inner.xMax <= outer.xMax + 0.5f && inner.yMax <= outer.yMax + 0.5f;
    }
}
