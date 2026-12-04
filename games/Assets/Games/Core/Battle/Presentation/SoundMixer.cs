using System;
using System.Collections.Generic;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-fighters.md#âm-thanh
    public readonly struct SoundShot
    {
        public readonly int Variant, Voice;
        public readonly float Volume, Pitch;

        public SoundShot(int variant, int voice, float volume, float pitch)
        {
            Variant = variant;
            Voice = voice;
            Volume = volume;
            Pitch = pitch;
        }
    }

    public sealed class SoundMixer
    {
        sealed class Entry
        {
            public int Last = SoundSpec.NoVariant;
            public long Time;
            public bool Played;
        }

        readonly Dictionary<string, Entry> _keys = new Dictionary<string, Entry>();
        readonly long[] _voices = new long[SoundSpec.Voices];
        readonly bool[] _busy = new bool[SoundSpec.Voices];

        public static int Variants(string key, int clips) => SoundSpec.Volumes.TryGetValue(key, out IReadOnlyList<float> v) ? v.Count : Math.Max(1, clips);

        public static float Volume(string key, int variant) =>
            SoundSpec.Volumes.TryGetValue(key, out IReadOnlyList<float> v) && variant < v.Count ? v[variant] * SoundSpec.Master / SoundSpec.Percent : 1f * SoundSpec.Master / SoundSpec.Percent;

        public static int LengthMs(int samples, int channels)
        {
            int ms = (int)((long)samples * channels * SoundSpec.BytesPerSample * 1000 / SoundSpec.BytesPerSecond);
            return ms > 0 ? ms : SoundSpec.EmptyMs;
        }

        public static long EndAt(long now, int lengthMs, float pitch) => now + (int)(lengthMs / pitch);

        public static int Variant(int n, int last, float r)
        {
            if (n <= 1) return 0;
            if (last < 0 || last >= n) return Math.Min((int)(r * n), n - 1);
            int i = Math.Min((int)(r * (n - 1)), n - 2);
            return i >= last ? i + 1 : i;
        }

        public bool Play(string key, int clips, long now, Func<int, int> lengthMs, Func<float> random, out SoundShot shot)
        {
            shot = default;
            if (!_keys.TryGetValue(key, out Entry e)) _keys[key] = e = new Entry();
            if (e.Played && now - e.Time < SoundSpec.GapMs) return false;
            int voice = -1;
            for (int i = 0; i < _voices.Length && voice < 0; i++)
                if (!_busy[i] || _voices[i] <= now) voice = i;
            if (voice < 0) return false;
            int n = Variants(key, clips);
            int variant = Variant(n, e.Last, random());
            float pitch = n > 1 ? 1 - SoundSpec.PitchSpread + 2 * SoundSpec.PitchSpread * random() : 1;
            shot = new SoundShot(variant, voice, Volume(key, variant), pitch);
            e.Last = variant;
            e.Time = now;
            e.Played = true;
            _voices[voice] = EndAt(now, lengthMs(variant), pitch);
            _busy[voice] = true;
            return true;
        }
    }
}
