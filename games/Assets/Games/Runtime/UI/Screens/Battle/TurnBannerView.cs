using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class TurnBannerView
    {
        readonly RectTransform _root;
        readonly Image _image;
        readonly Image _countLeft, _countRight;
        readonly NumberView _count;
        readonly CanvasGroup _group;
        readonly float _cx, _cy;
        int _kind, _duration, _ticks;

        public TurnBannerView(Transform parent, string name, float cx, float cy)
        {
            _cx = cx;
            _cy = cy;
            _root = Bu.Node(parent, name);
            _root.pivot = new Vector2(0.5f, 0.5f);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _image = Bu.Sprite(_root, "Image", null, 0, 0, 0, 0);
            _countLeft = Bu.Sprite(_root, "Con", null, 0, 0, 0, 0);
            _countRight = Bu.Sprite(_root, "Luot", null, 0, 0, 0, 0);
            _count = new NumberView(_root, "Count");
            Hide();
        }

        public int Kind => _kind;
        public int Ticks => _ticks;

        public void Show(int kind, int count = 0)
        {
            _kind = kind;
            _duration = BattleBanners.Duration(kind);
            _ticks = 0;
            _root.gameObject.SetActive(true);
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
            _root.gameObject.SetActive(false);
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
            float s = BattleBanners.Scale(_kind, t);
            _root.localScale = new Vector3(s, s, 1);
            _group.alpha = BattleBanners.Alpha(_kind, t, _duration);
            Bu.At(_root, _cx, _cy - BattleBanners.Shift(_kind, t) * BattleViewSpec.Open.BannerRise);
        }
    }
}
