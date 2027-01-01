using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Text;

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

        /// <summary>Bùa bảo vệ thần cấp của bản làm lại: giữ cấp tới +20 (game-server/docs/rules/smith.md#vũ-khí-17-20).</summary>
        public const int CharmTop = 816;

        /// <summary>Chuyển hoá trang bị sơ, trung, cao cấp (game-server <c>transmute</c>).</summary>
        public const int TransmuterFirst = 616, TransmuterLast = 618;

        /// <summary>Chuyển hoá trang bị siêu cấp của bản làm lại: nguồn tới +20 (game-server/docs/rules/smith.md#vũ-khí-17-20).</summary>
        public const int TransmuterTop = 830;

        /// <summary>
        /// Số bùa nhiều nhất mỗi lần Ghép bùa khi server chưa gửi SmithCharmLimits (project đặt, game-server/docs/rules/smith.md#ghép-bùa).
        /// </summary>
        public const int CharmMergeSlots = 4;

        /// <summary>Hỏa, Lôi, Thủy Linh Châu: vật phẩm của Đổi hệ trang bị (game-server <c>smith.linh_chau</c>).</summary>
        public const int LinhChauFirst = 18, LinhChauLast = 20;

        /// <summary>Nhẫn Luyện Ngục Tầng 1–6 (5, 6 = 748, 749 của bản làm lại): 2 nhẫn một tầng ghép ra tầng kế (game-server <c>smith.ring_tiers</c>).</summary>
        public static readonly IReadOnlyList<int> RingTiers = new int[] { 375, 402, 405, 408, 748, 749 };

        /// <summary>Ô của cửa sổ Ghép Nhẫn Luyện Ngục (đo CR1: <c>s2c/99</c> "abcd1008", n = 2).</summary>
        public const int PairSlots = 2;

        /// <summary>
        /// Ô của cửa sổ Đổi hệ trang bị: 1 trang bị và tối đa 2 chồng Linh Châu cùng loại, để dùng chung Linh Châu khoá và không khoá
        /// (project đặt 11/12; CR1 "abcd1005" có n = 2; game-server <c>smith::REELEMENT_SLOTS</c>).
        /// </summary>
        public const int ReelementSlots = 3;

        /// <summary>Số chồng Linh Châu đặt được ở Đổi hệ.</summary>
        public const int ReelementStacks = ReelementSlots - 1;

        /// <summary>
        /// Linh thú (Chế tạo → Linh thú, game-server <c>smith.spirit</c>, game-server/docs/rules/smith.md#linh-thú): số ô của Khai Linh (thú, Khai Linh
        /// Đan), Tẩy Linh (thú, Tẩy Linh Phù, Định Linh Phù), Phóng sinh (thú) là project đặt. Các số của luật không viết ở client:
        /// món nào dùng được, lời lúc trống và báo giá đều do server trả (admin sửa <c>smith.spirit</c> là client theo).
        /// </summary>
        public const int SpiritOpenSlots = 2, SpiritWashSlots = 3, SpiritReleaseSlots = 1;

        /// <summary>
        /// Tẩy cánh, cải trang (Chế tạo, project đặt, game-server <c>smith.gear_wash</c>): cánh hay cải trang và chồng phù tẩy.
        /// </summary>
        public const int GearWashSlots = 2;

        /// <summary>
        /// Vật phẩm bảng chọn của Linh thú (<c>smith.spirit</c> pill, wash, keep) và Tẩy cánh, cải trang (<c>smith.gear_wash</c>) hiện ra, theo
        /// world.toml. Chỉ để lọc bảng chọn; server mới quyết định món nào dùng được. Admin đổi sang món khác thì phải sửa ở đây.
        /// </summary>
        public const int SpiritPill = 717, SpiritWashCharm = 718, SpiritKeepCharm = 719, WingWashCharm = 831, CostumeWashCharm = 832;

        /// <summary>
        /// Tẩy xong, nút Kết hợp nghỉ ngần này giây: chạm đúp là tẩy mất luôn các dòng vừa ra.
        /// </summary>
        public const float GearWashRestSeconds = 1f;

        /// <summary>Loại vật phẩm thú cưng (bảng it1, <see cref="ItemSpec.TypeNames"/>: 5).</summary>
        public const int PetType = 5;

        /// <summary>Loại vật phẩm cải trang (bảng it1 1.2.1: 6): Thợ rèn, Pháp sư không nhận (server trả "Vật phẩm không phù hợp",
        /// game-server/docs/rules/items.md#cải-trang).</summary>
        public const int CostumeType = 6;

        /// <summary>Loại vật phẩm cánh (bảng it1: 4). Cánh không có hệ: Đổi hệ không nhận.</summary>
        public const int WingType = 4;

        /// <summary>Loại vật phẩm nón, áo, vũ khí, nhẫn, giày, dây chuyền (bảng it1, <see cref="ItemSpec.TypeNames"/>).</summary>
        public const int HatType = 0, ArmorType = 1, WeaponType = 2, RingType = 3, ShoesType = 8, NecklaceType = 9;

        /// <summary>Loại vật phẩm danh hiệu (bảng it1: 7, <see cref="ItemActionSpec.TitleType"/>): không đục lỗ, khảm, nâng sao.</summary>
        public const int TitleType = ItemActionSpec.TitleType;

        /// <summary>
        /// Số ô của lưới: <c>sqjf.m</c> = n &gt; 0 ? n : 18 (<c>sqjf.a(S,S,I)</c> 0x2d777b4), Nâng cấp và Chuyển hoá 18, Tách đá 0
        /// (<c>s2c/96</c> n = 0, không có lưới); Luyện đá 24 (<c>sqad</c>, <c>s2c/99</c>).
        /// </summary>
        public const int UpgradeSlots = 18, FuseSlots = 24;

        /// <summary>Chuyển hoá chỉ dùng một vật phẩm mỗi lần (project đặt; game gốc vẽ cả lưới 18 ô).</summary>
        public const int TransmuteSlots = 1;

        /// <summary>Nút dưới phải: <c>sqjf.b5</c> "Bắt đầu", <c>sqad.b3</c> "Kết hợp".</summary>
        public static string StartUpgrade => L.T("common.button.start");
        public static string StartFuse => L.T("smith.button.fuse");

        /// <summary>
        /// Chữ nút làm việc theo cửa sổ (project đặt; game gốc ghi "Bắt đầu" / "Kết hợp" ở mọi cửa sổ): đọc nút là biết bấm sẽ làm gì.
        /// Null: cửa sổ tự đặt (bảo thạch) hay chữ chung.
        /// </summary>
        public static string? StartFor(SmithMode mode) => mode switch
        {
            SmithMode.Upgrade or SmithMode.Careful => L.T("smith.action.upgrade"),
            SmithMode.Transmute => L.T("smith.action.transmute"),
            SmithMode.Split => L.T("smith.action.split"),
            SmithMode.Fuse => L.T("smith.action.fuse"),
            SmithMode.Reelement => L.T("smith.action.reelement"),
            SmithMode.RingMerge or SmithMode.CharmMerge => L.T("smith.action.merge"),
            SmithMode.SpiritOpen => L.T("smith.action.spirit_open"),
            SmithMode.SpiritWash => L.T("smith.action.spirit_wash"),
            SmithMode.SpiritRelease => L.T("smith.action.spirit_release"),
            SmithMode.GearWash => L.T("smith.action.gear_wash"),
            SmithMode.Socket => L.T("smith.action.socket"),
            SmithMode.StarUp => L.T("smith.action.star_up"),
            _ => null,
        };

        /// <summary>Hộp bận khi cửa sổ không có tiêu đề: <c>sqaz.a(tiêu đề, "Nâng cấp")</c>.</summary>
        public static string UpgradeWord => L.T("smith.window.upgrade_word");

        /// <summary>Nút của bảng chi tiết: <c>com.g.l.sqq</c> (ô cửa sổ) 10 "Bỏ ra", 11 "Bắt đầu" (bản này: chữ nút làm việc của cửa sổ, <see cref="StartFor"/>).</summary>
        public static string TakeOut => L.T("common.button.take_out");

        /// <summary>
        /// Bảng chọn của mọi cửa sổ Pháp sư, Bảo thạch (project đặt; game gốc chọn ở tab Hành trang): tiêu đề, lời khi trống, nút "Đổi" của
        /// món đã đặt, chữ "Chọn …" trên ô trang bị, ô bùa và ở viền lưới đá.
        /// </summary>
        public static class Picker
        {
            public static string Title(SmithPick pick) => L.T(pick switch
            {
                SmithPick.Gear or SmithPick.Source or SmithPick.Target => "smith.picker.title_gear", SmithPick.Stone => "smith.picker.title_stone", SmithPick.Charm => "smith.picker.title_charm",
                _ => "smith.picker.title_item",
            });
            public static string Empty(SmithPick pick) => L.T(pick switch
            {
                SmithPick.Gear or SmithPick.Source or SmithPick.Target => "smith.picker.empty_gear", SmithPick.Stone => "smith.picker.empty_stone", SmithPick.Charm => "smith.picker.empty_charm",
                _ => "smith.picker.empty_item",
            });
            public static string GemTitle => L.T("smith.picker.title_gem");

            /// <summary>Chữ trên viền lưới, cũng là tiêu đề bảng chọn của lưới: lưới nhận món gì, theo việc của cửa sổ.</summary>
            public static string Grid(SmithMode mode) => L.T(mode switch
            {
                SmithMode.Upgrade or SmithMode.Careful or SmithMode.Fuse => "smith.picker.label_stone",
                SmithMode.Transmute => "smith.picker.grid_transmute",
                SmithMode.Reelement => "smith.picker.grid_reelement",
                SmithMode.RingMerge => "smith.picker.grid_ring",
                SmithMode.SpiritOpen => "smith.picker.grid_spirit_open",
                SmithMode.SpiritWash => "smith.picker.grid_spirit_wash",
                SmithMode.SpiritRelease => "smith.picker.grid_spirit_release",
                SmithMode.GearWash => "smith.picker.grid_gear_wash",
                SmithMode.Socket => "smith.picker.grid_socket",
                SmithMode.StarUp => "smith.picker.grid_star_up",
                SmithMode.Split => "smith.picker.grid_split",
                SmithMode.CharmMerge => "smith.picker.grid_charm",
                _ => "smith.picker.label_item",
            });
            public static string ItemLabel => L.T("smith.picker.label_item");
            public static string GemLabel => L.T("smith.picker.label_gem");
            public static string SourceLabel => L.T("smith.picker.label_source");
            public static string TargetLabel => L.T("smith.picker.label_target");
            public static string MaterialLabel => L.T("smith.picker.label_material");
            public static string CharmAdd => L.T("smith.picker.charm_add");
            public static string Swap => L.T("smith.picker.swap");
            /// <summary>Tiêu đề hai phần của bảng chọn khi có món đang mặc.</summary>
            public static string SectionWorn => L.T("smith.picker.section_worn");
            public static string SectionBag => L.T("smith.picker.section_bag");
            public static string GearLabel => L.T("smith.picker.label_gear");
            public static string StoneLabel => L.T("smith.picker.label_stone");
            public static string CharmLabel => L.T("smith.picker.label_charm");
        }

        /// <summary>Hộp số lượng <c>com.g.e.sqhz</c> của "Chọn nhiều": "Đặt " + tên + " vào lưới", nút "Đặt" / "Hủy".</summary>
        public static string PlacePrefix => L.T("smith.place.prefix");
        public static string PlaceSuffix => L.T("smith.place.suffix");
        public static string Place => L.T("common.button.place");
        public static string Cancel => L.T("common.button.cancel");

        /// <summary>Lời của client (<c>sqo</c>, <c>sqq</c>, <c>sqhz</c>, <c>com.d.sqk.f</c>).</summary>
        public static string NotEnough => L.T("smith.error.not_enough");
        public static string BadQuantity => L.T("common.error.bad_quantity");
        public static string ItemChanged => L.T("smith.error.item_changed");
        public static string NoItem => L.T("smith.error.no_item");

        /// <summary>Lời từ chối của server game gốc khi đặt món (docs/app/events/16-upgrade.md#từ-chối).</summary>
        public static string NotSuitable => L.T("smith.error.not_suitable");
        public static string TransmuteNeed => L.T("smith.error.transmute_need");

        /// <summary>Lưới Nâng cấp hết chỗ.</summary>
        public static string GridFull(int max) => L.F("smith.error.grid_full", ("max", max));

        /// <summary>Bảng chi tiết của ô kết quả (<c>sqbm.o</c> 0x315d12c): tiêu đề "Cấp kế tiếp", không có nút.</summary>
        public static string NextLevel => L.T("smith.detail.next_level");

        /// <summary>
        /// Chữ kết quả trong bảng chữ bên phải (<c>sqk.sqr.run</c>, <c>squ.run</c>); "|n|" chọn màu ở <see cref="TextColors"/>:
        /// 2 FOREST thành công, 1 RED thất bại.
        /// </summary>
        public static string UpgradeOk => L.T("smith.result.upgrade_ok");
        public static string UpgradeFail => L.T("smith.result.upgrade_fail");
        public static string TransmuteOk => L.T("smith.result.transmute_ok");
        public static string TransmuteFail => L.T("smith.result.transmute_fail");
        public static string FuseOk => L.T("smith.result.fuse_ok");
        public static string FuseFail => L.T("smith.result.fuse_fail");

        /// <summary>Lời kết quả viết sẵn của các việc bảo thạch, khi SmithResult không mang lời (docs/remake/bao-thach-plan.md).</summary>
        public static string SocketOk => L.T("smith.result.socket_ok");
        public static string SocketFail => L.T("smith.result.socket_fail");
        public static string StarUpOk => L.T("smith.result.star_up_ok");
        public static string StarUpFail => L.T("smith.result.star_up_fail");
        public static string InlayOk => L.T("smith.result.inlay_ok");
        public static string InlayFail => L.T("smith.result.inlay_fail");
        public static string UnsocketOk => L.T("smith.result.unsocket_ok");
        public static string UnsocketFail => L.T("smith.result.unsocket_fail");
        public static string GemCraftOk => L.T("smith.result.gem_craft_ok");
        public static string GemCraftFail => L.T("smith.result.gem_craft_fail");
        public static string GemFuseOk => L.T("smith.result.gem_fuse_ok");
        public static string GemFuseFail => L.T("smith.result.gem_fuse_fail");

        /// <summary>Đục lỗ, Nâng sao: đặt nhiều nhất <see cref="GearStepSlots"/>; chỉ vẽ một hàng <see cref="GearStepRow"/> ô tới khi đặt đầy hàng đó.</summary>
        public const int GearStepSlots = 12, GearStepRow = 6;

        /// <summary>Chữ riêng của các cửa sổ bảo thạch: nhãn, nút, hộp hỏi Gỡ.</summary>
        public static class Gem
        {
            public static string HoleEmpty => L.T("smith.gem.hole_empty");
            public static string HoleShut => L.T("smith.gem.hole_shut");
            /// <summary>Chỗ hàng lỗ / sao khi chưa đặt trang bị.</summary>
            public static string PickGearHoles => L.T("smith.gem.pick_gear_holes");
            public static string PickGearStars => L.T("smith.gem.pick_gear_stars");
            /// <summary>Dòng dưới hàng lỗ / sao: đang có bao nhiêu, lần này lên bao nhiêu (sao: % chỉ số món).</summary>
            public static string HolesNext(int now, int next) => L.F("smith.gem.holes_next", ("now", now), ("next", next));
            public static string HolesFull(int max) => L.F("smith.gem.holes_full", ("max", max));
            public static string StarsNext(long now, long next) => L.F("smith.gem.stars_next", ("now", now), ("next", next));
            public static string StarsFull(int max, long pct) => L.F("smith.gem.stars_full", ("max", max), ("pct", pct));
            public static string Level(int level) => L.F("smith.gem.level", ("level", level));
            public static string Inlay => L.T("smith.gem.inlay");
            public static string Remove => L.T("smith.gem.remove");
            public static string RemoveAsk(string gem, int level, long kim) => L.F("smith.gem.remove_ask", ("gem", gem), ("level", level), ("kim", kim));
            public static string Craft => L.T("smith.gem.craft");
            public static string CraftLevel => L.T("smith.gem.craft_level");
            public static string CraftUse => L.T("smith.gem.craft_use");
            public static string CraftLocked => L.T("smith.gem.craft_locked");
            public static string CraftUnlocked => L.T("smith.gem.craft_unlocked");
            public static string CraftRandom => L.T("smith.gem.craft_random");
            public static string Fuse => L.T("smith.gem.fuse");
            public static string FuseHint => L.T("smith.gem.fuse_hint");
            /// <summary>"Đá và sao trên món sẽ mất." (bán, vứt, làm nguyên liệu món có đá hay sao: docs/remake/bao-thach-plan.md B7).</summary>
            public static string LostWarning => L.T("smith.gem.lost_warning");

            /// <summary>Câu hỏi <paramref name="ask"/>, thêm <see cref="LostWarning"/> ở dòng dưới khi <paramref name="loses"/>.</summary>
            public static string WarnLoss(string ask, bool loses) => loses ? ask + "\n" + LostWarning : ask;

            /// <summary>Hộp hỏi khi Bắt đầu dùng món có đá / sao làm nguyên liệu (Ghép Nhẫn).</summary>
            public static string LostAsk => L.T("smith.gem.lost_ask");

            /// <summary>Giá trong cửa sổ đổi lúc bảng chi tiết món đang che (bấm "Bắt đầu" trong bảng): không gửi, người chơi xem giá mới trước.</summary>
            public static string PriceChanged => L.T("smith.gem.price_changed");

            /// <summary>Kết quả tới sau khi hết hạn chờ, lúc cửa sổ đã sang món khác: chỉ báo lời, không đè món đang đặt.</summary>
            public static string LateResult(string text) => L.F("smith.gem.late_result", ("text", text));
        }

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
            public static string Upgrade => L.T("smith.window.upgrade");
            public static string Careful => L.T("smith.window.careful");
            /// <summary>Công tắc kiểu nâng cấp ở cạnh hai tab: Thường, Cẩn thận.</summary>
            public static string Mode(bool careful) => careful ? L.T("smith.window.mode_careful") : L.T("smith.window.mode_normal");
            /// <summary>Bấm công tắc lúc báo giá của kiểu đang dùng chưa về (project đặt).</summary>
            public static string ModeWait => L.T("smith.window.mode_wait");
            public static string Transmute => L.T("smith.window.transmute");
            public static string Split => L.T("smith.window.split");
            public static string Fuse => L.T("smith.window.fuse");

            public static string UpgradePrompt => L.T("smith.window.upgrade_prompt");
            public static string CarefulPrompt => L.T("smith.window.careful_prompt");
            public static string TransmutePrompt => L.T("smith.window.transmute_prompt");
            public static string SplitPrompt => L.T("smith.window.split_prompt");
            /// <summary>Tách đá không có lưới: chỗ lưới ghi món sẽ ra sao sau khi tách.</summary>
            public static string SplitNote => L.T("smith.window.split_note");
            /// <summary>Chuyển hoá: lời dưới ô vật phẩm.</summary>
            public static string TransmuteNote => L.T("smith.window.transmute_note");
            public static string FusePrompt => L.T("smith.window.fuse_prompt");

            /// <summary>Ghép bùa (project đặt; game gốc không có). Lời chỉ hiện tạm lúc chờ server.</summary>
            public static string CharmMerge => L.T("smith.window.charm_merge");
            public static string CharmMergePrompt => L.T("smith.window.charm_merge_prompt");
            /// <summary>Danh sách bùa của Ghép bùa: chữ của một dòng, tổng số bùa ở dưới, món vừa nhận.</summary>
            public static string CharmLocked => L.T("smith.window.charm_locked");
            public static string CharmReceived => L.T("smith.window.charm_received");
            public static string CharmCount(int n, int max) => L.F("smith.window.charm_count", ("n", n), ("max", max));
            public static string CharmDrop => L.T("smith.window.charm_drop");

            /// <summary>Tiêu đề và lời lúc trống của hai cửa sổ 2 ô trong Chế tạo (đo CR1, captures/cr1-2026-12-03).</summary>
            public static string Reelement => L.T("smith.window.reelement");
            public static string RingMerge => L.T("smith.window.ring_merge");
            public static string ReelementPrompt => L.T("smith.window.reelement_prompt");
            public static string RingMergePrompt => L.T("smith.window.ring_merge_prompt");

            /// <summary>
            /// Tiêu đề và lời lúc trống của ba cửa sổ Linh thú (project đặt; game gốc chưa đo). Lời lúc trống chỉ hiện tạm khi chưa có
            /// trả lời của server (mở cửa sổ là client hỏi giá với 0 ô, server trả lời theo luật <c>smith.spirit</c> đang chạy) hoặc khi
            /// không có kết nối; viết đúng lời mặc định của server.
            /// </summary>
            public static string SpiritOpen => L.T("smith.window.spirit_open");
            public static string SpiritWash => L.T("smith.window.spirit_wash");
            public static string SpiritRelease => L.T("smith.window.spirit_release");
            public static string SpiritOpenPrompt => L.T("smith.window.spirit_open_prompt");
            public static string SpiritWashPrompt => L.T("smith.window.spirit_wash_prompt");
            public static string SpiritReleasePrompt => L.T("smith.window.spirit_release_prompt");

            /// <summary>Tẩy cánh, cải trang (project đặt); lời lúc trống như ba cửa sổ Linh thú.</summary>
            public static string GearWash => L.T("smith.window.gear_wash");
            public static string GearWashPrompt => L.T("smith.window.gear_wash_prompt");

            /// <summary>
            /// Bảo thạch (docs/remake/bao-thach-plan.md): lời lúc trống chỉ hiện tạm, server trả lời theo luật đang chạy. Số admin chỉnh được
            /// (số lỗ, số sao tối đa) lấy từ <see cref="GemSpec.Rules"/> lúc đọc; số không có trong GemRules (% mỗi sao, tỉ lệ Dung hợp) không ghi.
            /// </summary>
            public static string Socket => L.T("smith.window.socket");
            public static string SocketPrompt => L.F("smith.window.socket_prompt", ("max", GemSpec.Rules.HoleCap));
            public static string StarUp => L.T("smith.window.star_up");
            public static string StarUpPrompt => L.F("smith.window.star_up_prompt", ("max", GemSpec.Rules.StarCap));
            public static string Inlay => L.T("smith.window.inlay");
            public static string InlayPrompt => L.T("smith.window.inlay_prompt");
            public static string Unsocket => L.T("smith.window.unsocket");
            public static string UnsocketPrompt => L.T("smith.window.unsocket_prompt");
            public static string GemCraft => L.T("smith.window.gem_craft");
            public static string GemCraftPrompt => L.T("smith.window.gem_craft_prompt");
            public static string GemFuse => L.T("smith.window.gem_fuse");
            public static string GemFusePrompt => L.T("smith.window.gem_fuse_prompt");
        }

        /// <summary>Hộp chọn dòng giữ lại của Tẩy Linh có Định Linh Phù (project đặt 11/12); các dòng là chữ server gửi.</summary>
        public static class Keep
        {
            public static string Title => L.T("smith.keep.title");
        }

        /// <summary>"Ghép nhiều" của Luyện đá (project đặt, <see cref="FuseBatch"/>): nút, hộp chọn cấp, tiến độ, kết quả.</summary>
        public static class Batch
        {
            /// <summary>Chờ kết quả hay gói túi lâu hơn chừng này thì coi như mất kết nối, dừng đợt (như <see cref="RingQuick.ReplyTimeoutSeconds"/>).</summary>
            public const float ReplyTimeoutSeconds = RingQuick.ReplyTimeoutSeconds;
            /// <summary>
            /// Hai lần gửi cách nhau ít nhất chừng này (giây), tối đa khoảng 14 gói mỗi giây: server đóng kết nối khi vượt 30 gói mỗi giây
            /// (game-server/docs/rules/limits.md#tần-suất-gói), mà mạng nhanh thì kết quả về chỉ sau một, hai khung hình.
            /// </summary>
            public const float StepSeconds = 0.07f;
            public static string Button => L.T("smith.batch.button");
            public static string Stop => L.T("common.button.stop");
            public static string Go => L.T("smith.batch.go");
            public static string Label => L.T("smith.batch.label");
            /// <summary>Nút chọn loại đá của đợt: đá không khoá hay đá khoá (một đợt không trộn hai loại).</summary>
            public static string Kind(bool unlocked) => L.T(unlocked ? "smith.batch.kind_unlocked" : "smith.batch.kind_locked");
            public static string None => L.T("smith.batch.none");
            public static string Nothing => L.T("smith.batch.nothing");
            public static string Busy => L.T("smith.batch.busy");
            public static string Xu => L.T("common.currency.xu");

            public static string Summary(int steps, string fee, string currency) =>
                L.F("smith.batch.summary", ("steps", steps), ("fee", fee), ("currency", currency));
            public static string Gets(string list) => L.F("smith.batch.gets", ("list", list));
            public static string Used(string list) => L.F("smith.batch.used", ("list", list));
            public static string Progress(int done, int total) => L.F("smith.batch.progress", ("done", done), ("total", total));
            public static string Done(int steps, string fee, string currency) =>
                L.F("smith.batch.done", ("steps", steps), ("fee", fee), ("currency", currency));
            public static string Stopped(int steps, string fee, string currency) =>
                L.F("smith.batch.stopped", ("steps", steps), ("fee", fee), ("currency", currency));
            public static string Amount(int n, string name) => L.F("smith.batch.amount", ("n", n), ("name", name));
        }

        /// <summary>Chữ của hiệu ứng nâng cấp: băng giữa màn khi thành công, chữ trên ô khi thất bại (game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app).</summary>
        public static class Fx
        {
            /// <summary>Chữ của băng giữa màn theo hạng 1–7 (<see cref="SmithFxTimeline.Grade"/>): Thành công, Tuyệt vời, Xuất sắc, Phi thường, Huyền thoại, Thần binh, Vô song.</summary>
            public static string Grade(int grade) => L.T(GradeKeys[System.Math.Clamp(grade, 1, GradeKeys.Length) - 1]);

            static readonly string[] GradeKeys =
            {
                "smith.fx.grade_1",
                "smith.fx.grade_2",
                "smith.fx.grade_3",
                "smith.fx.grade_4",
                "smith.fx.grade_5",
                "smith.fx.grade_6",
                "smith.fx.grade_7",
            };

            public static string Fail => L.T("smith.fx.fail");
            public static string Dropped(int plus) => L.F("smith.fx.dropped", ("plus", plus));
        }

        /// <summary>
        /// Nâng cấp (chủ game 29/12, game-server/docs/rules/smith.md#tự-chọn-đá): nút Tự chọn đá (server chọn) và đặt lại đá, bùa của lần
        /// vừa nâng (<see cref="SmithBench.Refill"/>).
        /// </summary>
        public static class Auto
        {
            public static string Button => L.T("smith.auto.button");
            public static string Short(int rate) => L.F("smith.auto.short", ("rate", rate));
            public static string RefillShort => L.T("smith.auto.refill_short");
            public static string NoCharm(string item) => L.F("smith.auto.no_charm", ("item", item));
        }

        /// <summary>
        /// "Ghép nhanh" của Ghép Nhẫn Luyện Ngục (project đặt, <see cref="RingBatch"/>): chữ như cửa sổ <c>com.g.s.sqa</c> của game gốc 1.2.1
        /// (captures/apk-1.2.1-vc11/notes/rings-chests-storage.md §1), tên tầng "Nhẫn LN" + tầng (<c>com.mh.ae.sqc.c(t)</c>).
        /// </summary>
        public static class RingQuick
        {
            /// <summary>Chờ giữa hai lần ghép, tính từ lúc gói túi sau kết quả tới (chủ game chọn).</summary>
            public const float StepDelaySeconds = 1f;
            /// <summary>
            /// Chờ kết quả hay gói túi sau kết quả lâu hơn chừng này (giây) thì coi như mất kết nối, dừng đợt (bản làm lại; game gốc không
            /// có). Rớt mạng thì yêu cầu đang chờ bị bỏ mà không có sự kiện nào báo về cửa sổ.
            /// </summary>
            public const float ReplyTimeoutSeconds = 10f;

            /// <summary>
            /// Tỉ lệ dùng cho ước tính và hộp xác nhận khi chưa có báo giá của server (server <c>smith.ring_rate</c> mặc định; báo giá chỉ có
            /// tỉ lệ khi gửi một cặp nhẫn hợp lệ).
            /// </summary>
            public const int DefaultRate = 50;

            /// <summary>Số nhẫn muốn có, Giữ lại tối đa (project đặt; biên của game gốc chưa đọc).</summary>
            public const int MaxWant = 99, MaxKeep = 99;

            public static string Button => L.T("smith.ring_quick.button");
            public static string GridNotEmpty => L.T("smith.ring_quick.grid_not_empty");
            public static string Title => L.T("smith.ring_quick.title");
            public static string Intro => L.T("smith.ring_quick.intro");
            public static string From => L.T("smith.ring_quick.from");
            public static string To => L.T("smith.ring_quick.to");
            public static string Want => L.T("smith.ring_quick.want");
            public static string Keep => L.T("smith.ring_quick.keep");
            public static string Use => L.T("smith.ring_quick.use");
            public static string WantAll => L.T("smith.ring_quick.want_all");
            public static string Go => L.T("smith.ring_quick.go");
            public static string None => L.T("smith.ring_quick.none");
            public static string Stop => L.T("common.button.stop");
            public static string Close => L.T("common.button.close");
            public static string Nothing => L.T("smith.ring_quick.nothing");
            public static string Stopped => L.T("smith.ring_quick.stopped");
            public static string OutOfPairs => L.T("smith.ring_quick.out_of_pairs");
            public static string Refused => L.T("smith.ring_quick.refused");

            /// <summary>Nhãn ba nút Dùng nhẫn theo <see cref="RingLockMode"/>.</summary>
            public static string ModeLabel(RingLockMode mode) => mode switch
            {
                RingLockMode.Unlocked => L.T("smith.ring_quick.mode_unlocked"),
                RingLockMode.Locked => L.T("smith.ring_quick.mode_locked"),
                _ => L.T("smith.ring_quick.mode_both"),
            };

            public static string Tier(int tier) => L.F("smith.ring_quick.tier", ("tier", tier));
            public static string TierShort(int tier) => L.F("smith.ring_quick.tier_short", ("tier", tier));
            public static string KeepValue(int n, int tier) => L.F("smith.ring_quick.keep_value", ("n", n), ("tier", tier));
            public static string Estimate(long x, int from, int want, int to) =>
                L.F("smith.ring_quick.estimate", ("x", x), ("from", from), ("want", want), ("to", to));
            public static string EstimateEach(long x, int from, int to) => L.F("smith.ring_quick.estimate_each", ("x", x), ("from", from), ("to", to));
            public static string RateLine(int rate) => L.F("smith.ring_quick.rate_line", ("rate", rate));
            public static string Confirm(int from, int to, int want, int rate) =>
                L.F("smith.ring_quick.confirm", ("from", from), ("to", to), ("want", want), ("rate", rate));
            public static string ConfirmAll(int from, int to, int rate) => L.F("smith.ring_quick.confirm_all", ("from", from), ("to", to), ("rate", rate));
            public static string Running(int step) => L.F("smith.ring_quick.running", ("step", step));
            public static string Summary(int steps, int ok, int fail) => L.F("smith.ring_quick.summary", ("steps", steps), ("ok", ok), ("fail", fail));
            public static string Gets(string list) => L.F("smith.ring_quick.gets", ("list", list));
            public static string Lost(string list) => L.F("smith.ring_quick.lost", ("list", list));
            public static string Reached(int want, int to) => L.F("smith.ring_quick.reached", ("want", want), ("to", to));
            public static string Amount(int n, int tier) => L.F("smith.ring_quick.amount", ("n", n), ("tier", tier));
        }

        /// <summary>Nhãn các nút của Pháp sư (NPC 161) mở cửa sổ (game-server data/world.toml, menu đo J1).</summary>
        public const int Npc = 161;
        public static readonly IReadOnlyList<string> MenuUpgrade = ServerTextSpec.Smith.MenuUpgrade;
        /// <summary>Nút Nâng sao (cửa sổ bảo thạch): nằm trong nhóm Trang bị.</summary>
        public const string MenuStarUp = ServerTextSpec.Smith.MenuStarUp;
        public const string MenuFuse = ServerTextSpec.Smith.MenuFuse;
        public const string MenuSplit = ServerTextSpec.Smith.MenuSplit;
        public const string MenuCharm = ServerTextSpec.Smith.MenuCharm;

        /// <summary>Nút mở cửa sổ Pháp sư 2 ô: Đổi hệ (nhóm Trang bị), Ghép Nhẫn (nhóm Chế tạo).</summary>
        public const string MenuReelement = ServerTextSpec.Smith.MenuReelement, MenuRingMerge = ServerTextSpec.Smith.MenuRingMerge;

        /// <summary>Nhóm Trang bị, nhóm Linh thú &amp; cánh và ba nút linh thú của nhóm đó.</summary>
        public const string MenuGearRoot = ServerTextSpec.Smith.MenuGearRoot, MenuPetRoot = ServerTextSpec.Smith.MenuPetRoot;
        public static readonly IReadOnlyList<string> MenuSpiritJobs = ServerTextSpec.Smith.MenuSpiritJobs;

        /// <summary>Nút Tẩy cánh, cải trang của nhóm Linh thú &amp; cánh (project đặt).</summary>
        public const string MenuGearWash = ServerTextSpec.Smith.MenuGearWash;
        public const string MenuGemRoot = ServerTextSpec.Smith.MenuGemRoot;

        /// <summary>Nút lá của Bảo thạch theo thứ tự trong menu, kèm cửa sổ mở ra. Nâng sao ở nhóm Trang bị (<see cref="MenuStarUp"/>).</summary>
        public static readonly IReadOnlyList<(string label, SmithMode mode)> MenuGemJobs = new (string, SmithMode)[]
        {
            (ServerTextSpec.Smith.MenuSocket, SmithMode.Socket), (ServerTextSpec.Smith.MenuInlay, SmithMode.Inlay),
            (ServerTextSpec.Smith.MenuUnsocket, SmithMode.Unsocket), (ServerTextSpec.Smith.MenuGemCraft, SmithMode.GemCraft),
            (ServerTextSpec.Smith.MenuGemFuse, SmithMode.GemFuse),
        };
    }
}
