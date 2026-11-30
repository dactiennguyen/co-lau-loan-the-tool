using System;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public static class GameClock
    {
        static bool frozen;
        static double frozenSeconds;
        static long frozenUtcMs;

        public static bool Frozen => frozen;

        public static void Freeze(double seconds, long utcMs = AppSpec.Freeze.UtcMs)
        {
            frozen = true;
            frozenSeconds = seconds;
            frozenUtcMs = utcMs;
        }

        public static void Unfreeze() => frozen = false;

        public static float Time => frozen ? (float)frozenSeconds : UnityEngine.Time.time;

        public static float UnscaledTime => frozen ? (float)frozenSeconds : UnityEngine.Time.unscaledTime;

        public static double UnscaledTimeAsDouble => frozen ? frozenSeconds : UnityEngine.Time.unscaledTimeAsDouble;

        public static float WallTime => UnityEngine.Time.unscaledTime;

        public static float DeltaTime => UnityEngine.Time.deltaTime;

        public static float UnscaledDeltaTime => UnityEngine.Time.unscaledDeltaTime;

        public static float FpsDeltaTime => frozen ? AppSpec.Freeze.FrameSeconds : UnityEngine.Time.unscaledDeltaTime;

        public static float FpsSmoothDeltaTime => frozen ? AppSpec.Freeze.FrameSeconds : UnityEngine.Time.smoothDeltaTime;

        public static int FrameCount => UnityEngine.Time.frameCount;

        public static long UtcNowMs => frozen ? frozenUtcMs : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static DateTime LocalNow => frozen ? DateTimeOffset.FromUnixTimeMilliseconds(frozenUtcMs).LocalDateTime : DateTime.Now;
    }
}
