using UnityEngine;

namespace DarklightKnight
{
    public class HubUpgradeStation : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => Loc.Get("hub.soul_forge");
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
            AudioManager.PlaySfx(SfxId.PickupOrb);
            HubUpgradeUI.Instance?.Open();
        }
    }
}
