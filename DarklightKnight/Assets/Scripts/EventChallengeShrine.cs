using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class EventChallengeShrine : MonoBehaviour, IInteractable
    {
        public RoomController parentRoom;
        public Light2D shrineLight;

        private SpriteRenderer _sr;
        private bool _used;

        public string InteractionPrompt => Loc.Get("prompt.challenge");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_used;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (shrineLight == null) shrineLight = GetComponentInChildren<Light2D>();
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

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_used) return;
            _used = true;
            InteractableRegistry.Unregister(this);

            Color amberRed = new Color(1f, 0.38f, 0.14f);
            AudioManager.PlaySfx(SfxId.BossDrain);
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 1.3f, amberRed);
            LightFlash.Spawn(transform.position, amberRed, 3.2f, 5.0f, 0.45f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
            GameHUD.ShowToast(Loc.Get("toast.trial_start"), amberRed, 2.8f);

            if (shrineLight != null)
            {
                shrineLight.intensity = 0.7f;
                shrineLight.pointLightOuterRadius = 1.9f;
            }
            if (_sr != null)
            {
                _sr.color = new Color(0.62f, 0.38f, 0.32f, 1f);
            }

            if (parentRoom != null)
            {
                parentRoom.StartChallengeAmbush(OnTrialCleared);
            }
            else
            {
                OnTrialCleared();
            }
        }

        private void OnTrialCleared()
        {
            if (PlayerController.Instance != null && PlayerController.Instance.IsDead) return;
            GameHUD.ShowToast(Loc.Get("toast.trial_complete"), new Color(1f, 0.88f, 0.38f), 3.0f);
            if (PerkSelectionUI.Instance != null)
            {
                PerkSelectionUI.Instance.Show(null);
            }
        }

        public static EventChallengeShrine Create(
            Vector3 position,
            RoomController room,
            Sprite statueSprite,
            Material litMat)
        {
            Transform parent = room != null ? room.transform : null;
            GameObject go = new GameObject("EventChallengeShrine");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = statueSprite != null ? statueSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.color = new Color(1f, 0.56f, 0.34f, 1f);
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.95f, 1.05f);

            GameObject lightObj = new GameObject("ChallengeShrineLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(1f, 0.38f, 0.14f);
            light2D.intensity = 2.0f;
            light2D.pointLightInnerRadius = 0.45f;
            light2D.pointLightOuterRadius = 3.8f;
            light2D.falloffIntensity = 0.56f;
            light2D.shadowsEnabled = false;
            room?.RegisterPropLight(light2D);

            EventChallengeShrine shrine = go.AddComponent<EventChallengeShrine>();
            shrine.parentRoom = room;
            shrine.shrineLight = light2D;
            return shrine;
        }
    }
}
