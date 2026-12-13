using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class HealthPotionPickup : MonoBehaviour
    {
        public static readonly List<HealthPotionPickup> ActivePotions = new List<HealthPotionPickup>();

        public int healAmount = 2;
        public float collectRadius = 0.7f;
        public float maxLifetime = 60f;

        private Vector3 _basePosition;
        private float _age;
        private float _bobPhase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActivePotions.Clear();
        }

        private void OnEnable()
        {
            if (!ActivePotions.Contains(this))
            {
                ActivePotions.Add(this);
            }
        }

        private void OnDisable()
        {
            ActivePotions.Remove(this);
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

            float bob = Mathf.Sin(Time.time * 3.4f + _bobPhase) * 0.08f;
            transform.position = _basePosition + new Vector3(0f, bob, 0f);

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead) return;
            if (player.CurrentHp >= player.maxHp) return;

            float distSq = ((Vector2)(player.transform.position - transform.position)).sqrMagnitude;
            if (distSq < collectRadius * collectRadius)
            {
                int totalHeal = healAmount + (PlayerController.Instance != null ? PlayerController.Instance.ExtraHeal : 0);
                player.Heal(totalHeal);
                FloatingDamageText.SpawnText(
                    player.transform.position + Vector3.up * 0.6f,
                    $"+{totalHeal} HP",
                    new Color(0.35f, 1f, 0.45f),
                    19,
                    1.05f);
                PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.0f, new Color(1f, 0.35f, 0.4f));
                AudioManager.PlaySfx(SfxId.PickupOrb);
                LightFlash.Spawn(transform.position, new Color(1f, 0.32f, 0.38f), 1.4f, 2.0f, 0.2f, true);
                Destroy(gameObject);
            }
        }

        public static void DestroyAllActive()
        {
            for (int i = ActivePotions.Count - 1; i >= 0; i--)
            {
                HealthPotionPickup potion = ActivePotions[i];
                if (potion != null)
                {
                    Destroy(potion.gameObject);
                }
            }
            ActivePotions.Clear();
        }

        public static HealthPotionPickup Spawn(Vector3 pos, Sprite potionSprite, int healAmount = 2)
        {
            GameObject go = new GameObject("HealthPotionPickup");
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (potionSprite != null)
            {
                sr.sprite = potionSprite;
                sr.color = new Color(1.25f, 1.05f, 1.05f, 1f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(1f, 0.25f, 0.3f) * 2.0f;
                go.transform.localScale = Vector3.one * 0.36f;
            }
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 8;

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(1f, 0.28f, 0.32f);
            light2D.intensity = 1.0f;
            light2D.pointLightInnerRadius = 0.2f;
            light2D.pointLightOuterRadius = 1.4f;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false;

            HealthPotionPickup pickup = go.AddComponent<HealthPotionPickup>();
            pickup.healAmount = Mathf.Max(1, healAmount);
            return pickup;
        }
    }
}
