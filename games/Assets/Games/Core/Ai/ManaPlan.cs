using System;
using System.Collections.Generic;
using Games.Core.Match3;
using PlanSpec = Games.Core.Ai.AutoAiSpec.Plan;

namespace Games.Core.Ai
{
    // docs/app/auto-fight-levels.md#để-dành-nội-lực-cho-chưởng-mạnh
    /// <summary>
    /// Chưởng đánh đáng để dành nội lực: thử "đổi chỗ tới khi đủ nội lực rồi tung" với từng chưởng, từ máu quái và nội lực lúc này, lấy chưởng
    /// hạ quái trong ít lượt nhất. Số viên một chưởng phá được ước theo số ô nó phủ, không thử trên bàn nên gần như không tốn thời gian.
    /// </summary>
    public static class ManaPlan
    {
        /// <summary>Chưởng nên để dành trong <paramref name="skills"/>; null khi không có chưởng đánh nào vừa thanh nội lực.</summary>
        public static SkillEffect? Pick(IReadOnlyList<SkillEffect> skills, in AiSide me, in AiSide mob, bool timed)
        {
            SkillEffect? best = null;
            double least = double.PositiveInfinity;
            foreach (SkillEffect e in skills)
            {
                if (e.Kind != SkillKind.Damage || e.Cost <= 0 || e.Cost > me.ManaMax) continue;
                double turns = Turns(e, me, mob, timed);
                if (turns >= least - AutoAiSpec.TieEps) continue;
                least = turns;
                best = e;
            }
            return best;
        }

        /// <summary>Số lượt của mình để hạ quái khi chỉ đổi chỗ và tung chưởng <paramref name="e"/>.</summary>
        public static double Turns(SkillEffect e, in AiSide me, in AiSide mob, bool timed)
        {
            double cells = Cells(e), pieces = cells * PlanSpec.PiecePerCell;
            double hit = me.Sword * (AutoAiSpec.LeastSkillSwords + pieces) + Math.Max(0, e.Damage) * AutoAiSpec.Actions.KeepK
                + pieces * me.Heart + e.DrainChance * e.DrainHp;
            double cast = timed ? 1 : 1 - Math.Min(PlanSpec.MostExtraTurn, cells * PlanSpec.ExtraTurnPerCell + e.KeepTurn);
            double swapDamage = me.Sword * (timed ? PlanSpec.TimedSwapSwords : PlanSpec.SwapSwords);
            double swapMana = Math.Max(PlanSpec.LeastSwapMana, PlanSpec.SwapYinYang * me.YinYang);
            // Nước cuối thường ăn dư nội lực; chưởng giá gần đầy thanh thì phần dư đó mất.
            double spill = Math.Max(0, Math.Min(PlanSpec.SpillYinYang * me.YinYang, e.Cost + PlanSpec.SpillYinYang * me.YinYang - me.ManaMax));
            double hp = Math.Min(mob.Hp, PlanSpec.MostMobSwords * me.Sword), mana = me.Mana, turns = 0;
            while (hp > 0)
            {
                if (mana >= e.Cost)
                {
                    turns += cast * Math.Min(1, hp / hit);
                    hp -= hit;
                    mana = Math.Min(me.ManaMax, mana - e.Cost + pieces * me.YinYang);
                    continue;
                }
                double swaps = Math.Min((e.Cost + spill - mana) / swapMana, hp / swapDamage);
                turns += swaps;
                hp -= swaps * swapDamage;
                mana = e.Cost;
            }
            return turns;
        }

        /// <summary>Số ô trung bình một lần tung phá được; các vùng có thể đè lên nhau.</summary>
        static double Cells(SkillEffect e)
        {
            const double board = Match3Spec.BoardSize * Match3Spec.BoardSize;
            if (e.Areas) return board * (1 - Math.Pow(1 - e.AreaH * e.AreaW / board, (e.AreaMin + e.AreaMax) / 2.0));
            if (e.Random) return (e.RandomMin + e.RandomMax) / 2.0;
            return Math.Min(board, (double)(e.Rows + e.Cols) * Match3Spec.BoardSize);
        }
    }
}
