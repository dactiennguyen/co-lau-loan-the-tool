using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Số đo bên trong hàng mã xác nhận của một màn (<see cref="CaptchaRowView"/>).</summary>
    readonly struct CaptchaRowGeo
    {
        /// <summary>Cỡ cả hàng.</summary>
        public readonly Vector2 Size;
        public readonly float PictureHeight, FramePad, Gap, RefreshWidth;
        /// <summary>Ảnh nhiều ký tự rộng quá chừng này thì thu nhỏ cả ảnh (giữ tỉ lệ) cho ô nhập còn chỗ; 0: không giới hạn.</summary>
        public readonly float MaxPictureWidth;

        public CaptchaRowGeo(Vector2 size, float pictureHeight, float framePad, float gap, float refreshWidth, float maxPictureWidth = 0)
        {
            Size = size;
            PictureHeight = pictureHeight;
            FramePad = framePad;
            Gap = gap;
            RefreshWidth = refreshWidth;
            MaxPictureWidth = maxPictureWidth;
        }
    }

    /// <summary>
    /// Hàng mã xác nhận dùng chung của màn Đăng ký và màn Đăng nhập: ô nhập lấp phần trái, ảnh trong khung ngay trái nút, nút đổi mã sát
    /// phải. Màn dựng ba phần bằng bộ ảnh của mình rồi giao cho lớp này giữ ảnh, mã đang hiện và xếp chỗ trong hàng; hàng ẩn tới khi có ảnh.
    /// </summary>
    sealed class CaptchaRowView
    {
        readonly CaptchaRowGeo _geo;
        readonly RectTransform _frame;
        readonly RawImage _picture;
        readonly string _screen;
        Texture2D _texture;

        /// <param name="screen">tên màn, cho dòng log khi ảnh không đọc được.</param>
        public CaptchaRowView(RectTransform row, InputField input, Image frame, Button refresh, CaptchaRowGeo geo, string screen)
        {
            Row = row;
            Input = input;
            Refresh = refresh;
            _geo = geo;
            _screen = screen;
            input.contentType = InputField.ContentType.Alphanumeric; // bàn phím chữ không dấu
            // Gõ phím, dán và chữ từ bàn phím điện thoại đều qua onValidateInput từng ký tự: chữ thường thành hoa ngay khi gõ.
            input.onValidateInput = (_, _, c) => Filter(c);
            // Ẩn ô nhập riêng của bàn phím điện thoại (ô đó hiện đúng chữ người gõ, có cả chữ thường): người chơi nhìn ô của game.
            input.shouldHideMobileInput = true;
            frame.raycastTarget = false;
            _frame = frame.rectTransform;
            _picture = UiKit.Node("Image", _frame).gameObject.AddComponent<RawImage>();
            UiKit.Stretch(_picture.rectTransform);
            _picture.rectTransform.offsetMin = new Vector2(geo.FramePad, geo.FramePad);
            _picture.rectTransform.offsetMax = -new Vector2(geo.FramePad, geo.FramePad);
            _picture.raycastTarget = false;
            UiKit.Place((RectTransform)refresh.transform, new Rect(geo.Size.x - geo.RefreshWidth, 0, geo.RefreshWidth, geo.Size.y));
        }

        public RectTransform Row { get; }
        public InputField Input { get; }
        public Button Refresh { get; }

        /// <summary>Mã của ảnh đang hiện; 0 khi hàng ẩn.</summary>
        public uint Id { get; private set; }

        public bool Shown => Id != 0;

        /// <summary>Đáp án người chơi gõ, chữ hoa, chỉ còn chữ không dấu và số (<see cref="Normalize"/>).</summary>
        public string Answer => Normalize(Input.text);

        /// <summary>Mã chỉ có chữ in hoa và số: chữ thường đổi thành hoa, ký tự khác bỏ.</summary>
        public static char Filter(char c) =>
            c >= 'a' && c <= 'z' ? char.ToUpperInvariant(c) : (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ? c : '\0';

        /// <summary>Chuỗi mã như sau <see cref="Filter"/> từng chữ: chữ thường thành hoa, bỏ mọi ký tự khác chữ không dấu và số.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
            {
                char f = Filter(c);
                if (f != '\0') sb.Append(f);
            }
            return sb.ToString();
        }

        /// <summary>Ảnh mới thì thay ảnh và xoá ô nhập; null (hay mã 0) thì ẩn hàng.</summary>
        public void Show(CaptchaImage image)
        {
            bool shown = image != null && image.Shown;
            if (_texture != null)
            {
                Object.Destroy(_texture);
                _texture = null;
            }
            Id = shown ? image.Id : 0;
            Input.SetTextWithoutNotify("");
            Input.characterLimit = shown ? image.Length : 0;
            Row.gameObject.SetActive(shown);
            if (!shown)
            {
                _picture.texture = null;
                return;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Captcha", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            if (image.Png.Length == 0 || !texture.LoadImage(image.Png)) Debug.LogWarning($"{_screen}: ảnh mã xác nhận không đọc được");
            _texture = texture;
            _picture.texture = texture;
            Lay(texture.width > 2 ? (float)texture.width / texture.height : 0);
        }

        /// <summary>Ảnh rộng theo tỉ lệ ảnh (0: ảnh hỏng thì khung vuông), ô nhập lấp phần còn lại.</summary>
        void Lay(float aspect)
        {
            float pictureH = _geo.PictureHeight;
            float pictureW = aspect > 0 ? pictureH * aspect : pictureH;
            if (_geo.MaxPictureWidth > 0 && pictureW > _geo.MaxPictureWidth)
            {
                pictureH *= _geo.MaxPictureWidth / pictureW;
                pictureW = _geo.MaxPictureWidth;
            }
            float frameW = pictureW + 2 * _geo.FramePad, frameH = pictureH + 2 * _geo.FramePad;
            float frameX = _geo.Size.x - _geo.RefreshWidth - _geo.Gap - frameW;
            UiKit.Place(_frame, new Rect(frameX, (_geo.Size.y - frameH) / 2, frameW, frameH));
            UiKit.Place((RectTransform)Input.transform, new Rect(0, 0, frameX - _geo.Gap, _geo.Size.y));
        }
    }
}
