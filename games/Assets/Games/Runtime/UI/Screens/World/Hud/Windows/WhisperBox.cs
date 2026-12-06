using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using DialogSpecs = Games.UI.Specs.DialogSpec;
using Spec = Games.UI.Specs.HudFriendsSpec.Whisper;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>Hộp "Chat với X" (xem <see cref="Open"/>). Không dựng gốc cửa sổ: nằm trên lớp phủ của cửa sổ đang mở.</summary>
    sealed class WhisperBox : HudWindowBase
    {
        public WhisperBox(HudWindows host) : base(host) { }

        /// <summary>
        /// Hộp "Chat với X" của game gốc (ô chữ, OK, Đóng; mở từ "Chat với X" của cửa sổ Bạn bè và từ một tin ở tab Riêng). OK
        /// gửi tin riêng (<see cref="WorldHud.Whisper"/>): Online gửi Whisper 173, tin hiện ở tab Riêng khi server gửi lại; lỗi
        /// của server tới bằng Notice. Hộp đóng sau khi gửi.
        /// </summary>
        public GameObject Open(Transform parent, long id, string name)
        {
            // Dọc: game gốc dùng hộp chat chung com.g.e.sqbq (com.g.e.sqbe.a(sqfd) 0x29474b0 gọi sqbq.a(Stage, "Chat với " + tên, sqbj,
            // null)), nên vẽ đúng hộp đó (BattleDialogLayout.Chat: rộng 21 + sqau.a(W) + 15, đáy cách đáy màn sqbq.c()).
            if (StageMode.Portrait) return WhisperPortrait(parent, id, name);
            Image block = UiKit.Image("Whisper", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            float x = (HudStageSpec.Width - Spec.W) / 2, y = (HudStageSpec.Height - Spec.H) / 2;
            RectTransform box = UiKit.Node(block.transform, "Box", x, y, Spec.W, Spec.H, Edge.C);
            const int border = DialogSpecs.Notice.FrameBorder;
            Image frame = UiKit.Nine(box, "Frame", DialogSpecs.Notice.Frame, border, border, border, border, 0, 0, Spec.W, Spec.H);
            frame.raycastTarget = true;
            UiKit.Txt(box, "Title", L.F("friends.popup.chat", ("name", name ?? "")), TextStyle.Heading(Spec.TitleSize, UiColor.Of(Palette.Navy), TextAnchor.MiddleCenter), Spec.Pad, Spec.Pad,
                Spec.W - Spec.Pad * 2, Spec.TitleH);
            InputField input = Field(box, "Input", "", Spec.Max, Spec.Pad, Spec.FieldY, Spec.W - Spec.Pad * 2, Spec.FieldH);
            float bx = (Spec.W - Spec.ButtonW * 2 - Spec.ButtonGap) / 2;
            UiKit.EnterSubmits(input, Btn(box, Spec.Ok, true, bx, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, Send));
            Btn(box, Spec.Close, false, bx + Spec.ButtonW + Spec.ButtonGap, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, () => UnityEngine.Object.Destroy(go));

            void Send()
            {
                string text = input.text.Trim();
                if (text.Length == 0) { UiKit.Toast(parent, L.T("chat.window.empty_input")); return; }
                string error = Hud.Whisper(id, name, text);
                if (!string.IsNullOrEmpty(error)) { UiKit.Toast(parent, error); return; }
                UnityEngine.Object.Destroy(go);
            }
            return go;
        }

        GameObject WhisperPortrait(Transform parent, long id, string name) =>
            ChatDialog.Open(parent, text =>
            {
                text = (text ?? "").Trim();
                if (text.Length == 0) { UiKit.Toast(parent, L.T("chat.window.empty_input")); return; }
                string error = Hud.Whisper(id, name, text);
                if (!string.IsNullOrEmpty(error)) UiKit.Toast(parent, error);
            }, L.F("friends.popup.chat", ("name", name ?? "")), true);
    }
}
