using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class LightableBrazier : MonoBehaviour
    {
        private static readonly Color WarmAmber = new Color(1f, 160f / 255f, 64f / 255f, 1f);

        public Sprite offSprite;
        public Sprite[] onFrames;
        public float animFps = 10f;

        public bool IsLit { get; private set; }

        private SpriteRenderer _sr;
        private CircleCollider2D _col;
        private Light2D _light;
        private float _baseIntensity = 1.65f;
        private float _baseOuterRadius = 4.5f;
        private float _flickerPhase;
        private float _animTimer;
        private int _frameIndex;
        private bool _roomActive = true;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null && offSprite != null && !IsLit)
            {
                _sr.sprite = offSprite;
            }

            _col = GetComponent<CircleCollider2D>();
            if (_col == null)
            {
                _col = gameObject.AddComponent<CircleCollider2D>();
            }
            _col.isTrigger = true;
            _col.radius = 0.55f;

            _light = GetComponentInChildren<Light2D>(true);
            if (_light == null)
            {
                GameObject lightObj = new GameObject("BrazierLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                _light = lightObj.AddComponent<Light2D>();
            }

            _light.lightType = Light2D.LightType.Point;
            _light.color = WarmAmber;
            _light.intensity = _baseIntensity;
            _light.pointLightInnerRadius = 0.75f;
            _light.pointLightOuterRadius = _baseOuterRadius;
            _light.falloffIntensity = 0.55f;
            _light.shadowsEnabled = false;
            _light.enabled = false;

            _flickerPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (!IsLit) return;

            if (onFrames != null && onFrames.Length > 0 && _sr != null)
            {
                if (onFrames.Length == 1)
                {
                    if (_sr.sprite != onFrames[0]) _sr.sprite = onFrames[0];
                }
                else
                {
                    _animTimer += Time.deltaTime;
                    float frameDuration = 1f / Mathf.Max(1f, animFps);
                    if (_animTimer >= frameDuration)
                    {
                        _animTimer -= frameDuration;
                        _frameIndex = (_frameIndex + 1) % onFrames.Length;
                        _sr.sprite = onFrames[_frameIndex];
                    }
                }
            }

            if (_light != null && _light.enabled)
            {
                float t = Time.time * 11f + _flickerPhase;
                float flicker = Mathf.Sin(t) * 0.12f + Mathf.Sin(t * 2.3f) * 0.06f;
                _light.intensity = _baseIntensity + flicker;
                _light.pointLightOuterRadius = _baseOuterRadius + flicker * 0.65f;
            }
        }

        public void Ignite()
        {
            if (IsLit) return;
            IsLit = true;

            _frameIndex = 0;
            _animTimer = 0f;
            if (_sr != null && onFrames != null && onFrames.Length > 0 && onFrames[0] != null)
            {
                _sr.sprite = onFrames[0];
            }

            if (_light != null)
            {
                _light.enabled = _roomActive;
            }

            AudioManager.PlaySfx(SfxId.BrazierIgnite);
            PixelVFXManager.Play(PixelVFXType.ExplosionFire, transform.position, 0f, 0.65f);
            LightFlash.Spawn(transform.position, WarmAmber, 2.2f, 5.2f, 0.25f, true);
        }

        public bool Illuminates(Vector2 point) => IsLit && _roomActive && _light != null &&
            Vector2.Distance(point, transform.position) <= _light.pointLightOuterRadius;

        public void SetRoomActive(bool active)
        {
            _roomActive = active;
            if (_light != null)
            {
                _light.enabled = active && IsLit;
            }
        }
    }
}
