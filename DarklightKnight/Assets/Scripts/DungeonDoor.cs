using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class DungeonDoor : MonoBehaviour
    {
        [Header("Visuals")]
        public Sprite openSprite;
        public Sprite closedSprite;
        public SpriteRenderer doorRenderer;
        public SpriteRenderer lockGlowRenderer;
        public Light2D lockLight;
        public BoxCollider2D doorCollider;

        public bool IsLocked { get; private set; }
        private bool _roomActive = true;

        private void Awake()
        {
            if (doorRenderer == null) doorRenderer = GetComponentInChildren<SpriteRenderer>();
            if (doorCollider == null) doorCollider = GetComponent<BoxCollider2D>();
            if (lockLight == null) lockLight = GetComponentInChildren<Light2D>();
        }

        public void SetLocked(bool locked)
        {
            IsLocked = locked;

            if (doorRenderer != null)
            {
                doorRenderer.sprite = locked ? closedSprite : openSprite;
                // Recessed floor threshold when open (-2); raised portcullis below wall tops when locked (1)
                doorRenderer.sortingOrder = locked ? 1 : -2;
            }

            if (doorCollider != null)
            {
                doorCollider.enabled = locked;
            }

            if (lockGlowRenderer != null)
            {
                lockGlowRenderer.enabled = locked;
            }

            if (lockLight != null)
            {
                lockLight.enabled = _roomActive && locked;
            }
        }

        public void SetRoomActive(bool active)
        {
            _roomActive = active;
            if (lockLight != null)
            {
                lockLight.enabled = active && IsLocked;
            }
        }

        private void Update()
        {
            if (!IsLocked || lockLight == null || !lockLight.enabled) return;

            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 6.0f);
            lockLight.intensity = 1.45f * pulse;
        }

        public static DungeonDoor Create(
            Vector3 position,
            DungeonDir dir,
            Sprite openSprite,
            Sprite closedSprite,
            Sprite glowSprite,
            Material litMat,
            Material unlitMat,
            Transform parent)
        {
            GameObject go = new GameObject($"Door_{dir}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            bool isHorizontalGate = (dir == DungeonDir.North || dir == DungeonDir.South);

            // Flush collider matching exact 3-tile corridor opening (ZERO wall overlap!)
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = isHorizontalGate ? new Vector2(2.9f, 0.85f) : new Vector2(0.85f, 2.9f);
            col.enabled = false;

            GameObject gateObj = new GameObject("GateVisual");
            gateObj.transform.SetParent(go.transform, false);
            gateObj.transform.localPosition = Vector3.zero;
            gateObj.transform.localScale = Vector3.one;

            SpriteRenderer gateSr = gateObj.AddComponent<SpriteRenderer>();
            gateSr.sprite = openSprite != null ? openSprite : closedSprite;
            gateSr.material = litMat;
            gateSr.sortingOrder = -2;

            GameObject lightObj = new GameObject("DoorLockLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D lockLight = lightObj.AddComponent<Light2D>();
            lockLight.lightType = Light2D.LightType.Point;
            lockLight.color = new Color(1f, 0.2f, 0.32f);
            lockLight.intensity = 1.45f;
            lockLight.pointLightInnerRadius = 0.2f;
            lockLight.pointLightOuterRadius = 2.4f;
            lockLight.falloffIntensity = 0.65f;
            lockLight.shadowsEnabled = false;
            lockLight.enabled = false;

            DungeonDoor door = go.AddComponent<DungeonDoor>();
            door.openSprite = openSprite;
            door.closedSprite = closedSprite;
            door.doorRenderer = gateSr;
            door.lockGlowRenderer = null;
            door.lockLight = lockLight;
            door.doorCollider = col;
            door.SetLocked(false);

            return door;
        }
    }
}
