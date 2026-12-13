using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class LightFlash : MonoBehaviour
    {
        private static readonly Queue<LightFlash> _pool = new Queue<LightFlash>();
        private static readonly List<LightFlash> _active = new List<LightFlash>();
        private static Transform _poolRoot;

        public static int PooledCount => _pool.Count;

        private Light2D _light;
        private SpriteRenderer _sr;
        private float _startIntensity;
        private float _startRadius;
        private float _duration;
        private float _elapsed;
        private bool _shrinkRadius;
        private bool _inPool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPool()
        {
            _pool.Clear();
            _active.Clear();
            _poolRoot = null;
        }

        public static void ReturnAllActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                LightFlash flash = _active[i];
                if (flash != null)
                {
                    flash.ReturnToPool();
                }
                else
                {
                    _active.RemoveAt(i);
                }
            }
        }

        private static Transform EnsurePoolRoot()
        {
            if (_poolRoot == null)
            {
                GameObject root = new GameObject("LightFlashPool");
                DontDestroyOnLoad(root);
                _poolRoot = root.transform;
            }
            return _poolRoot;
        }

        private static LightFlash AcquireInstance()
        {
            while (_pool.Count > 0)
            {
                LightFlash candidate = _pool.Dequeue();
                if (candidate != null)
                {
                    return candidate;
                }
            }

            GameObject go = new GameObject("LightFlash");
            go.transform.SetParent(EnsurePoolRoot(), false);

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.falloffIntensity = 0.6f;
            light2D.shadowsEnabled = false;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 15;
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.enabled = false;

            LightFlash flash = go.AddComponent<LightFlash>();
            flash._light = light2D;
            flash._sr = sr;
            return flash;
        }

        public static LightFlash Spawn(Vector3 position, Color color, float intensity, float outerRadius, float duration, bool shrinkRadius = false, Sprite optionalOrbSprite = null, float orbScale = 0.25f)
        {
            LightFlash flash = AcquireInstance();
            Transform root = EnsurePoolRoot();
            if (flash.transform.parent != root)
            {
                flash.transform.SetParent(root, false);
            }

            flash.transform.position = position;
            flash.transform.rotation = Quaternion.identity;

            Light2D light2D = flash._light;
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = color;
            light2D.intensity = intensity;
            light2D.pointLightInnerRadius = outerRadius * 0.2f;
            light2D.pointLightOuterRadius = outerRadius;
            light2D.falloffIntensity = 0.6f;
            light2D.shadowsEnabled = false;

            SpriteRenderer sr = flash._sr;
            if (optionalOrbSprite != null)
            {
                sr.enabled = true;
                sr.sprite = optionalOrbSprite;
                sr.color = color * 2.2f;
                sr.sortingOrder = 15;
                sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
                flash.transform.localScale = Vector3.one * orbScale;
            }
            else
            {
                sr.enabled = false;
                sr.sprite = null;
                flash.transform.localScale = Vector3.one;
            }

            flash._startIntensity = intensity;
            flash._startRadius = outerRadius;
            flash._duration = Mathf.Max(0.02f, duration);
            flash._elapsed = 0f;
            flash._shrinkRadius = shrinkRadius;
            flash._inPool = false;

            flash.gameObject.SetActive(true);
            _active.Add(flash);
            return flash;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (_light != null)
            {
                float fade = 1f - (t * t);
                _light.intensity = _startIntensity * fade;
                if (_shrinkRadius)
                {
                    _light.pointLightOuterRadius = Mathf.Lerp(_startRadius, 0.2f, t);
                }
            }

            if (_elapsed >= _duration)
            {
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            if (_inPool) return;
            _inPool = true;
            _active.Remove(this);
            gameObject.SetActive(false);
            _pool.Enqueue(this);
        }

        private void OnDestroy()
        {
            _active.Remove(this);
        }
    }

    public static class RuntimeVisuals
    {
        private static Sprite _circleSprite;
        private static Material _unlitSpriteMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _circleSprite = null;
            _unlitSpriteMat = null;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist <= radius)
                    {
                        float alpha = dist < radius * 0.65f ? 1f : Mathf.InverseLerp(radius, radius * 0.65f, dist);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _circleSprite;
        }

        private static Material _litSpriteMat;

        public static void RegisterMaterials(Material lit, Material unlit)
        {
            if (lit != null) _litSpriteMat = lit;
            if (unlit != null) _unlitSpriteMat = unlit;
        }

        public static Material GetLitSpriteMaterial()
        {
            if (_litSpriteMat != null) return _litSpriteMat;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _litSpriteMat = new Material(shader);
            return _litSpriteMat;
        }

        public static Material GetUnlitSpriteMaterial()
        {
            if (_unlitSpriteMat != null) return _unlitSpriteMat;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _unlitSpriteMat = new Material(shader);
            return _unlitSpriteMat;
        }
    }
}
