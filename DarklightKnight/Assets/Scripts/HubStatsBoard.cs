using UnityEngine;

namespace DarklightKnight
{
    public class HubStatsBoard : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt =>
            Loc.Format("prompt.hub_stats", MetaProgression.BestFloor, MetaProgression.RunsWon);

        public Vector3 Position => transform.position;
        public bool CanInteract => true;

        private string _popupText;
        private float _popupUntilTime;
        private GUIStyle _popupStyle;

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
            string summary = Loc.Format("stats.summary", MetaProgression.TotalKills, MetaProgression.RunsWon, MetaProgression.TotalCoins);
            _popupText = summary;
            _popupUntilTime = Time.unscaledTime + 3.2f;

            GameHUD.ShowToast(summary, new Color(1f, 0.90f, 0.38f), 3.2f);
            FloatingDamageText.SpawnText(
                transform.position + Vector3.up * 0.85f,
                summary,
                new Color(1f, 0.92f, 0.42f),
                16,
                1.6f);

            AudioManager.PlaySfx(SfxId.PickupOrb);
            LightFlash.Spawn(transform.position, new Color(1f, 0.88f, 0.35f), 2.2f, 3.2f, 0.3f, true);
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_popupText) || Time.unscaledTime >= _popupUntilTime) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            if (_popupStyle == null)
            {
                _popupStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
            }

            Vector3 screenPos = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.15f);
            if (screenPos.z < 0f) return;

            float guiY = Screen.height - screenPos.y;
            float remaining = _popupUntilTime - Time.unscaledTime;
            float alpha = remaining < 0.6f ? Mathf.Clamp01(remaining / 0.6f) : 1f;

            Rect rect = new Rect(screenPos.x - 200f, guiY - 18f, 400f, 36f);
            _popupStyle.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.9f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), _popupText, _popupStyle);

            _popupStyle.normal.textColor = new Color(1f, 0.94f, 0.45f, alpha);
            GUI.Label(rect, _popupText, _popupStyle);
        }
    }
}
