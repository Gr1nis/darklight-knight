using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class PerkSelectionUI : MonoBehaviour
    {
        public static PerkSelectionUI Instance { get; private set; }

        [Header("Pixel UI Art")]
        public Sprite stoneFrameSprite;
        public Sprite modalWindowSprite;
        public Sprite perkCardSprite;
        public Sprite perkCardHoverSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        public bool IsOpen { get; private set; }

        private Canvas _canvas;
        private GameObject _modalRoot;
        private Text _headerTitle;
        private Text _headerSubtitle;
        private PerkId[] _currentChoices;
        private Action _onCompleted;

        private readonly Image[] _cardIcons = new Image[3];
        private readonly Text[] _cardTitles = new Text[3];
        private readonly Text[] _cardDescs = new Text[3];
        private readonly Text[] _cardRankTexts = new Text[3];
        private readonly Button[] _cardButtons = new Button[3];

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
            Loc.OnLanguageChanged += RefreshCardTexts;
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= RefreshCardTexts;
        }

        private void Start()
        {
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (IsOpen) ModalManager.PopModal("PerkSelect");
                Instance = null;
            }
        }

        public void ForceClose()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            _onCompleted = null;
            ModalManager.PopModal("PerkSelect");
        }

        private void RefreshCardTexts()
        {
            if (!IsOpen || _currentChoices == null) return;
            if (_headerTitle != null) _headerTitle.text = Loc.Get("perk.title");
            if (_headerSubtitle != null) _headerSubtitle.text = Loc.Get("perk.subtitle");
            PerkSystem perks = PerkSystem.Instance;
            for (int i = 0; i < 3 && i < _currentChoices.Length; i++)
            {
                PerkId id = _currentChoices[i];
                int rank = perks != null ? perks.GetRank(id) : 0;
                if (_cardTitles[i] != null) _cardTitles[i].text = Loc.PerkTitle(id).ToUpperInvariant();
                if (_cardDescs[i] != null) _cardDescs[i].text = Loc.PerkDesc(id);
                if (_cardRankTexts[i] != null) _cardRankTexts[i].text = rank > 0 ? Loc.Format("perk.rank", rank + 1) : Loc.Get("perk.new_relic");
            }
        }

        private void BuildUI()
        {
            if (_canvas != null) return;

            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("PerkSelectionUI_Canvas", 60, transform);

            Image dim = PixelUIHelper.CreateFullscreenOverlay(_canvas.transform, new Color(0.02f, 0.025f, 0.06f, 0.84f));
            _modalRoot = dim.gameObject;

            // Top Header Banner framed in sleek obsidian modal window
            Sprite headerSpr = modalWindowSprite != null ? modalWindowSprite : stoneFrameSprite;
            Image headerBanner = PixelUIHelper.CreatePanel(
                _modalRoot.transform,
                headerSpr,
                new Vector2(640f, 76f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 214f),
                headerSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.96f));
            headerBanner.raycastTarget = false;

            _headerTitle = PixelUIHelper.CreateText(
                headerBanner.transform,
                Loc.Get("perk.title"),
                16,
                new Color(1f, 0.88f, 0.44f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _headerTitle.rectTransform.offsetMin = new Vector2(18f, 34f);
            _headerTitle.rectTransform.offsetMax = new Vector2(-18f, -14f);

            _headerSubtitle = PixelUIHelper.CreateText(
                headerBanner.transform,
                Loc.Get("perk.subtitle"),
                13,
                new Color(0.68f, 0.86f, 0.96f, 1f),
                TextAnchor.LowerCenter,
                FontStyle.Normal,
                true,
                false);
            _headerSubtitle.rectTransform.offsetMin = new Vector2(18f, 12f);
            _headerSubtitle.rectTransform.offsetMax = new Vector2(-18f, -42f);

            // 3 Ornate Relic Tarot Cards (248x320 each, SpriteSwap)
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xOffset = (i - 1) * 272f;

                Button cardBtn = PixelUIHelper.CreateStoneButton(
                    _modalRoot.transform,
                    perkCardSprite != null ? perkCardSprite : stoneFrameSprite,
                    perkCardHoverSprite != null ? perkCardHoverSprite : perkCardSprite,
                    perkCardHoverSprite != null ? perkCardHoverSprite : perkCardSprite,
                    "",
                    () => SelectChoice(idx),
                    new Vector2(248f, 320f),
                    12,
                    Color.white);

                RectTransform crt = cardBtn.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(xOffset, -16f);

                // Rank tag near top
                Text rankLbl = PixelUIHelper.CreateText(
                    cardBtn.transform,
                    "NEW",
                    10,
                    new Color(0.54f, 0.94f, 1f, 1f),
                    TextAnchor.UpperCenter,
                    FontStyle.Normal,
                    true,
                    true);
                rankLbl.rectTransform.offsetMin = new Vector2(16f, 282f);
                rankLbl.rectTransform.offsetMax = new Vector2(-16f, -18f);
                _cardRankTexts[i] = rankLbl;

                // Centered 3x crisp pixel perk icon (48x48) inside the top medallion area
                Image iconImg = PixelUIHelper.CreateIcon(cardBtn.transform, null, new Vector2(48f, 48f), Color.white);
                iconImg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                iconImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                iconImg.rectTransform.pivot = new Vector2(0.5f, 1f);
                iconImg.rectTransform.anchoredPosition = new Vector2(0f, -48f);
                _cardIcons[i] = iconImg;

                // Crisp gold/cyan title (PressStart2P 12px)
                Text cardTitle = PixelUIHelper.CreateText(
                    cardBtn.transform,
                    "PERK",
                    12,
                    new Color(1f, 0.90f, 0.48f, 1f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                cardTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
                cardTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
                cardTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
                cardTitle.rectTransform.anchoredPosition = new Vector2(0f, -114f);
                cardTitle.rectTransform.sizeDelta = new Vector2(-36f, 40f);
                _cardTitles[i] = cardTitle;

                // Clean wrapped description (Silkscreen 12px)
                Text cardDesc = PixelUIHelper.CreateText(
                    cardBtn.transform,
                    "",
                    12,
                    new Color(0.86f, 0.91f, 0.98f, 1f),
                    TextAnchor.UpperCenter,
                    FontStyle.Normal,
                    true,
                    false);
                cardDesc.rectTransform.anchorMin = new Vector2(0f, 0f);
                cardDesc.rectTransform.anchorMax = new Vector2(1f, 1f);
                cardDesc.rectTransform.offsetMin = new Vector2(24f, 54f);
                cardDesc.rectTransform.offsetMax = new Vector2(-24f, -160f);
                _cardDescs[i] = cardDesc;

                // Bronze [1] / [2] / [3] badge at bottom
                Text keyBadge = PixelUIHelper.CreateText(
                    cardBtn.transform,
                    $"[{i + 1}]",
                    12,
                    new Color(0.88f, 0.68f, 0.36f, 1f),
                    TextAnchor.LowerCenter,
                    FontStyle.Normal,
                    true,
                    true);
                keyBadge.rectTransform.offsetMin = new Vector2(16f, 22f);
                keyBadge.rectTransform.offsetMax = new Vector2(-16f, -264f);

                _cardButtons[i] = cardBtn;
            }

            _modalRoot.SetActive(false);
        }

        public void Show(Action onCompleted)
        {
            BuildUI();

            PerkSystem perks = PerkSystem.Instance;
            if (perks == null)
            {
                onCompleted?.Invoke();
                return;
            }

            _currentChoices = perks.RollThreeChoices();
            if (_currentChoices == null || _currentChoices.Length == 0)
            {
                onCompleted?.Invoke();
                return;
            }

            _onCompleted = onCompleted;

            if (_headerTitle != null) _headerTitle.text = Loc.Get("perk.title");
            if (_headerSubtitle != null) _headerSubtitle.text = Loc.Get("perk.subtitle");

            for (int i = 0; i < 3; i++)
            {
                bool valid = i < _currentChoices.Length;
                _cardButtons[i].gameObject.SetActive(valid);
                if (!valid) continue;

                PerkId id = _currentChoices[i];
                PerkInfo info = PerkSystem.GetInfo(id);
                Sprite icon = perks.GetIcon(id);
                int rank = perks.GetRank(id);

                _cardIcons[i].sprite = icon;
                _cardIcons[i].color = icon != null ? Color.white : new Color(0.45f, 0.92f, 1f, 1f);
                _cardTitles[i].text = Loc.PerkTitle(id).ToUpperInvariant();
                _cardTitles[i].color = rank > 0
                    ? new Color(0.48f, 0.95f, 1f, 1f)
                    : new Color(1f, 0.90f, 0.48f, 1f);
                _cardDescs[i].text = Loc.PerkDesc(id);
                _cardRankTexts[i].text = rank > 0 ? Loc.Format("perk.rank", rank + 1) : Loc.Get("perk.new_relic");
            }

            IsOpen = true;
            _modalRoot.SetActive(true);
            ModalManager.PushModal("PerkSelect", true);
        }

        private void Update()
        {
            if (!IsOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SelectChoice(0);
            else if (kb.digit2Key.wasPressedThisFrame) SelectChoice(1);
            else if (kb.digit3Key.wasPressedThisFrame) SelectChoice(2);
        }

        private void SelectChoice(int index)
        {
            if (!IsOpen || _currentChoices == null || index < 0 || index >= _currentChoices.Length) return;

            PerkId chosen = _currentChoices[index];
            PlayerController player = PlayerController.Instance;
            PlayerCombat combat = player != null ? player.GetComponent<PlayerCombat>() : null;

            PerkSystem.Instance?.ApplyPerk(chosen, player, combat);

            IsOpen = false;
            _modalRoot.SetActive(false);
            ModalManager.PopModal("PerkSelect");

            Action callback = _onCompleted;
            _onCompleted = null;
            callback?.Invoke();
        }
    }
}
