using UnityEngine;

namespace DarklightKnight
{
    // Keep every source pixel the same size, including in resizable Game views.
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class CryptPreviewCamera : MonoBehaviour
    {
        private Camera _camera;

        private void OnEnable() => _camera = GetComponent<Camera>();

        private void LateUpdate()
        {
            if (!_camera || _camera.pixelHeight == 0 || _camera.pixelWidth == 0) return;
            float fit = Mathf.Min(_camera.pixelWidth / 384f, _camera.pixelHeight / 224f);
            float scale = fit < 1f ? fit : Mathf.Floor(fit);
            float size = _camera.pixelHeight / (2f * 32f * scale);
            if (!Mathf.Approximately(size, _camera.orthographicSize))
                _camera.orthographicSize = size;
        }
    }
}
