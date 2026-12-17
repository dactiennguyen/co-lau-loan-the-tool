using System.Runtime.CompilerServices;

namespace Games.Core.Art
{
    public static class SlotFx
    {
        /// <summary>Bậc viền; trên +16 (vũ khí 151) giữ viền +16.</summary>
        public static int Tier(int plus) => plus < 1 ? 0 : SlotFxSpec.Tiers[Top(plus)];

        public static int Comets(int plus) => Tier(plus) == 0 ? 0 : SlotFxSpec.Comets[Top(plus)];

        static int Top(int plus) => System.Math.Min(plus, SlotFxSpec.Tiers.Count - 1);

        public static int Step(long tick, int phase)
        {
            long s = (tick + phase) % SlotFxSpec.Steps;
            return (int)(s < 0 ? s + SlotFxSpec.Steps : s);
        }

        public static int CometStep(int step, int index, int count) => (step + index * SlotFxSpec.Steps / count) % SlotFxSpec.Steps;

        public static int CometFrame(int s) => s % SlotFxSpec.CometFrames;

        public static float CometFrameBottom(int frame, float sheetHeight) => sheetHeight - (frame + 1) * sheetHeight / SlotFxSpec.CometFrames;

        public static float CometAngle(int s) => s / SlotFxSpec.CometFrames * SlotFxSpec.QuarterTurn;

        public static float GlowAlpha(int tier, int step) =>
            tier >= 0 && tier < SlotFxSpec.Pulses.Count && SlotFxSpec.Pulses[tier] ? SlotFxSpec.GlowPulse[step] : 1f;

        public static float GlintAlpha(int s) => SlotFxSpec.GlintPulse[s];

        public static float GlintX(int s) => SlotFxSpec.GlintX[s];

        public static float GlintY(int s) => SlotFxSpec.GlintY[s];

        public static int JavaHash(string s)
        {
            int h = 0;
            if (s != null)
                foreach (char c in s)
                    h = unchecked(31 * h + c);
            return h;
        }

        public static int Phase(int hash) => (hash & 0x7fffffff) % SlotFxSpec.Steps;

        public static int Phase(string uid, object owner) =>
            Phase(string.IsNullOrEmpty(uid) ? RuntimeHelpers.GetHashCode(owner) : JavaHash(uid));
    }
}
