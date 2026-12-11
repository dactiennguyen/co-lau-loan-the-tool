using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle.Rules;
using Games.Core.Items;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BagUi = Games.UI.Specs.BattleUiSpec.Bag;

namespace Games.UI.Screens
{
    static class BagDialog
    {
        public static GameObject Open(Transform parent, IList<BattleItem> items, Func<int, bool> use)
        {
            var list = new List<BattleItem>(items);
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Bag Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            UiKit.Click(block, () => UnityEngine.Object.Destroy(go));

            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(BagUi.PaneW, BagUi.PaneH);
            Shell(block.transform, BagUi.Title, box, () => UnityEngine.Object.Destroy(go));

            RectTransform view = UiKit.Node(block.transform, "Pane", box.Pane.x, box.Pane.y, BagUi.PaneW, BagUi.PaneH, Edge.C);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform pane = UiKit.Node("Content", view);
            pane.anchorMin = new Vector2(0, 1);
            pane.anchorMax = new Vector2(1, 1);
            pane.pivot = new Vector2(0, 1);
            pane.anchoredPosition = Vector2.zero;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = pane;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            int rows = (list.Count + BagUi.Columns - 1) / BagUi.Columns;
            float textY = rows * BagUi.Pitch + BagUi.NameGap;
            Text name = UiKit.Txt(pane, "Name", "", TextStyle.Body(BagUi.NameFont, UiColor.Of(BagUi.NameColor), TextAnchor.UpperLeft), BagUi.NameX, textY, BagUi.PaneW - BagUi.NameX, BagUi.NameLine);
            Text info = UiKit.Txt(pane, "Info", "", TextStyle.Body(BagUi.InfoFont, Color.black, TextAnchor.UpperLeft).Wrapped(), BagUi.NameX, textY + BagUi.NameLine, BagUi.PaneW - BagUi.NameX,
                BagUi.PaneH - textY - BagUi.NameLine);
            FocusCorners focus = FocusCorners.Make(pane);
            int selected = BagUi.FirstSelected;

            void Select(int i)
            {
                selected = i;
                ItemDef d = ItemArt.Catalog?.Get(list[i].ItemId);
                name.text = d?.name ?? "";
                info.text = d?.description ?? "";
                float infoH = Mathf.Max(BagUi.InfoLine, info.preferredHeight / HudStageSpec.Scale);
                info.rectTransform.sizeDelta = new Vector2(info.rectTransform.sizeDelta.x, infoH * HudStageSpec.Scale);
                pane.sizeDelta = new Vector2(0, Mathf.Max(BagUi.PaneH, textY + BagUi.NameLine + infoH) * HudStageSpec.Scale);
                focus.At(BagUi.Gap + i % BagUi.Columns * BagUi.Pitch, BagUi.Gap + i / BagUi.Columns * BagUi.Pitch);
            }

            for (int i = 0; i < list.Count; i++)
            {
                int k = i;
                BattleItem it = list[i];
                float cx = BagUi.Gap + i % BagUi.Columns * BagUi.Pitch, cy = BagUi.Gap + i / BagUi.Columns * BagUi.Pitch;
                Image slot = UiKit.Img(pane, "Slot " + it.Slot, HudListSpec.SlotEmpty, cx, cy, BagUi.Cell, BagUi.Cell);
                HudChrome.ItemSlot(pane, "Item " + it.Slot, new ItemStack { ItemId = it.ItemId, Quantity = it.Quantity }, cx, cy, BagUi.Cell, null);
                UiKit.Click(slot, () =>
                {
                    bool same = selected == k;
                    Select(k);
                    if (same) use?.Invoke(list[k].Slot);
                });
            }
            focus.transform.SetAsLastSibling();
            if (list.Count > selected) Select(selected);
            else
            {
                focus.gameObject.SetActive(false);
                pane.sizeDelta = new Vector2(0, BagUi.PaneH * HudStageSpec.Scale);
            }
            go.AddComponent<BagDialogKeys>().Use = () =>
            {
                if (selected >= 0 && selected < list.Count) use?.Invoke(list[selected].Slot);
            };
            return go;
        }

