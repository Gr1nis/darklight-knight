using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EventWishingWell : MonoBehaviour, IInteractable
    {
        private const int WishCost = 10;
        private const int MaxWishes = 3;

        public Light2D wellLight;

        private int _wishesRemaining = MaxWishes;

        public string InteractionPrompt => Loc.Format("prompt.well_clear", _wishesRemaining);
        public Vector3 Position => transform.position;
        public bool CanInteract => _wishesRemaining > 0;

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
            if (_wishesRemaining <= 0 || player == null) return;

            if (!player.TrySpendCoins(WishCost))
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                string needMsg = Loc.Format("toast.need_gold", WishCost);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, needMsg, new Color(1f, 0.35f, 0.35f), 17, 1.1f);
                GameHUD.ShowToast(needMsg, new Color(1f, 0.38f, 0.38f), 2.0f);
                return;
            }

            _wishesRemaining--;
            if (_wishesRemaining <= 0)
            {
                InteractableRegistry.Unregister(this);
                if (wellLight != null)
                {
                    wellLight.intensity = 0.65f;
                    wellLight.pointLightOuterRadius = 1.8f;
                }
            }

            Color azure = new Color(0.25f, 0.78f, 1f);
            int roll = Random.Range(0, 4);

            switch (roll)
            {
                case 0:
                {
                    // Full HP + Full Energy
                    player.Heal(player.maxHp);
                    player.AddEnergy(player.maxEnergy);
                    AudioManager.PlaySfx(SfxId.PerkSelect);
                    PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.35f, new Color(0.35f, 1f, 0.65f));
                    LightFlash.Spawn(transform.position, new Color(0.35f, 1f, 0.65f), 2.8f, 4.4f, 0.42f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.full_restore"), new Color(0.35f, 1f, 0.65f), 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.well_full"), new Color(0.35f, 1f, 0.65f), 2.8f);
                    break;
                }
                case 1:
                {
                    // Rare Weapon drop
                    AudioManager.PlaySfx(SfxId.ChestOpen);
                    PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.25f, azure);
                    LightFlash.Spawn(transform.position, azure, 2.6f, 4.0f, 0.38f, true, RuntimeVisuals.GetCircleSprite(), 0.4f);

                    DungeonGenerator gen = DungeonGenerator.Instance;
                    WeaponSO reward = gen != null ? gen.PickHighTierWeapon(false, combat) : null;
                    if (reward != null)
                    {
                        Vector3 dropPos = transform.position + new Vector3(Random.Range(-0.5f, 0.5f), -1.85f, 0f);
                        WeaponPickup pickup = WeaponPickup.Spawn(reward, dropPos, gen.litSpriteMaterial);
                        if (pickup != null && transform.parent != null)
                        {
                            pickup.transform.SetParent(transform.parent, true);
                        }
                        GameHUD.ShowToast(Loc.Format("toast.well_weapon", Loc.WeaponName(reward).ToUpperInvariant()), azure, 2.8f);
                    }
                    else
                    {
                        player.AddEnergy(60f);
                        FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, "+60 " + Loc.Get("hud.en"), azure, 19, 1.2f);
                        GameHUD.ShowToast(Loc.Get("toast.well_energy"), azure, 2.4f);
                    }
                    break;
                }
                case 2:
                {
                    // Jackpot +25g
                    Color gold = new Color(1f, 0.85f, 0.25f);
                    AudioManager.PlaySfx(SfxId.Buy);
                    PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.35f, gold);
                    LightFlash.Spawn(transform.position, gold, 3.0f, 4.5f, 0.42f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.jackpot"), gold, 21, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.well_jackpot"), gold, 2.8f);

                    Sprite[] coinFrames = DungeonGenerator.Instance != null ? DungeonGenerator.Instance.coinFrames : null;
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * (Mathf.PI * 2f / 5f);
                        Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.85f;
                        CoinPickup.Spawn(transform.position + offset, coinFrames, 5);
                    }
                    break;
                }
                default:
                {
                    // Splash!
                    AudioManager.PlaySfx(SfxId.PickupOrb);
                    PixelVFXManager.Play(PixelVFXType.FrostNova, transform.position, 0f, 0.85f, azure);
                    LightFlash.Spawn(transform.position, azure, 1.8f, 2.8f, 0.28f, true);
                    GameHUD.ShowToast(Loc.Get("toast.well_empty"), azure, 2.2f);
                    break;
                }
            }
        }

        public static EventWishingWell Create(
            Vector3 position,
            RoomController room,
            Sprite[] fountainBlueBasinFrames,
            Material litMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventWishingWell");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;
            if (fountainBlueBasinFrames != null && fountainBlueBasinFrames.Length > 0 && fountainBlueBasinFrames[0] != null)
            {
                sr.sprite = fountainBlueBasinFrames[0];
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.25f, 0.72f, 1f, 1f);
            }

            if (fountainBlueBasinFrames != null && fountainBlueBasinFrames.Length > 1)
            {
                SimpleSpriteAnimator anim = go.AddComponent<SimpleSpriteAnimator>();
                anim.idleFrames = fountainBlueBasinFrames;
                anim.runFrames = fountainBlueBasinFrames;
                anim.fps = 7f;
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.9f);

            GameObject lightObj = new GameObject("WishingWellLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.22f, 0.75f, 1f);
            light2D.intensity = 1.95f;
            light2D.pointLightInnerRadius = 0.45f;
            light2D.pointLightOuterRadius = 3.8f;
            light2D.falloffIntensity = 0.56f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventWishingWell well = go.AddComponent<EventWishingWell>();
            well.wellLight = light2D;
            return well;
        }
    }
}
