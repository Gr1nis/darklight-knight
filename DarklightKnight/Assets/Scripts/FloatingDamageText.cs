using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DarklightKnight
{
    /// <summary>
    /// Crisp, Retina-friendly uGUI floating damage numbers & world-space buff/status callouts.
    /// Pooled to avoid GC allocations during intense combat.
    /// </summary>
    public class FloatingDamageText : MonoBehaviour
    {
        private class Entry
        {
            public GameObject go;
            public RectTransform rt;
            public Text text;
            public Vector3 worldPos;
            public Vector2 velocity;
            public Color color;
            public float age;
            public float lifetime;
            public bool isBig;
        }

        public static FloatingDamageText Instance { get; private set; }

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private readonly List<Entry> _active = new List<Entry>(32);
        private readonly Stack<Entry> _pool = new Stack<Entry>(32);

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
            EnsureCanvas();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = PixelUIHelper.CreateCanvas("FloatingDamage_Canvas", 25, transform);
            GraphicRaycaster raycaster = _canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) Destroy(raycaster);
            _canvasRect = _canvas.GetComponent<RectTransform>();
        }

        private static FloatingDamageText EnsureInstance()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("FloatingDamageText");
                Instance = go.AddComponent<FloatingDamageText>();
            }
            Instance.EnsureCanvas();
            return Instance;
        }

        public static void Spawn(Vector3 worldPos, int amount, Color color, bool isCritOrKill = false)
        {
            string label = isCritOrKill ? $"{amount}!" : amount.ToString();
            int size = isCritOrKill ? 28 : 21;
            float life = isCritOrKill ? 0.82f : 0.68f;
            SpawnInternal(worldPos, label, color, size, life, true, isCritOrKill);
        }

        public static void SpawnText(Vector3 worldPos, string label, Color color, int fontSize = 18, float lifetime = 1.25f)
        {
            if (string.IsNullOrEmpty(label)) return;
            SpawnInternal(worldPos, label, color, fontSize, lifetime, false, true);
        }

        private static void SpawnInternal(
            Vector3 worldPos,
            string label,
            Color color,
            int fontSize,
            float lifetime,
            bool usePrimaryFont,
            bool isBig)
        {
            FloatingDamageText mgr = EnsureInstance();
            Entry entry = mgr.GetOrCreateEntry();

            entry.worldPos = worldPos + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0f, 0.12f), 0f);
            entry.velocity = new Vector2(Random.Range(-0.55f, 0.55f), isBig ? 2.25f : 1.75f);
            entry.color = color;
            entry.age = 0f;
            entry.lifetime = Mathf.Max(0.05f, lifetime);
            entry.isBig = isBig;

            entry.text.font = usePrimaryFont ? PixelUIHelper.GetPrimaryFont() : PixelUIHelper.GetBodyFont();
            entry.text.fontSize = fontSize;
            entry.text.text = label;
            entry.text.color = color;
            entry.go.SetActive(true);

            mgr.UpdateEntryVisual(entry);
            mgr._active.Add(entry);
        }

        private Entry GetOrCreateEntry()
        {
            if (_pool.Count > 0)
            {
                return _pool.Pop();
            }

            GameObject go = new GameObject("DmgPop");
            go.transform.SetParent(_canvas.transform, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(360f, 48f);

            Text txt = go.AddComponent<Text>();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            // Thick dark pixel outline + drop shadow for instant legibility on any background
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.03f, 0.06f, 0.96f);
            outline.effectDistance = new Vector2(2f, -2f);

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -3f);

            return new Entry
            {
                go = go,
                rt = rt,
                text = txt
            };
        }

        private void Update()
        {
            if (_active.Count == 0 || Time.timeScale <= 0.001f) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Entry entry = _active[i];
                entry.age += Time.deltaTime;
                if (entry.age >= entry.lifetime)
                {
                    entry.go.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Push(entry);
                    continue;
                }

                entry.worldPos += (Vector3)(entry.velocity * Time.deltaTime);
                entry.velocity.y = Mathf.Max(0.35f, entry.velocity.y - Time.deltaTime * 2.1f);
                entry.velocity.x *= (1f - Mathf.Clamp01(Time.deltaTime * 2.5f));
                UpdateEntryVisual(entry);
            }
        }

        private void UpdateEntryVisual(Entry entry)
        {
            Camera cam = Camera.main;
            if (cam == null || _canvasRect == null) return;

            Vector3 screenPos = cam.WorldToScreenPoint(entry.worldPos);
            if (screenPos.z < 0f)
            {
                entry.rt.localScale = Vector3.zero;
                return;
            }

            Vector2 canvasSize = _canvasRect.sizeDelta;
            float nx = (screenPos.x / Mathf.Max(1f, Screen.width)) - 0.5f;
            float ny = (screenPos.y / Mathf.Max(1f, Screen.height)) - 0.5f;
            entry.rt.anchoredPosition = new Vector2(nx * canvasSize.x, ny * canvasSize.y);

            float t = Mathf.Clamp01(entry.age / entry.lifetime);
            float scale;
            if (t < 0.12f)
            {
                scale = Mathf.Lerp(0.55f, entry.isBig ? 1.38f : 1.24f, t / 0.12f);
            }
            else if (t < 0.24f)
            {
                scale = Mathf.Lerp(entry.isBig ? 1.38f : 1.24f, 1.0f, (t - 0.12f) / 0.12f);
            }
            else
            {
                scale = 1.0f;
            }
            entry.rt.localScale = new Vector3(scale, scale, 1f);

            float alpha = t < 0.55f ? 1f : Mathf.SmoothStep(1f, 0f, (t - 0.55f) / 0.45f);
            entry.text.color = new Color(entry.color.r, entry.color.g, entry.color.b, alpha);
        }
    }
}
