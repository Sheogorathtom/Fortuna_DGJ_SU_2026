using UnityEngine;
using UnityEngine.InputSystem;

namespace Fortuna.Game.Retro
{
    /// <summary>
    /// F9 включает и выключает ретро-фильтр (Intensity материала 0 ↔ исходное значение). Только вид.
    /// Создаётся сам при старте игры; значения материала в Play Mode можно крутить в Inspector.
    /// Полностью выключить эффект без кода: убрать Inscryption Retro из PC_Renderer / Mobile_Renderer.
    /// </summary>
    public sealed class RetroToggle : MonoBehaviour
    {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private Material _material;
        private float _savedIntensity = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var material = Resources.Load<Material>("Retro/InscryptionRetro");
            if (material == null) return;
            var go = new GameObject("RetroToggle") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<RetroToggle>()._material = material;
        }

        private void Start()
        {
            if (_material != null) _savedIntensity = Mathf.Max(0.0001f, _material.GetFloat(IntensityId));
        }

        private void Update()
        {
            if (_material == null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f9Key.wasPressedThisFrame) return;
            var current = _material.GetFloat(IntensityId);
            if (current > 0.0001f)
            {
                _savedIntensity = current;
                _material.SetFloat(IntensityId, 0f);
            }
            else _material.SetFloat(IntensityId, _savedIntensity);
        }

        private void OnDestroy()
        {
            // Материал — ассет: при выходе возвращаем включённое состояние, чтобы F9 не сохранил «выключено» в файл.
            if (_material != null && _material.GetFloat(IntensityId) <= 0.0001f) _material.SetFloat(IntensityId, _savedIntensity);
        }
    }
}
