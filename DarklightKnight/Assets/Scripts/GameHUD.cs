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

        [Header("Pixel UI Kit")]
        public Sprite stoneFrameSprite;
        public Sprite barBgSprite;
        public Sprite slotFrameSprite;
        public Sprite slotActiveSprite;
        public Sprite heroBadgeSprite;

        [Header("Sleek HUD Sprites")]
        public Sprite vitalsPlateSprite;
        public Sprite portraitRingSprite;
        public Sprite slotIdleSprite;
        public Sprite keycapSprite;
        public Sprite bossBarFrameSprite;

        [Header("HUD Icons")]
        public Sprite heartSprite;
        public Sprite shieldSprite;
        public Sprite energySprite;
        public Sprite flareSprite;
        public Sprite coinSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        private Canvas _canvas;

        // Top-Left Stats
        private Image _heroPortraitImg;
        private Text _heroNameText;
        private HeroSO _lastDisplayedHero;
        private PixelBar _hpBar;
        private PixelBar _shieldBar;
        private PixelBar _energyBar;
        private Text _coinsText;

        // Bottom-Left Weapons & Flare
        private Image[] _slotPanels = new Image[2];
        private Image[] _slotIcons = new Image[2];
        private Text[] _slotKeyBadges = new Text[2];
        private Text[] _slotNameLabels = new Text[2];
        private Text[] _slotCostLabels = new Text[2];
        private PixelBar _flareBar;
        private Image _flareIconImg;

        // Top-Center Floor, Hub Hint, Perks & Room Cleared Banner
        private Text _floorText;
        private Text _subHeaderText;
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
        private bool _forceHeroRefresh;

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
            _forceHeroRefresh = true;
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
            BuildTopCenterFloorAndPerks(root);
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

        private void BuildTopLeftStats(Transform root)
        {
            // Sleek horizontal obsidian vitals plate (no chunky stone frame)
            Sprite plateSprite = vitalsPlateSprite;
            Image panel = PixelUIHelper.CreatePanel(
                root,
                plateSprite,
                new Vector2(276f, 114f),
                new Vector2(0f, 1f),
                new Vector2(16f, -14f),
                plateSprite != null ? Color.white : new Color(0.05f, 0.07f, 0.12f, 0.86f));
            panel.raycastTarget = false;

            // Portrait Ring on left side of plate
            Sprite ringSprite = portraitRingSprite != null ? portraitRingSprite : heroBadgeSprite;
            Image heroBadge = PixelUIHelper.CreatePanel(
                panel.transform,
                ringSprite,
                new Vector2(54f, 54f),
                new Vector2(0f, 1f),
                new Vector2(12f, -12f),
                ringSprite != null ? Color.white : new Color(0.10f, 0.14f, 0.22f, 0.95f));
            heroBadge.raycastTarget = false;

            _heroPortraitImg = PixelUIHelper.CreateIcon(
                heroBadge.transform,
                null,
                new Vector2(40f, 40f),
                Color.white);
            _heroPortraitImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _heroPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _heroPortraitImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _heroPortraitImg.rectTransform.anchoredPosition = Vector2.zero;
            _heroPortraitImg.enabled = false;

            // Hero Name cleanly above bars on right of portrait
            GameObject heroNameObj = new GameObject("HeroNameRow");
            heroNameObj.transform.SetParent(panel.transform, false);
            RectTransform hnRt = heroNameObj.AddComponent<RectTransform>();
            hnRt.anchorMin = new Vector2(0f, 1f);
            hnRt.anchorMax = new Vector2(1f, 1f);
            hnRt.pivot = new Vector2(0f, 1f);
            hnRt.anchoredPosition = new Vector2(74f, -10f);
            hnRt.sizeDelta = new Vector2(-86f, 20f);

            _heroNameText = PixelUIHelper.CreateText(
                heroNameObj.transform,
                "KNIGHT",
                10,
                new Color(0.92f, 0.96f, 1f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal,
                true,
                true);

            // Compact slim HP / SHD / EN bars
            float barX = 74f;
            _hpBar = CreateSlimStatRow(panel.transform, heartSprite, new Color(0.88f, 0.20f, 0.26f, 1f), new Color(1f, 0.35f, 0.4f, 1f), barX, -34f);
            _shieldBar = CreateSlimStatRow(panel.transform, shieldSprite, new Color(0.24f, 0.68f, 0.98f, 1f), new Color(0.55f, 0.85f, 1f, 1f), barX, -58f);
            _energyBar = CreateSlimStatRow(panel.transform, energySprite, new Color(0.18f, 0.86f, 0.64f, 1f), new Color(0.45f, 1f, 0.82f, 1f), barX, -82f);

            // Borderless Coin Counter right below the vitals plate (no box!)
            GameObject coinRow = new GameObject("CoinRow");
            coinRow.transform.SetParent(root, false);
            RectTransform crRt = coinRow.AddComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0f, 1f);
            crRt.anchorMax = new Vector2(0f, 1f);
            crRt.pivot = new Vector2(0f, 1f);
            crRt.anchoredPosition = new Vector2(22f, -134f);
            crRt.sizeDelta = new Vector2(180f, 22f);

            Image coinImg = PixelUIHelper.CreateIcon(
                coinRow.transform,
                coinSprite,
                new Vector2(16f, 16f),
                coinSprite != null ? Color.white : new Color(1f, 0.84f, 0.22f, 1f));
            coinImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            coinImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coinImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            coinImg.rectTransform.anchoredPosition = Vector2.zero;

            _coinsText = PixelUIHelper.CreateText(
                coinRow.transform,
                "0",
                11,
                new Color(1f, 0.88f, 0.36f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal,
                true,
                true);
            _coinsText.rectTransform.offsetMin = new Vector2(22f, 0f);
            _coinsText.rectTransform.offsetMax = Vector2.zero;
        }

        private PixelBar CreateSlimStatRow(Transform parent, Sprite icon, Color fillColor, Color fallbackIconColor, float xOffset, float yOffset)
        {
            GameObject row = new GameObject("StatRow");
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(xOffset, yOffset);
            rt.sizeDelta = new Vector2(-(xOffset + 12f), 18f);

            Image iconImg = PixelUIHelper.CreateIcon(row.transform, icon, new Vector2(15f, 15f), icon != null ? Color.white : fallbackIconColor);
            iconImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            iconImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            iconImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            iconImg.rectTransform.anchoredPosition = Vector2.zero;

            PixelBar bar = PixelUIHelper.CreateBar(row.transform, fillColor, new Vector2(160f, 16f), Color.white, 9, barBgSprite);
            bar.root.anchorMin = new Vector2(0f, 0.5f);
            bar.root.anchorMax = new Vector2(1f, 0.5f);
            bar.root.pivot = new Vector2(0f, 0.5f);
            bar.root.anchoredPosition = new Vector2(20f, 0f);
            bar.root.sizeDelta = new Vector2(-20f, 16f);
            return bar;
        }

        private void BuildBottomLeftWeapons(Transform root)
        {
            GameObject container = new GameObject("BottomLeftWeapons");
            container.transform.SetParent(root, false);
            RectTransform cRt = container.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(0f, 0f);
            cRt.pivot = new Vector2(0f, 0f);
            cRt.anchoredPosition = new Vector2(16f, 14f);
            cRt.sizeDelta = new Vector2(300f, 124f);

            Sprite idleSpr = slotIdleSprite != null ? slotIdleSprite : slotFrameSprite;

            // Two standalone sleek weapon slots (top = slot 1, middle = slot 2)
            for (int i = 0; i < 2; i++)
            {
                float yPos = i == 0 ? 80f : 34f;
                Image slotPanel = PixelUIHelper.CreatePanel(
                    container.transform,
                    idleSpr,
                    new Vector2(300f, 42f),
                    Vector2.zero,
                    new Vector2(0f, yPos),
                    idleSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.84f));
                slotPanel.raycastTarget = false;
                _slotPanels[i] = slotPanel;

                // Small keycap badge [1] / [2]
                Image keycapImg = PixelUIHelper.CreatePanel(
                    slotPanel.transform,
                    keycapSprite,
                    new Vector2(22f, 22f),
                    new Vector2(0f, 0.5f),
                    new Vector2(8f, 0f),
                    keycapSprite != null ? Color.white : new Color(0.14f, 0.18f, 0.28f, 0.95f));
                keycapImg.raycastTarget = false;

                Text keyBadge = PixelUIHelper.CreateText(
                    keycapImg.transform,
                    $"{i + 1}",
                    9,
                    new Color(0.76f, 0.94f, 1f, 1f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                _slotKeyBadges[i] = keyBadge;

                Image wIcon = PixelUIHelper.CreateIcon(slotPanel.transform, null, new Vector2(32f, 26f), Color.white);
                wIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                wIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                wIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                wIcon.rectTransform.anchoredPosition = new Vector2(36f, 0f);
                wIcon.enabled = false;
                _slotIcons[i] = wIcon;

                Text wName = PixelUIHelper.CreateText(
                    slotPanel.transform,
                    Loc.Get("hud.empty_slot"),
                    12,
                    Color.white,
                    TextAnchor.MiddleLeft,
                    FontStyle.Normal,
                    true,
                    false);
                wName.rectTransform.offsetMin = new Vector2(74f, 0f);
                wName.rectTransform.offsetMax = new Vector2(-58f, 0f);
                _slotNameLabels[i] = wName;

                Text wCost = PixelUIHelper.CreateText(
                    slotPanel.transform,
                    "",
                    9,
                    new Color(0.38f, 0.96f, 0.78f, 1f),
                    TextAnchor.MiddleRight,
                    FontStyle.Normal,
                    true,
                    true);
                wCost.rectTransform.offsetMin = new Vector2(214f, 0f);
                wCost.rectTransform.offsetMax = new Vector2(-10f, 0f);
                _slotCostLabels[i] = wCost;
            }

            // Sleek Flare Bar Row (dark glass pill, no heavy frame)
            Image flarePanel = PixelUIHelper.CreatePanel(
                container.transform,
                null,
                new Vector2(300f, 26f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.04f, 0.06f, 0.11f, 0.78f));
            flarePanel.raycastTarget = false;
            Outline flareRim = flarePanel.gameObject.AddComponent<Outline>();
            flareRim.effectColor = new Color(0.24f, 0.30f, 0.42f, 0.85f);
            flareRim.effectDistance = new Vector2(1f, -1f);

            _flareIconImg = PixelUIHelper.CreateIcon(
                flarePanel.transform,
                flareSprite,
                new Vector2(18f, 18f),
                flareSprite != null ? Color.white : new Color(1f, 0.88f, 0.42f, 1f));
            _flareIconImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _flareIconImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _flareIconImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            _flareIconImg.rectTransform.anchoredPosition = new Vector2(8f, 0f);

            _flareBar = PixelUIHelper.CreateBar(flarePanel.transform, new Color(1f, 0.78f, 0.22f, 1f), new Vector2(256f, 16f), Color.white, 9, barBgSprite);
            _flareBar.root.anchorMin = new Vector2(0f, 0.5f);
            _flareBar.root.anchorMax = new Vector2(1f, 0.5f);
            _flareBar.root.pivot = new Vector2(0f, 0.5f);
            _flareBar.root.anchoredPosition = new Vector2(32f, 0f);
            _flareBar.root.sizeDelta = new Vector2(-40f, 16f);
        }

        private void BuildTopCenterFloorAndPerks(Transform root)
        {
            // Borderless sleek floor title + subtitle (zero heavy frame!)
            GameObject headerObj = new GameObject("TopCenterHeader");
            headerObj.transform.SetParent(root, false);
            RectTransform hRt = headerObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 1f);
            hRt.anchorMax = new Vector2(0.5f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -12f);
            hRt.sizeDelta = new Vector2(420f, 44f);

            _floorText = PixelUIHelper.CreateText(
                headerObj.transform,
                Loc.Get("hud.sanctuary_hub"),
                12,
                new Color(0.92f, 0.96f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _floorText.rectTransform.offsetMin = new Vector2(0f, 20f);
            _floorText.rectTransform.offsetMax = Vector2.zero;

            _subHeaderText = PixelUIHelper.CreateText(
                headerObj.transform,
                "",
                12,
                new Color(0.70f, 0.84f, 0.96f, 0.90f),
                TextAnchor.LowerCenter,
                FontStyle.Normal,
                true,
                false);
            _subHeaderText.rectTransform.offsetMin = Vector2.zero;
            _subHeaderText.rectTransform.offsetMax = new Vector2(0f, -22f);

            // Perk Icon Strip directly under header
            GameObject stripObj = new GameObject("PerkIconStrip");
            stripObj.transform.SetParent(root, false);
            _perkStripRoot = stripObj.AddComponent<RectTransform>();
            _perkStripRoot.anchorMin = new Vector2(0.5f, 1f);
            _perkStripRoot.anchorMax = new Vector2(0.5f, 1f);
            _perkStripRoot.pivot = new Vector2(0.5f, 1f);
            _perkStripRoot.anchoredPosition = new Vector2(0f, -58f);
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
                11,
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

            _bossHpBar = PixelUIHelper.CreateBar(bossFrame.transform, new Color(0.68f, 0.18f, 0.88f, 1f), new Vector2(440f, 18f), Color.white, 10, barBgSprite);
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
            UpdateWeaponSlotsAndFlare();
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

        private void UpdatePlayerStats()
        {
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                HeroSO hero = player.ActiveHero;
                if (hero != _lastDisplayedHero || _forceHeroRefresh)
                {
                    _lastDisplayedHero = hero;
                    _forceHeroRefresh = false;
                    if (hero != null)
                    {
                        if (_heroPortraitImg != null)
                        {
                            Sprite portrait = (hero.idleFrames != null && hero.idleFrames.Length > 0) ? hero.idleFrames[0] : null;
                            _heroPortraitImg.sprite = portrait;
                            _heroPortraitImg.enabled = portrait != null;
                        }
                        if (_heroNameText != null)
                        {
                            _heroNameText.text = Loc.HeroName(hero).ToUpperInvariant();
                            _heroNameText.color = Color.Lerp(hero.accentColor, Color.white, 0.25f);
                        }
                    }
                    else
                    {
                        if (_heroPortraitImg != null) _heroPortraitImg.enabled = false;
                        if (_heroNameText != null)
                        {
                            _heroNameText.text = Loc.HeroName(null).ToUpperInvariant();
                            _heroNameText.color = new Color(0.88f, 0.96f, 1f, 1f);
                        }
                    }
                }

                float hpFill = player.maxHp > 0 ? player.CurrentHp / (float)player.maxHp : 0f;
                _hpBar.SetFill(hpFill, $"{Loc.Get("hud.hp")} {player.CurrentHp}/{player.maxHp}");

                float shFill = player.maxShield > 0 ? player.CurrentShield / (float)player.maxShield : 0f;
                _shieldBar.SetFill(shFill, $"{Loc.Get("hud.shd")} {player.CurrentShield}/{player.maxShield}");

                float enFill = player.maxEnergy > 0 ? player.CurrentEnergy / player.maxEnergy : 0f;
                _energyBar.SetFill(enFill, $"{Loc.Get("hud.en")} {Mathf.FloorToInt(player.CurrentEnergy)}/{player.maxEnergy}");
            }

            _coinsText.text = $"{MetaProgression.TotalCoins} {Loc.Get("hud.gold")}";
        }

        private void UpdateWeaponSlotsAndFlare()
        {
            PlayerController player = PlayerController.Instance;
            if (player != null && (_cachedCombat == null || _cachedCombat.gameObject != player.gameObject))
            {
                _cachedCombat = player.GetComponent<PlayerCombat>();
            }

            if (_cachedCombat == null)
            {
                if (_interactPromptRoot != null) _interactPromptRoot.SetActive(false);
                return;
            }

            Sprite idleSpr = slotIdleSprite != null ? slotIdleSprite : slotFrameSprite;

            for (int i = 0; i < 2; i++)
            {
                WeaponSO w = (_cachedCombat.weaponSlots != null && i < _cachedCombat.weaponSlots.Length)
                    ? _cachedCombat.weaponSlots[i]
                    : null;
                bool active = _cachedCombat.ActiveSlotIndex == i;

                Sprite targetFrame = active && slotActiveSprite != null ? slotActiveSprite : idleSpr;
                if (_slotPanels[i].sprite != targetFrame && targetFrame != null)
                {
                    _slotPanels[i].sprite = targetFrame;
                }
                _slotPanels[i].color = active ? Color.white : new Color(0.76f, 0.80f, 0.88f, 0.88f);

                _slotKeyBadges[i].color = active
                    ? new Color(1f, 0.92f, 0.45f, 1f)
                    : new Color(0.62f, 0.72f, 0.84f, 1f);

                if (w != null && w.weaponSprite != null)
                {
                    _slotIcons[i].sprite = w.weaponSprite;
                    _slotIcons[i].enabled = true;
                }
                else
                {
                    _slotIcons[i].enabled = false;
                }

                if (w != null)
                {
                    Color rarityCol = WeaponSO.GetRarityColor(w.rarity);
                    _slotNameLabels[i].text = Loc.WeaponName(w);
                    _slotNameLabels[i].color = active ? rarityCol : Color.Lerp(rarityCol, new Color(0.55f, 0.58f, 0.65f, 1f), 0.35f);

                    int enCost = Mathf.RoundToInt(w.energyCost);
                    _slotCostLabels[i].text = $"{enCost} {Loc.Get("hud.en")}";
                    _slotCostLabels[i].color = enCost <= 0
                        ? new Color(0.42f, 0.96f, 0.66f, 1f)
                        : new Color(0.46f, 0.88f, 1f, 1f);
                }
                else
                {
                    _slotNameLabels[i].text = Loc.Get("hud.empty_slot");
                    _slotNameLabels[i].color = new Color(0.52f, 0.56f, 0.66f, 1f);
                    _slotCostLabels[i].text = "";
                }
            }

            // Flare cooldown
            float rem = _cachedCombat.FlareCooldownRemaining;
            float cd = Mathf.Max(0.01f, _cachedCombat.flareCooldown);
            if (rem <= 0.05f)
            {
                _flareBar.fill.color = new Color(1f, 0.82f, 0.24f, 1f);
                _flareBar.SetFill(1f, Loc.Get("hud.flare_ready"));
            }
            else
            {
                _flareBar.fill.color = new Color(0.56f, 0.44f, 0.20f, 1f);
                _flareBar.SetFill(1f - Mathf.Clamp01(rem / cd), Loc.Format("hud.flare_cd", rem));
            }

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
            if (gen != null)
            {
                _floorText.text = Loc.Format("hud.floor", gen.CurrentFloor, gen.maxFloors);
                if (_subHeaderText != null)
                {
                    _subHeaderText.text = Loc.BiomeName(gen.CurrentFloor);
                }
            }
            else
            {
                string sceneName = SceneManager.GetActiveScene().name;
                if (sceneName == "HubLobby")
                {
                    _floorText.text = Loc.Get("hud.sanctuary_hub");
                    if (_subHeaderText != null)
                    {
                        _subHeaderText.text = Loc.Get("hud.hub_hero_hint");
                    }
                }
                else
                {
                    _floorText.text = sceneName.ToUpperInvariant();
                    if (_subHeaderText != null) _subHeaderText.text = "";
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

            Sprite badgeSpr = slotIdleSprite != null ? slotIdleSprite : slotFrameSprite;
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
                _bossTitleText.text = Loc.Get("hud.boss_phase2");
                _bossTitleText.color = new Color(1f, 0.45f, 0.5f, 1f);
            }
            else
            {
                if (_bossFrameImg != null) _bossFrameImg.color = Color.white;
                _bossHpBar.fill.color = new Color(0.68f, 0.22f, 0.90f, 1f);
                _bossTitleText.text = Loc.Get("hud.boss_name");
                _bossTitleText.color = new Color(0.92f, 0.80f, 1f, 1f);
            }

            _bossHpBar.SetFill(fill, $"{boss.CurrentHp} / {boss.maxHp}");
        }
    }
}
