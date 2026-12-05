using Fortuna.Game.Config;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fortuna.Game.Presentation
{
    /// <summary>Звуки интерфейса: наведение и клик. Один общий источник на всю игру, конфиг — из VisualConfig.Sounds.</summary>
    public static class UiSounds
    {
        private static SoundConfig _config;
        private static AudioSource _source;

        public static void Use(SoundConfig config) => _config = config;

        public static void Hover() => Play(_config != null ? _config.UiHover : null);
        public static void Click() => Play(_config != null ? _config.UiClick : null);

        public static void PanelOpen() => Play(_config != null ? _config.PanelOpen : null);
        public static void PanelClose() => Play(_config != null ? _config.PanelClose : null);
        public static void CardPreview() => Play(_config != null ? _config.CardPreview : null);

        private static void Play(AudioClip[] clips)
        {
            if (_config == null || _config.Mute || clips == null || clips.Length == 0) return;
            if (_source == null)
            {
                var go = new GameObject("UiSound") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) _source.PlayOneShot(clip, _config.EffectsVolume);
        }
    }

    /// <summary>Вешается на кнопки: звук при наведении и при клике (если кнопка активна).</summary>
    public sealed class UiButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        /// <summary>false — у кнопки свой звук действия (ставка, пас): клик не дублируется.</summary>
        public bool PlayClick = true;

        private bool Active
        {
            get
            {
                var selectable = GetComponent<Selectable>();
                return selectable == null || selectable.IsInteractable();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Active) UiSounds.Hover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (PlayClick && Active) UiSounds.Click();
        }
    }
}
