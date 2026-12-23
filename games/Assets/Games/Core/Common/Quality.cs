namespace Games.Core.Common
{
    /// <summary>
    /// Phẩm chất của món (<c>sqf.E</c>, <c>sqq.y</c>): số đúng như trên gói tin (byte phẩm chất của Bag, thư, chợ, đồ trên đất).
    /// <see cref="None"/> (−1) là món không có phẩm chất, mặc định của game gốc.
    /// </summary>
    // docs/app/hud-windows.md#phẩm-chất-của-món
    public enum Quality
    {
        None = -1,
        /// <summary>Thường.</summary>
        Common = 0,
        /// <summary>Hiếm.</summary>
        Rare = 1,
        /// <summary>Quý.</summary>
        Precious = 2,
        /// <summary>Sử Thi.</summary>
        Epic = 3,
    }
}
