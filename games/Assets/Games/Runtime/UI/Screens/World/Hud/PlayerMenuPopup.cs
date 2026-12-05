using System;
using System.Collections.Generic;
using Games.Core.Social;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudPlayerMenuSpec.Menu;

namespace Games.UI.Screens
{
    /// <summary>
    /// Menu bật lên dưới khung mục tiêu (<c>com.g.h.sqbe</c>, docs/app/player-menu-ui.md#bố-cục-menu): nền <c>popup_panel</c> rộng
    /// 200, mũi nhọn ở giữa phía trên, mỗi dòng 184 × 44 có biểu tượng 28 và chữ. Lớp chặn phủ cả HUD: nhấn ra ngoài nền thì
    /// đóng (chạm đó không đi xuống bản đồ). Nút xám vẫn bấm được: hiện lý do, menu ở lại; nút bật: đóng menu rồi chạy.
    /// </summary>
    sealed class PlayerMenuPopup
    {
        readonly GameObject _root;
        readonly RectTransform _hud;
        readonly Dictionary<PlayerAction, Button> _buttons = new Dictionary<PlayerAction, Button>();
        Action _closed;

        /// <summary>Chỗ đặt nền: góc trên trái (stage của HUD, y xuống) và mũi nhọn ở trên (<see cref="Up"/>) hay ở dưới nền.</summary>
        public readonly struct Placement
        {
            public readonly Vector2 At;
            public readonly bool Up;

            public Placement(Vector2 at, bool up)
            {
                At = at;
                Up = up;
            }
        }

        /// <summary>Menu dưới khung mục tiêu (<c>sql.c()</c>): <c>sqq(fx + 24, fy + 99, true)</c>.</summary>
        public PlayerMenuPopup(RectTransform hud, IReadOnlyList<PlayerAction> items, Func<PlayerAction, PlayerMenuBlock> disabled,
            Action<PlayerAction> run, Func<bool> stillThere)
            : this(hud, items, disabled, run, stillThere, UnderTarget(), null)
        {
        }

        static Placement UnderTarget()
        {
            bool portrait = StageMode.Portrait;
            (int sw, _) = StageSize.Current();
            return new Placement(Anchor(HudLogic.SelectedX(sw, portrait), HudLogic.SelectedY(portrait)), true);
        }

