using Games.Core.Battle.Presentation;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>Âm thanh trận: chọn tiếng và giọng qua <see cref="SoundMixer"/>, phát bằng AudioSource gắn vào camera chính.</summary>
    static class BattleSound
    {
        static readonly SoundMixer Mixer = new SoundMixer();
        static readonly AudioSource[] Voices = new AudioSource[SoundSpec.Voices];

        /// <summary>Đang tua các lượt dồn (<see cref="BattleController.CatchUp"/>): không phát tiếng nào.</summary>
        public static bool Quiet;

        // docs/app/battle-fighters.md#âm-thanh
        public static void Play(string key)
        {
            if (Quiet) return;
            BattleArt art = BattleArt.Load();
            System.Collections.Generic.List<AudioClip> clips = art != null ? art.Sounds(key) : null;
            if (clips == null || clips.Count == 0 || Application.isBatchMode) return;
            float level = HudPrefs.EffectsLevel;
            if (level <= 0) return;
            long now = (long)(Time.realtimeSinceStartupAsDouble * 1000);
            AudioClip Clip(int i) => clips[Mathf.Min(i, clips.Count - 1)];
            if (!Mixer.Play(key, clips.Count, now, i => SoundMixer.LengthMs(Clip(i).samples, Clip(i).channels), () => Random.value, out SoundShot shot)) return;
            AudioSource src = Voice(shot.Voice);
            if (src == null) return;
            src.clip = Clip(shot.Variant);
            src.volume = shot.Volume * level;
            src.pitch = shot.Pitch;
            src.panStereo = SoundSpec.Pan;
            src.Play();
        }

        static AudioSource Voice(int i)
        {
            if (Voices[i] != null) return Voices[i];
            Camera cam = Camera.main;
            if (cam == null) return null;
            AudioSource src = cam.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            return Voices[i] = src;
        }
    }
}