        // docs/app/battle-ui.md#phím-trong-túi-đồ-trận
        /// <summary>Phím của Túi đồ trong trận như <c>com.g.e.sqq.keyDown</c>: Enter dùng món đang chọn (cùng việc chạm lại ô, không tự đóng hộp).
        /// Không nhận khi đang gõ ô chữ. Mũi tên đổi ô (<c>sqm.a(sqm, dx, dy)</c>) chưa làm.</summary>
        internal sealed class BagDialogKeys : MonoBehaviour
        {
            public Action Use;
            int _born = -1;

            void Awake() => _born = Time.frameCount;

            void Update()
            {
                if (Time.frameCount == _born || Games.Controls.GameInput.Typing) return;
                foreach (KeyCode key in GameInputSpec.BagUse)
                    if (Input.GetKeyDown(key))
                    {
                        Use?.Invoke();
                        return;
                    }
            }
        }

        internal static void Shell(Transform parent, string title, BattleDialogLayout.Boxed box, Action close)
        {
            float x = box.Frame.x, y = box.Frame.y, w = box.Frame.width, h = box.Frame.height;
            Image frame = UiKit.Nine(parent, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, w, h, Edge.C);
            UiKit.Click(frame, () => { });
            float c = BagUi.CornerSize;
            UiKit.Img(parent, "TL", HudFrameSpec.Corner.TL, x, y, c, c, Edge.C);
            UiKit.Img(parent, "TR", HudFrameSpec.Corner.TR, x + w - c, y, c, c, Edge.C);
            UiKit.Img(parent, "BL", HudFrameSpec.Corner.BL, x, y + h - c, c, c, Edge.C);
            UiKit.Img(parent, "BR", HudFrameSpec.Corner.BR, x + w - c, y + h - c, c, c, Edge.C);
            UiKit.Nine(parent, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, box.Plate, Edge.C);
            UiKit.Txt(parent, "Title", title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(0.5f), box.Plate.x, box.Plate.y, box.Plate.width,
                box.Plate.height, Edge.C);
            Image shut = UiKit.Img(parent, "Close", HudFrameSpec.Dialog.Close, x + w - BagUi.CloseSize, y, BagUi.CloseSize, BagUi.CloseSize, Edge.C);
            UiKit.Click(shut, close);
        }

        internal sealed class FocusCorners : MonoBehaviour
        {
            readonly Image[] _corners = new Image[4];
            float _x, _y, _cell = BagUi.Cell;

            /// <param name="cell">Cỡ ô bốn góc ôm quanh: ô Túi đồ 48 (mặc định), ô hộp Kỹ năng 42.</param>
            public static FocusCorners Make(Transform parent, float cell = BagUi.Cell)
            {
                RectTransform root = UiKit.Node(parent, "Focus", 0, 0, cell, cell);
                FocusCorners f = root.gameObject.AddComponent<FocusCorners>();
                f._cell = cell;
                Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(BagUi.Focus) : Vector2.zero;
                float src = BagUi.FocusSrc * size.x / BagUi.FocusImage;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                    f._corners[i] = UiKit.Img(root, "Corner " + i, "", 0, 0, BagUi.FocusSize, BagUi.FocusSize);
                    f._corners[i].sprite = BattleArt.Load() != null ? BattleArt.Load().Region(BagUi.Focus, new Rect(sx, sy, src, src)) : null;
                    f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    f._corners[i].raycastTarget = false;
                }
                return f;
            }

            public void At(float x, float y)
            {
                _x = x;
                _y = y;
                Place();
            }

            void Update() => Place();

            void Place()
            {
                long t = GameTicker.LogicTick;
                float off = (t / BagUi.FocusTicks) % 2 == 1 ? -BagUi.FocusBounce : 0;
                float left = off, right = _cell - (BagUi.FocusSize + off);
                UiKit.Put((RectTransform)transform, _x, _y, _cell, _cell);
                for (int i = 0; i < 4; i++)
                    UiKit.Put(_corners[i].rectTransform, i % 2 == 0 ? left : right, i < 2 ? left : right, BagUi.FocusSize, BagUi.FocusSize);
            }
        }
    }
}
