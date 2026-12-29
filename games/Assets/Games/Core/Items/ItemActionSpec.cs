using Games.Core.Text;

namespace Games.Core.Items
{
    // docs/app/inventory.md#3-nút-của-bảng-chi-tiết-theo-loại
    public static class ItemActionSpec
    {
        public const int MaxEquipType = 9, TitleType = 7, OpenType = 29;
        /// <summary>Loại món dùng cộng dồn được (Tăng Kinh Nghiệm, Bùa Tự Động, Ẩn Binh Phù, Bình Kinh Nghiệm): Sử dụng hỏi số món.</summary>
        public const int BoostType = 23;
        /// <summary>Loại món Búa Sửa Chữa.</summary>
        public const int HammerType = 21;

        public static string Use => L.T("item.action.use");
        public static string Equip => L.T("item.action.equip");
        public static string Unequip => L.T("item.action.unequip");
        public static string Repair => L.T("item.action.repair");
        public static string Drop => L.T("item.action.drop");
        public static string Open => L.T("item.action.open");
        /// <summary>Hộp chọn số còn mở mà ô túi đã đổi món: không gửi.</summary>
        public static string SlotChanged => L.T("item.action.slot_changed");

        public static string ConfirmYes => L.T("common.button.ok");
        public static string ConfirmNo => L.T("common.button.cancel");
        public static string DropAsk => L.T("item.action.drop_ask");
        public static string DropAskEnd => L.T("item.action.drop_ask_end");
        public static string RepairAsk => L.T("item.action.repair_ask");
        public static string RepairAskMid => L.T("item.action.repair_ask_mid");
        public static string RepairAskEnd => L.T("item.action.repair_ask_end");
        public static string BindAsk => L.T("item.action.bind_ask");
        public static string BindAskEnd => L.T("item.action.bind_ask_end");
        public static string Repairing => L.T("item.action.repairing");
        public const float RepairWaitSeconds = 15f;

        public static string RepairNeed => L.T("item.action.repair_need");
        public static string RepairNeedEnd => L.T("item.action.repair_need_end");
        public static string RepairNever => L.T("item.action.repair_never");

        // docs/app/inventory.md#4-dùng-từng-nút
        public static class OpenFee
        {
            public const int Free = 0, Enough = 1, NoXu = 3;
            /// <summary>Mã loại tiền của phí như server gửi (OpenFees): 0 là Xu. Loại khác (2 Kim) client không hỏi, server tự kiểm.</summary>
            public const int CurrencyXu = 0;
            public static string Ask => L.T("item.open_fee.ask");
            public static string AskMid => L.T("item.open_fee.ask_mid");
            public static string AskEnd => L.T("item.open_fee.ask_end");
            public static string Xu => L.T("common.currency.xu");
            public static string NoXuText => L.T("item.open_fee.no_xu");
            public static string NoXuNoTopUpText => L.T("item.open_fee.no_xu_no_topup");
            public static string Yes => L.T("common.button.yes");
            public static string No => L.T("common.button.no");
        }

        // docs/app/inventory.md#1-ô-túi-phần-thêm
        public static class Quantity
        {
            public const long Plain = 10000, Thousand = 1000, Million = 1000000, Billion = 1000000000;
            public static string K => L.T("common.number.thousand");
            public static string Tr => L.T("common.number.million");
            public static string Ty => L.T("common.number.billion");
            public const string Dot = ".";
        }
    }
}
