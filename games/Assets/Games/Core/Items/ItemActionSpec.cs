namespace Games.Core.Items
{
    // docs/app/inventory.md#3-nút-của-bảng-chi-tiết-theo-loại
    public static class ItemActionSpec
    {
        public const int MaxEquipType = 9, TitleType = 7, OpenType = 29;

        public const string Use = "Sử dụng", Equip = "Trang bị", Unequip = "Cởi ra", Repair = "Sửa chữa", Drop = "Vứt bỏ", Open = "Mở";

        public const string ConfirmYes = "OK", ConfirmNo = "Hủy";
        public const string DropAsk = "Bạn có chắc là muốn vứt bỏ ", DropAskEnd = " này không?";
        public const string RepairAsk = "Bạn có chắc là muốn sửa chữa ", RepairAskMid = " này không? Cần ", RepairAskEnd = " búa.";
        public const string BindAsk = "Sau khi sử dụng, ", BindAskEnd = " sẽ bị khóa. Bạn có muốn sử dụng không?";
        public const string Repairing = "Đang sửa chữa...";
        public const float RepairWaitSeconds = 15f;

        public const string RepairNeed = "Cần ", RepairNeedEnd = " búa để sửa chữa", RepairNever = "Không thể sửa chữa";

        // docs/app/inventory.md#4-dùng-từng-nút
        public static class OpenFee
        {
            public const int Free = 0, Enough = 1, NoXuLock = 2, NoXu = 3;
            public const int CurrencyXu = 1, CurrencyXuLock = 0;
            public const string Ask = "Đập 1 ", AskMid = " mất ", AskEnd = ". Bạn có muốn đập không?";
            public const string Xu = "Xu", XuLock = "Xu khóa";
            public const string NoXuLockText = "Bạn không đủ Xu khóa để đập trứng";
            public const string NoXuText = "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không";
            public const string NoXuNoTopUpText = "Bạn không đủ Xu để đập trứng";
            public const string Yes = "Có", No = "Không";
        }

        // docs/app/inventory.md#1-ô-túi-phần-thêm
        public static class Quantity
        {
            public const long Plain = 10000, Thousand = 1000, Million = 1000000, Billion = 1000000000;
            public const string K = "K", Tr = "Tr", Ty = "Tỷ", Dot = ".";
        }
    }
}
