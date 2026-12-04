using System;
using Games.Core.Battle.Presentation;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ChatUi = Games.UI.Specs.BattleUiSpec.Chat;

namespace Games.UI.Screens
{
    static class ChatDialog
    {
        public static GameObject Open(Transform parent, Action<string> send, string label = null, bool sendEmpty = false)
        {
            label ??= ChatUi.Label;
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Chat Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();

            (int stageW, int stageH) = BattleUi.StageSize();
            float labelW = BattleGeometry.ChatWidth(stageW), pad = BattleDialogLayout.ChatInsetStart;
            Rect box = BattleDialogLayout.Chat(labelW, bottom: BattleDialogLayout.ChatBottom(StageMode.Portrait, stageH));
            float x = box.x, y = box.y, w = box.width, h = box.height;
            const int border = DialogSpec.Notice.FrameBorder;
            Image frame = HudUi.Nine(block.transform, "Frame", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.B);
            frame.raycastTarget = true;
            HudUi.Txt(frame.transform, "Label", label, ChatUi.LabelFont, Color.white, true, TextAnchor.MiddleLeft, pad, pad, labelW, ChatUi.LabelH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            var style = new InputStyle
            {
                Sprite = HudUi.Sliced(ChatUi.Field, ChatUi.FieldSlice),
                PixelsPerUnitMultiplier = HudArt.Density(ChatUi.Field) / HudStageSpec.Scale,
                Font = HudUi.Art != null ? HudUi.Art.heading : null,
                FontSize = Mathf.RoundToInt(ChatUi.FieldFont * HudStageSpec.Scale),
                Text = UiColor.Of(ChatUi.FieldInk),
                Caret = UiColor.Of(ChatUi.FieldInk),
                Transition = Selectable.Transition.None,
            };
            InputField field = UiKit.Input("Input", frame.transform, "", InputKind.Text, ChatUi.MaxLength, style);
            float fy = pad + ChatUi.LabelH + ChatUi.FieldTop;
            HudUi.Put((RectTransform)field.transform, pad, fy, labelW, ChatUi.FieldH);
            float by = fy + ChatUi.FieldH + ChatUi.ButtonTop, bx = pad + (labelW - 2 * ChatUi.ButtonW - 2 * ChatUi.ButtonGap) / 2;
            Button(frame.transform, ChatUi.Ok, HudFrameSpec.Button.Blue, bx, by, () =>
            {
                string text = field.text;
                UnityEngine.Object.Destroy(go);
                if (sendEmpty || !string.IsNullOrEmpty(text)) send?.Invoke(text);
            });
            Button(frame.transform, ChatUi.Close, HudFrameSpec.Button.Gray, bx + ChatUi.ButtonW + 2 * ChatUi.ButtonGap, by, () => UnityEngine.Object.Destroy(go));
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(field.gameObject);
            field.ActivateInputField();
            return go;
        }

        static void Button(Transform parent, string label, string key, float x, float y, Action click)
        {
            Image bg = HudUi.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, ChatUi.ButtonW, ChatUi.ButtonH);
            HudUi.Txt(bg.transform, "Label", label, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, ChatUi.ButtonW, ChatUi.ButtonH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            HudUi.Click(bg, click);
        }
    }
}
