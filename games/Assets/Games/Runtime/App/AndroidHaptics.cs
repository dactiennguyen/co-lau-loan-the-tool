#if UNITY_ANDROID
using UnityEngine;
using V = Games.Core.Specs.BattleFighterSpec.Haptics;

namespace Games
{
    // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
    static class AndroidHaptics
    {
        static bool _ready, _vibrator, _haptics;
        static int _sdk;
        static AndroidJavaObject _device;

        public static void Vibrate(int ms, int amplitude, bool fallback)
        {
            Init();
            if (!_haptics)
            {
                if (fallback) Vibrate(ms);
                return;
            }
            if (_sdk >= V.OneShotSdk) _device.Call("vibrate", OneShot(ms, Mathf.Clamp(amplitude, V.MinAmplitude, V.MaxAmplitude)));
        }

        static void Vibrate(int ms)
        {
            if (!_vibrator) return;
            if (_sdk >= V.OneShotSdk) _device.Call("vibrate", OneShot(ms, V.DefaultAmplitude));
            else _device.Call("vibrate", (long)ms);
        }

        static AndroidJavaObject OneShot(int ms, int amplitude)
        {
            using var effect = new AndroidJavaClass("android.os.VibrationEffect");
            return effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amplitude);
        }

        static void Init()
        {
            if (_ready) return;
            _ready = true;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (_sdk >= V.ManagerSdk)
            {
                using AndroidJavaObject manager = activity.Call<AndroidJavaObject>("getSystemService", V.Manager);
                _device = manager?.Call<AndroidJavaObject>("getDefaultVibrator");
            }
            else _device = activity.Call<AndroidJavaObject>("getSystemService", V.Vibrator);
            if (_device == null || !_device.Call<bool>("hasVibrator")) return;
            _vibrator = true;
            _haptics = _sdk >= V.AmplitudeSdk && _device.Call<bool>("hasAmplitudeControl");
        }
    }
}
#endif
