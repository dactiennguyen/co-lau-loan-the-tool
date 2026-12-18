using System;
using System.Collections.Generic;
using Games.Core.Art;
using ThrowSpec = Games.Core.Battle.Presentation.BattleFighterSpec.Throw;

namespace Games.Core.Battle.Presentation
{
    /// <summary>
    /// Bản làm lại (khác game gốc, 18/12): hiệu ứng quái ném khi vung đòn. Động tác 5 của tấm trận bay thẳng từ tâm hộp quái tới
    /// tâm người bị đánh trong đúng số tick tới lúc trúng (<see cref="FighterMotion.Throw"/>), tới nơi thì động tác 6 nổ một lần ở
    /// người bị đánh. Game gốc có <c>sqea.v</c> chạy động tác 5 nhưng chưa rõ vẽ ở đâu
    /// (docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6).
    /// </summary>
    public sealed class MobThrow
    {
        public sealed class Shot
        {
            public float FromX, FromY;
            public int Flight, Age;
            public bool Burst;

            public bool Flying => Age < Flight;

            /// <summary>Tick của động tác nổ (động tác 6), âm khi còn bay.</summary>
            public int BurstTick => Age - Flight;
        }

        readonly List<Shot> _shots = new List<Shot>();
        readonly int _burstTicks;

        public MobThrow(int burstTicks) => _burstTicks = Math.Max(0, burstTicks);

        public IReadOnlyList<Shot> Shots => _shots;

        /// <summary>Tấm có động tác 5 vẽ được (ít nhất một bước có mảnh, một tick không âm). Tấm ít hơn 6 động tác thì không.</summary>
        public static bool Usable(FxSheet? sheet)
        {
            FxAction? a = sheet?.Action(ThrowSpec.FlightAction);
            if (a == null || a.Length == 0) return false;
            bool drawn = false;
            foreach (FxPiece[] step in a.Steps) drawn |= step.Length > 0;
            if (!drawn) return false;
            foreach (short t in a.Ticks)
                if (t >= 0 && t < a.Steps.Length) return true;
            return false;
        }

        /// <summary>Số tick nổ: độ dài động tác 6, không có thì 0 (chỉ bay).</summary>
        public static int BurstTicks(FxSheet? sheet) => sheet?.Action(ThrowSpec.BurstAction)?.Length ?? 0;

        public void Launch(float fromX, float fromY, int flight, bool burst)
        {
            if (flight < 1) return;
            if (_shots.Count >= ThrowSpec.Pool) _shots.RemoveAt(0);
            _shots.Add(new Shot { FromX = fromX, FromY = fromY, Flight = flight, Burst = burst && _burstTicks > 0 });
        }

        /// <summary>Gọi một lần mỗi tick, trước <see cref="FighterMotion.Step"/> để phát ném mới ở tuổi 0.</summary>
        public void Step()
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot s = _shots[i];
                s.Age++;
                if (s.Age >= s.Flight + (s.Burst ? _burstTicks : 0)) _shots.RemoveAt(i);
            }
        }

        public void Clear() => _shots.Clear();

        /// <summary>Chỗ đang bay: thẳng từ điểm ném tới đích, tuổi 0 ở điểm ném, tuổi <c>Flight</c> ở đích.</summary>
        public static (float x, float y) At(Shot s, float toX, float toY)
        {
            float k = s.Flight <= 0 ? 1 : Math.Min(1f, s.Age / (float)s.Flight);
            return (s.FromX + (toX - s.FromX) * k, s.FromY + (toY - s.FromY) * k);
        }

        /// <summary>Tâm hộp đứng (x trái, y chân, w × h) khi vẽ ở cỡ <paramref name="scale"/> (giữa ngang, chân giữ nguyên).</summary>
        public static (float x, float y) Center(float x, float y, float w, float h, float scale) => (x + w / 2f, y - h * scale / 2f);
    }
}
