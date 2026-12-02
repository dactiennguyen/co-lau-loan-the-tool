using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using C = Games.UI.Specs.BattleUiSpec.Chat;
using D = Games.UI.Specs.HudFrameSpec.Dialog;

namespace Games.UI.Screens
{
    static class BattleDialogLayout
    {
        public struct Boxed
        {
            public Rect Frame, Plate, Pane;
        }

        static float PadLeft => D.FrameSlice.x;
        static float PadRight => D.FrameSlice.y;
        static float PadBottom => D.FrameSlice.w;

        // docs/app/battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ
        public static Boxed Box(float paneW, float paneH, float stageW = HudStageSpec.Width, float stageH = HudStageSpec.Height)
        {
            float plateTop = -BattleUiSpec.Frame.TitleRise, paneTop = plateTop + D.PlateH;
            float column = Math.Max(D.PlateW, paneW);
            float w = PadLeft + column + PadRight, h = paneTop + paneH + PadBottom;
            float x = Mathf.Floor((stageW - w) / 2);
            float bottom = DialogSpec.Ask.Space + Mathf.Floor((stageH - DialogSpec.Ask.Space - h) / 2);
            float y = stageH - bottom - h;
            return new Boxed
            {
                Frame = new Rect(x, y, w, h),
                Plate = new Rect(x + PadLeft + Mathf.Floor((column - D.PlateW) / 2), y + plateTop, D.PlateW, D.PlateH),
                Pane = new Rect(x + PadLeft, y + paneTop, paneW, paneH),
            };
        }

        // docs/app/battle-ui.md#vị-trí-từng-phần-cài-đặt-trận
        public static float SettingsPlateTop => -BattleUiSpec.Settings.TitleLift;

        public static float SettingsContentTop => SettingsPlateTop + D.PlateH + BattleUiSpec.Settings.BodyTop;

        public static float SettingsInnerWidth => BattleUiSpec.Settings.Width - PadLeft - PadRight;

        public static float SettingsHeight(float checkTop, float checkH) => checkTop + checkH + BattleUiSpec.Settings.CheckBottom + PadBottom;

        // docs/app/battle-ui.md#vị-trí-từng-phần-chat-trong-trận
        public static float ChatInsetStart => C.DialogPad + DialogSpec.Ask.Space + C.TablePad;

        public static float ChatInsetEnd => C.TablePad + C.DialogPad;

        public static Rect Chat(float labelW, float stageW = HudStageSpec.Width, float stageH = HudStageSpec.Height)
        {
            float w = ChatInsetStart + labelW + ChatInsetEnd;
            float h = ChatInsetStart + C.LabelH + C.FieldTop + C.FieldH + C.ButtonTop + C.ButtonH + ChatInsetEnd;
            return new Rect(BattleGeometry.Round((stageW - w) / 2), stageH - BattleLayoutSpec.ChatBox.Bottom - h, w, h);
        }
    }
}
