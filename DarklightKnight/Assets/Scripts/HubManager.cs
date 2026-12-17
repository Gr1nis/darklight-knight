using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class HubManager : MonoBehaviour
    {
        public static HubManager Instance { get; private set; }

        public Sprite sunSealSprite;
        public Sprite ivySprite;
        public Sprite candleSprite;
        public Sprite rubbleSprite;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            AudioManager.PlayMusic(MusicTrack.Hub);
            PerkSystem.Instance?.ResetRun();

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.IsInHub = true;
                PlayerController.Instance.InputLocked = false;
            }

            DressSanctuary();
            EnsureHubHeroesPresent();
            HubHeroNPC.RefreshAllVisibility();
        }

        private void DressSanctuary()
        {
            var player = PlayerController.Instance;
            if (player == null || !player.TryGetComponent(out SpriteRenderer playerRenderer)) return;

            void AddDetail(Sprite sprite, float x, float y, int order)
            {
                if (sprite == null) return;
                var detail = new GameObject(sprite.name);
                detail.transform.SetParent(transform, false);
                detail.transform.position = new Vector3(x, y);
                var renderer = detail.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = playerRenderer.sharedMaterial;
                renderer.sortingOrder = order;
            }

            AddDetail(sunSealSprite, 0f, 0f, -3);
            for (int side = -1; side <= 1; side += 2)
            {
                AddDetail(ivySprite, 7.25f * side, 6f, 4);
                AddDetail(ivySprite, 1.5f * side, 6f, 4);
                AddDetail(candleSprite, 1.7f * side, 3.65f, 3);
                AddDetail(candleSprite, 4.65f * side, -1.65f, 3);
                AddDetail(rubbleSprite, 6.6f * side, -4.55f, -2);
            }
        }

        private void EnsureHubHeroesPresent()
        {
            HubHeroNPC[] existing = FindObjectsByType<HubHeroNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existing != null && existing.Length > 0) return;

            PlayerController player = PlayerController.Instance;
            if (player == null || player.availableHeroes == null || player.availableHeroes.Length == 0) return;

            GameObject root = new GameObject("HubHeroRoster_Runtime");
            Vector3[] heroSpots =
            {
                new Vector3(-2.3f, 1.5f, 0f),
                new Vector3(2.3f, 1.5f, 0f),
                new Vector3(-2.7f, -0.3f, 0f),
                new Vector3(2.7f, -0.3f, 0f),
                new Vector3(-2.1f, -2.1f, 0f),
                new Vector3(2.1f, -2.1f, 0f)
            };

            Material portraitMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();

            for (int i = 0; i < player.availableHeroes.Length && i < heroSpots.Length; i++)
            {
                HeroSO hero = player.availableHeroes[i];
                if (hero == null) continue;

                GameObject npcObj = new GameObject($"HubHeroNPC_{hero.heroName}");
                npcObj.transform.SetParent(root.transform, false);
                npcObj.transform.position = heroSpots[i];

                SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
                sr.sprite = (hero.idleFrames != null && hero.idleFrames.Length > 0) ? hero.idleFrames[0] : null;
                sr.sharedMaterial = portraitMaterial;
                sr.sortingOrder = 9;
                sr.flipX = heroSpots[i].x > 0f;

                HubHeroNPC npc = npcObj.AddComponent<HubHeroNPC>();
                npc.hero = hero;
                npc.heroIndex = i;

                GameObject lightObj = new GameObject("HeroAccentLight");
                lightObj.transform.SetParent(npcObj.transform, false);
                Light2D light2D = lightObj.AddComponent<Light2D>();
                light2D.lightType = Light2D.LightType.Point;
                light2D.color = hero.accentColor;
                light2D.intensity = 0.64f;
                light2D.pointLightInnerRadius = 0.2f;
                light2D.pointLightOuterRadius = 2.2f;
                light2D.shadowsEnabled = false;
            }
        }
    }
}
