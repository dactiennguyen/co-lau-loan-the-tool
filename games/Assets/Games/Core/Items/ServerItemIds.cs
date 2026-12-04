namespace Games.Core.Items
{
    /// <summary>
    /// Mã vật phẩm server → client (game-server/docs/rules/items.md): server để 1–4 cho đồ mẫu riêng (client không có, đổi sang
    /// <see cref="ServerOnlyBase"/> + mã) và dời 4 món gốc mang mã đó sang 10001–10004 (đổi về 1–4); còn lại trùng mã của game.
    /// </summary>
    public static class ServerItemIds
    {
        /// <summary>Mã client cho món chỉ server có (đồ mẫu 1–4 của server): <see cref="ServerOnlyBase"/> + mã server.</summary>
        public const int ServerOnlyBase = 900000;

        public static int ClientItemId(uint id) =>
            id >= 10001 && id <= 10004 ? (int)(id - 10000) : id >= 1 && id <= 4 ? ServerOnlyBase + (int)id : (int)id;
    }
}
