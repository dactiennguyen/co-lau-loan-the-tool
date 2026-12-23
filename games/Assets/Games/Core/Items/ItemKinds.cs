namespace Games.Core.Items
{
    /// <summary>Phân loại vật phẩm theo mã.</summary>
    public static class ItemKinds
    {
        public static bool IsStone(int id) => id >= ItemSpec.StoneFirst && id <= ItemSpec.StoneLast;

        /// <summary>Nguyên liệu chế tạo và Linh Châu đổi hệ. Không theo loại 22 của bảng vật phẩm: loại đó lẫn cả bùa, vé, túi vải, tiền.</summary>
        public static bool IsMaterial(int id) =>
            (id >= ItemSpec.TierMaterialFirst && id <= ItemSpec.TierMaterialLast) || ItemSpec.OtherMaterials.Contains(id);
    }
}