        /// <param name="place">Chỗ đặt nền và hướng mũi nhọn.</param>
        /// <param name="closed">Gọi một lần khi menu đóng (nhấn ngoài, bấm nút, mục tiêu mất).</param>
        /// <param name="frame">
        /// null: <paramref name="place"/> tính từ góc trên trái của <paramref name="hud"/>. Có: tính từ góc trên trái của khung này (con
        /// cháu của <paramref name="hud"/>, vd. khung cửa sổ neo giữa màn); nền bám theo khung cả khi màn đổi cỡ.
        /// </param>
        public PlayerMenuPopup(RectTransform hud, IReadOnlyList<PlayerAction> items, Func<PlayerAction, PlayerMenuBlock> disabled,
            Action<PlayerAction> run, Func<bool> stillThere, Placement place, Action closed, RectTransform frame = null)
        {
            _hud = hud;
            _closed = closed;
            Image block = UiKit.Image("PlayerMenu", hud, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.transform.SetAsLastSibling();
            _root = block.gameObject;
            UiKit.Down(block, Close);
            Items = items;

            Vector2 at = place.At;
            float h = Spec.Height(items.Count);
            Transform space = frame != null ? Mirror(frame, hud, block.transform) : block.transform;
            Image panel = UiKit.Nine(space, "Panel", Spec.Panel, Spec.PanelSlice, at.x, at.y, Spec.W, h);
            panel.raycastTarget = true;
            Image nub = UiKit.Img(space, "Nub", Spec.Nub, place.Up ? NubRect(at) : NubBelowRect(at, h));
            nub.raycastTarget = false;
            if (!place.Up) FlipY(nub.rectTransform);
            for (int i = 0; i < items.Count; i++)
            {
                PlayerAction a = items[i];
                PlayerMenuBlock why = disabled(a);
                Rect r = RowRect(at, i);
                bool off = why != PlayerMenuBlock.None;
                Image row = UiKit.Img(space, "Row " + (int)a, off ? Spec.RowDisabled : Spec.Row, r);
                Image icon = UiKit.Img(row.transform, "Icon", PlayerMenuText.Icon(a), Spec.IconDx, Spec.IconDy, Spec.IconSize, Spec.IconSize);
                icon.raycastTarget = false;
                Text label = UiKit.Txt(row.transform, "Label", PlayerMenuText.Label(a),
                    TextStyle.Heading(Spec.TextSize, off ? Spec.Disabled : Color.white, TextAnchor.MiddleLeft).Outlined(HudFontSpec.Outline),
                    Spec.TextDx, 0, r.width - Spec.TextDx, r.height);
                label.raycastTarget = false;
                Button b = UiKit.Click(row, () =>
                {
                    if (off)
                    {
                        UiKit.Toast(_hud, PlayerMenuText.Reason(why));
                        return;
                    }
                    Close();
                    run(a);
                });
                _buttons[a] = b;
                if (!off && UiKit.Sliced(Spec.RowPressed, Vector4.zero) is Sprite down)
                {
                    b.transition = Selectable.Transition.SpriteSwap;
                    b.spriteState = new SpriteState { pressedSprite = down };
                }
                else b.transition = Selectable.Transition.None;
            }
            if (stillThere != null) _root.AddComponent<Watch>().still = () =>
            {
                if (stillThere()) return;
                Close();
            };
        }

        /// <summary>Các nút đang hiện, theo thứ tự (test, mock).</summary>
        public IReadOnlyList<PlayerAction> Items { get; }

        public bool Open => _root != null;

        /// <summary>Góc trên trái nền: <c>sqq(fx + 24, fy + 99)</c>, không kẹp vào mép màn hình.</summary>
        public static Vector2 Anchor(float frameX, float frameY) => new Vector2(frameX + Spec.AnchorDx, frameY + Spec.AnchorDy);

        public static Rect RowRect(Vector2 at, int i) => new Rect(at.x + Spec.RowX, at.y + Spec.RowTop + Spec.RowStep * i, Spec.RowW, Spec.RowH);

        /// <summary>Mũi nhọn giữa cạnh trên: x = round(neo + 100 − 17,5), y = neo − 12,8.</summary>
        public static Rect NubRect(Vector2 at) =>
            new Rect(Mathf.Round(at.x + Spec.W / 2 - Spec.NubW / 2), at.y + Spec.NubDy, Spec.NubW, Spec.NubH);

        /// <summary>Mũi nhọn dưới nền (c = false), lật dọc (<c>sqj.a(…, flipY = !c, …)</c>): đối xứng với <see cref="NubRect"/> qua giữa nền.</summary>
        public static Rect NubBelowRect(Vector2 at, float h) =>
            new Rect(Mathf.Round(at.x + Spec.W / 2 - Spec.NubW / 2), at.y + h - Spec.NubDy - Spec.NubH, Spec.NubW, Spec.NubH);

        /// <summary>
        /// Popup của một dòng danh sách (Bảng xếp hạng, <c>com.g.e.sqfv</c>; đo bằng Frida 05/12, docs/app/hud-windows.md#chạm-dòng-bxh):
        /// nền giữa ở <paramref name="centerX"/>, đỉnh nền = đáy dòng + 12,8, mũi nhọn lên; nền tràn quá <paramref name="limit"/> (đáy
        /// khung danh sách) thì lên trên dòng: đáy nền = đỉnh dòng − 12,8, mũi nhọn xuống. Không kẹp vào mép màn hình.
        /// </summary>
        public static Placement ForRow(float centerX, float rowTop, float rowBottom, float limit, int rows)
        {
            float h = Spec.Height(rows), x = Mathf.Round(centerX - Spec.W / 2), below = rowBottom - Spec.NubDy;
            return below + h <= limit ? new Placement(new Vector2(x, below), true) : new Placement(new Vector2(x, rowTop + Spec.NubDy - h), false);
        }

        /// <summary>Khung của <paramref name="target"/> trong toạ độ stage của <paramref name="space"/> (góc trên trái, y xuống), như <see cref="UiKit.Put(RectTransform, Rect)"/>.</summary>
        public static Rect StageRect(RectTransform space, RectTransform target)
        {
            var c = new Vector3[4];
            target.GetWorldCorners(c);
            Vector2 tl = space.InverseTransformPoint(c[1]), br = space.InverseTransformPoint(c[3]);
            Rect r = space.rect;
            float k = HudStageSpec.Scale;
            return new Rect((tl.x - r.xMin) / k, (r.yMax - tl.y) / k, (br.x - tl.x) / k, (tl.y - br.y) / k);
        }

        /// <summary>
        /// Dựng trong <paramref name="into"/> (phủ đúng như <paramref name="hud"/>) chuỗi node chép neo, cỡ, chỗ của từng tầng từ
        /// <paramref name="hud"/> xuống <paramref name="frame"/>; trả node ứng với <paramref name="frame"/>.
        /// </summary>
        static Transform Mirror(RectTransform frame, RectTransform hud, Transform into)
        {
            var chain = new List<RectTransform>();
            for (Transform t = frame; t != null && t != hud; t = t.parent)
                if (t is RectTransform rt) chain.Add(rt);
            Transform at = into;
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                RectTransform src = chain[i];
                var node = new GameObject(src.name + " Space", typeof(RectTransform));
                var rt = (RectTransform)node.transform;
                rt.SetParent(at, false);
                rt.anchorMin = src.anchorMin;
                rt.anchorMax = src.anchorMax;
                rt.pivot = src.pivot;
                rt.anchoredPosition = src.anchoredPosition;
                rt.sizeDelta = src.sizeDelta;
                rt.localScale = src.localScale;
                at = rt;
            }
            return at;
        }

        static void FlipY(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta, p = rt.pivot;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2((0.5f - p.x) * size.x, (0.5f - p.y) * size.y);
            rt.localScale = new Vector3(1, -1, 1);
        }

        public void Close()
        {
            Action closed = _closed;
            _closed = null;
            closed?.Invoke();
            if (_root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_root);
            else UnityEngine.Object.DestroyImmediate(_root);
        }

        /// <summary>Đóng menu khi mục tiêu không còn (<c>sqbe.act</c> 0x32753d4).</summary>
        sealed class Watch : MonoBehaviour
        {
            public Action still;
            void Update() => still?.Invoke();
        }

        /// <summary>Bấm nút <paramref name="a"/> như ngón tay (test, mock).</summary>
        internal bool Press(PlayerAction a)
        {
            if (_root == null || !_buttons.TryGetValue(a, out Button b)) return false;
            b.onClick.Invoke();
            return true;
        }
    }
}
