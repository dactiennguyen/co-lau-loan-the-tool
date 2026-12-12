using System.Collections.Generic;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#cánh-sau-lưng
    public static class WingSpec
    {
        public const int MetaOffset = 99;
        public const int None = 0;
        public const int ItemType = 4;
        public static readonly IReadOnlyList<int> ActionByMotion = new int[] { 0, 1, 2 };
        public const int Hidden = -1, Base = 0;

        public static int Action(int motion) => motion >= 0 && motion < ActionByMotion.Count ? ActionByMotion[motion] : Hidden;

        // docs/app/character-sprites.md#cánh-trong-trận
        public static readonly IReadOnlyList<int> ActionByBattleState = new int[] { 0, 2, 1, 0, 0, 1, 0, 0, 0, 1 };

        public static int BattleAction(int state) => state >= 0 && state < ActionByBattleState.Count ? ActionByBattleState[state] : Base;

        public static bool Restarts(int current, int next) => current != Base || next != Base;

        // docs/app/character-sprites.md#hình-khi-có-cánh
        public const int StandMotion = MotionSpec.JumpMotion;
        public static readonly IReadOnlyList<int> StandSteps = new int[] { 1 }, RunSteps = new int[] { 0 }, CopySteps = new int[] { 0, 0, 0, 1 };

        // docs/app/character-sprites.md#nhún-khi-có-cánh
        public const int BobHold = 10;
        public static readonly IReadOnlyList<int> BobSteps = new int[] { -1, 1 };
    }

    // docs/app/character-sprites.md#hào-quang
    public static class AuraSpec
    {
        public const int MetaBase = 9109;
        public const int None = 0;
        public static readonly IReadOnlyList<IReadOnlyList<int>> PartsByType = new int[][] { new int[0], new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 3, 2 } };
        public const int OffsetX = 13, OffsetXFlipped = 3;
        public const int OffsetYDivisor = 3;
        public const float ScaledNumerator = 3, ScaledDenominator = 2;

        public static IReadOnlyList<int> Parts(int type) => type > 0 && type < PartsByType.Count ? PartsByType[type] : PartsByType[0];
    }

    // docs/app/character-sprites.md#thú-cưng
    public static class PetSpec
    {
        public const int First = 9300, Last = 9399;
        public const int ItemType = 5;
        public const int SpawnBehind = 48;
        public const int GroundProbeUp = 48;
        public const int StandBit = 0x10;
        public const string BaseRole = "base";
        public const float UnitsPerPetPixel = 1f;

        public static bool Valid(int id) => id >= First && id <= Last;

        public static (int height, int width) Stage(int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0) return (StageHeight, StageMinWidth);
            int wide = (int)((long)StageHeight * screenWidth / screenHeight);
            if (wide >= StageMinWidth) return (StageHeight, wide);
            return ((int)((long)StageMinWidth * screenHeight / screenWidth), StageMinWidth);
        }

        public const int StageHeight = 500, StageMinWidth = 889;

        // docs/app/character-sprites.md#thú-cưng-tệp
        public static class Sheet
        {
            public const string FlyType = "fly", Idle = "idle", Emote = "emote", VariantRole = "variant", SleepRole = "sleep";
            public const string Move = "move", Jump = "jump", Fly = "fly", Hang = "hang", IdleFlavor = "idle_flavor", Attack = "attack";
            public const int NoValue = -1, Loops = 1, Cooldown = 125, GapMin = 75, GapMax = 200, SleepAfter = 500;
            public const int SleepLoopsMin = 5, SleepLoopsMax = 10;
            public const double Weight = 1, Chance = 1;
        }

        // docs/app/character-sprites.md#thú-cưng-ngẫu-nhiên
        public static class Random
        {
            public const ulong Golden = 0x9E3779B97F4A7C15UL, MixA = 0xBF58476D1CE4E5B9UL, MixB = 0x94D049BB133111EBUL;
            public const double UnitScale = 1.0 / (1L << 53);
        }

        // docs/app/character-sprites.md#thú-cưng-mặt-đất
        public static class Ground
        {
            public const int Tile = 48;
            public const int SlopeBit = 0x40, DownRightBit = 0x02, UpRightBit = 0x01;
        }

        // docs/app/character-sprites.md#thú-cưng-đi-theo
        public static class Follow
        {
            public const int Behind = 48, BehindFlying = 96, FlyBehind = 75, FlyBehindFlying = 108;
            public const int Hover = 20, HangBelow = 3;
            public const int ProbeUp = 48, ProbeDown = 4, OwnerAirGap = 12, StartGap = 12;
            public const int CatchUpFrom = 96, CatchUpDivisor = 4, CatchUpCap = 3;
            public const int ClimbMin = 12, ClimbPerSpeed = 2, ClimbExtra = 2;
            public const int BobMin = 2, BobMax = 5;
            public const int HoverMin = 12, HoverMax = 18;
            public const int PerchDivisor = 10, PerchRound = 9, PerchMin = 1;
        }

        // docs/app/character-sprites.md#thú-cưng-đi-theo
        public static class Owner
        {
            public const int Stand = 0, Run = 1, Slash = 4;
            public static readonly IReadOnlyList<int> LadderStates = new int[] { 2, 3, 8 }, AirStates = new int[] { 5, 6, 7 };
            public const int Speed = 6;
        }

        // docs/app/character-sprites.md#thú-cưng-động-tác
        public static class Motion
        {
            public const int Idle = 0, Move = 1, Jump = 2, Fly = 3, Hang = 4;
        }

        // docs/app/character-sprites.md#thú-cưng-động-tác; Act = chỉ bản làm lại (đùa quanh chủ, lao theo chủ đánh)
        public static class Mode
        {
            public const int Move = 0, Base = 1, Variant = 2, Emote = 3, Rest = 4, Sleep = 5, Act = 6;
        }

        // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — chỉ bản làm lại (07/12), không có trong game gốc
        public static class Cue
        {
            public const string Chat = "player_chat", LevelUp = "player_level_up", Hit = "player_hit", Dead = "player_dead";
            public const string Summon = "pet_summon", Fed = "pet_fed", Hungry = "pet_hungry", OwnerAttack = "owner_attack";
            public const string AttackState = "attack";
            // Chủ game chọn 07/12 (bản làm lại): chủ trúng đòn hay ngã thì thú khóc, chủ thắng trận thì múa vui. Các sự kiện này luôn
            // chạy đúng emote đã định (không tung chance, không chờ cooldown; đang múa đúng emote đó thì không bắt đầu lại).
            public const string Win = "player_win";
            public static readonly Dictionary<string, string[]> Fixed = new Dictionary<string, string[]>
            {
                { Hit, new[] { "cry" } },
                { Dead, new[] { "cry" } },
                { Win, new[] { "love", "alert" } },
            };
            // Emote chỉ chạy theo sự kiện: không tự chạy lúc đứng chơi dù tệp gốc ghi idle_flavor (thú gốc "chưa bị đánh đã khóc").
            // Chỉ bật cho thú hiện trong game (PetAnimator.Reactive); các emote khác vẫn chạy ngẫu nhiên như gốc.
            public static readonly string[] EventOnly = { "cry" };
            // Muối riêng cho bộ sinh số của các động tác làm lại: không rút từ hai bộ gốc sqe.a(idChủ, mã) / sqe.a(~idChủ, mã).
            public const long Salt = 0x5045_5443_5545L;
        }

        // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — đùa quanh chủ khi chủ đứng yên (chỉ trên bản đồ)
        public static class Play
        {
            public const long Salt = 0x504C_4159L;
            // Chủ đứng yên After + ngẫuNhiên(0, AfterJitter) tick (40 ms) thì thú bắt đầu chơi; xong một lần, chờ GapMin…GapMax.
            public const int After = 100, AfterJitter = 150, GapMin = 250, GapMax = 625;
            // Thú đi: chạy sang phía bên kia chủ RunMin…RunMax đơn vị, quay lại TurnTicks tick, chạy về chỗ cũ.
            public const int RunMin = 40, RunMax = 70, RunSpeed = 7, TurnTicks = 6;
            // Nhảy qua đầu chủ một lần (xác suất JumpChance): vòng cung cao JumpHeight trong ±JumpHalf quanh x của chủ.
            public const double JumpChance = 0.5;
            public const int JumpHalf = 24, JumpHeight = 26;
            // Đất lệch quá StepLimit so với đất lúc bắt đầu (bậc, hố) thì quay lại sớm.
            public const int StepLimit = 20;
            // Thú bay: một vòng elip quanh chủ, bán kính ngang = khoảng cách hiện tại (kẹp RadiusMin…RadiusMax), dọc RiseMin…RiseMax.
            public const int LoopTicksMin = 45, LoopTicksMax = 65, RadiusMin = 48, RadiusMax = 110, RiseMin = 12, RiseMax = 20;
        }

        // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — lao theo khi chủ chém trên bản đồ
        public static class Lunge
        {
            // Lao tối đa Max đơn vị, Speed mỗi tick; chủ không nhắm quái thì lao Reach về phía trước chủ.
            public const int Max = 80, Speed = 14, Reach = 60;
            // Quái nhắm quá Seek đơn vị so với chủ thì coi như không nhắm.
            public const int Seek = 200;
            // Tối thiểu 38 tick (1,52 s) giữa hai lần lao.
            public const int Cooldown = 38;
            // Thú chưa có trạng thái attack: giữ khung nhảy (thú đi) / bay (thú bay) FallbackTicks tick ở cuối, cung nhảy HopHeight.
            public const int FallbackTicks = 10, HopHeight = 14;
            // Thú bay lao tới y quái, kẹp trong [chân − AirAbove, chân − AirBelow].
            public const int AirAbove = 56, AirBelow = 8;
        }

        // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm — nhảy theo đòn thường trong trận
        public static class Strike
        {
            // Nhảy Hop đơn vị về phía địch trong HopTicks tick (cung cao HopHeight), đánh, rồi nhảy về.
            public const int Hop = 40, HopTicks = 4, HopHeight = 14;
            // Không có trạng thái attack: giữ khung FallbackTicks tick. Đòn chờ (nộ, chém: BattleFighterSpec.Delay = 13 tick)
            // mà sau ArmTicks tick chủ chưa lao thì bỏ.
            public const int FallbackTicks = 9, ArmTicks = 20;
        }

        // docs/app/character-sprites.md#thú-cưng-vẽ
        public static class Smooth
        {
            public const int Limit = 96;
            public const long NoTick = -1;
        }
    }

    // docs/app/map-players.md#nội-suy-vị-trí
    public static class PlayerTrackSpec
    {
        public const long DelayMs = 200;

        // docs/app/map-players.md#toạ-độ-client
        public static class Client
        {
            public const int Num = 3, Add = 1, Den = 2;
        }
        public const int Stand = 0, Run = 1, Ladder = 2, LeaveLadder = 3, Slash = 4, Jump = 5, Fall = 6, Land = 7, LadderMove = 8;
        // docs/app/checklist/01-map.md#rea-tĩnh-0312
        public const int LeaveTicks = 2;

        // docs/app/map-players.md#chỉnh-thời-điểm
        public static class Retime
        {
            public const long MaxGap = 180, Step = 120, Clamp = 60, Divisor = 10, StandGap = 40;
            public const long QueueLeadShort = 40, QueueLeadLong = 120;
            public const int QueueLeadShortStates = 0x95, QueueLeadStateBits = 31;
            /// <summary>
            /// Khác game gốc (sửa 12/12): thời điểm đã chỉnh không được trễ hơn thời điểm nhận quá chừng này ms. Công thức trên giả định
            /// mỗi gói cách ~120 ms; server bản làm lại gửi mỗi 100 ms (MOVE_EVERY, <c>RemoteWorld.MoveIntervalMs</c>) nên chạy lâu thì
            /// trễ dần ~14–18 ms mỗi gói (10 s chạy trễ hơn 1 s). 200 = <see cref="PlayerTrackSpec.DelayMs"/>: lớn hơn mọi độ trễ công
            /// thức gốc sinh ra ở nhịp 114–126 ms của nó (tối đa 54 ms; ví dụ trong docs 64 ms), vẫn đủ dàn đều hai gói về cùng lúc sau
            /// một lần mạng khựng, và giữ người khác hiện chậm nhất 400 ms so với lúc nhận.
            /// </summary>
            public const long MaxLag = 200;
        }
    }
}
