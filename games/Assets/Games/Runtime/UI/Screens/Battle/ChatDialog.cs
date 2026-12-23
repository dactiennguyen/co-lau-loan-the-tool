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
        /// <param name="fillLabel">Nhãn nút bên phải ô nhập.</param>
        /// <param name="fill">Chữ mà nút đó điền vào ô, đọc lúc bấm; null là không có nút.</param>
        // docs/app/hud-windows.md#nút-tất-cả-của-cộng-nhiều
        public static GameObject Open(Transform parent, Action<string> send, string label = null, bool sendEmpty = false, string fillLabel = null, Func<string> fill = null)
        {
            label ??= ChatUi.Label;
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Chat Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();

            (int stageW, int stageH) = StageSize.Current();
            float labelW = BattleGeometry.ChatWidth(stageW), pad = BattleDialogLayout.ChatInsetStart;
            Rect box = BattleDialogLayout.Chat(labelW, bottom: BattleDialogLayout.ChatBottom(StageMode.Portrait, stageH));
            float x = box.x, y = box.y, w = box.width, h = box.height;
            const int border = DialogSpec.Notice.FrameBorder;
            Image frame = UiKit.Nine(block.transform, "Frame", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.B);
            frame.raycastTarget = true;
            UiKit.Txt(frame.transform, "Label", label, TextStyle.Heading(ChatUi.LabelFont, Color.white, TextAnchor.MiddleLeft).Outlined(HudFontSpec.Outline), pad, pad, labelW, ChatUi.LabelH);
            var style = new InputStyle
            {
                Sprite = UiKit.Sliced(ChatUi.Field, ChatUi.FieldSlice),
                PixelsPerUnitMultiplier = HudArt.Density(ChatUi.Field) / HudStageSpec.Scale,
                Font = HudArt.Current != null ? HudArt.Current.heading : null,
                FontSize = Mathf.RoundToInt(ChatUi.FieldFont * HudStageSpec.Scale),
                Text = UiColor.Of(ChatUi.FieldInk),
                Caret = UiColor.Of(ChatUi.FieldInk),
                Transition = Selectable.Transition.None,
            };
            InputField field = UiKit.Input("Input", frame.transform, "", InputKind.Text, ChatUi.MaxLength, style);
            float fy = pad + ChatUi.LabelH + ChatUi.FieldTop;
            float fieldW = fill == null ? labelW : labelW - ChatUi.ButtonW - ChatUi.ButtonGap;
            UiKit.Put((RectTransform)field.transform, pad, fy, fieldW, ChatUi.FieldH);
            if (fill != null)
                Button(frame.transform, fillLabel, HudFrameSpec.Button.Yellow, pad + fieldW + ChatUi.ButtonGap, fy, () =>
                {
                    field.text = fill();
                    // Máy có bàn phím ảo: không mở lại bàn phím, bấm OK luôn được.
                    if (!TouchScreenKeyboard.isSupported) Focus(field);
                });
            float by = fy + ChatUi.FieldH + ChatUi.ButtonTop, bx = pad + (labelW - 2 * ChatUi.ButtonW - 2 * ChatUi.ButtonGap) / 2;
            Button ok = Button(frame.transform, ChatUi.Ok, HudFrameSpec.Button.Blue, bx, by, () =>
            {
                string text = field.text;
                UnityEngine.Object.Destroy(go);
                if (sendEmpty || !string.IsNullOrEmpty(text)) send?.Invoke(text);
            });
            Button(frame.transform, ChatUi.Close, HudFrameSpec.Button.Gray, bx + ChatUi.ButtonW + 2 * ChatUi.ButtonGap, by, () => UnityEngine.Object.Destroy(go));
            UiKit.EnterSubmits(field, ok);
            Focus(field);
            return go;
        }

        static void Focus(InputField field)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(field.gameObject);
            field.ActivateInputField();
        }

        static Button Button(Transform parent, string label, string key, float x, float y, Action click)
        {
            Image bg = UiKit.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, ChatUi.ButtonW, ChatUi.ButtonH);
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(HudFrameSpec.Button.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, ChatUi.ButtonW, ChatUi.ButtonH);
            return UiKit.Click(bg, click);
        }
    }
}
