using System;
using Games.Core.Battle;
using Games.Core.Specs;
using UnityEngine;
using W = Games.Core.Specs.SkillFxSpec.Sword;
using X = Games.Core.Specs.SkillFxSpec;

namespace Games.UI.Screens
{
    sealed class SwordEffect : ISkillFx
    {
        readonly LegacyImages _slash;
        readonly string _image;
        readonly int _x, _y;
        int _tick;

        public bool Running { get; private set; } = true;

        public SwordEffect(Transform parent, Transform bursts, SkillSword s, EffectsLayer effects, System.Random rng)
        {
            int burst = s.Burst < 0 || s.Burst > 2 ? 0 : s.Burst;
            _image = (W.SlashImage + burst).ToString();
            _x = s.SlashX;
            _y = s.SlashY;
            _slash = new LegacyImages(parent, "Slash " + _image);
            int sheet = BattleBoardSpec.Fire.Sheets[burst];
            for (int k = 0; k < W.Rows; k++)
            {
                int y = s.Y + W.RowFirst - W.RowStep * k;
                foreach (int side in new[] { -1, 1 })
                {
                    int x = s.X + side * W.Spread + Signed(rng) % W.JitterX;
                    effects.Explode(sheet, x, y + Signed(rng) % W.JitterY, SkillScriptSpec.Sword.HitDelay + W.Wait + rng.Next(W.WaitRandom), bursts);
                }
            }
        }

        static int Signed(System.Random rng) => rng.Next(int.MinValue, int.MaxValue);

        public void Step()
        {
            if (!Running) return;
            if (_tick >= W.SlashTicks.Length - 1) Running = false;
            _tick++;
        }

        public void Present()
        {
            _slash.Begin();
            if (Running)
            {
                int[] f = W.SlashFrames[W.SlashTicks[Math.Min(_tick, W.SlashTicks.Length - 1)]];
                int left = _x - W.SlashW / 2, top = _y - W.SlashH;
                _slash.Draw(_image, new Rect(f[0], f[1], f[2], f[3]), 0, left + f[4], top + f[5], X.AnchorTopLeft);
            }
            _slash.End();
        }

        public void Destroy() => UnityEngine.Object.Destroy(_slash.Root.gameObject);
    }
}
