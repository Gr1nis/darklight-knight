using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class HubUpgradeUI : MonoBehaviour
    {
        public static HubUpgradeUI Instance { get; private set; }

        [Header("Pixel UI Kit")]
        public Sprite stoneFrameSprite;
        public Sprite modalWindowSprite;
        public Sprite slotFrameSprite;
        public Sprite btnNormalSprite;
        public Sprite btnHoverSprite;
        public Sprite btnPressedSprite;
        public Sprite coinSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        public bool IsOpen { get; private set; }

        private struct UpgradeRowUI
        {
            public MetaUpgradeType type;
            public string titleKey;
            public string descKey;
            public Text titleText;
            public Text descText;
            public Text levelText;
            public Image[] pips;
            public Button buyButton;
            public Text buyButtonText;
        }

        private Canvas _canvas;
        private GameObject _modalRoot;
        private Text _titleText;
        private Text _closeBtnText;
        private Text _coinsHeaderText;
        private UpgradeRowUI[] _rows;

        private static readonly (MetaUpgradeType type, string titleKey, string descKey)[] UpgradeDefs =
        {
            (MetaUpgradeType.MaxHp, "forge.max_hp", "forge.max_hp_desc"),
            (MetaUpgradeType.MaxShield, "forge.max_shield", "forge.max_shield_desc"),
            (MetaUpgradeType.LanternRadius, "forge.lantern", "forge.lantern_desc"),
            (MetaUpgradeType.MaxEnergy, "forge.max_energy", "forge.max_energy_desc")
        };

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

        private void HandleLanguageChanged()
        {
            RefreshUI();
        }

        private void Start()
        {
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (IsOpen) ModalManager.PopModal("HubUpgrade");
                Instance = null;
            }
        }

        private void BuildUI()
        {
            if (_canvas != null) return;

            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("HubUpgradeUI_Canvas", 65, transform);

            Image dim = PixelUIHelper.CreateFullscreenOverlay(_canvas.transform, new Color(0.02f, 0.025f, 0.06f, 0.80f));
            _modalRoot = dim.gameObject;

            Sprite winSpr = modalWindowSprite != null ? modalWindowSprite : stoneFrameSprite;
            Image panel = PixelUIHelper.CreatePanel(
                _modalRoot.transform,
                winSpr,
                new Vector2(700f, 486f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                winSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.96f));

            _titleText = PixelUIHelper.CreateText(
                panel.transform,
                Loc.Get("forge.title"),
                15,
                new Color(1f, 0.88f, 0.42f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _titleText.rectTransform.offsetMin = new Vector2(24f, 424f);
            _titleText.rectTransform.offsetMax = new Vector2(-24f, -22f);

            // Coins badge
            GameObject coinBar = new GameObject("CoinsHeader");
            coinBar.transform.SetParent(panel.transform, false);
            RectTransform cRt = coinBar.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = new Vector2(0f, -56f);
            cRt.sizeDelta = new Vector2(220f, 28f);

            Image coinImg = PixelUIHelper.CreateIcon(
                coinBar.transform,
                coinSprite,
                new Vector2(20f, 20f),
                coinSprite != null ? Color.white : new Color(1f, 0.84f, 0.22f, 1f));
            coinImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            coinImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coinImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            coinImg.rectTransform.anchoredPosition = new Vector2(28f, 0f);

            _coinsHeaderText = PixelUIHelper.CreateText(
                coinBar.transform,
                "0 GOLD",
                13,
                new Color(1f, 0.90f, 0.36f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal,
                true,
                true);
            _coinsHeaderText.rectTransform.offsetMin = new Vector2(56f, 0f);
            _coinsHeaderText.rectTransform.offsetMax = Vector2.zero;

            // 4 Upgrade Rows
            _rows = new UpgradeRowUI[UpgradeDefs.Length];
            for (int i = 0; i < UpgradeDefs.Length; i++)
            {
                var def = UpgradeDefs[i];
                float yPos = -98f - i * 76f;

                Image rowPanel = PixelUIHelper.CreatePanel(
                    panel.transform,
                    slotFrameSprite != null ? slotFrameSprite : stoneFrameSprite,
                    new Vector2(636f, 66f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, yPos),
                    Color.white);
                rowPanel.raycastTarget = false;

                Text nameTxt = PixelUIHelper.CreateText(
                    rowPanel.transform,
                    Loc.Get(def.titleKey),
                    11,
                    Color.white,
                    TextAnchor.UpperLeft,
                    FontStyle.Normal,
                    true,
                    true);
                nameTxt.rectTransform.offsetMin = new Vector2(18f, 32f);
                nameTxt.rectTransform.offsetMax = new Vector2(-330f, -12f);

                Text descTxt = PixelUIHelper.CreateText(
                    rowPanel.transform,
                    Loc.Get(def.descKey),
                    12,
                    new Color(0.76f, 0.84f, 0.94f, 1f),
                    TextAnchor.LowerLeft,
                    FontStyle.Normal,
                    true,
                    false);
                descTxt.rectTransform.offsetMin = new Vector2(18f, 10f);
                descTxt.rectTransform.offsetMax = new Vector2(-310f, -34f);

                // Level label + 3 pips
                Text lvTxt = PixelUIHelper.CreateText(
                    rowPanel.transform,
                    "LV 0/3",
                    10,
                    new Color(0.52f, 0.94f, 1f, 1f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                lvTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                lvTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                lvTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                lvTxt.rectTransform.anchoredPosition = new Vector2(46f, 12f);
                lvTxt.rectTransform.sizeDelta = new Vector2(96f, 20f);

                Image[] pips = new Image[MetaProgression.MaxUpgradeLevel];
                for (int p = 0; p < MetaProgression.MaxUpgradeLevel; p++)
                {
                    GameObject pipObj = new GameObject($"Pip_{p}");
                    pipObj.transform.SetParent(rowPanel.transform, false);
                    RectTransform pRt = pipObj.AddComponent<RectTransform>();
                    pRt.anchorMin = new Vector2(0.5f, 0.5f);
                    pRt.anchorMax = new Vector2(0.5f, 0.5f);
                    pRt.pivot = new Vector2(0.5f, 0.5f);
                    pRt.anchoredPosition = new Vector2(20f + p * 26f, -12f);
                    pRt.sizeDelta = new Vector2(20f, 12f);

                    Image pipImg = pipObj.AddComponent<Image>();
                    pipImg.color = new Color(0.18f, 0.22f, 0.30f, 1f);
                    pipImg.raycastTarget = false;
                    pips[p] = pipImg;
                }

                MetaUpgradeType capturedType = def.type;
                Button buyBtn = PixelUIHelper.CreateStoneButton(
                    rowPanel.transform,
                    btnNormalSprite,
                    btnHoverSprite,
                    btnPressedSprite,
                    "BUY",
                    () => OnBuyClicked(capturedType),
                    new Vector2(168f, 44f),
                    11,
                    Color.white);
                RectTransform bRt = buyBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 0.5f);
                bRt.anchorMax = new Vector2(1f, 0.5f);
                bRt.pivot = new Vector2(1f, 0.5f);
                bRt.anchoredPosition = new Vector2(-14f, 0f);

                _rows[i] = new UpgradeRowUI
                {
                    type = def.type,
                    titleKey = def.titleKey,
                    descKey = def.descKey,
                    titleText = nameTxt,
                    descText = descTxt,
                    levelText = lvTxt,
                    pips = pips,
                    buyButton = buyBtn,
                    buyButtonText = buyBtn.GetComponentInChildren<Text>()
                };
            }

            // Close button
            Button closeBtn = PixelUIHelper.CreateStoneButton(
                panel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.close"),
                Close,
                new Vector2(220f, 44f),
                11,
                Color.white);
            RectTransform clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.5f, 0f);
            clRt.anchorMax = new Vector2(0.5f, 0f);
            clRt.pivot = new Vector2(0.5f, 0f);
            clRt.anchoredPosition = new Vector2(0f, 22f);
            _closeBtnText = closeBtn.GetComponentInChildren<Text>();

            _modalRoot.SetActive(false);
        }

        public void Open()
        {
            BuildUI();
            IsOpen = true;
            _modalRoot.SetActive(true);
            RefreshUI();
            ModalManager.PushModal("HubUpgrade", false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            ModalManager.PopModal("HubUpgrade");
        }

        private void Update()
        {
            if (!IsOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && ModalManager.TryConsumeEscape())
            {
                Close();
            }
        }

        private void OnBuyClicked(MetaUpgradeType type)
        {
            if (!MetaProgression.TryBuyUpgrade(type)) return;

            PlayerController.Instance?.ApplyMetaUpgrades();
            AudioManager.PlaySfx(SfxId.Buy);
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (_titleText != null) _titleText.text = Loc.Get("forge.title");
            if (_closeBtnText != null) _closeBtnText.text = Loc.Get("menu.close");

            int coins = MetaProgression.TotalCoins;
            if (_coinsHeaderText != null)
            {
                _coinsHeaderText.text = $"{coins} {Loc.Get("hud.gold")}";
            }

            if (_rows == null) return;

            for (int i = 0; i < _rows.Length; i++)
            {
                UpgradeRowUI row = _rows[i];
                if (row.titleText != null) row.titleText.text = Loc.Get(row.titleKey);
                if (row.descText != null) row.descText.text = Loc.Get(row.descKey);

                int lv = MetaProgression.GetUpgradeLevel(row.type);
                int cost = MetaProgression.GetUpgradeCost(row.type);
                bool maxed = lv >= MetaProgression.MaxUpgradeLevel;
                bool canAfford = !maxed && cost > 0 && coins >= cost;

                row.levelText.text = Loc.Format("forge.lv", lv, MetaProgression.MaxUpgradeLevel);

                for (int p = 0; p < row.pips.Length; p++)
                {
                    row.pips[p].color = p < lv
                        ? new Color(0.28f, 0.92f, 0.78f, 1f)
                        : new Color(0.14f, 0.17f, 0.25f, 1f);
                }

                row.buyButton.interactable = canAfford;
                Image btnImg = row.buyButton.GetComponent<Image>();

                if (maxed)
                {
                    row.buyButtonText.text = Loc.Get("forge.maxed");
                    row.buyButtonText.color = new Color(0.55f, 0.92f, 0.78f, 1f);
                    if (btnImg != null) btnImg.color = new Color(0.68f, 0.72f, 0.78f, 0.85f);
                }
                else
                {
                    row.buyButtonText.text = Loc.Format("forge.buy", cost);
                    row.buyButtonText.color = canAfford
                        ? new Color(1f, 0.92f, 0.48f, 1f)
                        : new Color(0.62f, 0.56f, 0.60f, 1f);
                    if (btnImg != null)
                    {
                        btnImg.color = canAfford
                            ? Color.white
                            : new Color(0.62f, 0.58f, 0.62f, 0.80f);
                    }
                }
            }
        }
    }
}
