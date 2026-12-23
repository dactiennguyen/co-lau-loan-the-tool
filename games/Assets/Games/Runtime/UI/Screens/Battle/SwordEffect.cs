using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using UnityEngine;
using SwordFx = Games.Core.Battle.Presentation.SkillFxSpec.Sword;

namespace Games.UI.Screens
{
    sealed class SwordEffect : ISkillFx
    {
        readonly LegacyImages _slash;
        readonly string _image;
        readonly int _x, _y;
        int _tick = -1;

        public bool Running { get; private set; } = true;

        public SwordEffect(Transform parent, Transform bursts, SkillSword s, EffectsLayer effects, System.Random rng)
        {
            int burst = s.Burst < 0 || s.Burst > 2 ? 0 : s.Burst;
            _image = (SwordFx.SlashImage + burst).ToString();
            _x = s.SlashX;
            _y = s.SlashY;
            _slash = new LegacyImages(parent, "Slash " + _image);
            int sheet = BattleBoardSpec.Fire.Sheets[burst];
            for (int k = 0; k < SwordFx.Rows; k++)
            {
                int y = s.Y + SwordFx.RowFirst - SwordFx.RowStep * k;
                foreach (int side in new[] { -1, 1 })
                {
                    int x = s.X + side * SwordFx.Spread + Signed(rng) % SwordFx.JitterX;
                    effects.Explode(sheet, x, y + Signed(rng) % SwordFx.JitterY, SwordFx.Wait + rng.Next(SwordFx.WaitRandom), bursts);
                }
            }
        }

        static int Signed(System.Random rng) => rng.Next(int.MinValue, int.MaxValue);

        public void Step()
        {
            if (!Running) return;
            if (_tick >= SwordFx.SlashTicks.Count - 1) Running = false;
            _tick++;
        }

        public void Present()
        {
            _slash.Begin();
            if (Running)
            {
                IReadOnlyList<int> f = SwordFx.SlashFrames[SwordFx.SlashTicks[Math.Min(Math.Max(_tick, 0), SwordFx.SlashTicks.Count - 1)]];
                int left = _x - SwordFx.SlashW / 2, top = _y - SwordFx.SlashH;
                _slash.Draw(_image, new Rect(f[0], f[1], f[2], f[3]), 0, left + f[4], top + f[5], SkillFxSpec.AnchorTopLeft);
            }
            _slash.End();
        }

        public void Destroy() => UnityEngine.Object.Destroy(_slash.Root.gameObject);
    }
}
