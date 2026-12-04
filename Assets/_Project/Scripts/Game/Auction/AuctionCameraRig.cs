using UnityEngine;

namespace Fortuna.Game.Auction
{
    /// <summary>
    /// Камера над столом аукциона: почти сверху вниз (GDD §5), подбирает дистанцию так,
    /// чтобы стол влез по ширине при любом соотношении сторон.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class AuctionCameraRig : MonoBehaviour
    {
        [Tooltip("90 — строго сверху вниз; немного меньше — видны фигурки на картах.")]
        [Range(45f, 90f)] public float Pitch = 80f;
        [Tooltip("Ширина стола, которая должна влезть в кадр (единицы мира).")]
        [Min(1f)] public float FitWidth = 22.5f;
        [Tooltip("Точка взгляда на столе: Z сдвигает стол между верхними плашками и нижней панелью.")]
        public Vector3 Target = new Vector3(0f, 0f, -0.5f);

        private Camera _camera;
        private float _lastAspect;

        private void LateUpdate()
        {
            if (_camera != null && !Mathf.Approximately(_camera.aspect, _lastAspect)) Fit();
        }

        public void Fit()
        {
            _camera = GetComponent<Camera>();
            _lastAspect = _camera.aspect;
            float vFov = _camera.fieldOfView * Mathf.Deg2Rad;
            float hFov = 2f * Mathf.Atan(Mathf.Tan(vFov / 2f) * _camera.aspect);
            float distance = FitWidth * 0.5f / Mathf.Tan(hFov / 2f);
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            transform.SetPositionAndRotation(Target - rotation * Vector3.forward * distance, rotation);
        }
    }
}
