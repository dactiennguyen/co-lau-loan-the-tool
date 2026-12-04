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

        public PlayerMenuPopup(RectTransform hud, IReadOnlyList<PlayerAction> items, Func<PlayerAction, PlayerMenuBlock> disabled,
            Action<PlayerAction> run, Func<bool> stillThere)
        {
            _hud = hud;
            Image block = UiKit.Image("PlayerMenu", hud, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.transform.SetAsLastSibling();
            _root = block.gameObject;
            UiKit.Down(block, Close);
            Items = items;

            bool portrait = StageMode.Portrait;
            (int sw, _) = StageSize.Current();
            Vector2 at = Anchor(HudLogic.SelectedX(sw, portrait), HudLogic.SelectedY(portrait));
            float h = Spec.Height(items.Count);
            Image panel = UiKit.Nine(block.transform, "Panel", Spec.Panel, Spec.PanelSlice, at.x, at.y, Spec.W, h);
            panel.raycastTarget = true;
            Rect nub = NubRect(at);
            UiKit.Img(block.transform, "Nub", Spec.Nub, nub).raycastTarget = false;
            for (int i = 0; i < items.Count; i++)
            {
                PlayerAction a = items[i];
                PlayerMenuBlock why = disabled(a);
                Rect r = RowRect(at, i);
                bool off = why != PlayerMenuBlock.None;
                Image row = UiKit.Img(block.transform, "Row " + (int)a, off ? Spec.RowDisabled : Spec.Row, r);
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

        public void Close()
        {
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
