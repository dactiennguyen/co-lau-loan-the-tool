using System.Linq;
using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>
    /// Dữ liệu game tải sau (Addressables, games/README.md mục "Dữ liệu tải sau"). Các bộ ảnh lớn nằm ở
    /// <see cref="Folder"/>, không vào bản cài; lần đầu mở game, màn splash hỏi rồi tải về từ <see cref="RemoteUrl"/>.
    /// </summary>
    public static class ContentSpec
    {
        /// <summary>Thư mục các bộ ảnh tải sau trong project (mỗi file là một mục Addressables, địa chỉ là tên file).</summary>
        public const string Folder = "Assets/Games/Content";

        /// <summary>Nhãn chung của mọi mục: màn splash tính dung lượng và tải theo nhãn này.</summary>
        public const string Label = "game";

        /// <summary>
        /// Đời dữ liệu. App chỉ đọc dữ liệu cùng đời: đổi kiểu dữ liệu của bộ ảnh (thêm lớp, đổi tên trường, bỏ trường
        /// đang dùng, bỏ hay thêm tấm mà app cũ sẽ vẽ sai) thì tăng số này, CI đăng dữ liệu sang chỗ mới và app cũ vẫn đọc chỗ cũ.
        /// </summary>
        public const string Generation = "g7"; // g2: gói mã hoá (ContentCrypto), app tự tải vào ContentCache; g3 (14/12): BattleArt bỏ bốn nền bkplay*; g4 (16/12): bỏ danh hiệu gốc 9288–9291, thêm cải trang (app cũ vẽ cải trang như áo); g5 (22/12): tách chỗ ảnh của bản mới, app 0.1.158 (g4) không thấy danh mục mới nên không bị hỏi tải; gói không đổi lấy lại từ kho g4 (ContentCache.Adopt); g6 (29/12): ảnh hiệu ứng nâng cấp + dấu đang mặc ở HudArt, app 1.0.9 (g5) không bị hỏi tải; g7 (01/01): M33/M34, thẻ Quân Lệnh, icon menu NPC, quái tô lại ở HudArt/MapArt/BattleArt, app 1.0.11 (g6) không bị hỏi tải

        /// <summary>
        /// Chỗ để dữ liệu của bản thường: mỗi nền tảng một release <c>assets-&lt;nền tảng&gt;-&lt;đời&gt;</c> trong repo tải game,
        /// chỉ workflow Game publish ghi (cùng lúc đăng bản cài).
        /// <c>[BuildTarget]</c> được Addressables thay lúc build (Android, StandaloneWindows64, StandaloneOSX).
        /// </summary>
        public const string RemoteUrl =
            "https://github.com/songlonghatho/tnsq-release/releases/download/assets-[BuildTarget]-" + Generation;

        /// <summary>
        /// Chỗ để dữ liệu của bản dev (<c>CiBuild -flavor dev</c>): release <c>assets-&lt;nền tảng&gt;-&lt;đời&gt;-dev</c>, CI đăng
        /// mỗi lần push main. Tách khỏi <see cref="RemoteUrl"/> để push main không đổi danh mục người chơi đang đọc; chỗ của bản
        /// thường chỉ workflow Game publish ghi.
        /// </summary>
        public const string DevRemoteUrl = RemoteUrl + "-dev";

        /// <summary>Mọi bộ ảnh tải sau (tên file trong <see cref="Folder"/>, cũng là địa chỉ Addressables).</summary>
        public static readonly string[] Addresses = new[]
        {
            AttackViewSpec.ArtResource,
            BattleViewSpec.ArtResource,
            CharacterCreateSpec.ArtResource,
            CharacterRigSpec.ExtraArtResource,
            CharacterRigSpec.FxArtResource,
            CharacterRigSpec.SheetsResource,
            HudArtSpec.Resource,
            ItemArtSpec.Resource,
            MapViewSpec.ArtResource,
            MapEntityViewSpec.ArtResource,
        }.Concat(BattleSceneSpec.Addresses).ToArray();

        /// <summary>
        /// Bộ ảnh tải cùng các bộ khác nhưng không nạp sẵn: <c>GameContent.Prepare</c> chỉ giữ bộ của chỗ đang đứng (nền trận theo bản
        /// đồ; nạp hết một lượt thì tốn thêm khoảng 70 MB RAM).
        /// </summary>
        public static string[] OnDemand => BattleSceneSpec.Addresses;

        /// <summary>
        /// Bộ ảnh màn splash nạp xong mới cho qua (có thanh tiến trình): những bộ các màn trước bản đồ dùng (khung, hộp
        /// thoại, bảng vật phẩm; vòng quay hộp chờ trong BattleArt; màn tạo nhân vật và hình nhân vật). Các bộ còn lại của
        /// <see cref="Addresses"/> (bản đồ, vật thể bản đồ, hiệu ứng nhân vật, đánh thường) nạp nền sau màn splash; vào
        /// bản đồ (<c>GameApp.EnterGame</c>) chờ chúng xong, hộp chờ vẫn quay. Project đặt (03/12), game gốc nạp từng ảnh
        /// khi cần.
        /// </summary>
        public static readonly string[] BootLoad =
        {
            HudArtSpec.Resource,
            ItemArtSpec.Resource,
            BattleViewSpec.ArtResource,
            CharacterCreateSpec.ArtResource,
            CharacterRigSpec.SheetsResource,
            CharacterRigSpec.ExtraArtResource,
        };

        /// <summary>
        /// Bộ ảnh khởi động (Resources, trong bản cài): một <c>HudArt</c> nhỏ chỉ gồm các ảnh màn tải và hộp thoại cần trước
        /// khi tải xong (<see cref="BootKeys"/>), cùng ba font. <c>ContentBuild</c> chép từ <c>Content/HudArt</c>.
        /// </summary>
        public const string BootArt = "BootArt";

        public static readonly string[] BootKeys =
        {
            LoadingBoxSpec.Box,
            LoadingBoxSpec.BarBack,
            LoadingBoxSpec.BarKnob,
            DialogSpec.Notice.Frame,
            HudFrameSpec.Button.Blue,
            HudFrameSpec.Button.Gray,
            DialogSpec.Ask.YesDownKey,
            DialogSpec.Ask.NoDownKey,
        };

        // Chữ của bước tải dữ liệu trong luồng khởi động com.mh.c.sqd và com.d.sqa (đọc từ lib, docs/app/loading-screen.md).

        /// <summary>
        /// Bước hỏi danh mục. Game gốc ẩn khung tải lúc này (<c>sqb.a</c>, chỉ còn nền); bản làm lại vẫn hiện khung với chữ
        /// này (project đặt 03/12), để màn splash lúc nào cũng có khung tải.
        /// </summary>
        public static string CheckingData => L.T("content.status.checking");

        /// <summary>Chữ trên thanh tiến trình lúc tải.</summary>
        public static string Downloading => L.T("content.status.downloading");

        /// <summary>
        /// Chữ lúc nạp các bộ ảnh <see cref="BootLoad"/> vào game (<c>ContentUpdater.Phase.Loading</c>). Game gốc không có
        /// bước này (nạp từng ảnh khi cần), nên chữ này là của bản làm lại, không lấy từ lib.
        /// </summary>
        public static string LoadingData => L.T("content.status.loading");

        /// <summary>Chữ dưới thanh lúc nạp: "N%  (đã nạp/tổng)", cùng kiểu với <see cref="PercentText"/>.</summary>
        public static string LoadText(int done, int total)
        {
            int n = total <= 0 ? 0 : System.Math.Min(100, done * 100 / total);
            return $"{n}%  ({done}/{total})";
        }

        /// <summary>Đầu hộp hỏi tải: chưa có dữ liệu cùng đời trên máy, hay đã có (bản cập nhật).</summary>
        public static string NeedData => L.T("content.ask.need_data");
        public static string NewUpdate => L.T("content.ask.new_update");

        /// <summary>Nút hộp hỏi tải (<c>sqa.c()</c>): trái nút xanh, phải nút xám; Từ chối thì thoát game.</summary>
        public static string Download => L.T("common.button.agree");
        public static string Refuse => L.T("content.ask.refuse");

        /// <summary>Nút hộp lỗi (<c>sqa.g()</c>, Android): Thử lại kiểm tra lại từ đầu, Thoát thì thoát game.</summary>
        public static string Retry => L.T("common.button.retry");
        public static string Quit => L.T("common.button.quit");

        static string CheckNetwork => L.T("content.error.check_network");

        /// <summary>Không hỏi được danh mục, máy chưa có dữ liệu (kèm <see cref="ErrorCode"/>).</summary>
        public static string Unreachable => L.T("content.error.unreachable") + CheckNetwork;

        /// <summary>Không hỏi được danh mục, đang tải dở (kèm <see cref="ErrorCode"/>).</summary>
        public static string Unfinished => L.T("content.error.unfinished") + CheckNetwork;

        /// <summary>Tải hỏng (game gốc ghép chữ lỗi của bộ tải, mặc định "Tải dữ liệu thất bại").</summary>
        public static string DownloadFailed => L.T("content.error.download_failed") + CheckNetwork;

        /// <summary>Lỗi khác (ở đây: nạp bộ ảnh hỏng).</summary>
        public static string BootFailed => L.T("content.error.boot_failed");

        /// <summary>Nội dung hộp hỏi tải: đầu hộp + "\nDung lượng cần tải: " + <see cref="Size"/> + "\nBạn có muốn tải về không?".</summary>
        public static string AskText(long bytes, bool update) =>
            (update ? NewUpdate : NeedData) + L.F("content.ask.size", ("size", Size(bytes)));

        /// <summary>
        /// Mã lỗi (<c>"\n(Mã lỗi: M-" + X + ")"</c>): <c>H&lt;mã&gt;</c> khi có mã HTTP, không thì theo chữ lỗi: DNS
        /// (unknownhost, unable to resolve), TO (timeout, timed out), CONN (refused, connectexception, noroutetohost), SSL
        /// (ssl, handshake, certificate), còn lại NET.
        /// </summary>
        public static string ErrorCode(long http, string error)
        {
            string e = (error ?? "").ToLowerInvariant();
            string x = http > 0 ? "H" + http
                : Has(e, "unknownhost", "unable to resolve", "cannot resolve") ? "DNS"
                : Has(e, "timeout", "timed out") ? "TO"
                : Has(e, "refused", "connectexception", "noroutetohost") ? "CONN"
                : Has(e, "ssl", "handshake", "certificate") ? "SSL"
                : "NET";
            return L.F("content.error.code", ("code", x));
        }

        static bool Has(string text, params string[] words)
        {
            foreach (string w in words)
                if (text.Contains(w)) return true;
            return false;
        }

        const long Kb = 1024, Mb = 1024 * 1024;

        /// <summary>Một dung lượng (<c>com.mh.c.sqi.a(long)</c>): "512 B", "1 KB", "1,00 MB", "12,04 MB" (cắt, không làm tròn).</summary>
        public static string Size(long bytes) =>
            bytes >= Mb ? Mbs(bytes) + " MB" : bytes >= Kb ? bytes / Kb + " KB" : bytes + " B";

        /// <summary>
        /// Đã tải / cần tải (<c>sqi.a(done, total)</c>): đơn vị theo tổng, đã tải kẹp trong 0..tổng, "0,33/1,00 MB",
        /// "1/1023 KB", "999/1000 B"; tổng ≤ 0 thì null.
        /// </summary>
        public static string Detail(long done, long total)
        {
            if (total <= 0) return null;
            done = done < 0 ? 0 : done > total ? total : done;
            if (total >= Mb) return Mbs(done) + "/" + Mbs(total) + " MB";
            if (total >= Kb) return done / Kb + "/" + total / Kb + " KB";
            return done + "/" + total + " B";
        }

        /// <summary>Số phần trăm (<c>sqb.h()</c>): -1 khi tổng ≤ 0, không thì <c>min(100, đã tải × 100 / tổng)</c> cắt số nguyên.</summary>
        public static int Percent(long done, long total) => total <= 0 ? -1 : (int)System.Math.Min(100, done * 100 / total);

        /// <summary>Chữ dưới thanh (<c>sqa.j()</c>): "N%" hay "N%  (đã tải/cần tải)"; số âm hiện 0.</summary>
        public static string PercentText(long done, long total)
        {
            int n = System.Math.Max(0, Percent(done, total));
            string detail = Detail(done, total);
            return detail == null ? n + "%" : n + "%  (" + detail + ")";
        }

        static string Mbs(long bytes)
        {
            long hundredths = bytes * 100 / Mb;
            return hundredths / 100 + "," + (hundredths % 100).ToString("00");
        }
    }
}
