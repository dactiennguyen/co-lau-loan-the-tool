using System.Collections.Generic;
using Games.Core.Items;

namespace Games.Core.Smith
{
    /// <summary>
    /// Cửa sổ Pháp sư của game gốc 1.1.2: <c>com.g.e.sqjf</c> (Nâng cấp, Chuyển hoá, Tách đá), <c>com.g.e.sqad</c> (Luyện đá),
    /// trạng thái ở các trường tĩnh của <c>com.d.sqk</c> (captures/evidence-smith-0212/README.md).
    /// </summary>
    public static class SmithSpec
    {
        /// <summary>Bùa bảo vệ sơ, trung, cao, siêu cấp (data/items.json, game-server data/world.toml <c>charm</c>).</summary>
        public const int CharmFirst = 35, CharmLast = 38;

        /// <summary>Chuyển hoá trang bị sơ, trung, cao cấp (game-server <c>transmute</c>).</summary>
        public const int TransmuterFirst = 616, TransmuterLast = 618;

        /// <summary>Hỏa, Lôi, Thủy Linh Châu: vật phẩm của Đổi hệ trang bị (game-server <c>smith.linh_chau</c>).</summary>
        public const int LinhChauFirst = 18, LinhChauLast = 20;

        /// <summary>Nhẫn Luyện Ngục Tầng 1–4: 2 nhẫn một tầng ghép ra tầng kế (game-server <c>smith.ring_tiers</c>).</summary>
        public static readonly IReadOnlyList<int> RingTiers = new int[] { 375, 402, 405, 408 };

        /// <summary>Ô của cửa sổ Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục (đo CR1: <c>s2c/99</c> "abcd1005", "abcd1008", n = 2).</summary>
        public const int PairSlots = 2;

        /// <summary>
        /// Linh thú (Chế tạo → Linh thú, game-server <c>smith.spirit</c>, game-server/docs/rules/smith.md#linh-thú): số ô của Khai Linh (thú, Khai Linh
        /// Đan), Tẩy Linh (thú, Tẩy Linh Phù), Phóng sinh (thú) là project đặt. Mã Khai Linh Đan, Tẩy Linh Phù và các số của luật không
        /// viết ở client: món nào dùng được, lời lúc trống và báo giá đều do server trả (admin sửa <c>smith.spirit</c> là client theo).
        /// </summary>
        public const int SpiritOpenSlots = 2, SpiritWashSlots = 2, SpiritReleaseSlots = 1;

        /// <summary>Loại vật phẩm thú cưng (bảng it1, <see cref="ItemSpec.TypeNames"/>: 5).</summary>
        public const int PetType = 5;

        /// <summary>
        /// Số ô của lưới: <c>sqjf.m</c> = n &gt; 0 ? n : 18 (<c>sqjf.a(S,S,I)</c> 0x2d777b4), Nâng cấp và Chuyển hoá 18, Tách đá 0
        /// (<c>s2c/96</c> n = 0, không có lưới); Luyện đá 24 (<c>sqad</c>, <c>s2c/99</c>).
        /// </summary>
        public const int UpgradeSlots = 18, FuseSlots = 24;

        /// <summary>Nhãn tab: <c>sqjf.l</c> "Nâng cấp", Chuyển hoá khi key "TRANSMUTE", <c>sqad.l</c> "Kết hợp"; tab 1 "Hành trang".</summary>
        public const string TabUpgrade = "Nâng cấp", TabTransmute = "Chuyển hoá", TabFuse = "Kết hợp", TabBag = "Hành trang";

        /// <summary>Nút dưới phải: <c>sqjf.b5</c> "Bắt đầu", <c>sqad.b3</c> "Kết hợp".</summary>
        public const string StartUpgrade = "Bắt đầu", StartFuse = "Kết hợp";

