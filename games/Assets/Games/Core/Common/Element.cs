namespace Games.Core.Common
{
    /// <summary>
    /// Hệ của nhân vật, quái, kỹ năng: số đúng như trên gói tin và trong mã kỹ năng (mã = hệ × 1000 + ô). <see cref="None"/> là
    /// không hệ / chưa biết.
    /// </summary>
    // docs/app/battle-skills.md#kỹ-năng--hiệu-ứng
    public enum Element
    {
        None = 0,
        /// <summary>Hỏa.</summary>
        Fire = 1,
        /// <summary>Lôi.</summary>
        Thunder = 2,
        /// <summary>Thủy.</summary>
        Water = 4,
    }
}
