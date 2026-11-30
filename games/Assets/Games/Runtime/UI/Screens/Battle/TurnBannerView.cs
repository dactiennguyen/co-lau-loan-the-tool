using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class TurnBannerView
    {
        readonly RectTransform _box, _root, _band;
        readonly Image _bandLeft, _bandMid, _bandRight;
        readonly Image _image;
        readonly Image _countLeft, _countRight;
        readonly NumberView _count;
        readonly CanvasGroup _group;
        float _cx, _cy, _scale = 1, _imageH;
        int _side, _kind, _duration, _ticks;

        public TurnBannerView(Transform parent, string name)
        {
            _box = Bu.Node(parent, name);
            _group = _box.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _band = Bu.Node(_box, "Band");
            Color ink = new Color(0, 0, 0, BattleLayoutSpec.Banner.BandAlpha);
            _bandLeft = Bu.Sprite(_band, "Left", Fade(), 0, 0, 0, 0);
            _bandMid = Bu.Sprite(_band, "Mid", null, 0, 0, 0, 0);
            _bandRight = Bu.Sprite(_band, "Right", Fade(), 0, 0, 0, 0);
            _bandRight.rectTransform.localScale = new Vector3(-1, 1, 1);
            _bandRight.rectTransform.pivot = new Vector2(0.5f, 1);
            _bandLeft.color = _bandMid.color = _bandRight.color = ink;
            _root = Bu.Node(_box, "Image Root");
            _root.pivot = new Vector2(0.5f, 0.5f);
            _image = Bu.Sprite(_root, "Image", null, 0, 0, 0, 0);
            _countLeft = Bu.Sprite(_root, "Con", null, 0, 0, 0, 0);
            _countRight = Bu.Sprite(_root, "Luot", null, 0, 0, 0, 0);
            _count = new NumberView(_root, "Count");
            Hide();
        }

        static Sprite _fade;

        static Sprite Fade()
        {
            if (_fade != null) return _fade;
            const int n = 32;
            var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < n; i++) tex.SetPixel(i, 0, new Color(1, 1, 1, i / (n - 1f)));
            tex.Apply();
            return _fade = Sprite.Create(tex, new Rect(0, 0, n, 1), new Vector2(0.5f, 0.5f));
        }

        public void Move(float cx, float cy, float scale, int boardSide)
        {
            _cx = cx;
            _cy = cy;
            _scale = scale;
            _side = boardSide;
            if (_kind != BattleBannerSpec.None) Present(0);
        }

        public int Kind => _kind;
        public int Ticks => _ticks;

        public void Show(int kind, int count = 0)
        {
            _kind = kind;
            _duration = BattleBanners.Duration(kind);
            _ticks = 0;
            _box.gameObject.SetActive(true);
            _image.enabled = kind != BattleBannerSpec.Count;
            _countLeft.enabled = _countRight.enabled = kind == BattleBannerSpec.Count;
            if (kind == BattleBannerSpec.Count)
            {
                _count.Root.gameObject.SetActive(true);
                Vector2 left = Bu.Art != null ? Bu.Art.Size(BattleViewSpec.CountGold) : Vector2.zero;
                Vector2 right = Bu.Art != null ? Bu.Art.Size(BattleViewSpec.TurnsGold) : Vector2.zero;
                string text = count.ToString();
                float numW = BattleNumbers.Width(text);
                float total = left.x + numW + right.x;
                Place(_countLeft, BattleViewSpec.CountGold, -total / 2, -left.y / 2, left);
                _count.Show(text, BattleNumberSpec.RowGold, -total / 2 + left.x + numW / 2, -BattleNumberSpec.GlyphH / 2f);
                Place(_countRight, BattleViewSpec.TurnsGold, -total / 2 + left.x + numW, -right.y / 2, right);
                _imageH = Mathf.Max(left.y, right.y);
            }
            else
            {
                _count.Hide();
                string key = kind switch
                {
                    BattleBannerSpec.Mine => BattleViewSpec.TurnMine,
                    BattleBannerSpec.Theirs => BattleViewSpec.TurnTheirs,
                    BattleBannerSpec.NoMove => BattleViewSpec.NoMove,
                    _ => BattleViewSpec.Waiting,
                };
                Vector2 size = Bu.Art != null ? Bu.Art.Size(key) : Vector2.zero;
                Place(_image, key, -size.x / 2, -size.y / 2, size);
                _imageH = size.y;
            }
            Present(0);
        }

        static void Place(Image img, string key, float x, float y, Vector2 size)
        {
            img.sprite = Bu.Art != null ? Bu.Art.Get(key) : null;
            img.color = img.sprite != null ? Color.white : HudColorSpec.MissingSprite;
            Bu.Box(img.rectTransform, x, y, size.x, size.y);
        }

        public void Hide()
        {
            _kind = BattleBannerSpec.None;
            _box.gameObject.SetActive(false);
        }

        public void Step()
        {
            if (_kind == BattleBannerSpec.None) return;
            _ticks++;
            if (_duration >= 0 && _ticks >= _duration) Hide();
        }

        public void Present(float alpha)
        {
            if (_kind == BattleBannerSpec.None) return;
            float t = _ticks + alpha;
            float s = BattleBanners.Scale(_kind, t) * _scale;
            _root.localScale = new Vector3(s, s, 1);
            _group.alpha = BattleBanners.Alpha(_kind, t, _duration);
            float cy = _cy - BattleBanners.Shift(_kind, t) * BattleViewSpec.Open.BannerRise;
            Bu.At(_root, _cx, cy);
            float h = BattleLayoutSpec.Banner.BandHeight * _imageH * s, edge = Mathf.Min(BattleGeometry.BandEdge(_side), _side / 2f);
            float x = _cx - _side / 2f, top = cy - h / 2;
            Bu.Box(_bandLeft.rectTransform, x, top, edge, h);
            Bu.Box(_bandMid.rectTransform, x + edge, top, _side - 2 * edge, h);
            Bu.Box(_bandRight.rectTransform, x + _side - edge / 2, top, edge, h);
        }
    }
}
