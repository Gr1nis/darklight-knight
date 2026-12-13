using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class CoinPickup : MonoBehaviour
    {
        public static readonly List<CoinPickup> ActiveCoins = new List<CoinPickup>();

        public int value = 1;
        public float magnetRadius = 3.8f;
        public float collectRadius = 0.45f;
        public float magnetSpeed = 11.5f;
        public float maxLifetime = 45f;
        public float animFps = 10f;

        private SpriteRenderer _sr;
        private Sprite[] _animFrames;
        private int _frameIndex;
        private float _animTimer;
        private Vector3 _basePosition;
        private float _age;
        private float _bobPhase;
        private bool _magnetizing;
        private Vector2 _scatterVel;
        private float _scatterTimer;
        private float _scatterDuration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveCoins.Clear();
        }

        private void OnEnable()
        {
            if (!ActiveCoins.Contains(this))
            {
                ActiveCoins.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveCoins.Remove(this);
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _basePosition = transform.position;
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= maxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (_animFrames != null && _animFrames.Length > 1 && _sr != null)
            {
                _animTimer += Time.deltaTime;
                float frameDuration = 1f / Mathf.Max(1f, animFps);
                if (_animTimer >= frameDuration)
                {
                    _animTimer -= frameDuration;
                    _frameIndex = (_frameIndex + 1) % _animFrames.Length;
                    _sr.sprite = _animFrames[_frameIndex];
                }
            }

            if (_scatterTimer > 0f)
            {
                _scatterTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(_scatterTimer / Mathf.Max(0.01f, _scatterDuration));
                _basePosition += (Vector3)(_scatterVel * Time.deltaTime * (1f - t));
                float arc = Mathf.Sin(t * Mathf.PI) * 0.55f;
                transform.position = _basePosition + new Vector3(0f, arc, 0f);
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                float distSq = toPlayer.sqrMagnitude;

                if (distSq <= collectRadius * collectRadius)
                {
                    Collect(player);
                    return;
                }

                if (distSq <= magnetRadius * magnetRadius)
                {
                    _magnetizing = true;
                    transform.position = Vector3.MoveTowards(
                        transform.position,
                        player.transform.position,
                        magnetSpeed * Time.deltaTime);
                    return;
                }
            }

            if (!_magnetizing)
            {
                float bob = Mathf.Sin(Time.time * 4.2f + _bobPhase) * 0.06f;
                transform.position = _basePosition + new Vector3(0f, bob, 0f);
            }
        }

        private void Collect(PlayerController player)
        {
            MetaProgression.AddCoins(value);
            player.AddRunCoins(value);
            AudioManager.PlaySfx(SfxId.PickupCoin);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 0.85f, new Color(1f, 0.86f, 0.3f));
            LightFlash.Spawn(transform.position, new Color(1f, 0.85f, 0.3f), 1.1f, 1.5f, 0.14f, true);
            Destroy(gameObject);
        }

        public static void DestroyAllActive()
        {
            for (int i = ActiveCoins.Count - 1; i >= 0; i--)
            {
                CoinPickup coin = ActiveCoins[i];
                if (coin != null)
                {
                    Destroy(coin.gameObject);
                }
            }
            ActiveCoins.Clear();
        }

        public static CoinPickup SpawnScattered(Vector3 center, Sprite[] animFrames, int value, Vector2 scatterVelocity)
        {
            CoinPickup coin = Spawn(center, animFrames, value);
            if (coin != null)
            {
                coin._basePosition = center;
                coin._scatterVel = scatterVelocity;
                coin._scatterDuration = 0.42f;
                coin._scatterTimer = 0.42f;
            }
            return coin;
        }

        public static CoinPickup Spawn(Vector3 pos, Sprite[] animFrames, int value = 1)
        {
            GameObject go = new GameObject("CoinPickup");
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (animFrames != null && animFrames.Length > 0 && animFrames[0] != null)
            {
                sr.sprite = animFrames[0];
                sr.color = new Color(1.25f, 1.18f, 0.95f, 1f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(1f, 0.85f, 0.25f) * 2.0f;
                go.transform.localScale = Vector3.one * 0.28f;
            }
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 8;

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(1f, 0.85f, 0.28f);
            light2D.intensity = 0.85f;
            light2D.pointLightInnerRadius = 0.15f;
            light2D.pointLightOuterRadius = 1.0f;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false;

            CoinPickup pickup = go.AddComponent<CoinPickup>();
            pickup.value = Mathf.Max(1, value);
            pickup._animFrames = animFrames;
            pickup._sr = sr;
            return pickup;
        }
    }
}
