using System.Threading.Tasks;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Content = Games.UI.Specs.ContentSpec;
using Spec = Games.UI.Specs.SplashSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Màn tải (game gốc: <c>com.d.sqa</c>, docs/app/loading-screen.md): nền như màn Đăng nhập, giữa màn khung tải
    /// <see cref="UiLoadingBox"/> có chữ trạng thái.
    /// <list type="number">
    /// <item>Hiện màn rồi chờ 0,5 s mới bắt đầu (<see cref="Spec.StartDelay"/>, như <c>sqa.render</c>).</item>
    /// <item>Lần đầu, bản production Android / Windows / macOS: kiểm tra phiên bản (<see cref="AppVersion"/>, như <c>sqd.d()</c>):
    /// thấp hơn <c>minimumVersion</c> thì hộp Cập nhật / Thoát, không đi tiếp; có bản mới hơn chưa bắt buộc thì hỏi một lần mỗi
    /// bản (project đặt 04/12); không tải được thì đi tiếp.</item>
    /// <item>Lần đầu: dữ liệu tải sau (<see cref="ContentUpdater"/>, games/README.md mục "Dữ liệu tải sau"), như bước cập
    /// nhật dữ liệu của luồng khởi động <c>com.mh.c.sqd.e()</c>: hỏi danh mục mới; thiếu dữ liệu thì hộp hỏi kiểu
    /// <c>sqam</c> với dung lượng (Đồng ý / Từ chối, từ chối thì thoát), đồng ý thì khung tải có thanh tiến trình và phần trăm
    /// (<c>sqa.i()</c>, <c>sqa.j()</c>); lỗi thì hộp hỏi Thử lại / Thoát. Game gốc ẩn khung ngoài lúc tải (<c>sqb.a</c>); bản làm lại
    /// hiện khung suốt màn, trừ lúc có hộp (project đặt 03/12). Rồi nạp các bộ ảnh màn trước bản đồ cần
    /// (<see cref="Content.BootLoad"/>, có thanh) và bảng vật phẩm; các bộ còn lại nạp nền.</item>
    /// <item>Chế độ Online: "Đang kết nối máy chủ...", nối server game (project đặt 02/12, game gốc nối ở màn Đăng nhập).
    /// Không nối được thì hộp báo có nút Thử lại.</item>
    /// <item>Xong thì sang màn Đăng nhập ngay. Đăng xuất, mất kết nối, đổi chế độ cũng quay lại đây để nối lại (bỏ phần
    /// nạp).</item>
    /// </list>
    /// Trước khi tải xong, khung tải và các hộp chỉ dùng bộ ảnh khởi động trong bản cài (<see cref="HudArt.Boot"/>).
    /// </summary>
    public sealed class SplashScreen : UiScreen
    {
        enum Step { Wait, Version, Asking, Content, Load, Connecting, Failed, Done }

        UiLoadingBox _loading;
        Step _step;
        float _shownAt;
        bool _loaded; // chỉ tải, nạp và hiện "Đang kiểm tra phiên bản..." lần đầu (màn này dựng một lần cho cả phiên chạy game)
        Task<bool> _connect;

        readonly VersionCheck _version = new VersionCheck();
        readonly ContentUpdater _content = new ContentUpdater();
        ContentUpdater.Phase _shown;
        GameObject _dialog;

        protected override void Build(RectTransform root)
        {
            // Game gốc dùng chung nền màn Đăng nhập; bản làm lại có ảnh riêng (nền đăng nhập + ba anh hùng, chủ game chọn 08/12).
            LoginArt art = LoginArt.Load();
            Sprite bg = art != null ? art.Splash : null;
            Image background = UiKit.Image("Background", root, bg != null ? Color.white : Color.black, bg);
            // Dọc: ảnh dọc phủ kín giữ tỉ lệ (màn tải com.d.sqa: Image(com.d.sqk.c()) Scaling.fill; sqk.c() 0x243adf4 chọn ảnh dọc khi sqo.g).
            // Ảnh splash riêng có nhân vật: ngang cũng phủ kín giữ tỉ lệ, giữ mép dưới (kéo giãn làm nhân vật bè ra).
            bool own = bg != null && bg == art.splash;
            if (StageMode.Portrait && bg != null) AuthArtwork.Cover(background);
            else if (own) AuthArtwork.Cover(background, 0f);
            else UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;
            _loading = UiLoadingBox.Build(root);
        }

        public override void OnShow()
        {
            _connect = null;
            _step = Step.Wait;
            _shownAt = GameClock.UnscaledTime;
            _loading.Visible = true;
            _loading.Status = _loaded && App.Services.Network != null ? Spec.Connecting : Spec.Checking;
            _loading.HideProgress();
        }

        protected override void Update()
        {
            switch (_step)
            {
                case Step.Wait:
                    if (GameClock.UnscaledTime - _shownAt < Spec.StartDelay) break;
                    if (_loaded)
                    {
                        _step = Step.Load;
                        break;
                    }
                    string platform = AppVersion.ShouldCheck(NetConfig.BuiltIn().flavor, Application.platform)
                        ? AppVersion.Platform(Application.platform)
                        : null;
                    if (platform == null)
                    {
                        StartContent();
                        break;
                    }
                    _step = Step.Version;
                    _version.Begin(platform);
                    break;
                case Step.Version:
                    _version.Tick();
                    if (_version.Done) Versioned(_version.Info);
                    break;
                case Step.Content:
                    TickContent();
                    break;
                case Step.Load:
                    if (!_loaded)
                    {
                        HudArt.Load();
                        _ = ItemArt.Catalog;
                        _loaded = true;
                    }
                    Connect();
                    break;
                case Step.Connecting:
                    if (!_connect.IsCompleted) break;
                    if (_connect.Status == TaskStatus.RanToCompletion && _connect.Result) Done();
                    else Fail();
                    break;
            }
        }

        void StartContent()
        {
            _step = Step.Content;
            _shown = (ContentUpdater.Phase)(-1);
            _content.Begin();
        }

        /// <summary>Kết quả kiểm tra phiên bản: hộp bắt buộc (dừng ở đây), hộp hỏi bản mới, hay đi tiếp.</summary>
        void Versioned(VersionInfo info)
        {
            switch (AppVersion.Judge(AppSpec.Version, info))
            {
                case VersionVerdict.Required:
                    // sqa.f(): hộp sqam "Cập nhật" / "Thoát"; Cập nhật mở updateUrl rồi thoát (sqe.run), Thoát thì thoát (sqf.run).
                    _step = Step.Asking;
                    _loading.Visible = false;
                    _dialog = UiKit.Ask(Root, AppVersion.RequiredText(info), () => OpenUpdate(info, true), Application.Quit,
                        VersionSpec.Update, VersionSpec.Quit);
                    break;
                case VersionVerdict.Newer when PlayerPrefs.GetString(VersionSpec.SkippedKey, "") != info.latestVersion:
                    _step = Step.Asking;
                    _loading.Visible = false;
                    _dialog = UiKit.Ask(Root, VersionSpec.Optional(info.latestVersion), () =>
                    {
                        OpenUpdate(info, false);
                        StartContent();
                    }, () =>
                    {
                        PlayerPrefs.SetString(VersionSpec.SkippedKey, info.latestVersion);
                        PlayerPrefs.Save();
                        StartContent();
                    }, VersionSpec.Update, VersionSpec.Later);
                    break;
                default:
                    StartContent();
                    break;
            }
        }

        static void OpenUpdate(VersionInfo info, bool quit)
        {
            try
            {
                Application.OpenURL(info.updateUrl);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Không mở được updateUrl: {info.updateUrl} ({e.Message})");
            }
            if (quit) Application.Quit();
        }

        void TickContent()
        {
            _content.Tick();
            ContentUpdater.Phase phase = _content.State;
            if (phase == ContentUpdater.Phase.Downloading)
            {
                _loading.Progress(Content.Percent(_content.Done, _content.Bytes), Content.PercentText(_content.Done, _content.Bytes));
            }
            else if (phase == ContentUpdater.Phase.Loading)
            {
                int total = _content.LoadTotal;
                _loading.Progress(total <= 0 ? 0 : _content.LoadedCount * 100 / total, Content.LoadText(_content.LoadedCount, total));
            }
            if (phase == _shown) return;
            _shown = phase;
            CloseDialog();
            // Khung tải hiện suốt màn splash (project đặt 03/12; game gốc ẩn khung lúc hỏi danh mục, chỉ còn nền), trừ lúc
            // có hộp hỏi tải hay hộp lỗi. Bước nạp (game gốc không có) có thanh: nạp các bộ ảnh màn trước bản đồ cần.
            _loading.Visible = phase != ContentUpdater.Phase.Ask && phase != ContentUpdater.Phase.Failed;
            switch (phase)
            {
                case ContentUpdater.Phase.Checking:
                    _loading.HideProgress();
                    _loading.Status = Content.CheckingData;
                    break;
                case ContentUpdater.Phase.Ask:
                    _dialog = UiKit.Ask(Root, Content.AskText(_content.Bytes, ContentUpdater.OnDevice == ContentUpdater.Saved.Ready || _content.Reused),
                        _content.Download, Application.Quit, Content.Download, Content.Refuse);
                    break;
                case ContentUpdater.Phase.Downloading:
                    _loading.Status = Content.Downloading;
                    _loading.Progress(0, Content.PercentText(0, _content.Bytes));
                    break;
                case ContentUpdater.Phase.Failed:
                    Debug.LogWarning($"SplashScreen: tải dữ liệu lỗi ({_content.FailedAt}): {_content.Error}");
                    _loading.HideProgress();
                    _dialog = UiKit.Ask(Root, FailText(), _content.Retry, Application.Quit, Content.Retry, Content.Quit);
                    break;
                case ContentUpdater.Phase.Loading:
                    _loading.Status = Content.LoadingData;
                    _loading.Progress(0, Content.LoadText(0, _content.LoadTotal));
                    break;
                case ContentUpdater.Phase.Ready:
                    _loading.HideProgress();
                    _loading.Visible = true;
                    _loading.Status = Spec.Checking;
                    _step = Step.Load;
                    break;
            }
        }

        /// <summary>Chữ hộp lỗi theo bước hỏng và dữ liệu trên máy (<c>sqd.e()</c>); lý do kỹ thuật chỉ ở log.</summary>
        string FailText()
        {
            switch (_content.FailedAt)
            {
                case ContentUpdater.FailStep.Check:
                    string code = Content.ErrorCode(_content.ErrorHttp, _content.Error);
                    return (ContentUpdater.OnDevice == ContentUpdater.Saved.Partial ? Content.Unfinished : Content.Unreachable) + code;
                case ContentUpdater.FailStep.Download:
                    return Content.DownloadFailed;
                default:
                    return Content.BootFailed;
            }
        }

        void CloseDialog()
        {
            if (_dialog != null) Object.Destroy(_dialog);
            _dialog = null;
        }

        void Connect()
        {
            NetSession net = App.Services.Network;
            if (net == null || net.State == Games.Core.Net.ConnectionState.Connected)
            {
                Done();
                return;
            }
            _loading.Status = Spec.Connecting;
            _connect = net.ConnectAsync();
            _step = Step.Connecting;
        }

        void Done()
        {
            _step = Step.Done;
            App.Show<LoginScreen>();
        }

        void Fail()
        {
            _step = Step.Failed;
            // Không hiện địa chỉ hay lý do kỹ thuật cho người chơi; lý do đã có trong log (NetSession.ConnectAsync).
            UiKit.Notice(Root, Spec.ConnectFailed, Spec.Retry, Connect);
        }
    }
}
