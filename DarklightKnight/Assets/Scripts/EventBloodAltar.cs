using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EventBloodAltar : MonoBehaviour, IInteractable
    {
        public Light2D altarLight;

        private SpriteRenderer _sr;
        private bool _used;

        public string InteractionPrompt => Loc.Get("prompt.blood_altar");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_used;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (altarLight == null) altarLight = GetComponentInChildren<Light2D>();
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

            if (player.CurrentHp <= 2)
            {
                AudioManager.PlaySfx(SfxId.DoorLock);
                string msg = Loc.Get("toast.blood_need_hp");
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, msg, new Color(1f, 0.25f, 0.25f), 17, 1.15f);
                GameHUD.ShowToast(msg, new Color(1f, 0.30f, 0.30f), 2.2f);
                return;
            }

            _used = true;
            InteractableRegistry.Unregister(this);

            player.TakeDirectHpCost(2);
            player.AddEnergy(40f);

            Color crimson = new Color(0.95f, 0.14f, 0.22f);
            AudioManager.PlaySfx(SfxId.BossDrain);
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 1.35f, crimson);
            LightFlash.Spawn(transform.position, crimson, 3.4f, 5.2f, 0.45f, true, RuntimeVisuals.GetCircleSprite(), 0.5f);
            FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.blood_pact"), new Color(1f, 0.45f, 0.55f), 20, 1.35f);

            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen != null)
            {
                WeaponSO reward = gen.PickHighTierWeapon(true, combat);
                if (reward != null)
                {
                    Vector3 dropPos = transform.position + new Vector3(0f, -1.35f, 0f);
                    WeaponPickup pickup = WeaponPickup.Spawn(reward, dropPos, gen.litSpriteMaterial);
                    if (pickup != null && transform.parent != null)
                    {
                        pickup.transform.SetParent(transform.parent, true);
                    }
                    GameHUD.ShowToast(Loc.Format("toast.blood_weapon", Loc.WeaponName(reward).ToUpperInvariant()), crimson, 3.0f);
                }
                else
                {
                    GameHUD.ShowToast(Loc.Get("toast.blood_energy"), crimson, 2.6f);
                }
            }

            if (altarLight != null)
            {
                altarLight.intensity = 0.65f;
                altarLight.pointLightOuterRadius = 1.8f;
            }

            if (_sr != null)
            {
                _sr.color = new Color(0.55f, 0.35f, 0.38f, 1f);
            }
        }

        public static EventBloodAltar Create(Vector3 position, RoomController room, Sprite altarSprite, Material litMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventBloodAltar");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = altarSprite != null ? altarSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.color = new Color(1f, 0.52f, 0.56f, 1f);
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.95f);

            GameObject lightObj = new GameObject("BloodAltarLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.95f, 0.14f, 0.22f);
            light2D.intensity = 2.0f;
            light2D.pointLightInnerRadius = 0.45f;
            light2D.pointLightOuterRadius = 3.8f;
            light2D.falloffIntensity = 0.55f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventBloodAltar altar = go.AddComponent<EventBloodAltar>();
            altar.altarLight = light2D;
            return altar;
        }
    }
}
