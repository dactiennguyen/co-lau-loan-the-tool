using System;
using Games.Core.Skills;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy
    /// <summary>
    /// Báo mana trên thanh của mình (bản làm lại, game gốc không có): thanh mana của mình vừa đầy thêm một cọc (25 mana) thì chớp trắng,
    /// đủ mana cho chưởng đánh rẻ nhất đã học thì phần xanh của thanh nháy sáng theo nhịp. Chạy theo tick trận, đọc mana đang vẽ trên thanh.
    /// </summary>
    public sealed class ManaCue
    {
        readonly int _cost;
        int _steps = -1;

        /// <param name="cost">Giá chưởng đánh rẻ nhất đã học; 0: không có chưởng nào để báo.</param>
        public ManaCue(int cost) => _cost = Math.Max(0, cost);

        /// <summary>Số tick đã chạy, cho nhịp nháy.</summary>
        public int Ticks { get; private set; }

        /// <summary>Còn bấy nhiêu tick chớp ở thanh mana; 0: không chớp.</summary>
        public int Flash { get; private set; }

        /// <summary>Mana đang vẽ đủ tung chưởng đánh rẻ nhất.</summary>
        public bool Ready { get; private set; }

        public void Step(int shownMana)
        {
            Ticks++;
            if (Flash > 0) Flash--;
            int steps = Math.Max(0, shownMana) / BattleSkillSpec.ManaPerStep;
            if (_steps >= 0 && steps > _steps) Flash = BattleCueSpec.FlashTicks;
            _steps = steps;
            Ready = _cost > 0 && shownMana >= _cost;
        }

        /// <summary>Độ trắng phủ lên thanh mana, 0..1: sáng nhất lúc vừa đầy cọc rồi tắt dần.</summary>
        public float FlashAlpha => Flash <= 0 ? 0 : BattleCueSpec.FlashAlpha * Flash / BattleCueSpec.FlashTicks;

        /// <summary>Pha của nhịp nháy, 0..1 trong một chu kỳ.</summary>
        public float Phase => Ticks % BattleCueSpec.PulseTicks / (float)BattleCueSpec.PulseTicks;

        /// <summary>Nhịp nháy: 0 ở đầu nhịp, 1 giữa nhịp, về 0 cuối nhịp (nửa vòng cos).</summary>
        public float Wave => 0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * Phase);

        /// <summary>Độ trắng phủ lên phần mana đã đầy: chớp khi vừa đầy cọc, nháy theo nhịp khi đủ mana chưởng, lấy cái sáng hơn.</summary>
        public float BarAlpha => Math.Max(FlashAlpha, Ready ? BattleCueSpec.BlinkAlpha * Wave : 0);
    }
}
