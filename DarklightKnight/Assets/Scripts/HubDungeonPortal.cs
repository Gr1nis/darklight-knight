using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarklightKnight
{
    public class HubDungeonPortal : MonoBehaviour, IInteractable
    {
        [Header("Portal Visuals")]
        public Sprite[] portalFrames;
        public Light2D portalLight;
        public float animFps = 8f;

        private SpriteRenderer _sr;
        private float _animTimer;
        private int _frameIndex;
        private bool _entering;

        public string InteractionPrompt => Loc.Get("hub.enter_dungeon");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_entering;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (portalLight == null)
            {
                portalLight = GetComponentInChildren<Light2D>(true);
            }

            if (portalLight == null)
            {
                GameObject lightObj = new GameObject("HubPortalLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = Vector3.zero;
                portalLight = lightObj.AddComponent<Light2D>();
                portalLight.lightType = Light2D.LightType.Point;
                portalLight.shadowsEnabled = false;
            }

            portalLight.color = new Color(0.22f, 0.94f, 1f);
            portalLight.intensity = 2.6f;
            portalLight.pointLightInnerRadius = 0.6f;
            portalLight.pointLightOuterRadius = 4.6f;
            portalLight.falloffIntensity = 0.55f;

            if (_sr != null && portalFrames != null && portalFrames.Length > 0 && portalFrames[0] != null)
            {
                _sr.sprite = portalFrames[0];
            }
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        private void Update()
        {
            if (_sr != null && portalFrames != null && portalFrames.Length > 0)
            {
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

            if (portalLight != null)
            {
                portalLight.intensity = 2.6f + Mathf.Sin(Time.time * 5.2f) * 0.35f;
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_entering) return;
            _entering = true;

            ModalManager.CleanupPoolsBeforeSceneLoad();
            AudioManager.PlaySfx(SfxId.PerkSelect);
            SceneManager.LoadScene("DungeonRun");
        }
    }
}
