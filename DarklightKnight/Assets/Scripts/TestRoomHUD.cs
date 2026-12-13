using UnityEngine;

namespace DarklightKnight
{
    public class TestRoomHUD : MonoBehaviour
    {
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _promptStyle;
        private Texture2D _whiteTex;
        private static string _toastMessage;
        private static float _toastUntilTime;

        public static void ShowToast(string message, float duration = 2.5f)
        {
            _toastMessage = message;
            _toastUntilTime = Time.unscaledTime + duration;
            GameHUD.ShowToast(message, null, duration);
        }

        private void Awake()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void OnDestroy()
        {
            if (_whiteTex != null)
            {
                Destroy(_whiteTex);
            }
        }

        private void InitStyles()
        {
            if (_labelStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            _labelStyle.normal.textColor = Color.white;

            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Normal
            };
            _smallStyle.normal.textColor = new Color(0.88f, 0.92f, 0.98f, 1f);

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _promptStyle.normal.textColor = new Color(1f, 0.92f, 0.45f, 1f);
        }

        private void DrawBar(Rect rect, float fill, Color fillColor, string text)
        {
            GUI.color = new Color(0.08f, 0.09f, 0.14f, 0.88f);
            GUI.DrawTexture(rect, _whiteTex);

            Rect inner = new Rect(rect.x + 2, rect.y + 2, (rect.width - 4) * Mathf.Clamp01(fill), rect.height - 4);
            GUI.color = fillColor;
            GUI.DrawTexture(inner, _whiteTex);

            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 8, rect.y + 1, rect.width, rect.height), text, _labelStyle);
        }

        private void DrawWeaponSlot(Rect rect, int slotNumber, WeaponSO weapon, bool isActive)
        {
            Color borderColor = isActive
                ? (weapon != null ? weapon.rarityColor : Color.cyan)
                : new Color(0.25f, 0.28f, 0.36f, 0.8f);

            GUI.color = borderColor;
            GUI.DrawTexture(rect, _whiteTex);

            Rect inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            GUI.color = isActive ? new Color(0.12f, 0.15f, 0.22f, 0.95f) : new Color(0.06f, 0.07f, 0.11f, 0.88f);
            GUI.DrawTexture(inner, _whiteTex);

            GUI.color = Color.white;
            string text = weapon != null
                ? $"[{slotNumber}] {weapon.weaponName} ({weapon.energyCost:0} EN)"
                : $"[{slotNumber}] Empty";

            Color prevText = _labelStyle.normal.textColor;
            _labelStyle.normal.textColor = isActive ? Color.white : new Color(0.65f, 0.7f, 0.78f, 1f);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 5f, rect.width - 16f, rect.height - 8f), text, _labelStyle);
            _labelStyle.normal.textColor = prevText;
        }

        private void OnGUI()
        {
            if (GameHUD.Instance != null) return;

            InitStyles();
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            PlayerCombat combat = player.GetComponent<PlayerCombat>();

            // Top-Left: Soul Knight Stats (HP / Shield / Energy)
            DrawBar(new Rect(18, 16, 210, 24), player.CurrentHp / (float)player.maxHp, new Color(0.85f, 0.2f, 0.25f), $"HP: {player.CurrentHp} / {player.maxHp}");
            DrawBar(new Rect(18, 46, 210, 24), player.CurrentShield / (float)player.maxShield, new Color(0.35f, 0.65f, 0.95f), $"SHIELD: {player.CurrentShield} / {player.maxShield}");
            DrawBar(new Rect(18, 76, 210, 24), player.CurrentEnergy / player.maxEnergy, new Color(0.25f, 0.85f, 0.65f), $"ENERGY: {Mathf.FloorToInt(player.CurrentEnergy)} / {player.maxEnergy}");

            // Top-Right: Enemies & Controls (shifted below Minimap if present)
            bool hasMinimap = MinimapHUD.Instance != null;
            float controlsY = hasMinimap ? 172f : 16f;
            float controlsW = 282f;
            float controlsX = Screen.width - controlsW - 18f;
            GUI.Box(new Rect(controlsX, controlsY, controlsW, 152), "", _boxStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 6f, 260, 22), $"Enemies Alive: {EnemyAI.AliveCount}", _labelStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 32f, 260, 20), "WASD: Move  |  Space: Dash", _smallStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 54f, 260, 20), "LMB: Shoot  |  RMB/Q: Flare", _smallStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 76f, 260, 20), "1/2/Scroll/Tab: Switch Weapon", _smallStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 98f, 260, 20), hasMinimap ? "E: Interact / Swap Weapon" : "E: Pickup/Swap Weapon", _smallStyle);
            GUI.Label(new Rect(controlsX + 12f, controlsY + 120f, 260, 20), hasMinimap ? "R: Restart Run" : "R: Restart Test Room", _smallStyle);

            // Bottom-Left: 2 Weapon Slots + Flare Cooldown
            if (combat != null)
            {
                WeaponSO slot0 = (combat.weaponSlots != null && combat.weaponSlots.Length > 0) ? combat.weaponSlots[0] : null;
                WeaponSO slot1 = (combat.weaponSlots != null && combat.weaponSlots.Length > 1) ? combat.weaponSlots[1] : null;

                DrawWeaponSlot(new Rect(18, Screen.height - 114, 300, 32), 1, slot0, combat.ActiveSlotIndex == 0);
                DrawWeaponSlot(new Rect(18, Screen.height - 78, 300, 32), 2, slot1, combat.ActiveSlotIndex == 1);

                GUI.Box(new Rect(18, Screen.height - 42, 300, 28), "", _boxStyle);
                string flareText = combat.FlareCooldownRemaining <= 0.05f
                    ? "Flare (RMB/Q): READY"
                    : $"Flare (RMB/Q): {combat.FlareCooldownRemaining:0.0}s";
                GUI.Label(new Rect(28, Screen.height - 38, 280, 22), flareText, _labelStyle);

                // Center-Bottom: Nearby Interactable / Weapon Pickup Prompt
                if (!string.IsNullOrEmpty(combat.NearbyInteractPrompt))
                {
                    Rect promptRect = new Rect(Screen.width * 0.5f - 200f, Screen.height - 78f, 400f, 36f);
                    GUI.Box(promptRect, "", _boxStyle);
                    GUI.Label(promptRect, combat.NearbyInteractPrompt, _promptStyle);
                }
            }

            if (!string.IsNullOrEmpty(_toastMessage) && Time.unscaledTime < _toastUntilTime)
            {
                Rect toastRect = new Rect(Screen.width * 0.5f - 210f, 18f, 420f, 36f);
                GUI.Box(toastRect, "", _boxStyle);
                GUI.Label(toastRect, _toastMessage, _promptStyle);
            }

            // Center banner on death, victory, or TestRoom clear
            DungeonGenerator gen = DungeonGenerator.Instance;
            if (player.IsDead)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 50, 360, 100), "", _boxStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 36, 360, 40), "YOU DIED IN THE DARK", _titleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f + 10, 360, 30), "Press [R] to Restart", _titleStyle);
            }
            else if (gen != null && gen.RunVictory)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 260, Screen.height * 0.5f - 58, 520, 116), "", _boxStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 260, Screen.height * 0.5f - 44, 520, 44), "VICTORY! YOU CONQUERED THE DARK", _titleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 260, Screen.height * 0.5f + 12, 520, 32), "[R] Play Again", _titleStyle);
            }
            else if (gen == null && EnemyAI.AliveCount == 0)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 190, 20, 380, 64), "", _boxStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 190, 26, 380, 32), "ROOM CLEARED!", _titleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 190, 56, 380, 24), "Press [R] to Respawn Enemies", _labelStyle);
            }
        }
    }
}
