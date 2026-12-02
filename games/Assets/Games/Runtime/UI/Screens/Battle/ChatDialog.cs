using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using C = Games.UI.Specs.BattleUiSpec.Chat;
using O = Games.UI.Specs.BattleUiSpec.Open;

namespace Games.UI.Screens
{
    static class ChatDialog
    {
        public static GameObject Open(Transform parent, Action<string> send, string label = C.Label, bool sendEmpty = false)
        {
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Chat Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();

            float pad = C.DialogPad + C.TablePad;
            float labelW = BattleGeometry.ChatWidth(Bu.StageSize().w);
            float w = labelW + 2 * pad;
            float h = 2 * pad + O.LabelH + C.FieldTop + C.FieldH + C.ButtonTop + C.ButtonH;
            float x = BattleGeometry.Round((HudStageSpec.Width - w) / 2), y = HudStageSpec.Height - BattleLayoutSpec.ChatBox.Bottom - h;
            Image frame = Hu.Nine(block.transform, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, w, h, Edge.B);
            frame.raycastTarget = true;
            Hu.Txt(frame.transform, "Label", label, C.LabelFont, Color.white, true, TextAnchor.MiddleCenter, pad, pad, labelW, O.LabelH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            var style = new InputStyle
            {
                Sprite = Hu.Sliced(C.Field, C.FieldSlice),
                PixelsPerUnitMultiplier = HudArt.Density(C.Field) / HudStageSpec.Scale,
                Font = Hu.Art != null ? Hu.Art.heading : null,
                FontSize = Mathf.RoundToInt(C.FieldFont * HudStageSpec.Scale),
                Text = UiColor.Of(C.FieldInk),
                Caret = UiColor.Of(C.FieldInk),
                Transition = Selectable.Transition.None,
            };
            InputField field = UiKit.Input("Input", frame.transform, "", InputKind.Text, C.MaxLength, style);
            float fy = pad + O.LabelH + C.FieldTop;
            Hu.Put((RectTransform)field.transform, pad, fy, labelW, C.FieldH);
            float by = fy + C.FieldH + C.ButtonTop, bx = (w - 2 * C.ButtonW - 2 * C.ButtonGap) / 2;
            Button(frame.transform, C.Ok, HudFrameSpec.Button.Blue, bx, by, () =>
            {
                string text = field.text;
                UnityEngine.Object.Destroy(go);
                if (sendEmpty || !string.IsNullOrEmpty(text)) send?.Invoke(text);
            });
            Button(frame.transform, C.Close, HudFrameSpec.Button.Gray, bx + C.ButtonW + 2 * C.ButtonGap, by, () => UnityEngine.Object.Destroy(go));
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(field.gameObject);
            field.ActivateInputField();
            return go;
        }

        static void Button(Transform parent, string label, string key, float x, float y, Action click)
        {
            Image bg = Hu.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, C.ButtonW, C.ButtonH);
            Hu.Txt(bg.transform, "Label", label, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, C.ButtonW, C.ButtonH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            Hu.Click(bg, click);
        }
    }
}