        /// <summary>Nút của bảng chi tiết: <c>com.g.l.sqo</c> (túi) 20 "Chọn", 21 "Chọn nhiều"; <c>com.g.l.sqq</c> (ô cửa sổ) 10 "Bỏ ra", 11 "Bắt đầu".</summary>
        public const string Pick = "Chọn", PickMany = "Chọn nhiều", TakeOut = "Bỏ ra", Begin = "Bắt đầu";

        /// <summary>Hộp số lượng <c>com.g.e.sqhz</c> của "Chọn nhiều": "Đặt " + tên + " vào lưới", nút "Đặt" / "Hủy".</summary>
        public const string PlacePrefix = "Đặt ", PlaceSuffix = " vào lưới", Place = "Đặt", Cancel = "Hủy";

        /// <summary>Lời của client (<c>sqo</c>, <c>sqq</c>, <c>sqhz</c>, <c>com.d.sqk.f</c>).</summary>
        public const string NotEnough = "Chưa đủ nguyên liệu. Vui lòng thử lại!";
        public const string BadQuantity = "Số lượng không chính xác!";
        public const string ItemChanged = "Vật phẩm đã thay đổi, vui lòng chọn lại.";
        public const string NoItem = "Vật phẩm không tồn tại!";

        /// <summary>Lời từ chối của server game gốc khi đặt món (docs/app/events/16-upgrade.md#từ-chối).</summary>
        public const string NotSuitable = "Vật phẩm không phù hợp";
        public const string TransmuteNeed = "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá";

        /// <summary>Lưới Nâng cấp hết chỗ.</summary>
        public static string GridFull(int max) => $"Tối đa {max} viên đá";

        /// <summary>Bảng chi tiết của ô kết quả (<c>sqbm.o</c> 0x315d12c): tiêu đề "Cấp kế tiếp", không có nút.</summary>
        public const string NextLevel = "Cấp kế tiếp";

        /// <summary>Hộp bận khi bấm Bắt đầu: "Đang " + chữ thường của tiêu đề + "..." (<c>sqjf.f()</c> = <c>sqaz.a(tiêu đề, "Nâng cấp")</c>).</summary>
        public const string BusyPrefix = "Đang ", BusySuffix = "...";

        /// <summary>Hộp bận tự đóng sau 60 s không trả lời (<c>com.f.sqa.a(String, F)</c> → <c>sqav.a(Stage, chữ, 60f)</c>).</summary>
        public const float BusyTimeout = 60f;

        /// <summary>
        /// Chữ kết quả trong bảng chữ bên phải (<c>sqk.sqr.run</c>, <c>squ.run</c>); "|n|" chọn màu ở <see cref="TextColors"/>:
        /// 2 FOREST thành công, 1 RED thất bại.
        /// </summary>
        public const string UpgradeOk = "|2|Nâng cấp thành công", UpgradeFail = "|1|Nâng cấp thất bại";
        public const string TransmuteOk = "|2|Chuyển hoá thành công", TransmuteFail = "|1|Chuyển hoá thất bại";
        public const string FuseOk = "|2|Kết hợp thành công", FuseFail = "|1|Kết hợp thất bại";

        /// <summary>Màu của "|n|" (<c>com.a.sqd.b[]</c>, clinit): BLACK, RED, FOREST, BLUE, ORANGE, GOLD, CYAN, WHITE (libGDX <c>Color</c>, RGB).</summary>
        public static readonly IReadOnlyList<uint> TextColors =
        new uint[] {
            0x000000, 0xFF0000, 0x228B22, 0x0000FF, 0xFFA500, 0xFFD700, 0x00FFFF, 0xFFFFFF,
        };

        /// <summary>
        /// Tiêu đề và lời nhắc của từng cửa sổ: chuỗi thứ tư và thứ ba của <c>s2c/96</c> / <c>s2c/99</c> đo trên game gốc
        /// (docs/app/events/16-upgrade.md#cửa-sổ). Server của bản làm lại không gửi gói mở cửa sổ nên client giữ các chuỗi này.
        /// </summary>
        public static class Window
        {
            public const string Upgrade = "Nâng cấp [thường]", Careful = "Nâng cấp [cẩn thận]", Transmute = "Chuyển hoá trang bị",
                Split = "Tách đá trang bị", FuseLock = "Luyện đá [Xu khóa]", FuseXu = "Luyện đá [Xu]";

