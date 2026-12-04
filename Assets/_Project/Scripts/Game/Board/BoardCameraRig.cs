using UnityEngine;

namespace Fortuna.Game.Board
{
    /// <summary>
    /// Неподвижная перспективная камера под углом сверху (55° по умолчанию: чуть круче 45°, по уточнению пользователя).
    /// Сама подбирает дистанцию так, чтобы доска влезла при любом соотношении сторон экрана.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCameraRig : MonoBehaviour
    {
        [Range(20f, 90f)] public float Pitch = 55f;
        [Tooltip("Запас вокруг доски (1 = впритык).")]
        [Min(1f)] public float Margin = 1.35f;
        [Tooltip("Сдвиг точки взгляда (в клетках) — освобождает место под HUD.")]
        public Vector3 TargetOffset = new Vector3(0f, 0.3f, -1.8f);

        private BoardView _board;
        private Camera _camera;
        private float _lastAspect;

        public void Bind(BoardView board)
        {
            _board = board;
            _camera = GetComponent<Camera>();
            Fit();
        }

        private void LateUpdate()
        {
            if (_board != null && !Mathf.Approximately(_camera.aspect, _lastAspect)) Fit();
        }

        public void Fit()
        {
            if (_board == null) return;
            _lastAspect = _camera.aspect;

            var size = _board.WorldSize;
            float vFov = _camera.fieldOfView * Mathf.Deg2Rad;
            float hFov = 2f * Mathf.Atan(Mathf.Tan(vFov / 2f) * _camera.aspect);
            float pitch = Pitch * Mathf.Deg2Rad;

            // Ширина доски по горизонтали экрана, глубина доски — проекция на вертикаль.
            float distanceForWidth = size.x * 0.5f / Mathf.Tan(hFov / 2f);
            float distanceForDepth = size.y * Mathf.Sin(pitch) * 0.5f / Mathf.Tan(vFov / 2f);
            float distance = Mathf.Max(distanceForWidth, distanceForDepth) * Margin;

            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            var target = _board.Center + TargetOffset * _board.CellSize;
            transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }
    }
}
