using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.NewbieGuideSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hướng dẫn tân thủ (<c>com.g.u.sqa.a(sqk)</c> 0x3749284, chạy mỗi khung hình): chọn bước bằng <see cref="NewbieGuide.Pick"/>, rồi hiện
    /// lời chào, lớp phủ hay ẩn. Máy không lưu gì: bước luôn lấy từ nhiệm vụ server gửi; server xong bước khi nhận gói OpenPanel
    /// (Cẩm nang, Bản thân, thẻ Chỉ số, thẻ Kỹ năng gửi lúc mở). docs/app/newbie-guide.md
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
            _guide.Show(NewbieGuide.Mode(step), target, NewbieGuide.Text(step), restart);
            _guide.Tick();
        }

        void GuideContinue() => _guideIntro++;

        /// <summary>Đích của bước (stage, y xuống), null khi đích bị che hay không có trên màn (<c>sqa.a(Actor, Rect)</c>, <c>sqa.b</c>).</summary>
        Rect? GuideTarget(GuideStep step, bool restart)
        {
            float w = StageWidth, h = HudStageSpec.Height;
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
                    return new Rect(b.x - Spec.QuestBackingX, b.y, Spec.QuestW, Spec.QuestH);
                }
                case GuideStep.IntroMenu:
                {
                    if (!HudFree()) return null;
                    if (!_cluster.Open) _cluster.SetOpen(true, false);
                    Rect r = new Rect(w - Spec.MenuAreaW, 0, Spec.MenuAreaW, Spec.MenuAreaH);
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
                    if (_windows.Current != "Menu" || !(Deep(_windows.CurrentRoot, "Cẩm nang") is RectTransform tile)) return null;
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
                {
                    if (_windows.Current != "Self") return null;
                    string tab = step == GuideStep.TabStats ? "Chỉ số" : "Kỹ năng";
                    return Deep(_windows.CurrentRoot, tab, true) is RectTransform t ? StageRect(t) : (Rect?)null;
                }
            }
            return null;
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
