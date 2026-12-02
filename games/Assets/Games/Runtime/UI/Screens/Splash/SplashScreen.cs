using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.SplashSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Màn tải (game gốc: <c>com.d.sqa</c>, docs/app/loading-screen.md): nền như màn Đăng nhập, giữa màn khung tải
    /// <see cref="UiLoadingBox"/> có chữ trạng thái.
    /// <list type="number">
    /// <item>Hiện màn rồi chờ 0,5 s mới bắt đầu (<see cref="Spec.StartDelay"/>, như <c>sqa.render</c>).</item>
    /// <item>Lần đầu: "Đang kiểm tra phiên bản...", nạp ảnh và bảng vật phẩm trên máy. Game gốc kiểm tra phiên bản và tải
    /// dữ liệu mới qua CDN ở đây; bản làm lại chưa có (làm sau).</item>
    /// <item>Chế độ Online: "Đang kết nối máy chủ...", nối server game (project đặt 02/12, game gốc nối ở màn Đăng nhập).
    /// Không nối được thì hộp báo có nút Thử lại.</item>
    /// <item>Xong thì sang màn Đăng nhập ngay. Đăng xuất, mất kết nối, đổi chế độ cũng quay lại đây để nối lại (bỏ phần
    /// nạp).</item>
    /// </list>
    /// </summary>
    public sealed class SplashScreen : UiScreen
    {
        enum Step { Wait, Load, Connecting, Failed, Done }

        UiLoadingBox _loading;
        Step _step;
        float _shownAt;
        static bool _loaded; // chỉ nạp và hiện "Đang kiểm tra phiên bản..." lần đầu
        Task<bool> _connect;

        protected override void Build(RectTransform root)
        {
            // Cùng nền với màn Đăng nhập (AuthArtwork.Chrome: LoginArt.background phủ kín màn).
            LoginArt art = LoginArt.Load();
            Sprite bg = art != null ? art.background : null;
            Image background = UiKit.Image("Background", root, bg != null ? Color.white : Color.black, bg);
            UiKit.Stretch(background.rectTransform);
            background.raycastTarget = false;
            _loading = UiLoadingBox.Build(root);
        }

        public override void OnShow()
        {
            _connect = null;
            _step = Step.Wait;
            _shownAt = GameClock.UnscaledTime;
            _loading.Status = _loaded && App.Services.Network != null ? Spec.Connecting : Spec.Checking;
        }

        protected override void Update()
        {
            switch (_step)
            {
                case Step.Wait:
                    if (GameClock.UnscaledTime - _shownAt >= Spec.StartDelay) _step = Step.Load;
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
            UiKit.Notice(Root, "", Spec.ConnectFailed, Spec.Retry, Connect);
        }
    }
}
