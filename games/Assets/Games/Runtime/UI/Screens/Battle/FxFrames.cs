using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class FxFrames
    {
        readonly RectTransform _root;
        readonly List<RawImage> _pool = new List<RawImage>();
        readonly FxSheet _sheet;
        readonly Texture2D _texture;
        readonly int _divisor;
        int _used;

        public FxFrames(Transform parent, string name, FxSheet sheet, Texture2D texture, int divisor)
        {
            _root = UiKit.Node(parent, name);
            _sheet = sheet;
            _texture = texture;
            _divisor = divisor;
        }

        public RectTransform Root => _root;

        public static (float x, float y, float w, float h) Box(FxFrame f, float x, float y, int clip, int anchor, int divisor)
        {
            float w = clip > 0 ? clip : f.Width / (float)divisor, h = f.Height / (float)divisor;
            if ((anchor & FxAction.HCenter) != 0) x -= w / 2;
            else if ((anchor & FxAction.Right) != 0) x -= w;
            if ((anchor & FxAction.VCenter) != 0) y -= h / 2;
            else if ((anchor & FxAction.Bottom) != 0) y -= h;
            return (x, y, w, h);
        }

        public void Begin()
        {
            _root.gameObject.SetActive(true);
            _used = 0;
        }

        public void Draw(int frame, float x, float y, int clip, bool flip, int anchor)
        {
            if (_sheet == null || _texture == null || frame < 0 || frame >= _sheet.Frames.Length) return;
            FxFrame f = _sheet.Frames[frame];
            (float left, float top, float w, float h) = Box(f, x, y, clip, anchor, _divisor);
            float srcW = clip > 0 ? clip * _divisor : f.Width;
            float u = f.X / (float)_texture.width, v = 1 - (f.Y + f.Height) / (float)_texture.height;
            float uw = srcW / _texture.width, vh = f.Height / (float)_texture.height;
            RawImage img = Next();
            img.uvRect = flip ? new Rect(u + uw, v, -uw, vh) : new Rect(u, v, uw, vh);
            img.rectTransform.sizeDelta = new Vector2(w, h) * HudStageSpec.Scale;
            img.rectTransform.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }

        public void End()
        {
            for (int i = _used; i < _pool.Count; i++) _pool[i].enabled = false;
        }

        public void Hide() => _root.gameObject.SetActive(false);

        RawImage Next()
        {
            if (_used == _pool.Count)
            {
                RawImage img = new GameObject("Piece", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(_root, false);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0, 1);
                img.texture = _texture;
                img.raycastTarget = false;
                _pool.Add(img);
            }
            RawImage i = _pool[_used++];
            i.enabled = true;
            return i;
        }
    }
}
