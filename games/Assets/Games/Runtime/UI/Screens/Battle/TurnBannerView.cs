using System.Collections.Generic;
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
        readonly List<Image> _columns = new List<Image>();
        readonly Image _image;
        readonly Image _countLeft, _countRight;
        readonly RectTransform _digits;
        readonly List<Image> _glyphs = new List<Image>();
        readonly CanvasGroup _group, _ink;
        float _cx, _cy, _notice = 1, _imageH, _bandHeight = BattleLayoutSpec.Banner.BandHeight;
        int _cell = (int)BattleLayoutSpec.Banner.Cell;
        int _side, _kind, _duration, _ticks;

        public TurnBannerView(Transform parent, string name)
        {
            _box = BattleUi.Node(parent, name);
            _group = _box.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _band = BattleUi.Node(_box, "Band");
            _root = BattleUi.Node(_box, "Image Root");
            _root.pivot = new Vector2(0.5f, 0.5f);
            _ink = _root.gameObject.AddComponent<CanvasGroup>();
            _ink.blocksRaycasts = false;
            _image = BattleUi.Sprite(_root, "Image", null, 0, 0, 0, 0);
            _countLeft = BattleUi.Sprite(_root, "Con", null, 0, 0, 0, 0);
            _countRight = BattleUi.Sprite(_root, "Luot", null, 0, 0, 0, 0);
            _digits = BattleUi.Node(_root, "Count");
            Hide();
        }

        public void Move(float cx, float cy, int cell, float notice, int boardSide)
        {
            _cx = cx;
            _cy = cy;
            _cell = cell;
            _notice = notice;
            _side = boardSide;
            if (_kind != BattleBannerSpec.None) Present(0);
        }

        public int Kind => _kind;
        public int Ticks => _ticks;

        public void Show(int kind, int count = 0, int side = 0)
        {
            _kind = kind;
            _duration = BattleBanners.Duration(kind);
            _ticks = 0;
            _box.gameObject.SetActive(true);
            _image.enabled = kind != BattleBannerSpec.Count;
            _countLeft.enabled = _countRight.enabled = kind == BattleBannerSpec.Count;
            _bandHeight = kind == BattleBannerSpec.Count ? BattleCountSpec.BandHeight : BattleLayoutSpec.Banner.BandHeight;
            _digits.gameObject.SetActive(kind == BattleBannerSpec.Count);
            if (kind == BattleBannerSpec.Count) ShowCount(count, side);
            else
            {
                string key = kind switch
                {
                    BattleBannerSpec.Mine => BattleViewSpec.TurnMine,
                    BattleBannerSpec.Theirs => BattleViewSpec.TurnTheirs,
                    BattleBannerSpec.NoMove => BattleViewSpec.NoMove,
                    _ => BattleViewSpec.Waiting,
                };
                Vector2 size = BattleUi.Art != null ? BattleUi.Art.Size(key) : Vector2.zero;
                Place(_image, key, -size.x / 2, -size.y / 2, size);
                _imageH = size.y;
            }
            Present(0);
        }

        // docs/app/battle-screen.md#còn-n-lượt
        void ShowCount(int count, int side)
        {
            bool red = side != 0;
            int row = red ? BattleNumberSpec.RowRed : BattleNumberSpec.RowGold;
            List<BattleBanners.CountPart> parts = BattleBanners.CountParts(count.ToString(), out float height);
            int n = 0;
            foreach (BattleBanners.CountPart p in parts)
            {
                var size = new Vector2(p.W, p.H);
                if (p.Glyph == BattleBanners.CountCon) Place(_countLeft, red ? BattleViewSpec.CountRed : BattleViewSpec.CountGold, p.X, p.Top, size);
                else if (p.Glyph == BattleBanners.CountLuot) Place(_countRight, red ? BattleViewSpec.TurnsRed : BattleViewSpec.TurnsGold, p.X, p.Top, size);
                else
                {
                    if (n >= _glyphs.Count) _glyphs.Add(BattleUi.Sprite(_digits, "Glyph", null, 0, 0, 0, 0));
                    Image g = _glyphs[n++];
                    g.enabled = true;
                    g.sprite = BattleUi.Art != null
                        ? BattleUi.Art.Region(BattleViewSpec.Numbers, new Rect(p.SrcX, row * BattleNumberSpec.GlyphH, p.SrcW, BattleNumberSpec.GlyphH))
                        : null;
                    g.color = g.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    BattleUi.Box(g.rectTransform, p.X, p.Top, p.W, p.H);
                }
            }
            for (int i = n; i < _glyphs.Count; i++) _glyphs[i].enabled = false;
            _imageH = height;
        }

        static void Place(Image img, string key, float x, float y, Vector2 size)
        {
            img.sprite = BattleUi.Art != null ? BattleUi.Art.Get(key) : null;
            img.color = img.sprite != null ? Color.white : HudColorSpec.MissingSprite;
            BattleUi.Box(img.rectTransform, x, y, size.x, size.y);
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
            float factor = BattleGeometry.BannerFactor(_kind, _cell) * _notice;
            float s = BattleBanners.Scale(_kind, t) * factor;
            _root.localScale = new Vector3(s, s, 1);
            float ink = BattleBanners.Alpha(_kind, t, _duration);
            _ink.alpha = ink;
            float cy = _cy - BattleBanners.Shift(_kind, t) * factor;
            BattleUi.At(_root, _cx, cy);
            float h = _bandHeight * _imageH * (_kind == BattleBannerSpec.Count ? factor : s);
            int top = BattleGeometry.Round(cy - h / 2), height = BattleGeometry.Round(h);
            List<(int x, int w, float alpha)> cols = BannerBand.Columns(BattleGeometry.Round(_cx - _side / 2f), _side, ink);
            while (_columns.Count < cols.Count) _columns.Add(BattleUi.Sprite(_band, "Column " + _columns.Count, null, 0, 0, 0, 0));
            for (int i = 0; i < _columns.Count; i++)
            {
                bool on = i < cols.Count && cols[i].w > 0;
                _columns[i].gameObject.SetActive(on);
                if (!on) continue;
                _columns[i].color = new Color(0, 0, 0, cols[i].alpha);
                BattleUi.Box(_columns[i].rectTransform, cols[i].x, top, cols[i].w, height);
            }
        }
    }
}
