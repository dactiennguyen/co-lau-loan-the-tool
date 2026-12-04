using Games.Core.Sound;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games
{
    // docs/app/sound-settings.md
    /// <summary>
    /// Nhạc nền theo màn đang mở (<see cref="TrackFor"/>): đổi màn thì bài cũ nhỏ dần rồi bài mới to dần
    /// (<see cref="SoundLevels.FadeSeconds"/>). Âm lượng đọc lại từ Cài đặt mỗi <see cref="SoundLevels.LevelPollSeconds"/> giây (<see cref="HudPrefs.MusicLevel"/>), nên
    /// tích "Nhạc nền", "Bật âm thanh" hay đổi "Âm lượng" có hiệu lực ngay; về 0 thì tạm dừng bài, bật lại chạy tiếp chỗ cũ.
    /// Bài lấy từ <see cref="MapExtraArt"/> (Resources, trong bản cài) theo khoá <c>music_title</c>, <c>music_map</c>, <c>music_battle</c>.
    /// </summary>
    public sealed class GameMusic
    {
        readonly GameObject _host;
        AudioSource _source;
        MusicTrack _wanted = MusicTrack.None, _playing = MusicTrack.None;
        float _fade, _level, _poll;

        public GameMusic(GameObject host) => _host = host;

        public MusicTrack Wanted => _wanted;

        public static MusicTrack TrackFor(UiScreen screen) =>
            screen is BattleScreen ? MusicTrack.Battle : screen is WorldScreen ? MusicTrack.Map : MusicTrack.Title;

        public static string Key(MusicTrack track) =>
            track == MusicTrack.Title ? "music_title" : track == MusicTrack.Map ? "music_map" : track == MusicTrack.Battle ? "music_battle" : null;

        public void Play(MusicTrack track) => _wanted = track;

        public void Tick(float dt)
        {
            if (Application.isBatchMode || _host == null) return;
            float step = dt / SoundLevels.FadeSeconds;
            if (_wanted != _playing)
            {
                _fade -= step;
                if (_fade <= 0 || _source == null || !_source.isPlaying) Switch();
            }
            else if (_fade < 1) _fade = Mathf.Min(1, _fade + step);
            if (_source == null || _source.clip == null) return;
            _poll -= dt;
            if (_poll <= 0)
            {
                _level = HudPrefs.MusicLevel;
                _poll = SoundLevels.LevelPollSeconds;
            }
            float level = _level;
            _source.volume = level * Mathf.Clamp01(_fade);
            if (level <= 0)
            {
                if (_source.isPlaying) _source.Pause();
            }
            else if (!_source.isPlaying) _source.UnPause();
        }

        void Switch()
        {
            _playing = _wanted;
            _fade = 0;
            string key = Key(_wanted);
            AudioClip clip = key != null && MapExtraArt.Load() is MapExtraArt art ? art.Sound(key) : null;
            if (_source == null)
            {
                _source = _host.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.loop = true;
                _source.spatialBlend = 0;
            }
            _source.Stop();
            _source.clip = clip;
            _source.volume = 0;
            if (clip != null) _source.Play();
        }
    }
}
