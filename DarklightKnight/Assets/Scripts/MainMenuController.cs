using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Pixel UI Art")]
        public Sprite titleLogoSprite;
        public Sprite stoneFrameSprite;
        public Sprite modalWindowSprite;
        public Sprite btnNormalSprite;
        public Sprite btnHoverSprite;
        public Sprite btnPressedSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        private Canvas _canvas;
        private RectTransform _logoRect;
        private Vector2 _logoBasePos;
        private GameObject _controlsCard;
        private GameObject _creditsCard;

        // Localized labels for instant RU/EN refresh
        private Text _playBtnText;
        private Text _heroesBtnText;
        private Text _settingsBtnText;
        private Text _controlsBtnText;
        private Text _creditsBtnText;
        private Text _quitBtnText;

        private Text _controlsTitleText;
        private Text _controlsBodyText;
        private Text _controlsCloseText;
        private Text _creditsTitleText;
        private Text _creditsBodyText;
        private Text _creditsCloseText;

        private void Awake()
        {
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
            Time.timeScale = 1f;
            Cursor.visible = true;
            AudioManager.PlayMusic(MusicTrack.Hub);
            BuildMenuUI();
            RefreshLocalization();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
        }

        private void HandleLanguageChanged()
        {
            RefreshLocalization();
        }

        private void RefreshLocalization()
        {
            if (_playBtnText != null) _playBtnText.text = Loc.Get("menu.play");
            if (_heroesBtnText != null) _heroesBtnText.text = Loc.Get("menu.heroes");
            if (_settingsBtnText != null) _settingsBtnText.text = Loc.Get("menu.settings");
            if (_controlsBtnText != null) _controlsBtnText.text = Loc.Get("menu.controls");
            if (_creditsBtnText != null) _creditsBtnText.text = Loc.Get("menu.credits");
            if (_quitBtnText != null) _quitBtnText.text = Loc.Get("menu.quit");

            if (_controlsTitleText != null) _controlsTitleText.text = Loc.Get("menu.controls_title");
            if (_controlsBodyText != null) _controlsBodyText.text = Loc.Get("menu.controls_body");
            if (_controlsCloseText != null) _controlsCloseText.text = Loc.Get("menu.close");

            if (_creditsTitleText != null) _creditsTitleText.text = Loc.Get("menu.credits_title");
            if (_creditsBodyText != null) _creditsBodyText.text = Loc.Get("menu.credits_body");
            if (_creditsCloseText != null) _creditsCloseText.text = Loc.Get("menu.close");
        }

        private void Update()
        {
            if (!Cursor.visible)
            {
                Cursor.visible = true;
            }

            if (_logoRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 2.1f) * 5f;
                _logoRect.anchoredPosition = _logoBasePos + new Vector2(0f, bob);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen) return;
                if (HeroSelectUI.Instance != null && HeroSelectUI.Instance.IsOpen) return;
                if (!ModalManager.TryConsumeEscape()) return;

                if (_controlsCard != null && _controlsCard.activeSelf)
                {
                    _controlsCard.SetActive(false);
                }
                else if (_creditsCard != null && _creditsCard.activeSelf)
                {
                    _creditsCard.SetActive(false);
                }
            }
        }

        private void BuildMenuUI()
        {
            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("MainMenu_Canvas", 50, transform);
            Transform root = _canvas.transform;

            // Handcrafted Pixel Title Logo at top-center (gentle vertical bobbing)
            if (titleLogoSprite != null)
            {
                GameObject logoObj = new GameObject("TitleLogo");
                logoObj.transform.SetParent(root, false);
                _logoRect = logoObj.AddComponent<RectTransform>();
                _logoRect.anchorMin = new Vector2(0.5f, 1f);
                _logoRect.anchorMax = new Vector2(0.5f, 1f);
                _logoRect.pivot = new Vector2(0.5f, 1f);
                _logoBasePos = new Vector2(0f, -24f);
                _logoRect.anchoredPosition = _logoBasePos;
                _logoRect.sizeDelta = new Vector2(620f, 170f);

                Image logoImg = logoObj.AddComponent<Image>();
                logoImg.sprite = titleLogoSprite;
                logoImg.preserveAspect = true;
                logoImg.color = Color.white;
                logoImg.raycastTarget = false;
            }
            else
            {
                Text fallbackTitle = PixelUIHelper.CreateText(
                    root,
                    "DARKLIGHT KNIGHT",
                    22,
                    new Color(0.52f, 0.95f, 1f, 1f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                _logoRect = fallbackTitle.rectTransform;
                _logoRect.anchorMin = new Vector2(0.5f, 1f);
                _logoRect.anchorMax = new Vector2(0.5f, 1f);
                _logoRect.pivot = new Vector2(0.5f, 1f);
                _logoBasePos = new Vector2(0f, -44f);
                _logoRect.anchoredPosition = _logoBasePos;
                _logoRect.sizeDelta = new Vector2(620f, 64f);
            }

            Vector2 mainBtnSize = new Vector2(272f, 44f);
            Vector2 halfBtnSize = new Vector2(132f, 40f);

            Button playBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.play"),
                OnPlayClicked,
                mainBtnSize,
                24,
                new Color(1f, 0.92f, 0.56f, 1f));
            PlaceCentered(playBtn.GetComponent<RectTransform>(), 0f, -42f);
            _playBtnText = playBtn.GetComponentInChildren<Text>();

            Button heroesBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.heroes"),
                OnHeroesClicked,
                mainBtnSize,
                24,
                new Color(0.52f, 0.94f, 1f, 1f));
            PlaceCentered(heroesBtn.GetComponent<RectTransform>(), 0f, -94f);
            _heroesBtnText = heroesBtn.GetComponentInChildren<Text>();

            Button settingsBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.settings"),
                OnSettingsClicked,
                mainBtnSize,
                24,
                new Color(0.90f, 0.94f, 1f, 1f));
            PlaceCentered(settingsBtn.GetComponent<RectTransform>(), 0f, -146f);
            _settingsBtnText = settingsBtn.GetComponentInChildren<Text>();

            Button controlsBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.controls"),
                ToggleControls,
                mainBtnSize,
                24,
                new Color(0.86f, 0.92f, 1f, 1f));
            PlaceCentered(controlsBtn.GetComponent<RectTransform>(), 0f, -198f);
            _controlsBtnText = controlsBtn.GetComponentInChildren<Text>();

            // Compact bottom row: CREDITS + QUIT side by side
            Button creditsBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.credits"),
                ToggleCredits,
                halfBtnSize,
                11,
                new Color(0.82f, 0.88f, 0.96f, 1f));
            PlaceCentered(creditsBtn.GetComponent<RectTransform>(), -70f, -248f);
            _creditsBtnText = creditsBtn.GetComponentInChildren<Text>();

            Button quitBtn = PixelUIHelper.CreateStoneButton(
                root,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.quit"),
                OnQuitClicked,
                halfBtnSize,
                11,
                new Color(0.96f, 0.64f, 0.68f, 1f));
            PlaceCentered(quitBtn.GetComponent<RectTransform>(), 70f, -248f);
            _quitBtnText = quitBtn.GetComponentInChildren<Text>();

            // Controls Overlay
            _controlsCard = BuildInfoCard(
                root,
                Loc.Get("menu.controls_title"),
                Loc.Get("menu.controls_body"),
                () => _controlsCard.SetActive(false),
                out _controlsTitleText,
                out _controlsBodyText,
                out _controlsCloseText);

            // Credits Overlay
            _creditsCard = BuildInfoCard(
                root,
                Loc.Get("menu.credits_title"),
                Loc.Get("menu.credits_body"),
                () => _creditsCard.SetActive(false),
                out _creditsTitleText,
                out _creditsBodyText,
                out _creditsCloseText);
        }

        private GameObject BuildInfoCard(
            Transform root,
            string header,
            string body,
            System.Action onClose,
            out Text titleOut,
            out Text bodyOut,
            out Text closeOut)
        {
            Image dim = PixelUIHelper.CreateFullscreenOverlay(root, new Color(0.02f, 0.02f, 0.05f, 0.78f));

            Sprite winSpr = modalWindowSprite != null ? modalWindowSprite : stoneFrameSprite;
            Image card = PixelUIHelper.CreatePanel(
                dim.transform,
                winSpr,
                new Vector2(600f, 410f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                winSpr != null ? Color.white : new Color(0.07f, 0.09f, 0.14f, 0.96f));

            titleOut = PixelUIHelper.CreateText(
                card.transform,
                header,
                16,
                new Color(0.52f, 0.94f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            titleOut.rectTransform.offsetMin = new Vector2(24f, 344f);
            titleOut.rectTransform.offsetMax = new Vector2(-24f, -24f);

            bodyOut = PixelUIHelper.CreateText(
                card.transform,
                body,
                14,
                new Color(0.90f, 0.93f, 0.98f, 1f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                false);
            bodyOut.rectTransform.offsetMin = new Vector2(32f, 84f);
            bodyOut.rectTransform.offsetMax = new Vector2(-32f, -68f);

            Button closeBtn = PixelUIHelper.CreateStoneButton(
                card.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("menu.close"),
                onClose,
                new Vector2(220f, 42f),
                11,
                Color.white);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 22f);
            closeOut = closeBtn.GetComponentInChildren<Text>();

            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        private void OnPlayClicked()
        {
            ModalManager.CleanupPoolsBeforeSceneLoad();
            AudioManager.PlaySfx(SfxId.PerkSelect, 0.8f);
            SceneManager.LoadScene("HubLobby");
        }

        private void OnHeroesClicked()
        {
            if (_controlsCard != null) _controlsCard.SetActive(false);
            if (_creditsCard != null) _creditsCard.SetActive(false);
            HeroSelectUI.Instance?.Open();
        }

        private void OnSettingsClicked()
        {
            if (_controlsCard != null) _controlsCard.SetActive(false);
            if (_creditsCard != null) _creditsCard.SetActive(false);
            SettingsUI.Instance?.Open();
        }

        private void ToggleControls()
        {
            if (_creditsCard != null) _creditsCard.SetActive(false);
            if (_controlsCard != null) _controlsCard.SetActive(!_controlsCard.activeSelf);
        }

        private void ToggleCredits()
        {
            if (_controlsCard != null) _controlsCard.SetActive(false);
            if (_creditsCard != null) _creditsCard.SetActive(!_creditsCard.activeSelf);
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void PlaceCentered(RectTransform rt, float x, float y)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
        }
    }
}
