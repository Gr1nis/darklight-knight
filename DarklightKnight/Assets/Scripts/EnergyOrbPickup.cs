using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EnergyOrbPickup : MonoBehaviour
    {
        public static readonly List<EnergyOrbPickup> ActiveOrbs = new List<EnergyOrbPickup>();

        public float energyAmount = 15f;
        public float magnetRadius = 3.6f;
        public float collectRadius = 0.45f;
        public float magnetSpeed = 10.5f;
        public float maxLifetime = 30f;

        private Vector3 _basePosition;
        private float _age;
        private float _bobPhase;
        private bool _magnetizing;

        private void OnEnable()
        {
            if (!ActiveOrbs.Contains(this))
            {
                ActiveOrbs.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveOrbs.Remove(this);
        }

        private void Awake()
        {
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

            PlayerController player = PlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                float distSq = toPlayer.sqrMagnitude;

                if (distSq <= collectRadius * collectRadius)
                {
                    float totalEnergy = energyAmount + (PlayerController.Instance != null ? PlayerController.Instance.ExtraOrbEnergy : 0f);
                    player.AddEnergy(totalEnergy);
                    AudioManager.PlaySfx(SfxId.PickupOrb, 0.35f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.45f, $"+{Mathf.RoundToInt(totalEnergy)} {Loc.Get("hud.en")}", new Color(0.32f, 0.94f, 1f), 15, 0.75f);
                    LightFlash.Spawn(transform.position, new Color(0.25f, 0.95f, 1f), 1.35f, 1.8f, 0.16f, true);
                    Destroy(gameObject);
                    return;
                }

                if (distSq <= magnetRadius * magnetRadius)
                {
                    _magnetizing = true;
                    transform.position = Vector3.MoveTowards(transform.position, player.transform.position, magnetSpeed * Time.deltaTime);
                    return;
                }
            }

            if (!_magnetizing)
            {
                float bob = Mathf.Sin(Time.time * 4f + _bobPhase) * 0.07f;
                transform.position = _basePosition + new Vector3(0f, bob, 0f);
            }
        }

        public static void DestroyAllActive()
        {
            for (int i = ActiveOrbs.Count - 1; i >= 0; i--)
            {
                EnergyOrbPickup orb = ActiveOrbs[i];
                if (orb != null)
                {
                    Destroy(orb.gameObject);
                }
            }
            ActiveOrbs.Clear();
        }

        public static EnergyOrbPickup Spawn(Vector3 position, Sprite orbSprite, Material unlitMat)
        {
            GameObject go = new GameObject("EnergyOrbPickup");
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (orbSprite != null)
            {
                sr.sprite = orbSprite;
                sr.color = new Color(0.75f, 1.45f, 1.65f, 1f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.25f, 0.92f, 1f) * 2.2f;
                go.transform.localScale = Vector3.one * 0.34f;
            }
            sr.material = unlitMat != null ? unlitMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 8;

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.25f, 0.92f, 1f);
            light2D.intensity = 1.0f;
            light2D.pointLightInnerRadius = 0.18f;
            light2D.pointLightOuterRadius = 1.1f;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false;

            return go.AddComponent<EnergyOrbPickup>();
        }
    }
}
