using UnityEngine;
using UnityEngine.InputSystem;

namespace DarklightKnight
{
    public class PixelCrosshair : MonoBehaviour
    {
        public static PixelCrosshair Instance { get; private set; }

        public Texture2D crosshairTexture;
        public float baseSize = 24f;

        private Texture2D _fallbackTexture;
        private float _recoilScale = 1f;
        private bool _lowEnergyWarning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (crosshairTexture == null)
            {
                _fallbackTexture = CreateFallbackTexture();
            }
        }

        private void OnEnable()
        {
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
            if (Instance == this)
            {
                Instance = null;
            }

            if (_fallbackTexture != null)
            {
                Destroy(_fallbackTexture);
            }
        }

        public void PulseRecoil(float amount = 0.35f)
        {
            _recoilScale = Mathf.Min(2.2f, _recoilScale + amount);
        }

        public void SetLowEnergyWarning(bool low)
        {
            _lowEnergyWarning = low;
        }

        private void Update()
        {
            if (Cursor.visible)
            {
                Cursor.visible = false;
            }

            _recoilScale = Mathf.Lerp(_recoilScale, 1f, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        private void OnGUI()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Texture2D tex = crosshairTexture != null ? crosshairTexture : _fallbackTexture;
            if (tex == null) return;

            if (tex.filterMode != FilterMode.Point)
            {
                tex.filterMode = FilterMode.Point;
            }

            Vector2 mousePos = mouse.position.ReadValue();
            float size = baseSize * _recoilScale;
            Rect rect = new Rect(mousePos.x - size * 0.5f, (Screen.height - mousePos.y) - size * 0.5f, size, size);

            Color prevColor = GUI.color;
            GUI.color = _lowEnergyWarning ? new Color(1f, 0.38f, 0.2f, 0.95f) : Color.white;
            GUI.DrawTexture(rect, tex);
            GUI.color = prevColor;
        }

        private static Texture2D CreateFallbackTexture()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            void SetPx(int x, int y, Color c)
            {
                if (x >= 0 && x < size && y >= 0 && y < size)
                {
                    pixels[y * size + x] = c;
                }
            }

            Color white = Color.white;
            Color outline = new Color(0f, 0f, 0f, 0.8f);

            // Center pixel
            SetPx(7, 7, white);
            SetPx(8, 7, white);
            SetPx(7, 8, white);
            SetPx(8, 8, white);

            // 4 ticks with dark outline
            int[] arms = { 2, 3, 4, 11, 12, 13 };
            foreach (int i in arms)
            {
                SetPx(i, 7, white);
                SetPx(i, 8, white);
                SetPx(i, 6, outline);
                SetPx(i, 9, outline);

                SetPx(7, i, white);
                SetPx(8, i, white);
                SetPx(6, i, outline);
                SetPx(9, i, outline);
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
