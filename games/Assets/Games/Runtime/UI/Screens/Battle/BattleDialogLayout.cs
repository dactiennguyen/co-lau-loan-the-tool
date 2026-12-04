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

        static float PadTop => D.FrameSlice.z;

        // docs/app/battle-ui.md#hàng-có-padtop-âm
        public static (float row, float top) PaddedRow(float padTop, float actorH, float padBottom = 0)
        {
            float row = Math.Max(0, actorH + padTop + padBottom);
            return (row, padTop + Mathf.Ceil((row - padTop - padBottom - actorH) / 2));
        }

        // docs/app/battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ
        public static Boxed Box(float paneW, float paneH, float stageW = HudStageSpec.Width, float stageH = HudStageSpec.Height)
        {
            (float row, float top) title = PaddedRow(-PadTop - BattleUiSpec.Frame.TitleRise, D.PlateH);
            float plateTop = PadTop + title.top, paneTop = PadTop + title.row;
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

        static (float row, float top) SettingsTitle => PaddedRow(-PadTop - BattleUiSpec.Settings.TitleLift, D.PlateH);

        // docs/app/battle-ui.md#vị-trí-từng-phần-cài-đặt-trận
        public static float SettingsPlateTop => PadTop + SettingsTitle.top;

        public static float SettingsContentTop => PadTop + SettingsTitle.row + BattleUiSpec.Settings.BodyTop;

        public static float SettingsInnerWidth => BattleUiSpec.Settings.Width - PadLeft - PadRight;

        public static float SettingsHeight(float checkTop, float checkH) => checkTop + checkH + BattleUiSpec.Settings.CheckBottom + PadBottom;

        static (float row, float top) SettingsMarks => PaddedRow(BattleUiSpec.Settings.MarkTop, BattleUiSpec.Settings.MarkH, BattleUiSpec.Settings.MarkBottom);

        public static float SettingsMarkTop => BattleUiSpec.Settings.HeaderH + BattleUiSpec.Settings.SliderH + SettingsMarks.top;

        public static float SettingsRowH => BattleUiSpec.Settings.HeaderH + BattleUiSpec.Settings.SliderH + SettingsMarks.row;

        // docs/app/battle-ui.md#vị-trí-từng-phần-chat-trong-trận
        public static float ChatInsetStart => C.DialogPad + DialogSpec.Ask.Space + C.TablePad;

        public static float ChatInsetEnd => C.TablePad + C.DialogPad;

        public static Rect Chat(float labelW, float stageW = HudStageSpec.Width, float stageH = HudStageSpec.Height, float bottom = BattleLayoutSpec.ChatBox.Bottom)
        {
            float w = ChatInsetStart + labelW + ChatInsetEnd;
            float h = ChatInsetStart + C.LabelH + C.FieldTop + C.FieldH + C.ButtonTop + C.ButtonH + ChatInsetEnd;
            return new Rect(BattleGeometry.Round((stageW - w) / 2), stageH - bottom - h, w, h);
        }

        // docs/remake/portrait-mode.md#tiến-độ: sqbq.c() = sqag.a(sqo.g, 30); dọc = max(30, 60 + R) với R của nút lệnh HUD.
        public static int ChatBottom(bool portrait, int stageH) => portrait
            ? Math.Max(BattleLayoutSpec.ChatBox.Bottom, BattleLayoutSpec.ChatBox.PortraitBottom + HudActionButton.PortraitLift(stageH))
            : BattleLayoutSpec.ChatBox.Bottom;
    }
}
