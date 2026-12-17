using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public enum MerchantOfferType
    {
        Weapon,
        HealthPotion,
        ManaFlask
    }

    public class MerchantPedestal : MonoBehaviour, IInteractable
    {
        public MerchantOfferType offerType;
        public int cost = 10;
        public WeaponSO weaponOffer;
        public Light2D pedestalLight;
        public SpriteRenderer itemRenderer;

        private bool _purchased;

        public string InteractionPrompt
        {
            get
            {
                switch (offerType)
                {
                    case MerchantOfferType.Weapon:
                        return Loc.Format("prompt.merchant_weapon", Loc.WeaponName(weaponOffer), cost);
                    case MerchantOfferType.HealthPotion:
                        return Loc.Format("prompt.merchant_hp", cost);
                    case MerchantOfferType.ManaFlask:
                        return Loc.Format("prompt.merchant_mana", cost);
                    default:
                        return Loc.Format("prompt.buy", "", cost);
                }
            }
        }

        public Vector3 Position => transform.position;
        public bool CanInteract => !_purchased;

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_purchased || player == null) return;

            if (offerType == MerchantOfferType.HealthPotion && player.CurrentHp >= player.maxHp)
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                GameHUD.ShowToast(Loc.Get("toast.already_full"), new Color(0.55f, 0.92f, 1f), 1.8f);
                return;
            }
            if (offerType == MerchantOfferType.ManaFlask && player.CurrentEnergy >= player.maxEnergy - 0.5f)
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                GameHUD.ShowToast(Loc.Get("toast.already_full"), new Color(0.55f, 0.92f, 1f), 1.8f);
                return;
            }

            if (!player.TrySpendCoins(cost))
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                string needMsg = Loc.Format("toast.need_gold", cost);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.7f, needMsg, new Color(1f, 0.35f, 0.35f), 17, 1.1f);
                GameHUD.ShowToast(needMsg, new Color(1f, 0.38f, 0.38f), 2.0f);
                return;
            }

            _purchased = true;
            InteractableRegistry.Unregister(this);

            Color gold = new Color(1f, 0.85f, 0.3f);
            AudioManager.PlaySfx(SfxId.Buy);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.15f, gold);
            LightFlash.Spawn(transform.position, gold, 2.4f, 3.6f, 0.35f, true, RuntimeVisuals.GetCircleSprite(), 0.35f);

            switch (offerType)
            {
                case MerchantOfferType.Weapon:
                {
                    WeaponSO toSpawn = weaponOffer;
                    if (toSpawn == null && DungeonGenerator.Instance != null)
                    {
                        toSpawn = DungeonGenerator.Instance.PickHighTierWeapon(false, combat);
                    }

                    if (toSpawn != null)
                    {
                        Material litMat = DungeonGenerator.Instance != null ? DungeonGenerator.Instance.litSpriteMaterial : null;
                        WeaponPickup pickup = WeaponPickup.Spawn(toSpawn, transform.position + Vector3.down * 0.6f, litMat);
                        if (pickup != null && transform.parent != null)
                        {
                            pickup.transform.SetParent(transform.parent, true);
                        }
                        string wLoc = Loc.WeaponName(toSpawn).ToUpperInvariant();
                        FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, wLoc, gold, 18, 1.25f);
                        GameHUD.ShowToast(Loc.Format("toast.merchant_bought", wLoc), gold, 2.5f);
                    }
                    break;
                }
                case MerchantOfferType.HealthPotion:
                {
                    int healAmt = 3 + player.ExtraHeal;
                    player.Heal(healAmt);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, $"+{healAmt} HP", new Color(0.35f, 1f, 0.45f), 20, 1.2f);
                    GameHUD.ShowToast(Loc.Get("toast.merchant_hp"), new Color(0.35f, 1f, 0.45f), 2.4f);
                    break;
                }
                case MerchantOfferType.ManaFlask:
                {
                    player.AddEnergy(80f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, "+80 " + Loc.Get("hud.en"), new Color(0.3f, 0.92f, 1f), 20, 1.2f);
                    GameHUD.ShowToast(Loc.Get("toast.merchant_mana"), new Color(0.3f, 0.92f, 1f), 2.4f);
                    break;
                }
            }

            if (itemRenderer != null)
            {
                itemRenderer.enabled = false;
            }
            if (pedestalLight != null)
            {
                pedestalLight.intensity = 0.35f;
                pedestalLight.pointLightOuterRadius = 1.2f;
            }
        }
    }

    public class EventMerchant : MonoBehaviour, IInteractable
    {
        public Light2D merchantLight;

        public string InteractionPrompt => Loc.Get("prompt.merchant_talk");
        public Vector3 Position => transform.position;
        public bool CanInteract => true;

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            GameHUD.ShowToast(Loc.Get("toast.merchant_talk"), new Color(1f, 0.84f, 0.44f), 2.6f);
        }

        public static EventMerchant Create(
            Vector3 position,
            RoomController room,
            Sprite[] docIdleFrames,
            Sprite healthPotionSprite,
            Sprite energyOrbSprite,
            Material litMat,
            Material unlitMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventMerchant");
            go.transform.SetParent(parent, false);
            go.transform.position = position + new Vector3(0f, 1.35f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 6;
            if (docIdleFrames != null && docIdleFrames.Length > 0 && docIdleFrames[0] != null)
            {
                sr.sprite = docIdleFrames[0];
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.75f, 0.52f, 0.95f, 1f);
            }

            if (docIdleFrames != null && docIdleFrames.Length > 1)
            {
                SimpleSpriteAnimator anim = go.AddComponent<SimpleSpriteAnimator>();
                anim.idleFrames = docIdleFrames;
                anim.runFrames = docIdleFrames;
                anim.fps = 6f;
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.85f, 0.95f);

            GameObject lightObj = new GameObject("MerchantLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(1f, 0.76f, 0.36f);
            light2D.intensity = 1.9f;
            light2D.pointLightInnerRadius = 0.55f;
            light2D.pointLightOuterRadius = 4.2f;
            light2D.falloffIntensity = 0.58f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventMerchant merchant = go.AddComponent<EventMerchant>();
            merchant.merchantLight = light2D;

            // Spawn 3 buyable pedestals in an arc below the merchant
            PlayerCombat combat = PlayerController.Instance != null
                ? PlayerController.Instance.GetComponent<PlayerCombat>()
                : null;
            WeaponSO weaponOffer = DungeonGenerator.Instance != null
                ? DungeonGenerator.Instance.PickHighTierWeapon(false, combat)
                : null;

            CreatePedestal(
                position + new Vector3(-2.3f, -0.65f, 0f),
                MerchantOfferType.Weapon,
                weaponOffer != null && weaponOffer.rarity == WeaponRarity.Legendary ? 45 : 25,
                weaponOffer,
                weaponOffer != null ? weaponOffer.weaponSprite : null,
                weaponOffer != null ? weaponOffer.rarityColor : new Color(0.45f, 0.85f, 1f),
                room,
                litMat,
                unlitMat);

            CreatePedestal(
                position + new Vector3(0f, -1.05f, 0f),
                MerchantOfferType.HealthPotion,
                12,
                null,
                healthPotionSprite,
                new Color(1f, 0.32f, 0.4f),
                room,
                litMat,
                unlitMat);

            CreatePedestal(
                position + new Vector3(2.3f, -0.65f, 0f),
                MerchantOfferType.ManaFlask,
                10,
                null,
                energyOrbSprite,
                new Color(0.28f, 0.88f, 1f),
                room,
                litMat,
                unlitMat);

            return merchant;
        }

        private static MerchantPedestal CreatePedestal(
            Vector3 pos,
            MerchantOfferType offerType,
            int cost,
            WeaponSO weapon,
            Sprite itemSprite,
            Color glowColor,
            RoomController room,
            Material litMat,
            Material unlitMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject pedObj = new GameObject($"MerchantPedestal_{offerType}");
            pedObj.transform.SetParent(parent, false);
            pedObj.transform.position = pos;

            SpriteRenderer baseSr = pedObj.AddComponent<SpriteRenderer>();
            baseSr.sprite = RuntimeVisuals.GetCircleSprite();
            baseSr.color = new Color(0.22f, 0.19f, 0.28f, 0.9f);
            baseSr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            baseSr.sortingOrder = 4;
            pedObj.transform.localScale = new Vector3(0.95f, 0.55f, 1f);

            GameObject itemObj = new GameObject("ItemVisual");
            itemObj.transform.SetParent(pedObj.transform, false);
            itemObj.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            itemObj.transform.localScale = new Vector3(1f / 0.95f, 1f / 0.55f, 1f);
            if (weapon != null)
            {
                itemObj.transform.localRotation = Quaternion.Euler(0f, 0f, weapon.spriteRotationOffset);
            }

            SpriteRenderer itemSr = itemObj.AddComponent<SpriteRenderer>();
            itemSr.sprite = itemSprite != null ? itemSprite : RuntimeVisuals.GetCircleSprite();
            itemSr.color = itemSprite != null ? Color.white : glowColor;
            itemSr.material = unlitMat != null ? unlitMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            itemSr.sortingOrder = 7;

            GameObject lightObj = new GameObject("PedestalLight");
            lightObj.transform.SetParent(pedObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.4f, 0f);

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = glowColor;
            light2D.intensity = 1.25f;
            light2D.pointLightInnerRadius = 0.25f;
            light2D.pointLightOuterRadius = 2.0f;
            light2D.falloffIntensity = 0.62f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            MerchantPedestal pedestal = pedObj.AddComponent<MerchantPedestal>();
            pedestal.offerType = offerType;
            pedestal.cost = cost;
            pedestal.weaponOffer = weapon;
            pedestal.pedestalLight = light2D;
            pedestal.itemRenderer = itemSr;
            return pedestal;
        }
    }
}
