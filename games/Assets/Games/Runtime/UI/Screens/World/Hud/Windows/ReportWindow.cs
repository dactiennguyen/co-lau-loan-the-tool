using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Social;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudPlayerMenuSpec.Report;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp Báo cáo (<c>com.g.d.sql</c>, docs/app/player-menu-ui.md#hộp-báo-cáo-comgdsql): lời "Báo cáo X. Chọn lý do:", bốn ô chọn
    /// một (bấm lại ô đang chọn thì bỏ chọn), lời cảnh báo, Gửi / Hủy. Chưa chọn thì Gửi xám và bấm không làm gì. Gửi được thì hộp
    /// chờ 10 giây; server trả lời được thì đóng hộp, báo đã gửi; hỏng thì báo lời server, hộp ở lại.
    /// </summary>
    sealed class ReportWindow : HudWindowBase
    {
        public const string Name = "Report";

        long _id;
        string _name = "";
        bool _waiting;
        ReportReason? _picked;

        public ReportWindow(HudWindows host) : base(host) { }

        public bool IsOpen => Current == Name;

        /// <summary>Lý do đang chọn (null: chưa chọn).</summary>
        internal ReportReason? Picked => IsOpen ? _picked : null;
        internal bool Waiting => _waiting;

        internal Button SendButton { get; private set; }

        /// <summary>Chạm từng ô theo <see cref="SocialMessages.DialogOrder"/> (test, mock).</summary>
        internal List<Button> Checks { get; } = new List<Button>();

        public static Rect Box((int w, int h) stage)
        {
            if (StageMode.Portrait) return FromStage(HudPortraitDialogSpec.Box(Spec.W, Spec.H, stage.w, stage.h));
            return new Rect((HudStageSpec.Width - Spec.W) / 2, HudPlayerMenuSpec.CenteredTop(HudStageSpec.Height, Spec.H), Spec.W, Spec.H);
        }

        public void Open(long id, string name)
        {
            _id = id;
            _name = name ?? "";
            _picked = null;
            _waiting = false;
            Checks.Clear();
            RectTransform f = Dialog(Name, L.T("social.report.title"), Box(StageSize.Current()));
            float left = Spec.PadLeft, top = Spec.PadTop;
            float textX = left + (Spec.ContentW - Spec.TextW) / 2;
            float y = top + Spec.AskTop;
            UiKit.Txt(f, "Ask", L.F("social.report.ask", ("name", _name)), TextStyle.Body(CommonSpec.Check.FontSize, Ink, TextAnchor.MiddleLeft).Wrapped(),
                textX, y, Spec.TextW, Spec.AskH);
            y += Spec.AskH + Spec.ChecksTop;
            var boxes = new List<Image>();
            IReadOnlyList<ReportReason> order = SocialMessages.DialogOrder;
            for (int i = 0; i < order.Count; i++)
            {
                ReportReason reason = order[i];
                float x = left + Spec.ChecksLeft;
                Image box = UiKit.Img(f, "Check " + reason, CommonSpec.Check.Off, x, y, Spec.CheckBox, Spec.CheckBox);
                Text label = UiKit.Txt(f, "CheckLabel " + reason, " " + PlayerMenuText.ReportReasonLabel(reason),
                    TextStyle.Body(Spec.CheckSize, Ink, TextAnchor.MiddleLeft), x + Spec.CheckBox + CommonSpec.Check.LabelGap, y, Spec.TextW, Spec.CheckBox);
                boxes.Add(box);
                Button b = UiKit.Click(box, () => Pick(reason, boxes));
                UiKit.Click(label, () => Pick(reason, boxes)).transition = Selectable.Transition.None;
                Checks.Add(b);
                y += Spec.CheckBox + Spec.CheckStep;
            }
            y += Spec.WarningTop - Spec.CheckStep;
            UiKit.Txt(f, "Warning", L.T("social.report.warning"), TextStyle.Body(Spec.WarningSize, UiColor.Of(Spec.WarningInk), TextAnchor.MiddleLeft).Wrapped(),
                textX, y, Spec.TextW, Spec.WarningH);
            y += Spec.WarningH + Spec.ButtonsTop;
            float bx = left + (Spec.ContentW - Spec.ButtonW * 2 - Spec.ButtonGap) / 2;
            SendButton = Btn(f, L.T("social.report.send"), false, bx, y, Spec.ButtonW, Spec.ButtonH, Send);
            Btn(f, L.T("common.button.cancel"), false, bx + Spec.ButtonW + Spec.ButtonGap, y, Spec.ButtonW, Spec.ButtonH, Close);
        }

        void Pick(ReportReason reason, List<Image> boxes)
        {
            // ButtonGroup chọn tối thiểu 0, tối đa 1, uncheckLast: bấm ô khác thì đổi, bấm lại ô đang chọn thì bỏ.
            _picked = _picked == reason ? (ReportReason?)null : reason;
            IReadOnlyList<ReportReason> order = SocialMessages.DialogOrder;
            for (int i = 0; i < boxes.Count; i++) UiKit.SetSprite(boxes[i], _picked == order[i] ? CommonSpec.Check.On : CommonSpec.Check.Off);
            // sql.h() 0x293cbac: Gửi xám khi chưa chọn, xanh khi đã chọn (vẫn bấm được).
            if (SendButton != null && SendButton.targetGraphic is Image bg)
                bg.sprite = UiKit.Sliced(_picked.HasValue ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
        }

        void Send()
        {
            if (!_picked.HasValue || _waiting) return;
            string error = Hud.Report(_id, _name, _picked.Value);
            if (error.Length > 0)
            {
                HudToast(error);
                return;
            }
            _waiting = true;
            UiTimedWait.Show(Host.HudRoot, () => !_waiting, () =>
            {
                _waiting = false;
                Hud.ReportTimedOut();
                HudToast(TimedWaitSpec.TimeoutText);
            });
        }

        /// <summary>Gói ReportResult (<c>sqh.a(sqe)</c>): tắt hộp chờ; được thì đóng hộp và báo đã gửi, hỏng thì báo lời server. Hộp này không
        /// chờ (đã hết giờ, chưa gửi) thì bỏ qua: trả lời muộn không đóng hộp Báo cáo mở lại cho người khác, không tắt hộp chờ của việc khác.</summary>
        public void Answered(bool ok, string text)
        {
            if (!_waiting) return;
            _waiting = false;
            UiTimedWait.Hide();
            if (ok)
            {
                if (IsOpen) Close();
                HudToast(L.T("social.report.sent"));
                return;
            }
            HudToast(string.IsNullOrEmpty(text) ? L.T("social.report.failed") : text);
        }

        // Hộp bị ẩn lúc đang chờ (code mở cửa sổ khác) vẫn giữ _waiting: trả lời tới sau vẫn báo "đã gửi" hay lời server. Mở lại cho
        // người khác (Open) mới bỏ lần chờ cũ.
    }
}
