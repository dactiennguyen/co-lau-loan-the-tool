namespace Games.Core.Items
{
    /// <summary>Mười loại bảo thạch, thứ tự như poster (docs/remake/bao-thach-plan.md). 0 là lỗ trống.</summary>
    public enum GemKind
    {
        None = 0,
        Power = 1,
        Agility = 2,
        Inner = 3,
        Vitality = 4,
        Attack = 5,
        Defense = 6,
        Hp = 7,
        Crit = 8,
        Evasion = 9,
        Accuracy = 10,
    }

    /// <summary>Một lỗ của món đồ: loại và cấp viên đá khảm trong đó; <see cref="Empty"/> là lỗ trống.</summary>
    public readonly struct GemSocket
    {
        public readonly GemKind Kind;
        public readonly int Level;

        public GemSocket(GemKind kind, int level)
        {
            Kind = kind;
            Level = level;
        }

        public static GemSocket Empty => default;
        public bool Filled => Kind != GemKind.None && Level > 0;
    }
}
