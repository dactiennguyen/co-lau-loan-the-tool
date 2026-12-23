using Games.Core.Battle.Presentation;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class ClockView
    {
        readonly RectTransform _root, _digitsRoot, _plate;
        readonly NumberView _white, _red;
        bool _running;
        int _remaining, _seconds, _digitTop;

        public ClockView(Transform parent, float cx, float cy)
        {
            _root = UiKit.Node(parent, "Clock");
            _plate = UiKit.Img(_root, "Plate", UiArt.Battle, BattleViewSpec.Clock.Plate, BattleClockSpec.ArtX, BattleClockSpec.ArtY,
                BattleClockSpec.ArtW, BattleClockSpec.ArtH).rectTransform;
            _digitsRoot = UiKit.Node(_root, "Digits");
            _digitsRoot.pivot = new Vector2(0.5f, 0.5f);
            float centerX = BattleClockSpec.DigitCenter - BattleClockSpec.PlateHalfW;
            _white = new NumberView(_digitsRoot, "White", BattleViewSpec.Clock.Digits, BattleClockSpec.DigitCount, 1);
            _red = new NumberView(_digitsRoot, "Red", BattleViewSpec.Clock.DigitsRed, BattleClockSpec.DigitCount, 1);
            Move(cx, cy);
            _white.Show("0", 0, centerX, _digitTop);
            _red.Show("0", 0, centerX, _digitTop);
            Stop();
        }

        public void Move(float cx, float cy)
        {
            UiKit.At(_root, cx, cy);
            int y = Mathf.RoundToInt(cy);
            UiKit.Box(_plate, BattleClockSpec.DigitCenter - BattleClockSpec.PlateHalfW + BattleClockSpec.ArtX,
                BattleClock.PlateTop(y) - y + BattleClockSpec.CircleY + BattleClockSpec.ArtY, BattleClockSpec.ArtW, BattleClockSpec.ArtH);
            _digitTop = BattleClock.DigitTop(y) - y;
            if (_running) Present();
        }

        public bool Running => _running;

        public void Run(int remainingMs)
        {
            _running = true;
            _remaining = remainingMs;
            _seconds = BattleClock.Shown(remainingMs, _seconds);
            Present();
        }

        public void Stop()
        {
            _running = false;
            _white.Hide();
            _red.Hide();
            _root.localScale = Vector3.one;
        }

        public void Present()
        {
            if (!_running) return;
            bool red = BattleClock.RedSeconds(_seconds);
            string text = _seconds.ToString();
            float centerX = BattleClockSpec.DigitCenter - BattleClockSpec.PlateHalfW;
            (red ? _red : _white).Show(text, 0, centerX, _digitTop);
            (red ? _white : _red).Hide();
            float s = BattleClock.Scale(_remaining);
            _root.localScale = new Vector3(s, s, 1);
        }
    }
}
