using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EventStatue : MonoBehaviour, IInteractable
    {
        private const int PrayerCost = 15;

        public Light2D statueLight;

        private SpriteRenderer _sr;
        private bool _used;

        public string InteractionPrompt => Loc.Get("prompt.statue_clear");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_used;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (statueLight == null) statueLight = GetComponentInChildren<Light2D>();
        }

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
            if (_used || player == null) return;

            if (!player.TrySpendCoins(PrayerCost))
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                string needMsg = Loc.Format("toast.need_gold", PrayerCost);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, needMsg, new Color(1f, 0.35f, 0.35f), 17, 1.1f);
                GameHUD.ShowToast(needMsg, new Color(1f, 0.38f, 0.38f), 2.0f);
                return;
            }

            _used = true;
            InteractableRegistry.Unregister(this);

            Color cyan = new Color(0.28f, 0.95f, 1f);
            int roll = UnityEngine.Random.Range(0, 4);
            switch (roll)
            {
                case 0:
                    player.AddBonusDamage(1);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.dmg_up"), new Color(1f, 0.65f, 0.25f), 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.statue_dmg"), new Color(1f, 0.68f, 0.28f), 3.0f);
                    break;
                case 1:
                    player.MultiplyFireRate(1.2f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.firerate_up"), new Color(1f, 0.9f, 0.35f), 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.statue_firerate"), new Color(1f, 0.9f, 0.35f), 3.0f);
                    break;
                case 2:
                    player.MultiplyMoveSpeed(1.2f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.speed_up"), new Color(0.45f, 1f, 0.65f), 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.statue_speed"), new Color(0.45f, 1f, 0.65f), 3.0f);
                    break;
                default:
                    GrantRandomUnownedPerk(player, combat);
                    break;
            }

            AudioManager.PlaySfx(SfxId.PerkSelect);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.35f, cyan);
            LightFlash.Spawn(transform.position, cyan, 3.0f, 4.8f, 0.45f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);

            if (statueLight != null)
            {
                statueLight.intensity = 0.7f;
                statueLight.pointLightOuterRadius = 2.0f;
            }
            if (_sr != null)
            {
                _sr.color = new Color(0.72f, 0.85f, 0.92f, 1f);
            }
        }

        private void GrantRandomUnownedPerk(PlayerController player, PlayerCombat combat)
        {
            PerkSystem perks = PerkSystem.Instance;
            if (perks == null)
            {
                player.AddBonusDamage(1);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.dmg_up"), new Color(1f, 0.82f, 0.3f), 20, 1.35f);
                GameHUD.ShowToast(Loc.Get("toast.statue_dmg"), new Color(1f, 0.82f, 0.3f), 3.0f);
                return;
            }

            PerkId[] all = (PerkId[])Enum.GetValues(typeof(PerkId));
            List<PerkId> unowned = new List<PerkId>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                if (!perks.HasPerk(all[i]))
                {
                    unowned.Add(all[i]);
                }
            }

            PerkId chosen = unowned.Count > 0
                ? unowned[UnityEngine.Random.Range(0, unowned.Count)]
                : all[UnityEngine.Random.Range(0, all.Length)];

            perks.ApplyPerk(chosen, player, combat);
            string perkTitle = Loc.PerkTitle(chosen);
            string perkDesc = Loc.PerkDesc(chosen);
            FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, perkTitle.ToUpperInvariant(), new Color(0.38f, 0.95f, 1f), 20, 1.4f);
            GameHUD.ShowToast(Loc.Format("toast.statue_perk", perkTitle.ToUpperInvariant(), perkDesc), new Color(0.38f, 0.95f, 1f), 3.6f);
        }

        public static EventStatue Create(Vector3 position, RoomController room, Sprite statueSprite, Material litMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventStatue");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = statueSprite != null ? statueSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.95f, 1.05f);

            GameObject lightObj = new GameObject("StatueLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.25f, 0.92f, 1f);
            light2D.intensity = 1.9f;
            light2D.pointLightInnerRadius = 0.45f;
            light2D.pointLightOuterRadius = 3.6f;
            light2D.falloffIntensity = 0.58f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventStatue statue = go.AddComponent<EventStatue>();
            statue.statueLight = light2D;
            return statue;
        }
    }
}
