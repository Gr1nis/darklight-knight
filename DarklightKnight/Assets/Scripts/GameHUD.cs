using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        [Header("Knight HUD")]
        public Sprite plateArt;
        public Sprite slotArt;
        public Sprite selectedArt;
        public Sprite keyArt;
        public Sprite hotkeyArt;
        public Sprite trackArt;
        public Sprite hpArt;
        public Sprite armorArt;
        public Sprite manaArt;
        public Sprite heartArt;
        public Sprite shieldArt;
        public Sprite boltArt;
        public Sprite coinArt;
        public Sprite lanternArt;
        public Sprite dashArt;

        [Header("Perks, prompts and boss")]
        public Sprite slotIdleSprite;
        public Sprite bossBarFrameSprite;
        public Sprite barBgSprite;
        public Sprite keycapSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        private Canvas _canvas;

        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Color Cream = new Color32(255, 246, 224, 255);
        private static readonly Color Gold = new Color32(255, 201, 49, 255);

        private class Meter
        {
            public Image Track;
            public Text Number;
            public readonly List<Image> Cells = new List<Image>();
            public int Value = -1, Max = -1;
        }

        private class Ability
        {
            public Image Icon;
            public Text Label;
            public int Tenths = -1;
        }

        private Meter _hp, _shield, _energy;
        private Ability _flare, _dash;
        private Text _coinsText, _weaponName, _floorText, _subHeaderText;
        private int _lastCoins = -1, _lastFloor = -1;
        private WeaponSO _lastWeapon;
        private readonly Image[] _slotPanels = new Image[2];
        private readonly Image[] _slotIcons = new Image[2];
        private readonly Image[] _slotKeys = new Image[2];
        private RectTransform _perkStripRoot;
        private readonly List<GameObject> _perkIconObjs = new List<GameObject>();
        private int _lastPerkCount = -1;

        private GameObject _roomClearedRoot;
        private CanvasGroup _roomClearedGroup;
        private RectTransform _roomClearedRect;
        private Text _roomClearedTitle;
        private Text _roomClearedSub;
        private float _roomClearedTimer;
        private const float RoomClearedDuration = 2.2f;

        // Animated Top-Center Notification Toast (Shrines, Statues, Events, Floor, Boss)
        private GameObject _toastRoot;
        private CanvasGroup _toastGroup;
        private RectTransform _toastRect;
        private Text _toastText;
        private Image _toastTopAccent;
        private Image _toastBottomAccent;
        private float _toastTimer;
        private float _toastTotalDuration = 2.8f;

        // Perk Hover Tooltip Card
        private GameObject _perkTooltipRoot;
        private Text _perkTooltipTitle;
        private Text _perkTooltipDesc;

        // Subtle Full-Screen Damage Flash
        private Image _damageFlashImg;
        private float _damageFlashTimer;
        private Color _damageFlashColor;

        private class PerkHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public PerkId perkId;
            public int rank;
            public void OnPointerEnter(PointerEventData eventData) => GameHUD.Instance?.ShowPerkTooltip(perkId, rank);
            public void OnPointerExit(PointerEventData eventData) => GameHUD.Instance?.HidePerkTooltip();
        }

        // Bottom-Center Boss Bar & Interact Prompt
        private GameObject _bossBarRoot;
        private Image _bossFrameImg;
        private Text _bossTitleText;
        private PixelBar _bossHpBar;

        private GameObject _interactPromptRoot;
        private Text _interactPromptText;

        private PlayerCombat _cachedCombat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            PixelUIHelper.SetFonts(primaryFont, bodyFont);
        }

        private void OnEnable()
        {
            Loc.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Start()
        {
            BuildHUD();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleLanguageChanged()
        {
            _lastFloor = -1;
            if (_weaponName != null) _weaponName.text = "";
            if (_flare != null) _flare.Tenths = -1;
            if (_dash != null) _dash.Tenths = -1;
            if (_roomClearedTitle != null)
            {
                _roomClearedTitle.text = Loc.Get("hud.room_cleared");
            }
            if (_roomClearedSub != null)
            {
                _roomClearedSub.text = Loc.Get("hud.room_cleared_sub");
            }
        }

        public void ShowRoomClearedBanner()
        {
            if (_roomClearedRoot == null) return;
            _roomClearedTitle.text = Loc.Get("hud.room_cleared");
            _roomClearedSub.text = Loc.Get("hud.room_cleared_sub");
            _roomClearedTimer = RoomClearedDuration;
            _roomClearedRoot.SetActive(true);
            if (_roomClearedGroup != null) _roomClearedGroup.alpha = 1f;
        }

        public static void ShowToast(string message, Color? accent = null, float duration = 2.8f)
        {
            if (Instance == null || string.IsNullOrEmpty(message)) return;
            Instance.ShowToastInternal(message, accent ?? new Color(1f, 0.88f, 0.42f, 1f), Mathf.Max(1.0f, duration));
        }

        private void ShowToastInternal(string message, Color accent, float duration)
        {
            if (_toastRoot == null) return;
            _toastText.text = message;
            _toastText.color = Color.Lerp(accent, Color.white, 0.45f);
            if (_toastTopAccent != null) _toastTopAccent.color = accent;
            if (_toastBottomAccent != null) _toastBottomAccent.color = new Color(accent.r, accent.g, accent.b, 0.55f);
            _toastTotalDuration = duration;
            _toastTimer = duration;
            _toastRoot.SetActive(true);
            if (_toastGroup != null) _toastGroup.alpha = 1f;
        }

        public void TriggerDamageFlash(bool shieldHit)
        {
            if (_damageFlashImg == null) return;
            _damageFlashColor = shieldHit
                ? new Color(0.24f, 0.82f, 1f, 0.24f)
                : new Color(0.96f, 0.12f, 0.18f, 0.30f);
            _damageFlashTimer = 0.26f;
            _damageFlashImg.color = _damageFlashColor;
            _damageFlashImg.enabled = true;
        }

        public void ShowPerkTooltip(PerkId id, int rank)
        {
            if (_perkTooltipRoot == null || !Cursor.visible) return;
            string rankStr = Loc.Format("perk.rank", Mathf.Max(1, rank));
            _perkTooltipTitle.text = $"{Loc.PerkTitle(id).ToUpperInvariant()}  ({rankStr})";
            _perkTooltipDesc.text = Loc.PerkDesc(id);
            _perkTooltipRoot.SetActive(true);
        }

        public void HidePerkTooltip()
        {
            if (_perkTooltipRoot != null) _perkTooltipRoot.SetActive(false);
        }

        private void BuildHUD()
        {
            _canvas = PixelUIHelper.CreateCanvas("GameHUD_Canvas", 10, transform);
            Transform root = _canvas.transform;

            BuildDamageFlashOverlay(root);
            BuildTopLeftStats(root);
            BuildBottomLeftWeapons(root);
            BuildFloorAndPerks(root);
            BuildPerkTooltip(root);
            BuildToastBanner(root);
            BuildRoomClearedBanner(root);
            BuildBottomCenterBossAndPrompt(root);
        }

        private void BuildDamageFlashOverlay(Transform root)
        {
            GameObject flashObj = new GameObject("DamageFlashOverlay");
            flashObj.transform.SetParent(root, false);
            RectTransform rt = flashObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _damageFlashImg = flashObj.AddComponent<Image>();
            _damageFlashImg.color = Color.clear;
            _damageFlashImg.raycastTarget = false;
            _damageFlashImg.enabled = false;
        }

        private void BuildPerkTooltip(Transform root)
        {
            Image panel = PixelUIHelper.CreatePanel(
                root,
                null,
                new Vector2(360f, 74f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -96f),
                new Color(0.035f, 0.048f, 0.085f, 0.94f));
            panel.raycastTarget = false;
            Outline rim = panel.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.95f, 0.82f, 0.36f, 0.85f);
            rim.effectDistance = new Vector2(1f, -1f);

            _perkTooltipTitle = PixelUIHelper.CreateText(
                panel.transform,
                "",
                11,
                new Color(1f, 0.90f, 0.48f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _perkTooltipTitle.rectTransform.offsetMin = new Vector2(10f, 42f);
            _perkTooltipTitle.rectTransform.offsetMax = new Vector2(-10f, -8f);

            _perkTooltipDesc = PixelUIHelper.CreateText(
                panel.transform,
                "",
                13,
                new Color(0.88f, 0.94f, 1f, 1f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                false);
            _perkTooltipDesc.rectTransform.offsetMin = new Vector2(12f, 6f);
            _perkTooltipDesc.rectTransform.offsetMax = new Vector2(-12f, -30f);

            _perkTooltipRoot = panel.gameObject;
            _perkTooltipRoot.SetActive(false);
        }

        private void BuildToastBanner(Transform root)
        {
            GameObject toastObj = new GameObject("ToastBanner");
            toastObj.transform.SetParent(root, false);
            _toastRect = toastObj.AddComponent<RectTransform>();
            _toastRect.anchorMin = new Vector2(0.5f, 1f);
            _toastRect.anchorMax = new Vector2(0.5f, 1f);
            _toastRect.pivot = new Vector2(0.5f, 1f);
            _toastRect.anchoredPosition = new Vector2(0f, -104f);
            _toastRect.sizeDelta = new Vector2(540f, 40f);

            _toastGroup = toastObj.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;

            Image bg = toastObj.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.055f, 0.10f, 0.88f);
            bg.raycastTarget = false;

            _toastTopAccent = CreateAccentLineImg(toastObj.transform, true, new Color(1f, 0.88f, 0.42f, 0.95f));
            _toastBottomAccent = CreateAccentLineImg(toastObj.transform, false, new Color(1f, 0.88f, 0.42f, 0.55f));

            _toastText = PixelUIHelper.CreateText(
                toastObj.transform,
                "",
                14,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                false);
            _toastText.rectTransform.offsetMin = new Vector2(16f, 4f);
            _toastText.rectTransform.offsetMax = new Vector2(-16f, -4f);

            _toastRoot = toastObj;
            _toastRoot.SetActive(false);
        }

        private static Image CreateAccentLineImg(Transform parent, bool top, Color color)
        {
            GameObject line = new GameObject(top ? "TopAccent" : "BottomAccent");
            line.transform.SetParent(parent, false);
            RectTransform rt = line.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(0.96f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 2f);
            Image img = line.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image Panel(Transform parent, Sprite art, Vector2 anchor, int x, int y, int w, int h)
        {
            Image panel = PixelUIHelper.CreatePanel(parent, art, new Vector2(w, h), anchor, new Vector2(x, y));
            panel.raycastTarget = false;
            return panel;
        }

        private static Text Label(Transform parent, string value, int size, Vector2 anchor,
            int x, int y, int width, TextAnchor align = TextAnchor.MiddleCenter)
        {
            Text label = PixelUIHelper.CreateText(parent, value, size, Cream, align, usePrimaryFont: true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.supportRichText = false;
            RectTransform rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(align == TextAnchor.MiddleLeft ? 0f : 0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, size + 8);
            rt.anchoredPosition = new Vector2(x, y);
            return label;
        }

        private static Image Icon(Transform parent, Sprite art, Vector2 anchor, int x, int y, int w, int h)
        {
            Image icon = PixelUIHelper.CreateIcon(parent, art, new Vector2(w, h));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = anchor;
            icon.rectTransform.anchoredPosition = new Vector2(x, y);
            return icon;
        }

        private void BuildTopLeftStats(Transform root)
        {
            Transform plate = Panel(root, plateArt, TopLeft, 14, -14, 346, 138).transform;
            _hp = BuildMeter(plate, heartArt, -32);
            _shield = BuildMeter(plate, shieldArt, -70);
            _energy = BuildMeter(plate, boltArt, -108);
            _energy.Cells.Add(Panel(_energy.Track.transform, manaArt, TopLeft, 4, -4, 172, 16));
            Icon(root, coinArt, TopLeft, 42, -176, 28, 28);
            _coinsText = Label(root, "", 32, TopLeft, 66, -176, 210, TextAnchor.MiddleLeft);
        }

        private Meter BuildMeter(Transform plate, Sprite art, int y)
        {
            Icon(plate, art, TopLeft, 40, y, 34, 34);
            return new Meter
            {
                Track = Panel(plate, trackArt, TopLeft, 68, y + 12, 180, 24),
                Number = Label(plate, "", 32, TopLeft, 296, y, 88)
            };
        }

        private void BuildBottomLeftWeapons(Transform root)
        {
            _weaponName = Label(root, "", 32, Vector2.zero, 30, 154, 460, TextAnchor.MiddleLeft);
            for (int i = 0; i < _slotPanels.Length; i++)
            {
                Image slot = Panel(root, slotArt, Vector2.zero, 30 + 116 * i, 24, 102, 100);
                _slotPanels[i] = slot;
                _slotIcons[i] = Icon(slot.transform, null, TopLeft, 52, -56, 76, 56);
                _slotIcons[i].enabled = false;
                _slotKeys[i] = Panel(slot.transform, keyArt, TopLeft, 0, 2, 38, 36);
                Label(_slotKeys[i].transform, (i + 1).ToString(), 32, Vector2.one * 0.5f, 0, 0, 38);
            }
            _flare = BuildAbility(root, 94, "Q", 46, lanternArt);
            _dash = BuildAbility(root, 26, "Shift", 76, dashArt);
        }

        private Ability BuildAbility(Transform root, int bottom, string key, int keyWidth, Sprite art)
        {
            Transform plate = Panel(root, plateArt, Vector2.right, -24, bottom, 278, 60).transform;
            Image cap = Panel(plate, keyArt, TopLeft, 18, -12, keyWidth, 36);
            Label(cap.transform, key, key.Length == 1 ? 32 : 24, Vector2.one * 0.5f, 0, 0, keyWidth);
            return new Ability
            {
                Icon = Icon(plate, art, TopLeft, keyWidth + 56, -30, 42, 44),
                Label = Label(plate, "", 32, TopLeft, keyWidth + 94, -30, 112, TextAnchor.MiddleLeft)
            };
        }

        private void BuildFloorAndPerks(Transform root)
        {
            _floorText = Label(root, "", 32, Vector2.one, -138, -26, 260);
            _floorText.color = Gold;
            _subHeaderText = Label(root, "", 24, Vector2.one, -138, -58, 264);

            GameObject stripObj = new GameObject("PerkIconStrip");
            stripObj.transform.SetParent(root, false);
            _perkStripRoot = stripObj.AddComponent<RectTransform>();
            _perkStripRoot.anchorMin = new Vector2(0.5f, 1f);
            _perkStripRoot.anchorMax = new Vector2(0.5f, 1f);
            _perkStripRoot.pivot = new Vector2(0.5f, 1f);
            _perkStripRoot.anchoredPosition = new Vector2(0f, -16f);
            _perkStripRoot.sizeDelta = new Vector2(380f, 34f);

            HorizontalLayoutGroup hlg = stripObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        private void BuildRoomClearedBanner(Transform root)
        {
            GameObject bannerObj = new GameObject("RoomClearedBanner");
            bannerObj.transform.SetParent(root, false);
            _roomClearedRect = bannerObj.AddComponent<RectTransform>();
            _roomClearedRect.anchorMin = new Vector2(0.5f, 0.72f);
            _roomClearedRect.anchorMax = new Vector2(0.5f, 0.72f);
            _roomClearedRect.pivot = new Vector2(0.5f, 0.5f);
            _roomClearedRect.anchoredPosition = Vector2.zero;
            _roomClearedRect.sizeDelta = new Vector2(460f, 64f);

            _roomClearedGroup = bannerObj.AddComponent<CanvasGroup>();
            _roomClearedGroup.blocksRaycasts = false;
            _roomClearedGroup.interactable = false;

            // Subtle dark gradient backdrop band
            Image band = bannerObj.AddComponent<Image>();
            band.color = new Color(0.04f, 0.06f, 0.12f, 0.72f);
            band.raycastTarget = false;

            // Thin top & bottom gold accent lines
            CreateAccentLine(bannerObj.transform, true, new Color(1f, 0.84f, 0.34f, 0.92f));
            CreateAccentLine(bannerObj.transform, false, new Color(0.32f, 0.92f, 1f, 0.85f));

            _roomClearedTitle = PixelUIHelper.CreateText(
                bannerObj.transform,
                Loc.Get("hud.room_cleared"),
                15,
                new Color(1f, 0.92f, 0.44f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _roomClearedTitle.rectTransform.offsetMin = new Vector2(12f, 26f);
            _roomClearedTitle.rectTransform.offsetMax = new Vector2(-12f, -10f);

            _roomClearedSub = PixelUIHelper.CreateText(
                bannerObj.transform,
                Loc.Get("hud.room_cleared_sub"),
                13,
                new Color(0.70f, 0.95f, 1f, 1f),
                TextAnchor.LowerCenter,
                FontStyle.Normal,
                true,
                false);
            _roomClearedSub.rectTransform.offsetMin = new Vector2(12f, 8f);
            _roomClearedSub.rectTransform.offsetMax = new Vector2(-12f, -34f);

            _roomClearedRoot = bannerObj;
            _roomClearedRoot.SetActive(false);
        }

        private static void CreateAccentLine(Transform parent, bool top, Color color)
        {
            GameObject line = new GameObject(top ? "TopAccent" : "BottomAccent");
            line.transform.SetParent(parent, false);
            RectTransform rt = line.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(0.92f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 2f);
            Image img = line.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private void BuildBottomCenterBossAndPrompt(Transform root)
        {
            // Gothic Boss HP Bar using dedicated bossBarFrameSprite
            GameObject bossContainer = new GameObject("BossBarContainer");
            bossContainer.transform.SetParent(root, false);
            RectTransform bRt = bossContainer.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 68f);
            bRt.sizeDelta = new Vector2(480f, 56f);

            _bossTitleText = PixelUIHelper.CreateText(
                bossContainer.transform,
                "VOID WARDEN",
                24,
                new Color(0.95f, 0.78f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _bossTitleText.rectTransform.offsetMin = new Vector2(8f, 34f);
            _bossTitleText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            Image bossFrame = PixelUIHelper.CreatePanel(
                bossContainer.transform,
                bossBarFrameSprite,
                new Vector2(480f, 30f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                bossBarFrameSprite != null ? Color.white : new Color(0.10f, 0.05f, 0.14f, 0.90f));
            bossFrame.raycastTarget = false;
            _bossFrameImg = bossFrame;

            _bossHpBar = PixelUIHelper.CreateBar(bossFrame.transform, new Color(0.68f, 0.18f, 0.88f, 1f), new Vector2(440f, 18f), Color.white, 16, barBgSprite);
            _bossHpBar.root.anchorMin = new Vector2(0f, 0.5f);
            _bossHpBar.root.anchorMax = new Vector2(1f, 0.5f);
            _bossHpBar.root.pivot = new Vector2(0.5f, 0.5f);
            _bossHpBar.root.anchoredPosition = Vector2.zero;
            _bossHpBar.root.sizeDelta = new Vector2(-36f, 18f);

            _bossBarRoot = bossContainer;
            _bossBarRoot.SetActive(false);

            // Compact dark translucent [E] Interaction Pill (no chunky stone frame!)
            Image promptPanel = PixelUIHelper.CreatePanel(
                root,
                null,
                new Vector2(410f, 34f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 16f),
                new Color(0.04f, 0.06f, 0.11f, 0.84f));
            promptPanel.raycastTarget = false;
            Outline pRim = promptPanel.gameObject.AddComponent<Outline>();
            pRim.effectColor = new Color(0.42f, 0.62f, 0.84f, 0.85f);
            pRim.effectDistance = new Vector2(1f, -1f);

            Image keycap = PixelUIHelper.CreatePanel(
                promptPanel.transform,
                keycapSprite,
                new Vector2(22f, 22f),
                new Vector2(0f, 0.5f),
                new Vector2(10f, 0f),
                keycapSprite != null ? Color.white : new Color(0.16f, 0.22f, 0.34f, 1f));
            keycap.raycastTarget = false;

            PixelUIHelper.CreateText(
                keycap.transform,
                "E",
                9,
                new Color(1f, 0.92f, 0.45f, 1f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                true);

            _interactPromptText = PixelUIHelper.CreateText(
                promptPanel.transform,
                "",
                13,
                new Color(1f, 0.94f, 0.56f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal,
                true,
                false);
            _interactPromptText.rectTransform.offsetMin = new Vector2(40f, 2f);
            _interactPromptText.rectTransform.offsetMax = new Vector2(-12f, -2f);

            _interactPromptRoot = promptPanel.gameObject;
            _interactPromptRoot.SetActive(false);
        }

        private void Update()
        {
            if (_canvas == null) return;

            UpdatePlayerStats();
            UpdateEquipment();
            UpdateFloorAndPerks();
            UpdateToastBanner();
            UpdateDamageFlash();
            UpdateRoomClearedBanner();
            UpdateBossBar();
        }

        private void UpdateToastBanner()
        {
            if (_toastRoot == null || !_toastRoot.activeSelf) return;
            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f)
            {
                _toastRoot.SetActive(false);
                return;
            }

            float elapsed = _toastTotalDuration - _toastTimer;
            if (elapsed < 0.14f)
            {
                float t = elapsed / 0.14f;
                float s = Mathf.Lerp(0.88f, 1.03f, t);
                _toastRect.localScale = new Vector3(s, s, 1f);
                _toastGroup.alpha = t;
            }
            else if (_toastTimer < 0.4f)
            {
                _toastRect.localScale = Vector3.one;
                _toastGroup.alpha = Mathf.Clamp01(_toastTimer / 0.4f);
            }
            else
            {
                _toastRect.localScale = Vector3.one;
                _toastGroup.alpha = 1f;
            }
        }

        private void UpdateDamageFlash()
        {
            if (_damageFlashImg == null || !_damageFlashImg.enabled) return;
            _damageFlashTimer -= Time.unscaledDeltaTime;
            if (_damageFlashTimer <= 0f)
            {
                _damageFlashImg.enabled = false;
                return;
            }
            float t = Mathf.Clamp01(_damageFlashTimer / 0.26f);
            _damageFlashImg.color = new Color(_damageFlashColor.r, _damageFlashColor.g, _damageFlashColor.b, _damageFlashColor.a * t);
        }

        private void UpdateRoomClearedBanner()
        {
            if (_roomClearedRoot == null || !_roomClearedRoot.activeSelf) return;

            _roomClearedTimer -= Time.unscaledDeltaTime;
            if (_roomClearedTimer <= 0f)
            {
                _roomClearedRoot.SetActive(false);
                return;
            }

            float elapsed = RoomClearedDuration - _roomClearedTimer;
            if (elapsed < 0.18f)
            {
                float t = elapsed / 0.18f;
                float scale = Mathf.Lerp(0.84f, 1.04f, t);
                _roomClearedRect.localScale = new Vector3(scale, scale, 1f);
                _roomClearedGroup.alpha = t;
            }
            else if (elapsed < 0.28f)
            {
                float t = (elapsed - 0.18f) / 0.10f;
                float scale = Mathf.Lerp(1.04f, 1f, t);
                _roomClearedRect.localScale = new Vector3(scale, scale, 1f);
                _roomClearedGroup.alpha = 1f;
            }
            else if (_roomClearedTimer < 0.45f)
            {
                _roomClearedRect.localScale = Vector3.one;
                _roomClearedGroup.alpha = Mathf.Clamp01(_roomClearedTimer / 0.45f);
            }
            else
            {
                _roomClearedRect.localScale = Vector3.one;
                _roomClearedGroup.alpha = 1f;
            }
        }

        private static void SetSegments(Meter meter, int value, int max, Sprite art)
        {
            if (value == meter.Value && max == meter.Max) return;
            if (max != meter.Max)
            {
                while (meter.Cells.Count < max)
                    meter.Cells.Add(Panel(meter.Track.transform, art, TopLeft, 4, -4, 16, 16));

                // Snap each shared boundary separately so rounding never shifts the last cell.
                for (int i = 0; i < meter.Cells.Count; i++)
                {
                    Image cell = meter.Cells[i];
                    cell.enabled = i < max;
                    if (!cell.enabled) continue;
                    int left = Mathf.RoundToInt(i * 174f / max);
                    int right = Mathf.RoundToInt((i + 1) * 174f / max);
                    cell.rectTransform.anchoredPosition = new Vector2(4 + left, -4);
                    cell.rectTransform.sizeDelta = new Vector2(right - left - 2, 16);
                }
                meter.Number.fontSize = max >= 10 ? 24 : 32;
                meter.Max = max;
            }
            for (int i = 0; i < max; i++)
                meter.Cells[i].color = i < value ? Color.white : new Color32(27, 33, 48, 255);
            meter.Number.text = $"{value}/{max}";
            meter.Value = value;
        }

        private void UpdatePlayerStats()
        {
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                SetSegments(_hp, player.CurrentHp, player.maxHp, hpArt);
                SetSegments(_shield, player.CurrentShield, player.maxShield, armorArt);
                int energy = Mathf.FloorToInt(player.CurrentEnergy);
                if (energy != _energy.Value || player.maxEnergy != _energy.Max)
                {
                    _energy.Value = energy;
                    _energy.Max = player.maxEnergy;
                    _energy.Number.text = energy.ToString();
                    float fraction = Mathf.Clamp01(energy / (float)Mathf.Max(1, player.maxEnergy));
                    _energy.Cells[0].rectTransform.sizeDelta = new Vector2(Mathf.Round(172 * fraction), 16);
                }
            }

            int coins = MetaProgression.TotalCoins;
            if (_lastCoins == coins) return;
            _lastCoins = coins;
            _coinsText.text = coins.ToString();
        }

        private static void UpdateAbility(Ability ability, float remaining, string nameKey)
        {
            int tenths = Mathf.CeilToInt(remaining * 10);
            if (ability.Tenths == tenths) return;
            ability.Tenths = tenths;
            ability.Icon.color = tenths == 0 ? Color.white : new Color(0.5f, 0.5f, 0.5f);
            ability.Label.text = tenths == 0 ? Loc.Get(nameKey) : Loc.Format("hud.cooldown", tenths * 0.1f);
        }

        private void UpdateEquipment()
        {
            PlayerController player = PlayerController.Instance;
            if (player != null && (_cachedCombat == null || _cachedCombat.gameObject != player.gameObject))
                _cachedCombat = player.GetComponent<PlayerCombat>();

            if (player == null || _cachedCombat == null)
            {
                _interactPromptRoot.SetActive(false);
                return;
            }

            WeaponSO[] slots = _cachedCombat.weaponSlots;
            for (int i = 0; i < _slotPanels.Length; i++)
            {
                bool active = _cachedCombat.ActiveSlotIndex == i;
                _slotPanels[i].sprite = active ? selectedArt : slotArt;
                _slotKeys[i].sprite = active ? hotkeyArt : keyArt;
                WeaponSO item = slots != null && i < slots.Length ? slots[i] : null;
                _slotIcons[i].sprite = item != null ? item.weaponSprite : null;
                _slotIcons[i].enabled = _slotIcons[i].sprite != null;
            }
            if (_lastWeapon != _cachedCombat.ActiveWeapon || string.IsNullOrEmpty(_weaponName.text))
            {
                _lastWeapon = _cachedCombat.ActiveWeapon;
                _weaponName.text = Loc.WeaponName(_lastWeapon);
                _weaponName.color = _lastWeapon != null ? WeaponSO.GetRarityColor(_lastWeapon.rarity) : Color.white;
            }
            UpdateAbility(_flare, _cachedCombat.FlareCooldownRemaining, "hud.flare");
            UpdateAbility(_dash, player.DashCooldownRemaining, "hud.dash");

            // Interact prompt (strip leading "[E] " if already present since keycap badge shows E)
            string prompt = _cachedCombat.NearbyInteractPrompt;
            bool showPrompt = !string.IsNullOrEmpty(prompt) && Time.timeScale > 0.01f;
            if (_interactPromptRoot.activeSelf != showPrompt)
            {
                _interactPromptRoot.SetActive(showPrompt);
            }
            if (showPrompt)
            {
                string cleanPrompt = prompt.StartsWith("[E] ") ? prompt.Substring(4) : prompt;
                _interactPromptText.text = cleanPrompt;
            }
        }

        private void UpdateFloorAndPerks()
        {
            DungeonGenerator gen = DungeonGenerator.Instance;
            int floor = gen != null ? gen.CurrentFloor : 0;
            if (_lastFloor != floor)
            {
                _lastFloor = floor;
                if (gen != null)
                {
                    _floorText.text = Loc.Format("hud.floor", floor);
                    _subHeaderText.text = Loc.BiomeName(floor);
                }
                else
                {
                    string scene = SceneManager.GetActiveScene().name;
                    _floorText.fontSize = 24;
                    _floorText.text = scene == "HubLobby" ? Loc.Get("hud.sanctuary_hub") : scene.ToUpperInvariant();
                    _subHeaderText.text = scene == "HubLobby" ? Loc.Get("hud.hub_hero_hint") : "";
                }
            }

            PerkSystem perks = PerkSystem.Instance;
            int count = perks != null && perks.ActivePerks != null ? perks.ActivePerks.Count : 0;
            if (count != _lastPerkCount)
            {
                _lastPerkCount = count;
                RebuildPerkStrip(perks);
            }
        }

        private void RebuildPerkStrip(PerkSystem perks)
        {
            HidePerkTooltip();
            for (int i = 0; i < _perkIconObjs.Count; i++)
            {
                if (_perkIconObjs[i] != null) Destroy(_perkIconObjs[i]);
            }
            _perkIconObjs.Clear();

            if (perks == null || perks.ActivePerks == null) return;

            Sprite badgeSpr = slotIdleSprite;
            HashSet<PerkId> seen = new HashSet<PerkId>();

            for (int i = 0; i < perks.ActivePerks.Count; i++)
            {
                PerkId id = perks.ActivePerks[i];
                if (!seen.Add(id)) continue;

                int rank = perks.GetRank(id);
                Image frame = PixelUIHelper.CreatePanel(
                    _perkStripRoot,
                    badgeSpr,
                    new Vector2(32f, 32f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    badgeSpr != null ? Color.white : new Color(0.08f, 0.11f, 0.18f, 0.90f));
                frame.raycastTarget = true;
                PerkHoverHandler hover = frame.gameObject.AddComponent<PerkHoverHandler>();
                hover.perkId = id;
                hover.rank = rank;

                Sprite icon = perks.GetIcon(id);
                Image iconImg = PixelUIHelper.CreateIcon(
                    frame.transform,
                    icon,
                    new Vector2(20f, 20f),
                    icon != null ? Color.white : new Color(0.5f, 0.9f, 1f, 1f));
                iconImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                iconImg.rectTransform.anchoredPosition = Vector2.zero;

                if (rank > 1)
                {
                    Text rankBadge = PixelUIHelper.CreateText(
                        frame.transform,
                        $"x{rank}",
                        8,
                        new Color(1f, 0.92f, 0.42f, 1f),
                        TextAnchor.LowerRight,
                        FontStyle.Normal,
                        true,
                        true);
                    rankBadge.rectTransform.offsetMin = Vector2.zero;
                    rankBadge.rectTransform.offsetMax = new Vector2(-2f, -1f);
                }

                _perkIconObjs.Add(frame.gameObject);
            }
        }

        private void UpdateBossBar()
        {
            BossVoidWarden boss = BossVoidWarden.ActiveBoss;
            bool show = boss != null && boss.CurrentHp > 0;

            if (_bossBarRoot.activeSelf != show)
            {
                _bossBarRoot.SetActive(show);
            }

            if (!show) return;

            float fill = boss.maxHp > 0 ? boss.CurrentHp / (float)boss.maxHp : 0f;
            bool phase2 = boss.IsPhase2;

            if (phase2)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 8f);
                if (_bossFrameImg != null) _bossFrameImg.color = new Color(1f, 0.75f, 0.78f, pulse);
                _bossHpBar.fill.color = new Color(0.95f, 0.14f, 0.26f, 1f);
                _bossTitleText.text = boss.Title + Loc.Get("hud.boss_enraged");
                _bossTitleText.color = new Color(1f, 0.45f, 0.5f, 1f);
            }
            else
            {
                if (_bossFrameImg != null) _bossFrameImg.color = Color.white;
                _bossHpBar.fill.color = new Color(0.68f, 0.22f, 0.90f, 1f);
                _bossTitleText.text = boss.Title;
                _bossTitleText.color = new Color(0.92f, 0.80f, 1f, 1f);
            }

            _bossHpBar.SetFill(fill, $"{boss.CurrentHp} / {boss.maxHp}");
        }
    }
}
