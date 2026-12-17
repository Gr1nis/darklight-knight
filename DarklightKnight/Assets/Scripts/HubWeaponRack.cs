using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class HubWeaponRack : MonoBehaviour, IInteractable
    {
        [Header("Starter Weapon Config")]
        public WeaponSO weapon;
        public int starterIndex;

        [Header("Visuals")]
        public SpriteRenderer weaponSpriteRenderer;
        public Light2D rackLight;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 3.0f;

        private Vector3 _weaponBaseLocalPos;
        private float _bobPhase;

        private int RentalPrice => weapon.rarity == WeaponRarity.Rare ? 12 : 8;

        public string InteractionPrompt => MetaProgression.StarterSecondaryIndex >= 0
            ? Loc.Get("hub.rented") : weapon != null
            ? Loc.Format("prompt.hub_rack", Loc.WeaponName(weapon), RentalPrice)
            : "";

        public Vector3 Position => transform.position;
        public bool CanInteract => weapon != null;

        private void Awake()
        {
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
            EnsureVisuals();
        }

        private void Start()
        {
            RefreshVisuals();
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        private void EnsureVisuals(Material overrideMaterial = null)
        {
            if (weaponSpriteRenderer == null)
            {
                Transform existing = transform.Find("WeaponVisual");
                if (existing != null)
                {
                    weaponSpriteRenderer = existing.GetComponent<SpriteRenderer>();
                }
            }

            if (weaponSpriteRenderer == null)
            {
                GameObject visualObj = new GameObject("WeaponVisual");
                visualObj.transform.SetParent(transform, false);
                visualObj.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                weaponSpriteRenderer = visualObj.AddComponent<SpriteRenderer>();
                weaponSpriteRenderer.sortingOrder = 10;
            }

            if (overrideMaterial != null)
            {
                weaponSpriteRenderer.sharedMaterial = overrideMaterial;
            }
            else if (weaponSpriteRenderer.sharedMaterial == null)
            {
                weaponSpriteRenderer.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            }

            _weaponBaseLocalPos = weaponSpriteRenderer.transform.localPosition;

            if (rackLight == null)
            {
                rackLight = GetComponentInChildren<Light2D>(true);
            }

            if (rackLight == null)
            {
                GameObject lightObj = new GameObject("RackLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                rackLight = lightObj.AddComponent<Light2D>();
                rackLight.lightType = Light2D.LightType.Point;
                rackLight.pointLightInnerRadius = 0.25f;
                rackLight.pointLightOuterRadius = 2.4f;
                rackLight.intensity = 1.4f;
                rackLight.falloffIntensity = 0.6f;
                rackLight.shadowsEnabled = false;
            }
        }

        public void RefreshVisuals(Material overrideMaterial = null)
        {
            EnsureVisuals(overrideMaterial);
            if (weapon == null) return;

            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.sprite = weapon.weaponSprite;
                weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, weapon.spriteRotationOffset);
            }

            if (rackLight != null)
            {
                rackLight.color = WeaponSO.GetRarityColor(weapon.rarity);
            }
        }

        private void Update()
        {
            if (weaponSpriteRenderer != null)
            {
                float bob = Mathf.Sin(Time.time * bobSpeed + _bobPhase) * bobAmplitude;
                weaponSpriteRenderer.transform.localPosition = _weaponBaseLocalPos + new Vector3(0f, bob, 0f);
            }

            if (rackLight != null && weapon != null)
            {
                bool isSelected = MetaProgression.StarterSecondaryIndex == starterIndex;
                PlayerController player = PlayerController.Instance;
                if (player != null)
                {
                    PlayerCombat combat = player.GetComponent<PlayerCombat>();
                    if (combat != null && combat.weaponSlots != null && combat.weaponSlots.Length > 1)
                    {
                        isSelected = combat.weaponSlots[1] == weapon;
                    }
                }

                float baseIntensity = isSelected ? 1.90f : 1.15f;
                rackLight.intensity = baseIntensity + Mathf.Sin(Time.time * 4f + _bobPhase) * 0.18f;
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (weapon == null || combat == null || player == null || starterIndex < 0 || starterIndex > 3 ||
                MetaProgression.StarterSecondaryIndex >= 0) return;
            if (!player.TrySpendCoins(RentalPrice))
            {
                GameHUD.ShowToast(Loc.Format("toast.need_gold", RentalPrice));
                AudioManager.PlaySfx(SfxId.DoorLock);
                return;
            }

            if (combat.weaponSlots == null || combat.weaponSlots.Length < 2)
            {
                combat.weaponSlots = new WeaponSO[2];
            }

            combat.weaponSlots[1] = weapon;
            combat.SelectSlot(1);
            if (starterIndex >= 0 && starterIndex <= 3)
            {
                MetaProgression.StarterSecondaryIndex = starterIndex;
            }

            Color col = WeaponSO.GetRarityColor(weapon.rarity);
            AudioManager.PlaySfx(SfxId.PickupOrb);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.1f, col);
            LightFlash.Spawn(transform.position, col, 2.4f, 3.4f, 0.3f, true);
            string wLoc = Loc.WeaponName(weapon);
            FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, wLoc, col, 18, 1.15f);
            GameHUD.ShowToast(Loc.Format("toast.equipped", wLoc), col, 2.4f);
        }
    }
}
