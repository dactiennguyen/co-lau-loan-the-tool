using System;
using Games.Core.Lucky;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudTrialsSpec;
using TowerSpec = Games.UI.Specs.HudTrialsSpec.Tower;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Tháp của cửa sổ Thập Nhị Ải: 12 tầng trong một khung, không cuộn. Bên trái là bảng "Tầng n" màu theo trạng thái, bên phải là quà của tầng đã
    /// qua, sát mép là nút "?", tầng đang tới có dải sáng. Tháp chỉ để xem: không chọn được tầng để đánh.
    /// </summary>
    static class TrialsTower
    {
        /// <param name="gift">vẽ ô món (cha, món, x, y, cỡ).</param>
        /// <param name="help">bấm nút "?" của một tầng (số từ 1).</param>
        /// <param name="guide">bấm nút Hướng dẫn.</param>
        public static void Draw(Transform frame, Rect view, TrialInfo i, Action<RectTransform, LuckyCard, float, float, float> gift, Action<int> help, Action guide)
        {
            float w = view.width, h = view.height;
            RectTransform root = UiKit.Node(frame, "Gates", view);
            root.gameObject.AddComponent<RectMask2D>();
            float skyW = Mathf.Max(w, h / TowerSpec.SkyRatio), skyH = skyW * TowerSpec.SkyRatio;
            UiKit.Img(root, "Sky", TowerSpec.Sky, (w - skyW) / 2, h - skyH, skyW, skyH);
            int next = i.Done ? 0 : i.State == TrialState.None ? 1 : i.Cleared + 1;
            if (next > 0 && next <= i.Gates.Count) Plate(root, "Lit", TowerSpec.Glow, TowerSpec.Tap(next, w, h));
            Put(root, "Base", TowerSpec.Base, TowerSpec.Row(0, w, h));
            for (int n = 1; n <= TowerSpec.Floors; n++) Floor(root, w, h, n, i, next, gift, help);
            Btn(root, L.T("trials.guide.button"), true, TowerSpec.Guide, guide);

            UiKit.Nine(frame, "Tower Edge", TowerSpec.Edge, TowerSpec.EdgeSlice, view.x - 1, view.y - 1, w + 2, h + 2).raycastTarget = false;
        }

        static Image Put(Transform parent, string name, string key, Rect r) => UiKit.Img(parent, name, key, r.x, r.y, r.width, r.height);

        static Image Plate(Transform parent, string name, Color color, Rect r)
        {
            Image plate = UiKit.Image(name, parent, color, UiKit.Rounded);
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            UiKit.Put(plate.rectTransform, r.x, r.y, r.width, r.height);
            return plate;
        }

        static void Floor(RectTransform root, float w, float h, int n, TrialInfo i, int next, Action<RectTransform, LuckyCard, float, float, float> gift, Action<int> help)
        {
            bool open = n <= i.Gates.Count, passed = i.State != TrialState.None && n <= i.Cleared;
            Put(root, "Picture " + n, TowerSpec.Picture(n), TowerSpec.Row(n, w, h)).color = open ? Color.white : TowerSpec.Closed;
            Rect row = TowerSpec.Tap(n, w, h);
            RectTransform floor = UiKit.Node(root, "Floor " + (n - 1), row);
            float eave = TowerSpec.Eave(n, h), tagH = row.height - 2 * TowerSpec.TagPad, right = w / 2 + eave + TowerSpec.SideGap;
            Color ink = !open ? TowerSpec.Shut : passed ? TowerSpec.Passed : n == next ? TowerSpec.Next : TowerSpec.Ahead;
            RectTransform tag = Plate(floor, open ? "Gate " + (n - 1) : "Closed", TowerSpec.TagEdgeInk, new Rect(w / 2 - eave - TowerSpec.TagGap - TowerSpec.TagW, TowerSpec.TagPad, TowerSpec.TagW, tagH)).rectTransform;
            Plate(tag, "Fill", ink, new Rect(TowerSpec.TagEdge, TowerSpec.TagEdge, TowerSpec.TagW - 2 * TowerSpec.TagEdge, tagH - 2 * TowerSpec.TagEdge));
            White(tag, "Number", Spec.Gate(n), TowerSpec.TagSize, new Rect(0, 0, TowerSpec.TagW, tagH), TextAnchor.MiddleCenter);
            if (!open)
            {
                UiKit.Img(floor, "Lock", TowerSpec.Lock, right, (row.height - TowerSpec.LockH) / 2, TowerSpec.LockW, TowerSpec.LockH);
                White(floor, "Soon", L.T("trials.window.soon"), Spec.SmallSize, new Rect(right + TowerSpec.LockW + 3, 0, TowerSpec.SoonW, row.height), TextAnchor.MiddleLeft);
                return;
            }
            Help(floor, w, row.height, () => help(n));
            if (!passed) return;
            if (i.GotAt(n) is LuckyCard won) gift(floor, won, right, (row.height - TowerSpec.Gift) / 2, TowerSpec.Gift);
            else if (i.GiftLost(n)) White(floor, "Won Name", L.T("trials.window.gift_lost"), Spec.SmallSize, new Rect(right, 0, TowerSpec.SoonW, row.height), TextAnchor.MiddleLeft);
        }

        /// <summary>Nút "?" tròn sát mép phải; vùng chạm rộng hơn hình, cao bằng cả hàng.</summary>
        static void Help(RectTransform floor, float w, float h, Action click)
        {
            const float size = TowerSpec.HelpSize, edge = TowerSpec.TagEdge;
            Image hit = UiKit.Image("Floor Help", floor, new Color(0, 0, 0, 0));
            UiKit.Put(hit.rectTransform, w - TowerSpec.HelpHitW, 0, TowerSpec.HelpHitW, h);
            RectTransform ring = Plate(hit.transform, "Ring", TowerSpec.TagEdgeInk, new Rect(TowerSpec.HelpHitW - size - TowerSpec.HelpRight, (h - size) / 2, size, size)).rectTransform;
            Plate(ring, "Fill", TowerSpec.HelpInk, new Rect(edge, edge, size - 2 * edge, size - 2 * edge));
            White(ring, "Mark", TowerSpec.HelpMark, TowerSpec.HelpFont, new Rect(0, 0, size, size), TextAnchor.MiddleCenter);
            UiKit.Click(hit, click).transition = Selectable.Transition.None;
        }

        static Text Label(Transform parent, string name, string text, float size, Color ink, Rect r, TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Txt(parent, name, text, TextStyle.Heading(size, ink, align), r);

        static void White(Transform parent, string name, string text, float size, Rect r, TextAnchor align) =>
            UiKit.Txt(parent, name, text, TextStyle.Heading(size, Color.white, align).Outlined(HudFontSpec.Outline), r);

        /// <param name="then">loại viên sau khi sứ quân đổi thế; −1: không đổi.</param>
        internal static void Gems(Transform side, string name, string label, Color ink, float w, float y, int kind, int then)
        {
            float x = (w - Spec.TagW - 2 * Spec.GemStep) / 2;
            Label(side, name + " Label", label, Spec.SmallSize, ink, new Rect(x, y, Spec.TagW - 2, Spec.GemSize), TextAnchor.MiddleRight);
            BattleTrialView.GemIcon(side, name, kind, x + Spec.TagW + 2, y, Spec.GemSize);
            if (then >= 0) BattleTrialView.GemIcon(side, name + " Then", then, x + Spec.TagW + 2 + Spec.GemStep, y, Spec.GemSize);
        }
    }
}