            public const string UpgradePrompt = "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)";
            public const string TransmutePrompt =
                "Nguồn: chưa có (trang bị đã cường hoá)\nĐích: chưa có (trang bị +0 cùng loại, bậc bằng hoặc cao hơn)\nVật phẩm: chưa có (sơ cấp tới +10, trung cấp tới +13, cao cấp tới +16)";
            public const string SplitPrompt = "Cần chọn trang bị đã nâng cấp";
            public const string FusePrompt = "Cần chọn đá số lượng 2 đến 24";

            /// <summary>Tiêu đề và lời lúc trống của hai cửa sổ 2 ô trong Chế tạo (đo CR1, captures/cr1-2026-12-03).</summary>
            public const string Reelement = "Đổi hệ trang bị", RingMerge = "Ghép Nhẫn Luyện Ngục";
            public const string ReelementPrompt = "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên";
            public const string RingMergePrompt =
                "Ghép Nhẫn Luyện Ngục: 50% thành công, miễn phí\nNhẫn: 0/2\nĐặt 2 nhẫn cùng tầng còn nguyên độ bền, ghép lên tầng kế tiếp\nThất bại mất 1 nhẫn (nhẫn khoá giao dịch mất trước)";

            /// <summary>
            /// Tiêu đề và lời lúc trống của ba cửa sổ Linh thú (project đặt; game gốc chưa đo). Lời lúc trống chỉ hiện tạm khi chưa có
            /// trả lời của server (mở cửa sổ là client hỏi giá với 0 ô, server trả lời theo luật <c>smith.spirit</c> đang chạy) hoặc khi
            /// không có kết nối; viết đúng lời mặc định của server.
            /// </summary>
            public const string SpiritOpen = "Khai Linh", SpiritWash = "Tẩy Linh", SpiritRelease = "Phóng sinh";
            public const string SpiritOpenPrompt =
                "Khai Linh: 1 thú cưng và 1 Khai Linh Đan\nMỗi lần +1 (tối đa +8), thêm % một chỉ số ngẫu nhiên\nThường 3%, Hiếm 4%, Quý 5%, Sử Thi 6%";
            public const string SpiritWashPrompt = "Tẩy Linh: 1 thú cưng và 1 Tẩy Linh Phù\nThú về +0, xoá hết các dòng Khai Linh";
            public const string SpiritReleasePrompt =
                "Phóng sinh: đặt 1 thú cưng\nThú cưng sẽ mất hẳn, nhận lại 1 Khai Linh Đan mỗi cấp +";
        }

        /// <summary>Nhãn các nút của Pháp sư (NPC 161) mở cửa sổ (game-server data/world.toml, menu đo J1).</summary>
        public const int Npc = 161;
        public static readonly IReadOnlyList<string> MenuUpgrade = new string[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Chuyển hoá trang bị" };
        public static readonly IReadOnlyList<string> MenuFuse = new string[] { "Luyện đá [Xu khóa]", "Luyện đá [Xu]" };
        public const string MenuSplit = "Tách đá";

        /// <summary>Nút trong Chế tạo (đo CR1: dòng 3, 4 của menu Chế tạo) mở cửa sổ Pháp sư 2 ô.</summary>
        public const string MenuReelement = "Đổi hệ trang bị", MenuRingMerge = "Ghép Nhẫn Luyện Ngục";

        /// <summary>Nút Linh thú của Chế tạo và menu con của nó (đo CR1: "Cậu muốn ta giúp việc gì." → Khai Linh, Tẩy Linh, Phóng sinh).</summary>
        public const string MenuSpirit = "Linh thú";
        public static readonly IReadOnlyList<string> MenuSpiritJobs = new string[] { "Khai Linh", "Tẩy Linh", "Phóng sinh" };
    }
}
