namespace Games.Core.Items
{
    /// <summary>Phân loại vật phẩm theo mã.</summary>
    public static class ItemKinds
    {
        public static bool IsStone(int id) => id >= ItemSpec.StoneFirst && id <= ItemSpec.StoneLast;
    }
}
