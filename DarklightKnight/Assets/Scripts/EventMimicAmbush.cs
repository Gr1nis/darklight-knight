using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EventMimicAmbush : MonoBehaviour, IInteractable
    {
        public RoomController parentRoom;
        public Light2D chestLight;

        private SpriteRenderer _sr;
        private BoxCollider2D _col;
        private bool _triggered;
        private EnemyAI _spawnedMimic;

        public string InteractionPrompt => Loc.Get("prompt.mimic");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_triggered;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<BoxCollider2D>();
            if (chestLight == null) chestLight = GetComponentInChildren<Light2D>();
            if (parentRoom == null) parentRoom = GetComponentInParent<RoomController>();
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            if (_spawnedMimic != null)
            {
                _spawnedMimic.OnDied -= HandleMimicDied;
                _spawnedMimic = null;
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_triggered) return;
            _triggered = true;
            InteractableRegistry.Unregister(this);

            Vector3 pos = transform.position;
            Color purple = new Color(0.72f, 0.2f, 1f);

            AudioManager.PlaySfx(SfxId.DoorLock);
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, pos, 0f, 1.35f, purple);
            LightFlash.Spawn(pos, purple, 3.2f, 4.8f, 0.42f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
            CameraFollow.Instance?.Shake(0.22f, 0.16f);
            GameHUD.ShowToast(Loc.Get("toast.mimic_ambush"), purple, 2.8f);

            if (_sr != null) _sr.enabled = false;
            if (_col != null) _col.enabled = false;
            if (chestLight != null)
            {
                chestLight.enabled = false;
                Destroy(chestLight.gameObject);
                chestLight = null;
            }

            parentRoom?.StartMimicLock();

            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen != null)
            {
                _spawnedMimic = gen.SpawnEnemy(EnemyArchetype.ShadowMimic, pos, gen.CurrentFloor, transform.parent);
                if (_spawnedMimic != null)
                {
                    _spawnedMimic.gameObject.name = "MimicMiniBoss";
                    _spawnedMimic.InitializeStats(24 + gen.CurrentFloor * 10, 2.25f, 2.0f, 1.35f);
                    _spawnedMimic.OnDied += HandleMimicDied;
                }
            }
        }

        private void HandleMimicDied(EnemyAI mimic)
        {
            if (mimic != null)
            {
                mimic.OnDied -= HandleMimicDied;
            }
            _spawnedMimic = null;
            parentRoom?.EndMimicLock();

            Vector3 dropPos = mimic != null ? mimic.transform.position : transform.position;
            Color gold = new Color(1f, 0.85f, 0.25f);

            DungeonGenerator gen = DungeonGenerator.Instance;
            Sprite[] coinFrames = gen != null ? gen.coinFrames : null;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * (Mathf.PI * 2f / 4f);
                Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.75f;
                CoinPickup.Spawn(dropPos + offset, coinFrames, 5);
            }

            if (gen != null)
            {
                PlayerCombat combat = PlayerController.Instance != null
                    ? PlayerController.Instance.GetComponent<PlayerCombat>()
                    : null;
                WeaponSO reward = gen.PickHighTierWeapon(false, combat);
                if (reward != null)
                {
                    WeaponPickup pickup = WeaponPickup.Spawn(reward, dropPos, gen.litSpriteMaterial);
                    if (pickup != null && transform.parent != null)
                    {
                        pickup.transform.SetParent(transform.parent, true);
                    }
                }
            }

            PixelVFXManager.Play(PixelVFXType.CollectBurst, dropPos, 0f, 1.4f, gold);
            LightFlash.Spawn(dropPos, gold, 3.0f, 4.6f, 0.45f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
            GameHUD.ShowToast(Loc.Get("toast.mimic_slain"), gold, 3.0f);
        }

        public static EventMimicAmbush Create(
            Vector3 position,
            RoomController room,
            Sprite[] mimicChestFrames,
            Sprite[] fallbackChestFrames,
            Material litMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventMimicAmbush");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            Sprite chestSprite = null;
            if (mimicChestFrames != null && mimicChestFrames.Length > 0 && mimicChestFrames[0] != null)
            {
                chestSprite = mimicChestFrames[0];
            }
            else if (fallbackChestFrames != null && fallbackChestFrames.Length > 0 && fallbackChestFrames[0] != null)
            {
                chestSprite = fallbackChestFrames[0];
            }

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = chestSprite != null ? chestSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.color = new Color(0.95f, 0.85f, 1f, 1f);
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.8f);

            GameObject lightObj = new GameObject("MimicChestLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.68f, 0.25f, 0.95f);
            light2D.intensity = 1.35f;
            light2D.pointLightInnerRadius = 0.35f;
            light2D.pointLightOuterRadius = 2.6f;
            light2D.falloffIntensity = 0.62f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventMimicAmbush mimic = go.AddComponent<EventMimicAmbush>();
            mimic.chestLight = light2D;
            return mimic;
        }
    }
}
