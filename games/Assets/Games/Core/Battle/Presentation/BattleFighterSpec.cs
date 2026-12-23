using System.Collections.Generic;
using Games.Core.Text;

namespace Games.Core.Battle.Presentation
{
    public static class BattleFighterSpec
    {
        // docs/app/battle-fighters.md#lớp-và-dữ-liệu
        public const int Idle = 0, Swing = 1, Lunge = 2, Hurt = 3, Down = 4, Back = 5, Cast = 6, Dodge = 7, Hurt2 = 8;
        public const int Away = -1000;
        public const int MobStartTick = -1;
        public const int MinHits = 11, Delay = 13, Steps = 2, MobRiseSteps = 3;
        public const int PlayerMinSpeed = 5, PlayerDodge = 10, PlayerDodgeSpeed = 5;
        public const int MobDodge = 15, MobDodgeSpeed = 7, MobReach = 10;
        public const int ImpactFromEnd = 6, SpeedStep = 2, SpeedFloor = 3;
        public static readonly IReadOnlyList<int> Hop = new int[] { -10, -10, 10, 10, 0, 0, 0, 0, 0 };
        public const int MobHurtMinMotions = 4;
        public const int MobDownMinMotions = 5;

        // docs/app/battle-fighters.md#người-chơi-commhsqeb
        public static class Player
        {
            public const int StandMotion = 0, SwingMotion = 2, LungeMotion = 1, HurtMotion = 7, BackMotion = 9, DownMotion = 8, CastMotion = 6;
            public static readonly IReadOnlyList<int> Swing = new int[] { 0, 0, 1, 1, 2, 2, 3, 3, 3 };
            public static readonly IReadOnlyList<int> Lunge = new int[] { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };
            public static readonly IReadOnlyList<int> Hurt = new int[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            public static readonly IReadOnlyList<int> Back = new int[] { 0, 0, 0, 0, 0 };
            public static readonly IReadOnlyList<int> Down = new int[] { 0 };
            public static readonly IReadOnlyList<int> Cast = new int[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            public const int FrameW = 84, FrameH = 81;
        }

        // docs/app/battle-fighters.md#tư-thế-niệm-chú
        public static class Ball
        {
            public const int Sheet = 9210, Action = 2, Ticks = 11;
            public const int Left = 53, Right = 42, Drop = 8;
        }

        // docs/app/battle-fighters.md#cờ-của-đòn
        public static class Flags
        {
            public const int Heavy = 1, Miss = 2, Slash = 3, Block = 4;
            public const int SwordHits = 36, SwordHold = 26;
        }

        // docs/app/battle-fighters.md#lớp-và-dữ-liệu
        public static class Fx
        {
            public const int Rage = 9200, Shield = 9207;
            public const int SheetDivisor = 2;
            public const int Side = 5, Below = 11;
            public const int TextDrop = 20, TextTicks = 20;
            public const string Miss = "txt_miss", Block = "txt_block", Revive = "txt_revive", ReviveSound = "atk_revive";
            public const string Dash = "atk_dash", Swing = "atk_swing", HitMiss = "atk_miss", HitBlock = "atk_block", HitHeavy = "atk_hit_heavy", Hit = "atk_hit";
            public const string Roar = "boss_tiger_roar", RoarName = ServerTextSpec.Battle.RoarName;
        }

        // docs/app/battle-fighters.md#rung-màn-khi-đòn-nặng
        public static class Shake
        {
            public const int Ticks = 20;
            public static readonly IReadOnlyList<int> X = new int[] { -7, 7, 0, 0, 0 };
            public static readonly IReadOnlyList<int> Y = new int[] { 0, 0, 7, -7, 0 };
            public static readonly IReadOnlyList<int> VibrateMs = new int[] { 120, 60, 60, 60 };
            public static readonly IReadOnlyList<int> VibrateStrength = new int[] { 255, 179, 115, 64 };
            public const int VibrateGap = 5;
            public const bool VibrateFallback = true;
        }

        // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
        public static class Haptics
        {
            public const int OneShotSdk = 26, AmplitudeSdk = 29, ManagerSdk = 31;
            public const int DefaultAmplitude = -1, MinAmplitude = 0, MaxAmplitude = 255;
            public const string Vibrator = "vibrator", Manager = "vibrator_manager", Permission = "android.permission.VIBRATE";
        }

        // docs/app/battle-fighters.md#bóng-dưới-chân-commhsqcg
        public static class Shadow
        {
            public const string Key = "99099";
            public const int Drop = 2, Tier = 2, Shift = 4, Basis = 26;
        }

        // docs/app/battle-fighters.md#lửa-giận-khi-nộ-đầy
        public static class Rage
        {
            public const int LastAction = 2;
            public const int FrontAction = 1, FrontFrom = 3, FrontTo = 4, FrontFrameAction = 3;
            public const int TransRot90 = 5;
            public static readonly IReadOnlyList<IReadOnlyList<int>> Front = new int[][] { new[] { 5, -5, 5, 40, 0 }, new[] { -1, -7, 5, 36, 0 }, new[] { 2, -9, 0, 33, 1 } };
        }

        // docs/app/battle-fighters.md#tia-trúng-đòn-commhsqlc
        public static class Spark
        {
            public const int Count = 15, Pool = 25, Sheet = 9209, Action = 1;
            public const int Trim = 5;
            public const int StartTicks = 10;
            public const int BackX = 5, SpreadX = 80, SpreadY = 100;
            public const int GlideX = 4, GlideY = 8, Jitter = 2;
            public const int DriftX = 20, Floor = 40, FallSpread = 100, FallX = 14, FallY = 10;
        }

        // docs/app/battle-fighters.md#bộ-đếm-sqlle-và-phản-ứng-của-bên-bị-đánh
        public static class React
        {
            public const int At = 9, QueueMin = 5;
        }

        // docs/app/battle-skills.md#chùm-tia-nội-lực-của-4003
        public static class ManaSpark
        {
            public const int Pool = 10, Action = 2, Wait = 10;
        }

        // docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6
        /// <summary>
        /// Bản làm lại (khác game gốc, 18/12): quái ném động tác 5 của tấm trận, nổ động tác 6 ở người bị đánh. Thời gian bay không
        /// cố định: bằng một vòng vung của quái (Hổ Tinh 5 tick, Gà Điên 8), để nổ đúng tick trúng. Điểm ném = tâm hộp quái, đích =
        /// tâm hộp người bị đánh, cả hai ở cỡ nhân vật <c>BattleGeometry.FighterScale</c>.
        /// </summary>
        public static class Throw
        {
            public const int FlightAction = 5, BurstAction = 6;
            /// <summary>Số hiệu ứng cùng lúc: một cái đang bay + một cái đang nổ, thêm một cho chắc.</summary>
            public const int Pool = 3;
            /// <summary>Bay ít nhất chừng này tick: vòng vung ngắn hơn (Hỏa Hầu, Voi Mập… 1 tick) thì bay qua vài vòng.</summary>
            public const int MinFlight = 3;
        }

        // docs/app/battle-fighters.md#vết-chém-sqee
        public static class SlashMark
        {
            public const int Image = SkillFxSpec.Sword.SlashImage, W = SkillFxSpec.Sword.SlashW, H = SkillFxSpec.Sword.SlashH;
            public static readonly IReadOnlyList<IReadOnlyList<int>> Frames = SkillFxSpec.Sword.SlashFrames;
            public static readonly IReadOnlyList<int> Ticks = SkillFxSpec.Sword.SlashTicks;
        }
    }
}
