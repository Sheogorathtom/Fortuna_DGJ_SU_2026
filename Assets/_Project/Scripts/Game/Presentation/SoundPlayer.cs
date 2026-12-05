using System.Collections.Generic;
using Fortuna.Game.Config;
using UnityEngine;

namespace Fortuna.Game.Presentation
{
    /// <summary>
    /// Проигрывает клипы из <see cref="SoundConfig"/>. Эффекты и музыка — разные источники, громкости — из конфига.
    /// Случайный клип из списка, одинаковый подряд не повторяется. Пустой конфиг или клип — тихо ничего не делает.
    /// </summary>
    public sealed class SoundPlayer
    {
        private readonly SoundConfig _config;
        private readonly AudioSource _effects;
        private readonly AudioSource _music;
        private readonly Dictionary<AudioClip[], int> _last = new Dictionary<AudioClip[], int>();

        public SoundPlayer(SoundConfig config, Transform parent)
        {
            _config = config;
            // Без AudioListener Unity ничего не воспроизводит: страховка, если у камеры сцены его нет.
            if (Object.FindFirstObjectByType<AudioListener>() == null && Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();
            var root = new GameObject("Sound");
            root.transform.SetParent(parent, false);
            _effects = root.AddComponent<AudioSource>();
            _effects.playOnAwake = false;
            _effects.spatialBlend = 0f;

            var musicGo = new GameObject("Music");
            musicGo.transform.SetParent(root.transform, false);
            _music = musicGo.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
        }

        public SoundConfig Config => _config;

        public void Play(AudioClip[] clips)
        {
            if (_config == null || _config.Mute || clips == null || clips.Length == 0) return;
            var clip = Next(clips);
            if (clip != null) _effects.PlayOneShot(clip, _config.EffectsVolume);
        }

        /// <summary>Фоновая музыка из конфига; без клипа ничего не играет.</summary>
        public void StartMusic()
        {
            if (_config == null || _config.Mute || _config.Music == null) return;
            _music.clip = _config.Music;
            _music.volume = _config.MusicVolume;
            _music.Play();
        }

        private AudioClip Next(AudioClip[] clips)
        {
            int count = clips.Length;
            int index = count == 1 ? 0 : Random.Range(0, count);
            if (count > 1 && _last.TryGetValue(clips, out var previous) && previous == index)
                index = (index + 1 + Random.Range(0, count - 1)) % count;
            _last[clips] = index;
            return clips[index];
        }
    }
}
