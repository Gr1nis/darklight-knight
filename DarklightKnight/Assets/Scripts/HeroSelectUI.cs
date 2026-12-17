using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class HeroSelectUI : MonoBehaviour
    {
        public static HeroSelectUI Instance { get; private set; }

        [Header("Data")]
        public HeroSO[] allHeroes;

        [Header("UI Art")]
        public Sprite modalWindowSprite;
        public Sprite slotIdleSprite;
        public Sprite slotActiveSprite;
        public Sprite btnNormalSprite;
        public Sprite btnHoverSprite;
        public Sprite btnPressedSprite;
        public Font primaryFont;
        public Font bodyFont;

        public bool IsOpen { get; private set; }

        private Canvas _canvas;
        private GameObject _root;
        private Text _titleText;
        private Text _hintText;
        private Text _closeBtnText;
        private readonly Image[] _cardFrames = new Image[6];
        private readonly Image[] _portraits = new Image[6];
        private readonly Text[] _nameTexts = new Text[6];
        private readonly Text[] _statsTexts = new Text[6];
        private readonly Text[] _weaponTexts = new Text[6];
        private readonly Text[] _passiveTexts = new Text[6];
        private readonly Text[] _selectBtnTexts = new Text[6];
        private Action _onClosed;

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
            if (primaryFont != null || bodyFont != null)
            {
                PixelUIHelper.SetFonts(primaryFont, bodyFont);
            }
        }

        private void OnEnable()
        {
            Loc.OnLanguageChanged += RefreshUI;
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= RefreshUI;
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
            // The roster can be open while the gameplay clock is paused.
            if (IsOpen && allHeroes != null)
            {
                for (int i = 0; i < Mathf.Min(_portraits.Length, allHeroes.Length); i++)
                {
                    if (allHeroes[i] == null || _portraits[i] == null) continue;
                    Sprite frame = allHeroes[i].IdleAt(Time.unscaledTime);
                    if (_portraits[i].sprite != frame) _portraits[i].sprite = frame;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (IsOpen && (kb.hKey.wasPressedThisFrame || (kb.escapeKey.wasPressedThisFrame && ModalManager.TryConsumeEscape())))
            {
                Close();
                return;
            }

            // Allow [H] hotkey in HubLobby to open Hero Roster anytime
            if (!IsOpen && HubManager.Instance != null && !ModalManager.IsAnyOpen && kb.hKey.wasPressedThisFrame)
            {
                Open();
            }
        }

        public void Open(Action onClosed = null)
        {
            if (_canvas == null) BuildUI();
            _onClosed = onClosed;
            IsOpen = true;
            _root.SetActive(true);
            ModalManager.PushModal("HeroSelect", false);
            RefreshUI();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_root != null) _root.SetActive(false);
            ModalManager.PopModal("HeroSelect");
            Action cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        private void BuildUI()
        {
            if (_canvas != null) return;
            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("HeroSelectUI_Canvas", 115, transform);

            Image dim = PixelUIHelper.CreateFullscreenOverlay(_canvas.transform, new Color(0.02f, 0.025f, 0.05f, 0.82f));
            _root = dim.gameObject;

            Image win = PixelUIHelper.CreatePanel(
                _root.transform,
                modalWindowSprite,
                new Vector2(960f, 570f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Color.white);

            _titleText = PixelUIHelper.CreateText(win.transform, "", 16, new Color(0.95f, 0.85f, 0.52f, 1f), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            _titleText.rectTransform.offsetMin = new Vector2(18f, 520f);
            _titleText.rectTransform.offsetMax = new Vector2(-18f, -16f);

            _hintText = PixelUIHelper.CreateText(win.transform, "", 13, new Color(0.72f, 0.78f, 0.88f, 1f), TextAnchor.UpperCenter, FontStyle.Normal, true, false);
            _hintText.rectTransform.offsetMin = new Vector2(18f, 492f);
            _hintText.rectTransform.offsetMax = new Vector2(-18f, -44f);

            int count = allHeroes != null ? Mathf.Min(6, allHeroes.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                int col = i % 3;
                int row = i / 3;
                float x = (col - 1) * 304f;
                float y = (row == 0 ? 104f : -106f);

                Image card = PixelUIHelper.CreatePanel(
                    win.transform,
                    slotIdleSprite,
                    new Vector2(288f, 194f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(x, y),
                    Color.white);
                _cardFrames[i] = card;

                // Portrait on top-left of card
                GameObject pObj = new GameObject($"HeroPortrait_{i}");
                pObj.transform.SetParent(card.transform, false);
                RectTransform pRt = pObj.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0f, 1f);
                pRt.anchorMax = new Vector2(0f, 1f);
                pRt.pivot = new Vector2(0f, 1f);
                pRt.anchoredPosition = new Vector2(8f, -4f);
                // Match the atlas cell at the reference resolution to avoid resampling each pose.
                pRt.sizeDelta = new Vector2(80f, 80f);
                Image pImg = pObj.AddComponent<Image>();
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                _portraits[i] = pImg;

                _nameTexts[i] = PixelUIHelper.CreateText(card.transform, "", 12, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                _nameTexts[i].rectTransform.offsetMin = new Vector2(92f, 148f);
                _nameTexts[i].rectTransform.offsetMax = new Vector2(-10f, -16f);

                _statsTexts[i] = PixelUIHelper.CreateText(card.transform, "", 13, new Color(0.68f, 0.90f, 1f, 1f), TextAnchor.UpperLeft, FontStyle.Normal, true, false);
                _statsTexts[i].rectTransform.offsetMin = new Vector2(92f, 122f);
                _statsTexts[i].rectTransform.offsetMax = new Vector2(-10f, -44f);

                _weaponTexts[i] = PixelUIHelper.CreateText(card.transform, "", 12, new Color(1f, 0.85f, 0.50f, 1f), TextAnchor.UpperLeft, FontStyle.Normal, true, false);
                _weaponTexts[i].rectTransform.offsetMin = new Vector2(14f, 80f);
                _weaponTexts[i].rectTransform.offsetMax = new Vector2(-12f, -78f);

                _passiveTexts[i] = PixelUIHelper.CreateText(card.transform, "", 12, new Color(0.80f, 0.86f, 0.94f, 1f), TextAnchor.UpperLeft, FontStyle.Normal, true, false);
                _passiveTexts[i].rectTransform.offsetMin = new Vector2(14f, 48f);
                _passiveTexts[i].rectTransform.offsetMax = new Vector2(-12f, -116f);

                Button selBtn = PixelUIHelper.CreateStoneButton(card.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("ui.select"), () => SelectHero(idx), new Vector2(220f, 34f), 11);
                RectTransform bRt = selBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 0f);
                bRt.anchorMax = new Vector2(0.5f, 0f);
                bRt.pivot = new Vector2(0.5f, 0f);
                bRt.anchoredPosition = new Vector2(0f, 10f);
                _selectBtnTexts[i] = selBtn.GetComponentInChildren<Text>();
            }

            Button closeBtn = PixelUIHelper.CreateStoneButton(win.transform, btnNormalSprite, btnHoverSprite, btnPressedSprite, Loc.Get("ui.back"), Close, new Vector2(190f, 40f), 12);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 16f);
            _closeBtnText = closeBtn.GetComponentInChildren<Text>();

            RefreshUI();
        }

        private void SelectHero(int idx)
        {
            if (allHeroes == null || idx < 0 || idx >= allHeroes.Length) return;
            HeroSO hero = allHeroes[idx];
            if (hero == null) return;

            if (!MetaProgression.TryRecruit(idx))
            {
                _hintText.text = Loc.Format("toast.need_gold", MetaProgression.HeroPrice(idx)) + "   " +
                    Loc.Format("forge.coins", MetaProgression.TotalCoins);
                AudioManager.PlaySfx(SfxId.DoorLock);
                return;
            }
            MetaProgression.SelectedHeroIndex = idx;
            AudioManager.PlaySfx(SfxId.PerkSelect);

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ApplyHero(hero, PlayerController.Instance.GetComponent<PlayerCombat>());
                HubHeroNPC.RefreshAllVisibility();
                LightFlash.Spawn(PlayerController.Instance.transform.position, hero.accentColor, 2.4f, 4.4f, 0.45f, true);
                PixelVFXManager.Play(PixelVFXType.CollectBurst, PlayerController.Instance.transform.position, 0f, 0.9f, hero.accentColor);
            }

            RefreshUI();
        }

        private void RefreshUI()
        {
            if (_titleText == null) return;
            _titleText.text = Loc.Get("heroes.title");
            _hintText.text = Loc.Format("heroes.hint", MetaProgression.TotalCoins);
            _closeBtnText.text = Loc.Get("ui.back");

            int selected = MetaProgression.SelectedHeroIndex;
            int count = allHeroes != null ? Mathf.Min(6, allHeroes.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                HeroSO h = allHeroes[i];
                if (h == null) continue;
                bool isSel = (i == selected);

                if (_cardFrames[i] != null)
                {
                    _cardFrames[i].sprite = isSel && slotActiveSprite != null ? slotActiveSprite : slotIdleSprite;
                }
                if (_portraits[i] != null && h.idleFrames != null && h.idleFrames.Length > 0)
                {
                    _portraits[i].sprite = h.IdleAt(Time.unscaledTime);
                }
                if (_nameTexts[i] != null)
                {
                    _nameTexts[i].text = Loc.HeroName(h).ToUpperInvariant();
                    _nameTexts[i].color = isSel ? new Color(1f, 0.88f, 0.42f, 1f) : h.accentColor;
                }
                if (_statsTexts[i] != null)
                {
                    _statsTexts[i].text = Loc.Format("heroes.stats", h.maxHp, h.maxShield, h.maxEnergy);
                }
                if (_weaponTexts[i] != null)
                {
                    string w1 = h.starterPrimary != null ? Loc.WeaponName(h.starterPrimary) : "-";
                    _weaponTexts[i].text = w1;
                }
                if (_passiveTexts[i] != null)
                {
                    _passiveTexts[i].text = Loc.HeroPassiveDesc(h.passive);
                }
                if (_selectBtnTexts[i] != null)
                {
                    _selectBtnTexts[i].text = !MetaProgression.OwnsHero(i)
                        ? Loc.Format("heroes.buy", MetaProgression.HeroPrice(i)) : isSel ? Loc.Get("ui.active") : Loc.Get("ui.select");
                    _selectBtnTexts[i].color = isSel ? new Color(1f, 0.88f, 0.42f, 1f) : Color.white;
                }
            }
        }
    }
}
