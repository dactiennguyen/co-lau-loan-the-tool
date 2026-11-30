using System;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public static class GameClock
    {
        static bool _frozen;
        static double _frozenSeconds;
        static long _frozenUtcMs;

        public static bool Frozen => _frozen;

        public static void Freeze(double seconds, long utcMs = AppSpec.Freeze.UtcMs)
        {
            _frozen = true;
            _frozenSeconds = seconds;
            _frozenUtcMs = utcMs;
        }

        public static void Unfreeze() => _frozen = false;

        public static float Time => _frozen ? (float)_frozenSeconds : UnityEngine.Time.time;

        public static float UnscaledTime => _frozen ? (float)_frozenSeconds : UnityEngine.Time.unscaledTime;

        public static double UnscaledTimeAsDouble => _frozen ? _frozenSeconds : UnityEngine.Time.unscaledTimeAsDouble;

        public static float WallTime => UnityEngine.Time.unscaledTime;

        public static float DeltaTime => UnityEngine.Time.deltaTime;

        public static float UnscaledDeltaTime => UnityEngine.Time.unscaledDeltaTime;

        public static float FpsDeltaTime => _frozen ? AppSpec.Freeze.FrameSeconds : UnityEngine.Time.unscaledDeltaTime;

        public static float FpsSmoothDeltaTime => _frozen ? AppSpec.Freeze.FrameSeconds : UnityEngine.Time.smoothDeltaTime;

        public static int FrameCount => UnityEngine.Time.frameCount;

        public static long UtcNowMs => _frozen ? _frozenUtcMs : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static DateTime LocalNow => _frozen ? DateTimeOffset.FromUnixTimeMilliseconds(_frozenUtcMs).LocalDateTime : DateTime.Now;
    }
}
