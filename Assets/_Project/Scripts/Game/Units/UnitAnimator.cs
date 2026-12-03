using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Fortuna.Game.Units
{
    /// <summary>
    /// Проигрывает клипы напрямую через Playables — без AnimatorController.
    /// Все модели Kenney Mini Characters используют один скелет, поэтому клипы общие
    /// и новая модель подключается без настройки анимаций.
    /// </summary>
    public sealed class UnitAnimator : MonoBehaviour
    {
        private PlayableGraph _graph;
        private AnimationPlayableOutput _output;
        private AnimationClipPlayable _current;
        private AnimationClip _currentClip;
        private bool _loop;

        public void Init()
        {
            var animator = GetComponent<Animator>();
            if (animator == null) animator = gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            _graph = PlayableGraph.Create($"{name}.Animation");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _output = AnimationPlayableOutput.Create(_graph, "Animation", animator);
            _graph.Play();
        }

        /// <summary>Запускает клип с начала. Возвращает его длину (0, если клипа нет).</summary>
        public float Play(AnimationClip clip, bool loop)
        {
            if (clip == null || !_graph.IsValid()) return 0f;
            if (_current.IsValid()) _current.Destroy();

            _current = AnimationClipPlayable.Create(_graph, clip);
            _current.SetTime(0);
            _output.SetSourcePlayable(_current);
            _currentClip = clip;
            _loop = loop;
            return clip.length;
        }

        private void Update()
        {
            if (!_loop || !_current.IsValid() || _currentClip == null || _currentClip.length <= 0f) return;
            double time = _current.GetTime();
            if (time >= _currentClip.length) _current.SetTime(time % _currentClip.length);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
