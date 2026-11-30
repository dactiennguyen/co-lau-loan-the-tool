namespace Games.Core.Specs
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

        public const int HintMs = 10000;
        public const int DefaultTurnSeconds = 30;

        // docs/app/battle-screen.md#lượt-của-đối-thủ
        public static class Mob
        {
            public const int RequestDelay = 25;
            public const int GlidePause = 20;
        }

        // docs/app/battle-transition.md#hết-trận-và-về-bản-đồ
        public static class End
        {
            public const int BannerTicks = 51;
            public const int LeaveTicks = 15;
        }

        // docs/app/battle-screen.md#trong-trận
        public static class Open
        {
            public const bool OpenWithFill = true;
            public const int AutoDelay = Mob.RequestDelay;
            public const int LungeTicks = 2;
        }
    }
}
