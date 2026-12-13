using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class HubManager : MonoBehaviour
    {
        public static HubManager Instance { get; private set; }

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

            EnsureHubHeroesPresent();
            HubHeroNPC.RefreshAllVisibility();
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

            SpriteRenderer playerSr = player.GetComponent<SpriteRenderer>();
            Material litMat = playerSr != null ? playerSr.sharedMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();

            for (int i = 0; i < player.availableHeroes.Length && i < heroSpots.Length; i++)
            {
                HeroSO hero = player.availableHeroes[i];
                if (hero == null) continue;

                GameObject npcObj = new GameObject($"HubHeroNPC_{hero.heroName}");
                npcObj.transform.SetParent(root.transform, false);
                npcObj.transform.position = heroSpots[i];

                SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
                sr.sprite = (hero.idleFrames != null && hero.idleFrames.Length > 0) ? hero.idleFrames[0] : null;
                sr.material = litMat;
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
                light2D.intensity = 0.95f;
                light2D.pointLightInnerRadius = 0.2f;
                light2D.pointLightOuterRadius = 2.2f;
                light2D.shadowsEnabled = false;
            }
        }
    }
}
