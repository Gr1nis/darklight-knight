using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class SettingsUI : MonoBehaviour
    {
        public static SettingsUI Instance { get; private set; }

        [Header("UI Art")]
        public Sprite modalWindowSprite;
        public Sprite btnNormalSprite;
        public Sprite btnHoverSprite;
        public Sprite btnPressedSprite;
        public Sprite barBgSprite;
        public Font primaryFont;
        public Font bodyFont;

        public bool IsOpen { get; private set; }

        private Canvas _canvas;
        private GameObject _root;
        private Text _titleText;
        private Text _langLabel;
        private Text _langBtnText;
        private Text _sfxLabel;
        private PixelBar _sfxBar;
        private Text _musicLabel;
        private PixelBar _musicBar;
        private Text _fsLabel;
        private Text _fsBtnText;
        private Text _fpsLabel;
        private Text _fpsBtnText;
        private Text _backBtnText;
        private Action _onClosed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private bool _desiredFullscreen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (primaryFont != null || bodyFont != null)
            {
                PixelUIHelper.SetFonts(primaryFont, bodyFont);
            }
            _desiredFullscreen = PlayerPrefs.GetInt("DLK_Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
#if !UNITY_EDITOR
            if (PlayerPrefs.HasKey("DLK_Fullscreen"))
            {
                ApplyFullscreenMode(_desiredFullscreen);
            }
#endif
            if (PlayerPrefs.HasKey("DLK_ShowFps"))
            {
                PerformanceMonitor.SetVisible(PlayerPrefs.GetInt("DLK_ShowFps", 0) == 1);
            }
        }

        private void OnEnable()
        {
            Loc.OnLanguageChanged += RefreshLocalizedTexts;
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= RefreshLocalizedTexts;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BuildUI();
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && ModalManager.TryConsumeEscape())
            {
                Close();
            }
        }

        public void Open(Action onClosed = null)
        {
            if (_canvas == null) BuildUI();
            _onClosed = onClosed;
            IsOpen = true;
            _desiredFullscreen = Screen.fullScreen;
            _root.SetActive(true);
            ModalManager.PushModal("Settings", false);
            RefreshLocalizedTexts();
            RefreshValues();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_root != null) _root.SetActive(false);
            ModalManager.PopModal("Settings");
            Action cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        private static void ApplyFullscreenMode(bool fullscreen)
        {
            if (fullscreen)
            {
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            }
            else
            {
                int w = Mathf.Min(1280, Mathf.Max(640, Display.main.systemWidth - 120));
                int h = Mathf.Min(720, Mathf.Max(480, Display.main.systemHeight - 120));
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
            }
        }

        private void BuildUI()
        {
            if (_canvas != null) return;
            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("SettingsUI_Canvas", 120, transform);

            Image dim = PixelUIHelper.CreateFullscreenOverlay(_canvas.transform, new Color(0.02f, 0.024f, 0.045f, 0.78f));
            _root = dim.gameObject;

            Image win = PixelUIHelper.CreatePanel(
                _root.transform,
                modalWindowSprite,
                new Vector2(540f, 410f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Color.white);

            _titleText = PixelUIHelper.CreateText(win.transform, "", 16, new Color(0.95f, 0.85f, 0.52f, 1f), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            _titleText.rectTransform.offsetMin = new Vector2(18f, 352f);
            _titleText.rectTransform.offsetMax = new Vector2(-18f, -18f);

            // Row 1: Language
            _langLabel = CreateRowLabel(win.transform, 294f);
            Button langBtn = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("settings.lang_name"), () =>
            {
                Loc.ToggleLanguage();
                AudioManager.PlaySfx(SfxId.PickupOrb);
            }, new Vector2(190f, 38f), 11);
            PlaceAt(langBtn.GetComponent<RectTransform>(), 120f, 108f);
            _langBtnText = langBtn.GetComponentInChildren<Text>();

            // Row 2: SFX Volume
            _sfxLabel = CreateRowLabel(win.transform, 236f);
            Button sfxMinus = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, "-", () => ChangeSfx(-0.1f), new Vector2(40f, 36f), 14);
            PlaceAt(sfxMinus.GetComponent<RectTransform>(), 24f, 50f);
            _sfxBar = PixelUIHelper.CreateBar(win.transform, new Color(0.28f, 0.84f, 0.78f, 1f), new Vector2(124f, 22f), Color.white, 10, barBgSprite);
            PlaceAt(_sfxBar.root, 114f, 50f);
            Button sfxPlus = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, "+", () => ChangeSfx(0.1f), new Vector2(40f, 36f), 14);
            PlaceAt(sfxPlus.GetComponent<RectTransform>(), 204f, 50f);

            // Row 3: Music Volume
            _musicLabel = CreateRowLabel(win.transform, 178f);
            Button musMinus = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, "-", () => ChangeMusic(-0.1f), new Vector2(40f, 36f), 14);
            PlaceAt(musMinus.GetComponent<RectTransform>(), 24f, -8f);
            _musicBar = PixelUIHelper.CreateBar(win.transform, new Color(0.92f, 0.62f, 0.24f, 1f), new Vector2(124f, 22f), Color.white, 10, barBgSprite);
            PlaceAt(_musicBar.root, 114f, -8f);
            Button musPlus = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, "+", () => ChangeMusic(0.1f), new Vector2(40f, 36f), 14);
            PlaceAt(musPlus.GetComponent<RectTransform>(), 204f, -8f);

            // Row 4: Fullscreen
            _fsLabel = CreateRowLabel(win.transform, 120f);
            Button fsBtn = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("ui.off"), () =>
            {
                _desiredFullscreen = !_desiredFullscreen;
                ApplyFullscreenMode(_desiredFullscreen);
                PlayerPrefs.SetInt("DLK_Fullscreen", _desiredFullscreen ? 1 : 0);
                PlayerPrefs.Save();
                RefreshValues();
            }, new Vector2(190f, 36f), 11);
            PlaceAt(fsBtn.GetComponent<RectTransform>(), 120f, -66f);
            _fsBtnText = fsBtn.GetComponentInChildren<Text>();

            // Row 5: FPS Counter
            _fpsLabel = CreateRowLabel(win.transform, 64f);
            Button fpsBtn = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("ui.off"), () =>
            {
                bool next = !PerformanceMonitor.IsVisible;
                PerformanceMonitor.SetVisible(next);
                PlayerPrefs.SetInt("DLK_ShowFps", next ? 1 : 0);
                PlayerPrefs.Save();
                RefreshValues();
            }, new Vector2(190f, 36f), 11);
            PlaceAt(fpsBtn.GetComponent<RectTransform>(), 120f, -122f);
            _fpsBtnText = fpsBtn.GetComponentInChildren<Text>();

            // Close Button
            Button closeBtn = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("ui.back"), Close, new Vector2(180f, 40f), 12);
            PlaceAt(closeBtn.GetComponent<RectTransform>(), 0f, -172f);
            _backBtnText = closeBtn.GetComponentInChildren<Text>();

            RefreshLocalizedTexts();
            RefreshValues();
        }

        private Text CreateRowLabel(Transform parent, float yFromBottom)
        {
            Text t = PixelUIHelper.CreateText(parent, "", 14, new Color(0.88f, 0.91f, 0.96f, 1f), TextAnchor.MiddleLeft, FontStyle.Normal, true, false);
            t.rectTransform.offsetMin = new Vector2(28f, yFromBottom);
            t.rectTransform.offsetMax = new Vector2(-240f, -(410f - yFromBottom - 36f));
            return t;
        }

        private void ChangeSfx(float delta)
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.SfxVolume = Mathf.Clamp01(AudioManager.Instance.SfxVolume + delta);
            AudioManager.PlaySfx(SfxId.PickupOrb);
            RefreshValues();
        }

        private void ChangeMusic(float delta)
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.MusicVolume = Mathf.Clamp01(AudioManager.Instance.MusicVolume + delta);
            RefreshValues();
        }

        private void RefreshLocalizedTexts()
        {
            if (_titleText == null) return;
            _titleText.text = Loc.Get("settings.title");
            _langLabel.text = Loc.Get("settings.language");
            _langBtnText.text = Loc.Get("settings.lang_name");
            _sfxLabel.text = Loc.Get("settings.sfx");
            _musicLabel.text = Loc.Get("settings.music");
            _fsLabel.text = Loc.Get("settings.fullscreen");
            _fpsLabel.text = Loc.Get("settings.fps");
            _backBtnText.text = Loc.Get("ui.back");
            RefreshValues();
        }

        private void RefreshValues()
        {
            float sfx = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.75f;
            float mus = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.42f;
            _sfxBar?.SetFill(sfx, $"{Mathf.RoundToInt(sfx * 100f)}%");
            _musicBar?.SetFill(mus, $"{Mathf.RoundToInt(mus * 100f)}%");
            if (_fsBtnText != null) _fsBtnText.text = _desiredFullscreen ? Loc.Get("ui.on") : Loc.Get("ui.off");
            if (_fpsBtnText != null) _fpsBtnText.text = PerformanceMonitor.IsVisible ? Loc.Get("ui.on") : Loc.Get("ui.off");
        }

        private static void PlaceAt(RectTransform rt, float x, float y)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
        }
    }
}
