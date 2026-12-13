using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    /// <summary>
    /// Centralizes modal UI state, Escape key consumption (1 modal per frame),
    /// Time.timeScale pause ref-counting, cursor/crosshair visibility, and scene pool cleanup.
    /// </summary>
    public static class ModalManager
    {
        private static readonly HashSet<string> _openModals = new HashSet<string>();
        private static readonly HashSet<string> _pauseModals = new HashSet<string>();
        private static int _lastEscConsumedFrame = -1;

        public static bool IsAnyOpen => _openModals.Count > 0;
        public static bool IsTimePaused => _pauseModals.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _openModals.Clear();
            _pauseModals.Clear();
            _lastEscConsumedFrame = -1;
        }

        public static bool TryConsumeEscape()
        {
            if (_lastEscConsumedFrame == Time.frameCount) return false;
            _lastEscConsumedFrame = Time.frameCount;
            return true;
        }

        public static void PushModal(string modalId, bool pauseTime = false)
        {
            if (string.IsNullOrEmpty(modalId)) return;
            _openModals.Add(modalId);
            if (pauseTime)
            {
                _pauseModals.Add(modalId);
            }
            ApplyState();
        }

        public static void PopModal(string modalId)
        {
            if (string.IsNullOrEmpty(modalId)) return;
            _openModals.Remove(modalId);
            _pauseModals.Remove(modalId);
            ApplyState();
        }

        public static void ClearAll()
        {
            _openModals.Clear();
            _pauseModals.Clear();
            _lastEscConsumedFrame = -1;
            Time.timeScale = 1f;
        }

        public static void CloseAllTransientModals()
        {
            if (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen)
            {
                SettingsUI.Instance.Close();
            }
            if (HeroSelectUI.Instance != null && HeroSelectUI.Instance.IsOpen)
            {
                HeroSelectUI.Instance.Close();
            }
            if (HubUpgradeUI.Instance != null && HubUpgradeUI.Instance.IsOpen)
            {
                HubUpgradeUI.Instance.Close();
            }
            if (PerkSelectionUI.Instance != null && PerkSelectionUI.Instance.IsOpen)
            {
                PerkSelectionUI.Instance.ForceClose();
            }
        }

        public static void ApplyState()
        {
            bool anyOpen = IsAnyOpen;
            bool paused = IsTimePaused;

            Time.timeScale = paused ? 0f : 1f;

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.InputLocked = anyOpen;
            }

            if (PixelCrosshair.Instance != null)
            {
                PixelCrosshair.Instance.enabled = !anyOpen;
            }

            // On MainMenu (no PlayerController), keep cursor always visible
            if (PlayerController.Instance == null)
            {
                Cursor.visible = true;
            }
            else
            {
                Cursor.visible = anyOpen;
            }
        }

        public static void CleanupPoolsBeforeSceneLoad()
        {
            MetaProgression.FlushSave();
            Projectile.ReturnAllActive();
            LightFlash.ReturnAllActive();
            PixelVFXManager.ReturnAllActive();
            BattleDecalsManager.Instance?.ClearFloorDecals();
            FlareBeacon.DestroyAllActive();
            ClearAll();
            Cursor.visible = true;
        }
    }
}
