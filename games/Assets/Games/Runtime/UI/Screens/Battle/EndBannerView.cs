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
            _image = Bu.Sprite(parent, "End Banner", null, 0, 0, 0, 0);
            _image.enabled = false;
        }

        public void Move(float cx, float cy)
        {
            _cx = cx;
            _cy = cy;
            if (_tick >= 0) Present();
        }

        public bool Showing => _tick >= 0 && _tick < BattleEndBanner.Length;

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
            if (frame < 0 || Bu.Art == null) return;
            Sprite s = Bu.Art.Cell(_key, BattleEndSpec.Frames, 1, frame, 0);
            _image.sprite = s;
            _image.color = Color.white;
            if (s == null) return;
            float w = s.rect.width / BattleViewSpec.Open.EndDensity, h = s.rect.height / BattleViewSpec.Open.EndDensity;
            Bu.Box(_image.rectTransform, _cx - w / 2, _cy - h / 2, w, h);
        }
    }
}
