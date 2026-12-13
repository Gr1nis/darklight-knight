using UnityEngine;
using UnityEngine.InputSystem;

namespace DarklightKnight
{
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public float smoothSpeed = 8f;
        public float mouseLookOffset = 1.2f;

        private Camera _cam;
        private float _baseOrthoSize = 6.5f;
        private float _zoomDelta;
        private float _zoomDuration;
        private float _zoomElapsed;
        private bool _zoomActive;

        // Follow position stored independently of shake so Pause/HitStop never drift camera!
        private Vector3 _followPos;
        private bool _followInitialized;
        private float _shakeTimer;
        private float _shakeMagnitude;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                _baseOrthoSize = _cam.orthographicSize;
            }
            _followPos = transform.position;
            _followPos.z = -10f;
            _followInitialized = true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SnapTo(Vector3 pos)
        {
            _followPos = new Vector3(pos.x, pos.y, -10f);
            _followInitialized = true;
            transform.position = _followPos;
        }

        public void PulseZoom(float orthoDelta, float duration = 0.25f)
        {
            if (_cam == null) return;
            _zoomDelta = orthoDelta;
            _zoomDuration = Mathf.Max(0.05f, duration);
            _zoomElapsed = 0f;
            _zoomActive = true;
        }

        public void Shake(float magnitude, float duration)
        {
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (_zoomActive && _cam != null)
            {
                _zoomElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_zoomElapsed / _zoomDuration);
                if (t >= 1f)
                {
                    _cam.orthographicSize = _baseOrthoSize;
                    _zoomActive = false;
                }
                else
                {
                    float curve = t < 0.2f
                        ? Mathf.SmoothStep(0f, 1f, t / 0.2f)
                        : Mathf.Pow(1f - ((t - 0.2f) / 0.8f), 2f);
                    _cam.orthographicSize = Mathf.Max(2f, _baseOrthoSize + _zoomDelta * curve);
                }
            }

            if (target == null) return;
            if (!_followInitialized)
            {
                _followPos = new Vector3(transform.position.x, transform.position.y, -10f);
                _followInitialized = true;
            }

            // Freeze camera cleanly when game is paused (Time.timeScale == 0)
            if (Time.timeScale <= 0.001f)
            {
                transform.position = _followPos;
                return;
            }

            Vector3 desired = target.position;

            if (Mouse.current != null && _cam != null && !ModalManager.IsAnyOpen)
            {
                Vector2 mouseScreen = Mouse.current.position.ReadValue();
                Vector3 mouseWorld = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_followPos.z));
                Vector2 delta = (mouseWorld - target.position);
                if (delta.sqrMagnitude > 0.01f)
                {
                    desired += (Vector3)(Vector2.ClampMagnitude(delta * 0.2f, mouseLookOffset));
                }
            }

            desired.z = -10f;
            _followPos = Vector3.Lerp(_followPos, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                if (_shakeTimer <= 0f)
                {
                    _shakeTimer = 0f;
                    _shakeMagnitude = 0f;
                }
                else
                {
                    Vector2 rnd = Random.insideUnitCircle * _shakeMagnitude;
                    shakeOffset = new Vector3(rnd.x, rnd.y, 0f);
                }
            }

            transform.position = _followPos + shakeOffset;
        }
    }
}
