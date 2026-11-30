using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class FxView
    {
        readonly RectTransform _root;
        readonly List<RawImage> _pieces = new List<RawImage>();
        readonly FxSheet _sheet;
        readonly Texture2D _texture;
        readonly float _unit;
        FxAction _lastAction;
        int _lastStep;
        bool _lastFlip, _shown;

        public FxView(string name, Transform parent, FxSheet sheet, Texture2D texture, float unit)
        {
            _sheet = sheet;
            _texture = texture;
            _unit = unit;
            _root = UiKit.Node(name, parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.sizeDelta = Vector2.zero;
        }

        public RectTransform Root => _root;
        public FxSheet Sheet => _sheet;

        public void Show(FxAction action, int step, bool flip)
        {
            if (_shown && action == _lastAction && step == _lastStep && flip == _lastFlip) return;
            _shown = true;
            _lastAction = action;
            _lastStep = step;
            _lastFlip = flip;
            int used = 0;
            if (action != null && _texture != null && step >= 0 && step < action.Steps.Length)
            {
                foreach (FxPiece p in action.Steps[step])
                {
                    FxFrame f = _sheet.Frames[p.Frame];
                    if (f.Width == 0 || f.Height == 0) continue;
                    RawImage img = Piece(used++);
                    float u = f.X / (float)_texture.width, v = 1 - (f.Y + f.Height) / (float)_texture.height;
                    float uw = f.Width / (float)_texture.width, vh = f.Height / (float)_texture.height;
                    float x = p.Dx;
                    if (flip)
                    {
                        x = action.Width - p.Dx - f.Width;
                        img.uvRect = new Rect(u + uw, v, -uw, vh);
                    }
                    else img.uvRect = new Rect(u, v, uw, vh);
                    img.rectTransform.sizeDelta = new Vector2(f.Width, f.Height) * (FxViewSpec.PixelScale * _unit);
                    img.rectTransform.anchoredPosition = new Vector2(x, -p.Dy) * (FxViewSpec.PixelScale * _unit);
                }
            }
            for (int i = 0; i < _pieces.Count; i++) _pieces[i].enabled = i < used;
        }

        RawImage Piece(int i)
        {
            while (_pieces.Count <= i)
            {
                RawImage img = new GameObject("Piece", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(_root, false);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0, 1);
                img.texture = _texture;
                img.raycastTarget = false;
                _pieces.Add(img);
            }
            return _pieces[i];
        }

        public void Place(float x, float y) => _root.anchoredPosition = new Vector2(x, -y) * _unit;
    }
}
