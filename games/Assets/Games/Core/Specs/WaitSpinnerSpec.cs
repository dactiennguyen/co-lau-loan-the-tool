namespace Games.Core.Specs
{
    // docs/app/checklist/09-skill-tab-layout.md#ô-quay-sqbt
    public static class WaitSpinnerSpec
    {
        public const int Sheet = 9212, Action = 0, Slots = 9;
        public const float Period = 0.04f;
        public static readonly int[] Steps = { 0, 0, 1, 2 };
        public static readonly int[] SlotX = { -13, -15, -10, 0, 9, 14, 12, 5, -6 };
        public static readonly int[] SlotY = { 7, -3, -12, -15, -12, -3, 7, 14, 14 };
    }
}
