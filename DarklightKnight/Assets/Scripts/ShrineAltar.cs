using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class ShrineAltar : MonoBehaviour, IInteractable
    {
        public Light2D altarLight;

        private SpriteRenderer _sr;
        private bool _used;
        private int _blessingType;

        public string InteractionPrompt
        {
            get
            {
                return _blessingType switch
                {
                    0 => Loc.Get("prompt.shrine_lantern"),
                    1 => Loc.Get("prompt.shrine_shield"),
                    _ => Loc.Get("prompt.shrine_energy")
                };
            }
        }

        public Vector3 Position => transform.position;
        public bool CanInteract => !_used;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (altarLight == null) altarLight = GetComponentInChildren<Light2D>();
            _blessingType = Random.Range(0, 3);
            ApplyBlessingLightColor();
        }

        private void ApplyBlessingLightColor()
        {
            if (altarLight == null) return;
            altarLight.color = GetBlessingColor();
        }

        private Color GetBlessingColor()
        {
            return _blessingType switch
            {
                0 => new Color(1f, 0.86f, 0.34f),     // Gold: Lantern Radius
                1 => new Color(0.25f, 0.88f, 1f),     // Cyan: Max Shield
                _ => new Color(0.26f, 0.96f, 0.66f)   // Emerald: Max Mana
            };
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        public void SetRoomActive(bool active)
        {
            if (altarLight != null)
            {
                altarLight.enabled = active;
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_used || player == null) return;
            _used = true;

            Color accent = GetBlessingColor();
            switch (_blessingType)
            {
                case 0:
                    player.UpgradeLanternRadius(1.22f);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.shrine_lantern"), accent, 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.shrine_lantern"), accent, 3.0f);
                    break;
                case 1:
                    player.UpgradeMaxShield(1);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.shrine_shield"), accent, 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.shrine_shield"), accent, 3.0f);
                    break;
                default:
                    player.UpgradeMaxEnergy(30);
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.8f, Loc.Get("callout.shrine_energy"), accent, 20, 1.35f);
                    GameHUD.ShowToast(Loc.Get("toast.shrine_energy"), accent, 3.0f);
                    break;
            }

            if (altarLight != null)
            {
                altarLight.intensity = 0.75f;
                altarLight.pointLightOuterRadius = 2.1f;
            }

            if (_sr != null)
            {
                _sr.color = new Color(0.75f, 0.85f, 0.95f, 1f);
            }

            AudioManager.PlaySfx(SfxId.PerkSelect);
            CameraFollow.Instance?.Shake(0.10f, 0.08f);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.3f, accent);
            LightFlash.Spawn(transform.position, accent, 3.0f, 4.6f, 0.42f, true, RuntimeVisuals.GetCircleSprite(), 0.5f);
        }

        public static ShrineAltar Create(Vector3 position, Sprite anvilSprite, Material litMat, Transform parent)
        {
            GameObject go = new GameObject("ShrineAltar");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = anvilSprite != null ? anvilSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat;
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.9f);

            GameObject lightObj = new GameObject("ShrineLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.25f, 0.9f, 1f);
            light2D.intensity = 1.85f;
            light2D.pointLightInnerRadius = 0.45f;
            light2D.pointLightOuterRadius = 3.4f;
            light2D.falloffIntensity = 0.58f;
            light2D.shadowsEnabled = false;

            ShrineAltar shrine = go.AddComponent<ShrineAltar>();
            shrine.altarLight = light2D;
            shrine.ApplyBlessingLightColor();
            return shrine;
        }
    }
}
