using Games.Core.Net;
using Games.Core.Specs;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Tự động của chế độ Offline: trả lời gói Auto ngay trên máy theo luật của server (game-server/docs/rules/auto.md): cấp mở 10,
    /// <see cref="FreeMinutes"/> phút miễn phí, giờ chỉ trôi khi đang chạy. Không lưu qua lần chạy.
    /// </summary>
    public static class MockAuto
    {
        public const int Level = 10, FreeMinutes = 60;
        const long Minute = 60_000;

        static long _usedMs, _since = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Auto = Answer;

        static long Now => GameClock.UtcNowMs;

        static long FreeMs => FreeMinutes * Minute;

        public static void Reset()
        {
            _usedMs = 0;
            _since = -1;
        }

        static void Settle(long now)
        {
            if (_since < 0) return;
            _usedMs = System.Math.Min(FreeMs, _usedMs + System.Math.Max(0, now - _since));
            _since = -1;
        }

        static AutoStatus Status(int kind, int code, string text, long now)
        {
            long used = _since >= 0 ? System.Math.Min(FreeMs, _usedMs + now - _since) : _usedMs;
            return new AutoStatus
            {
                Kind = kind, Code = code, Text = text ?? "", Running = _since >= 0, LeftMs = FreeMs - used, FreeUsedMs = used, FreeMaxMs = FreeMs, Level = Level,
            };
        }

        public static AutoStatus Answer(byte[] payload, int level)
        {
            long now = Now;
            (int kind, System.Collections.Generic.List<int> mobs, int _) = AutoMessages.Read(payload);
            if (kind == AutoMessages.Open) return Status(kind, AutoMessages.Ok, "", now);
            Settle(now);
            if (kind != AutoMessages.Start) return Status(kind, AutoMessages.Ok, "", now);
            if (mobs.Count == 0) return Status(kind, 1, AutoFarmSpec.Text.PickMob, now);
            if (level < Level) return Status(kind, 2, AutoFarmSpec.Text.Level(Level), now);
            if (_usedMs >= FreeMs) return Status(kind, 3, AutoFarmSpec.Text.OutOfTime, now);
            _since = now;
            return Status(kind, AutoMessages.Ok, "", now);
        }
    }
}
