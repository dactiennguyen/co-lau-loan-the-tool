using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/map-swap.md
    /// <summary>
    /// Đổi cảnh bản đồ và đổi khu như game gốc (<see cref="MapSwap"/>): gói bản đồ tới thì tick sau màn đen, HUD ẩn; khung hình
    /// sau đó dựng cảnh mới và hiện HUD. Đổi khu: hộp "Vui lòng chờ..." không giờ từ lúc chọn khu tới khi server trả lời.
    /// </summary>
    sealed class WorldSwap
    {
        readonly MapSwap _swap = new MapSwap();
        Image _blank;
        bool _zoneBox;

        public WorldSwap(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        internal MapSwap State => _swap;

        /// <summary>Lớp đen giữa bản đồ và HUD (cảnh <c>sqiq.p</c> = null: chỉ còn màu xoá màn).</summary>
        internal void Build(RectTransform root)
        {
            _blank = UiKit.Image("SwapBlank", root, WorldScreenSpec.SwapBlank);
            UiKit.Stretch(_blank.rectTransform);
            _blank.gameObject.AddComponent<SafeAreaBleed>(); // che cả phần bản đồ dưới tai thỏ
            _blank.raycastTarget = true;
            _blank.gameObject.SetActive(false);
        }

        internal bool BlankShown => _blank != null && _blank.gameObject.activeSelf;

        internal void MapArrived() => _swap.Request();

        /// <summary>Đã gửi đổi khu: hộp Khu vực đã đóng, hiện hộp chờ (<c>com.f.sqa.z()</c> → <c>sqjk.a(Stage)</c>).</summary>
        internal void ZoneSent()
        {
            _swap.ZoneSent();
            UiWait.Show(Host.Root);
            _zoneBox = true;
        }

        internal void ZoneArrived()
        {
            if (_swap.ZoneArrived()) CloseBox();
        }

        internal void Noticed()
        {
            if (_swap.Noticed()) CloseBox();
        }

        /// <summary>Mỗi tick 40 ms, trước bước của nhân vật (<c>sqiq.e_</c> đổi cảnh thay cho tick của cảnh).</summary>
        internal void Tick()
        {
            if (_swap.Tick(Time.frameCount) != MapSwapStep.Blank) return;
            _blank.gameObject.SetActive(true);
            Host.BlankScene();
        }

        /// <summary>Mỗi khung hình: màn đen đã vẽ thì dựng cảnh mới.</summary>
        internal void Frame()
        {
            if (_swap.Frame(Time.frameCount) != MapSwapStep.Show) return;
            Host.ShowScene();
            _blank.gameObject.SetActive(false);
        }

        /// <summary>Rời màn hay bỏ bản đồ.</summary>
        internal void Drop()
        {
            bool blank = BlankShown;
            _swap.Reset();
            CloseBox();
            if (_blank != null) _blank.gameObject.SetActive(false);
            if (blank) Host.Hud?.SetSceneVisible(true);
        }

        void CloseBox()
        {
            if (!_zoneBox) return;
            _zoneBox = false;
            UiWait.Hide();
        }
    }
}
