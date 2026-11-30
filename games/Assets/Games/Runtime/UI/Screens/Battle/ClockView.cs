using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class ClockView
    {
        readonly RectTransform _root, _digitsRoot;
        readonly NumberView _white, _red;
        bool _running;
        int _remaining;

        public ClockView(Transform parent, float cx, float cy)
        {
            _root = Bu.Node(parent, "Clock");
            Bu.Img(_root, "Plate", BattleViewSpec.Clock.Plate, -BattleClockSpec.PlateHalfW, -BattleClockSpec.PlateHalfH,
                BattleClockSpec.PlateW, BattleClockSpec.PlateH);
            _digitsRoot = Bu.Node(_root, "Digits");
            _digitsRoot.pivot = new Vector2(0.5f, 0.5f);
            float centerX = BattleClockSpec.DigitCenter - BattleClockSpec.PlateHalfW;
            _white = new NumberView(_digitsRoot, "White", BattleViewSpec.Clock.Digits, BattleClockSpec.DigitCount, 1);
            _red = new NumberView(_digitsRoot, "Red", BattleViewSpec.Clock.DigitsRed, BattleClockSpec.DigitCount, 1);
            _white.Show("0", 0, centerX, BattleClockSpec.DigitTop);
            _red.Show("0", 0, centerX, BattleClockSpec.DigitTop);
            Stop();
            Move(cx, cy);
        }

        public void Move(float cx, float cy) => Bu.At(_root, cx, cy);

        public bool Running => _running;

        public void Run(int remainingMs)
        {
            _running = true;
            _remaining = remainingMs;
            Present();
        }

        public void Stop()
        {
            _running = false;
            _white.Hide();
            _red.Hide();
        }

        public void Present()
        {
            if (!_running) return;
            bool red = BattleClock.Red(_remaining);
            string text = BattleClock.Seconds(_remaining).ToString();
            float centerX = BattleClockSpec.DigitCenter - BattleClockSpec.PlateHalfW;
            (red ? _red : _white).Show(text, 0, centerX, BattleClockSpec.DigitTop);
            (red ? _white : _red).Hide();
            float s = BattleClock.Scale(_remaining);
            _digitsRoot.localScale = new Vector3(s, s, 1);
        }
    }
}
