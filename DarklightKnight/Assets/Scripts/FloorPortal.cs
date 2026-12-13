using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class FloorPortal : MonoBehaviour, IInteractable
    {
        public Sprite[] portalFrames;
        public Light2D portalLight;
        public float animFps = 8f;
        public bool isFinalFloor;

        public bool IsActive { get; private set; }

        private SpriteRenderer _sr;
        private float _animTimer;
        private int _frameIndex;

        public string InteractionPrompt => IsFinalFloorResolved()
            ? Loc.Get("interact.portal_victory")
            : Loc.Get("interact.portal_next");

        public Vector3 Position => transform.position;

        public bool CanInteract => IsActive && (DungeonGenerator.Instance == null || !DungeonGenerator.Instance.RunVictory);

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (portalLight == null) portalLight = GetComponentInChildren<Light2D>();
            SetPortalActive(false);
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        private bool IsFinalFloorResolved()
        {
            if (isFinalFloor) return true;
            if (DungeonGenerator.Instance != null)
            {
                return DungeonGenerator.Instance.CurrentFloor >= DungeonGenerator.Instance.maxFloors;
            }
            return false;
        }

        public void SetPortalActive(bool active)
        {
            IsActive = active;

            if (_sr != null)
            {
                _sr.color = active
                    ? new Color(1.25f, 1.35f, 1.5f, 1f)
                    : new Color(0.32f, 0.36f, 0.44f, 0.8f);
            }

            if (portalLight != null)
            {
                portalLight.intensity = active ? 2.1f : 0.45f;
                portalLight.pointLightOuterRadius = active ? 3.8f : 1.7f;
            }
        }

        public void SetRoomActive(bool roomActive)
        {
            if (portalLight != null)
            {
                portalLight.enabled = roomActive;
            }
        }

        private void Update()
        {
            if (!IsActive || _sr == null || portalFrames == null || portalFrames.Length == 0) return;

            _animTimer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, animFps);
            if (_animTimer >= frameDuration)
            {
                _animTimer -= frameDuration;
                _frameIndex = (_frameIndex + 1) % portalFrames.Length;
                if (portalFrames[_frameIndex] != null)
                {
                    _sr.sprite = portalFrames[_frameIndex];
                }
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (!CanInteract) return;

            if (DungeonGenerator.Instance != null)
            {
                DungeonGenerator.Instance.AdvanceFloor();
            }
        }

        public static FloorPortal Create(Vector3 position, Sprite[] portalFrames, Material unlitMat, bool isFinalFloor, Transform parent)
        {
            GameObject go = new GameObject("FloorPortal");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (portalFrames != null && portalFrames.Length > 0 && portalFrames[0] != null)
            {
                sr.sprite = portalFrames[0];
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                go.transform.localScale = Vector3.one * 1.15f;
            }
            sr.material = unlitMat != null ? unlitMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = -2;

            GameObject lightObj = new GameObject("PortalLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(0.22f, 0.92f, 1f);
            light2D.intensity = 0.45f;
            light2D.pointLightInnerRadius = 0.55f;
            light2D.pointLightOuterRadius = 3.8f;
            light2D.falloffIntensity = 0.58f;
            light2D.shadowsEnabled = false;

            FloorPortal portal = go.AddComponent<FloorPortal>();
            portal.portalFrames = portalFrames;
            portal.portalLight = light2D;
            portal.isFinalFloor = isFinalFloor;
            portal.SetPortalActive(false);
            return portal;
        }
    }
}
