using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class EndBannerView
    {
        readonly Image _image;
        float _cx, _cy;
        string _key;
        int _tick = -1;

        public EndBannerView(Transform parent, float cx, float cy)
        {
            _cx = cx;
            _cy = cy;
            _image = BattleUi.Sprite(parent, "End Banner", null, 0, 0, 0, 0);
            _image.enabled = false;
        }

        public void Move(float cx, float cy)
        {
            _cx = cx;
            _cy = cy;
            if (_tick >= 0) Present();
        }

        public bool Showing => _tick >= 0 && _tick < BattleEndBanner.Length;

        public int Frame => BattleEndBanner.Frame(_tick);

        public (int x, int y, int w, int h) Box { get; private set; }

        public void Show(bool won)
        {
            _key = won ? BattleViewSpec.Win : BattleViewSpec.Lose;
            _tick = 0;
            Present();
        }

        public void Step()
        {
            if (_tick >= 0) _tick++;
        }

        public void Present()
        {
            int frame = BattleEndBanner.Frame(_tick);
            _image.enabled = frame >= 0;
            if (frame < 0 || BattleUi.Art == null) return;
            Sprite s = BattleUi.Art.Cell(_key, BattleEndSpec.Frames, 1, frame, 0);
            _image.sprite = s;
            _image.color = Color.white;
            if (s == null) return;
            int w = Mathf.RoundToInt(s.rect.width / BattleViewSpec.Open.EndDensity), h = Mathf.RoundToInt(s.rect.height / BattleViewSpec.Open.EndDensity);
            (int x, int y) = BattleGeometry.BannerTopLeft(Mathf.RoundToInt(_cx), Mathf.RoundToInt(_cy), w, h);
            Box = (x, y, w, h);
            BattleUi.Box(_image.rectTransform, x, y, w, h);
        }
    }
}
