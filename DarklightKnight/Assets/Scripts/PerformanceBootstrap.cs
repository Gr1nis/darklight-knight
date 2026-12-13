using UnityEngine;
using UnityEngine.InputSystem;

namespace DarklightKnight
{
    public static class PerformanceBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;

            if (PerformanceMonitor.Instance == null)
            {
                GameObject go = new GameObject("PerformanceMonitor");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<PerformanceMonitor>();
            }
        }
    }

    public class PerformanceMonitor : MonoBehaviour
    {
        public static PerformanceMonitor Instance { get; private set; }
        public static bool IsVisible => Instance != null && Instance._visible;

        public static void SetVisible(bool visible)
        {
            if (Instance != null)
            {
                Instance._visible = visible;
            }
        }

        private const float UpdateInterval = 0.25f;

        private bool _visible;
        private float _elapsed;
        private int _frameCount;
        private float _fps = 60f;

        private GUIStyle _pillStyle;
        private Texture2D _pillBg;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                _visible = !_visible;
            }

            _frameCount++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= UpdateInterval)
            {
                _fps = _frameCount / _elapsed;
                _frameCount = 0;
                _elapsed = 0f;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;

            EnsureStyle();

            string text = $"{Mathf.RoundToInt(_fps)} FPS | Pool P:{Projectile.PooledCount} L:{LightFlash.PooledCount}";
            const float width = 220f;
            const float height = 24f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, 8f, width, height);
            GUI.Label(rect, text, _pillStyle);
        }

        private void EnsureStyle()
        {
            if (_pillBg == null)
            {
                _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _pillBg.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.1f, 0.82f));
                _pillBg.Apply();
            }

            if (_pillStyle == null)
            {
                _pillStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.92f, 0.96f, 1f, 1f), background = _pillBg }
                };
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_pillBg != null)
            {
                Destroy(_pillBg);
                _pillBg = null;
            }
        }
    }
}
