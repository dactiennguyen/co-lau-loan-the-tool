using System.Collections.Generic;

namespace Games.Core.Battle.Rules
{
    // docs/app/battle-screen.md#máy-trạng-thái-sqnc
    public static class BattleFlowSpec
    {
        public const int TickMs = 40;
        public const int MaxStepsPerFrame = 2;

        public const int FillWait = 26;
        public const int SwapWait = 4;
        public const int SwapBackWait = 4;
        public const int ClearWait = 8;
        public const int DropExtra = 1;
        public const int TurnWaitMob = 15;
        public const int TurnWaitPlayer = 5;
        public const int ClearBoardWait = 22;
        public const int NoMoveWait = 20;
        // docs/app/battle-screen.md#dùng-bình-trong-trận
        public const int ItemWait = 15;

        public const int HintMs = 10000;
        public static readonly IReadOnlyList<int> NoBannerKinds = new int[] { 1, 9 };
        public const int NoTurnSoundKind = 9;
        public const int DefaultTurnSeconds = 30;
        public const int TimeoutKind = 0;

        // docs/app/battle-screen.md#đồng-hồ-lượt
        public const int SecondMs = 1000;

        /// <summary>Kiểu trận tính giờ của BattleStart (Bạch Hổ, Luyện Ngục; game-server/docs/rules/battle.md#trận-tính-giờ): lượt luôn là của
        /// mình, quái đánh theo đồng hồ (BattleBlow).</summary>
        public const int TimedKind = 1;

        /// <summary>Kiểu trận xem trận (byte 1 = 9 của <c>s2c/22</c> khi xem, DT1; gói WatchStart, game-server/docs/rules/arena.md#xem-trận):
        /// không nhận nước, kết quả của cả hai bên chờ diễn như lượt quái.</summary>
        public const int WatchKind = 9;

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public static class AutoStop
        {
            public const int First = 2, Second = 2;
            public const int NoTarget = -1;
            public const int HeldKey = 95;
        }

        // docs/app/battle-screen.md#lượt-của-đối-thủ
        public static class Mob
        {
            public const int RequestDelay = 25;
            public const int GlidePause = 20;
        }

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public static class End
        {
            public const int PauseTicks = 30;
            public const int LeaveTicks = 15;
            /// <summary>Bản làm lại (khác game gốc, 12/12): chờ hai người rảnh (trước kỹ năng, trước màn hết trận) quá bấy nhiêu tick
            /// (4 giây) thì đưa cả hai về chỗ đứng rồi đi tiếp, để một hoạt cảnh kẹt không làm treo trận.</summary>
            public const int SettleTicks = 100;
        }

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public static class Pace
        {
            public const int Steps = 3;
            public const int Ticks = 2;
        }

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        public static class Cast
        {
            public const int Add = 10;
            public const int Phoenix = 1008, PhoenixFloor = 16;
        }

        // docs/app/battle-screen.md#còn-n-lượt
        public static class Count
        {
            public const int SkipKind = 1, MinShown = 1, Floor = 0;
        }

        // docs/app/battle-screen.md#trong-trận
        public static class Open
        {
            public const bool OpenWithFill = true;
            public const int LungeTicks = 2;
        }

        // docs/app/battle-skills.md#nhịp-tự-chơi
        /// <summary>Nhịp tự đánh: chờ <see cref="MoveMs"/> sau khi bàn nhận nước (game gốc 700 + ngẫu nhiên 0…700; bản làm lại cố định),
        /// không sớm hơn <see cref="AfterResultMs"/> + <see cref="GapMs"/> sau gói kết quả đổi viên trước (như game gốc).</summary>
        public static class Auto
        {
            public const int MoveMs = 1000;
            public const int AfterResultMs = 150, GapMs = 2500;
            // docs/app/battle-skills.md#nhịp-tự-chơi-trận-tính-giờ
            /// <summary>Trận tính giờ: không có lượt quái để nhìn, mỗi giây chờ là thêm đòn của quái, nên chỉ chờ bấy nhiêu và không chờ mốc sau gói kết quả.
            /// Đừng hạ nữa: server báo tự động có trung vị nhịp dưới 900 ms (<c>auto_fast_ms</c>).</summary>
            public const int TimedMoveMs = 400;
            /// <summary>Máy đánh nốt một trận tay (Đánh hộ, Tiếp tục giữa trận): mỗi nước chờ thêm ngẫu nhiên tới bấy nhiêu. Server ghi trận
            /// này là trận tay, trận tính giờ lại không có lượt quái xen giữa: nhịp đều tăm tắp thì bị cảnh báo nhầm là dùng tool.</summary>
            // docs/app/auto-fight-original.md#đánh-hộ
            public const int AssistSpreadMs = 400;
            /// <summary>Nước đổi viên của tự chơi: con trỏ xanh ngọc lướt tới ô nguồn rồi chờ bấy nhiêu tick mới tráo, như nước quái
            /// (<see cref="Mob.GlidePause"/>). Khác game gốc có chủ ý (người dùng 07/12): <c>sqma.q14</c> chọn ô rồi tráo ngay trong cùng
            /// lời gọi nên không thấy con trỏ.</summary>
            // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
            public const int CursorPause = Mob.GlidePause;
            /// <summary>Trận tính giờ: con trỏ lướt rồi tráo sau bấy nhiêu tick.</summary>
            public const int TimedCursorPause = 8;
            /// <summary>Bản làm lại (12/12): số lần gửi không được liền nhau thì tự đánh thôi thử, tới khi có lượt hay kết quả mới (mất
            /// kết nối, trận đã hết ở server: không đổi viên rồi đổi lại mỗi giây). docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời</summary>
            public const int MaxSendFails = 3;
        }
    }
}
