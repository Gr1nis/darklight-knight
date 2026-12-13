using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class PauseAndEndUI : MonoBehaviour
    {
        public static PauseAndEndUI Instance { get; private set; }

        [Header("Pixel UI Kit")]
        public Sprite stoneFrameSprite;
        public Sprite modalWindowSprite;
        public Sprite slotFrameSprite;
        public Sprite btnNormalSprite;
        public Sprite btnHoverSprite;
        public Sprite btnPressedSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        public bool IsPaused { get; private set; }
        public bool IsEndScreenOpen { get; private set; }

        private Canvas _canvas;

        // Pause Overlay (Left: Menu Buttons, Right: Active Relics & Build Inspector)
        private GameObject _pauseRoot;
        private Text _pauseTitleText;
        private Text _resumeBtnText;
        private Text _settingsBtnText;
        private Text _pauseHubBtnText;
        private Text _pauseMenuBtnText;

        private Text _perksPanelTitle;
        private Text _buildStatsText;
        private Text _noPerksText;
        private Transform _perksListContainer;
        private readonly List<GameObject> _perkRowObjs = new List<GameObject>();

        // End Overlay (Death / Victory)
        private GameObject _endRoot;
        private Image _endPanel;
        private Text _endTitleText;
        private Text _endSubtitleText;
        private Text _endStatsText;
        private Text _retryButtonText;
        private Text _endHubButtonText;
        private bool _endIsVictory;

        // Run delta tracking
        private int _startTotalKills;
        private int _startTotalCoins;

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
            RefreshLocalizedLabels();
            if (IsPaused) RefreshPerksAndBuild();
        }

        private void RefreshLocalizedLabels()
        {
            if (_pauseTitleText != null) _pauseTitleText.text = Loc.Get("pause.title");
            if (_resumeBtnText != null) _resumeBtnText.text = Loc.Get("pause.resume");
            if (_settingsBtnText != null) _settingsBtnText.text = Loc.Get("pause.settings");
            if (_pauseHubBtnText != null) _pauseHubBtnText.text = Loc.Get("pause.hub");
            if (_pauseMenuBtnText != null) _pauseMenuBtnText.text = Loc.Get("pause.menu");
            if (_perksPanelTitle != null) _perksPanelTitle.text = Loc.Get("pause.active_perks");
            if (_noPerksText != null) _noPerksText.text = Loc.Get("pause.no_perks");
            if (_endHubButtonText != null) _endHubButtonText.text = Loc.Get("pause.hub");
        }

        private void Start()
        {
            _startTotalKills = MetaProgression.TotalKills;
            _startTotalCoins = MetaProgression.TotalCoins;
            BuildUI();
            RefreshLocalizedLabels();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (IsPaused) ModalManager.PopModal("Pause");
                if (IsEndScreenOpen) ModalManager.PopModal("EndScreen");
                Instance = null;
            }
        }

        private void BuildUI()
        {
            if (_canvas != null) return;

            PixelUIHelper.EnsureEventSystem();
            _canvas = PixelUIHelper.CreateCanvas("PauseAndEndUI_Canvas", 70, transform);

            BuildPauseOverlay(_canvas.transform);
            BuildEndOverlay(_canvas.transform);
        }

        private void BuildPauseOverlay(Transform root)
        {
            Image dim = PixelUIHelper.CreateFullscreenOverlay(root, new Color(0.02f, 0.025f, 0.06f, 0.80f));
            _pauseRoot = dim.gameObject;

            Sprite winSpr = modalWindowSprite != null ? modalWindowSprite : stoneFrameSprite;

            // Left Card: Clean Pause Menu (Volume sliders moved cleanly to Settings!)
            Image leftPanel = PixelUIHelper.CreatePanel(
                _pauseRoot.transform,
                winSpr,
                new Vector2(344f, 360f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-236f, 0f),
                winSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.96f));

            _pauseTitleText = PixelUIHelper.CreateText(
                leftPanel.transform,
                Loc.Get("pause.title"),
                18,
                new Color(0.52f, 0.94f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _pauseTitleText.rectTransform.offsetMin = new Vector2(18f, 294f);
            _pauseTitleText.rectTransform.offsetMax = new Vector2(-18f, -22f);

            Button resumeBtn = PixelUIHelper.CreateStoneButton(
                leftPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("pause.resume"),
                ResumeGame,
                new Vector2(280f, 44f),
                12,
                new Color(1f, 0.92f, 0.52f, 1f));
            PlaceCentered(resumeBtn.GetComponent<RectTransform>(), 0f, 76f);
            _resumeBtnText = resumeBtn.GetComponentInChildren<Text>();

            Button settingsBtn = PixelUIHelper.CreateStoneButton(
                leftPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("pause.settings"),
                () => SettingsUI.Instance?.Open(),
                new Vector2(280f, 44f),
                12,
                new Color(0.68f, 0.94f, 1f, 1f));
            PlaceCentered(settingsBtn.GetComponent<RectTransform>(), 0f, 18f);
            _settingsBtnText = settingsBtn.GetComponentInChildren<Text>();

            Button hubBtn = PixelUIHelper.CreateStoneButton(
                leftPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("pause.hub"),
                () => LoadSceneClean("HubLobby"),
                new Vector2(280f, 44f),
                12,
                Color.white);
            PlaceCentered(hubBtn.GetComponent<RectTransform>(), 0f, -40f);
            _pauseHubBtnText = hubBtn.GetComponentInChildren<Text>();

            Button menuBtn = PixelUIHelper.CreateStoneButton(
                leftPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("pause.menu"),
                () => LoadSceneClean("MainMenu"),
                new Vector2(280f, 44f),
                12,
                new Color(0.96f, 0.68f, 0.72f, 1f));
            PlaceCentered(menuBtn.GetComponent<RectTransform>(), 0f, -98f);
            _pauseMenuBtnText = menuBtn.GetComponentInChildren<Text>();

            // Right Card: Active Relics & Build Stats Inspector
            Image rightPanel = PixelUIHelper.CreatePanel(
                _pauseRoot.transform,
                winSpr,
                new Vector2(452f, 360f),
                new Vector2(0.5f, 0.5f),
                new Vector2(182f, 0f),
                winSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.96f));

            _perksPanelTitle = PixelUIHelper.CreateText(
                rightPanel.transform,
                Loc.Get("pause.active_perks"),
                13,
                new Color(1f, 0.90f, 0.46f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _perksPanelTitle.rectTransform.offsetMin = new Vector2(16f, 306f);
            _perksPanelTitle.rectTransform.offsetMax = new Vector2(-16f, -20f);

            _buildStatsText = PixelUIHelper.CreateText(
                rightPanel.transform,
                "",
                12,
                new Color(0.72f, 0.92f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                false);
            _buildStatsText.rectTransform.offsetMin = new Vector2(14f, 272f);
            _buildStatsText.rectTransform.offsetMax = new Vector2(-14f, -52f);

            GameObject listObj = new GameObject("ActivePerksList");
            listObj.transform.SetParent(rightPanel.transform, false);
            RectTransform listRt = listObj.AddComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.offsetMin = new Vector2(16f, 18f);
            listRt.offsetMax = new Vector2(-16f, -82f);

            VerticalLayoutGroup vlg = listObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            _perksListContainer = listObj.transform;

            _noPerksText = PixelUIHelper.CreateText(
                rightPanel.transform,
                Loc.Get("pause.no_perks"),
                13,
                new Color(0.64f, 0.72f, 0.84f, 0.9f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                false);
            _noPerksText.rectTransform.offsetMin = new Vector2(24f, 30f);
            _noPerksText.rectTransform.offsetMax = new Vector2(-24f, -86f);

            _pauseRoot.SetActive(false);
        }

        private void RefreshPerksAndBuild()
        {
            PlayerController player = PlayerController.Instance;
            if (_buildStatsText != null)
            {
                if (player != null)
                {
                    int ratePct = Mathf.RoundToInt(player.FireRateMultiplier * 100f);
                    int speedPct = Mathf.RoundToInt(player.MoveSpeedMultiplier * 100f);
                    _buildStatsText.text = Loc.Format(
                        "pause.build_stats",
                        player.BonusDamage,
                        ratePct,
                        speedPct,
                        player.baseLanternRadius);
                }
                else
                {
                    _buildStatsText.text = "";
                }
            }

            for (int i = 0; i < _perkRowObjs.Count; i++)
            {
                if (_perkRowObjs[i] != null) Destroy(_perkRowObjs[i]);
            }
            _perkRowObjs.Clear();

            PerkSystem perks = PerkSystem.Instance;
            bool hasPerks = perks != null && perks.ActivePerks != null && perks.ActivePerks.Count > 0;
            if (_noPerksText != null) _noPerksText.gameObject.SetActive(!hasPerks);
            if (!hasPerks || _perksListContainer == null) return;

            HashSet<PerkId> seen = new HashSet<PerkId>();
            List<PerkId> uniquePerks = new List<PerkId>(8);
            for (int i = 0; i < perks.ActivePerks.Count; i++)
            {
                if (seen.Add(perks.ActivePerks[i]))
                {
                    uniquePerks.Add(perks.ActivePerks[i]);
                }
            }

            float rowHeight = uniquePerks.Count > 5 ? 32f : 44f;
            for (int i = 0; i < uniquePerks.Count; i++)
            {
                PerkId id = uniquePerks[i];
                int rank = perks.GetRank(id);

                GameObject rowObj = new GameObject($"PerkRow_{id}");
                rowObj.transform.SetParent(_perksListContainer, false);
                RectTransform rRt = rowObj.AddComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(0f, rowHeight);

                Image rowBg = rowObj.AddComponent<Image>();
                if (slotFrameSprite != null)
                {
                    rowBg.sprite = slotFrameSprite;
                    rowBg.type = Image.Type.Sliced;
                    rowBg.color = Color.white;
                }
                else
                {
                    rowBg.color = new Color(0.08f, 0.11f, 0.18f, 0.90f);
                }
                rowBg.raycastTarget = false;

                Sprite icon = perks.GetIcon(id);
                Image iconImg = PixelUIHelper.CreateIcon(rowObj.transform, icon, new Vector2(28f, 28f), icon != null ? Color.white : Color.cyan);
                iconImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                iconImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                iconImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                iconImg.rectTransform.anchoredPosition = new Vector2(10f, 0f);

                string rankLabel = Loc.Format("perk.rank", Mathf.Max(1, rank));
                Text nameTxt = PixelUIHelper.CreateText(
                    rowObj.transform,
                    $"{Loc.PerkTitle(id)} ({rankLabel})",
                    11,
                    new Color(1f, 0.90f, 0.48f, 1f),
                    TextAnchor.UpperLeft,
                    FontStyle.Normal,
                    true,
                    true);
                nameTxt.rectTransform.offsetMin = new Vector2(46f, 22f);
                nameTxt.rectTransform.offsetMax = new Vector2(-10f, -5f);

                Text descTxt = PixelUIHelper.CreateText(
                    rowObj.transform,
                    Loc.PerkDesc(id),
                    12,
                    new Color(0.84f, 0.90f, 0.98f, 1f),
                    TextAnchor.LowerLeft,
                    FontStyle.Normal,
                    true,
                    false);
                descTxt.rectTransform.offsetMin = new Vector2(46f, 4f);
                descTxt.rectTransform.offsetMax = new Vector2(-10f, -22f);

                _perkRowObjs.Add(rowObj);
            }
        }

        private void BuildEndOverlay(Transform root)
        {
            Image dim = PixelUIHelper.CreateFullscreenOverlay(root, new Color(0.02f, 0.02f, 0.05f, 0.84f));
            _endRoot = dim.gameObject;

            Sprite winSpr = modalWindowSprite != null ? modalWindowSprite : stoneFrameSprite;
            _endPanel = PixelUIHelper.CreatePanel(
                _endRoot.transform,
                winSpr,
                new Vector2(580f, 400f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                winSpr != null ? Color.white : new Color(0.06f, 0.08f, 0.14f, 0.96f));

            _endTitleText = PixelUIHelper.CreateText(
                _endPanel.transform,
                Loc.Get("end.defeat_title"),
                18,
                new Color(1f, 0.34f, 0.38f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _endTitleText.rectTransform.offsetMin = new Vector2(24f, 326f);
            _endTitleText.rectTransform.offsetMax = new Vector2(-24f, -26f);

            _endSubtitleText = PixelUIHelper.CreateText(
                _endPanel.transform,
                Loc.Get("end.defeat_sub"),
                13,
                new Color(0.80f, 0.86f, 0.96f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                false);
            _endSubtitleText.rectTransform.offsetMin = new Vector2(28f, 286f);
            _endSubtitleText.rectTransform.offsetMax = new Vector2(-28f, -68f);

            Image statsBox = PixelUIHelper.CreatePanel(
                _endPanel.transform,
                slotFrameSprite != null ? slotFrameSprite : stoneFrameSprite,
                new Vector2(488f, 134f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 12f),
                Color.white);
            statsBox.raycastTarget = false;

            _endStatsText = PixelUIHelper.CreateText(
                statsBox.transform,
                "",
                14,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Normal,
                true,
                false);
            _endStatsText.rectTransform.offsetMin = new Vector2(18f, 14f);
            _endStatsText.rectTransform.offsetMax = new Vector2(-18f, -14f);

            Button retryBtn = PixelUIHelper.CreateStoneButton(
                _endPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("end.retry"),
                OnRetryOrPlayAgain,
                new Vector2(230f, 48f),
                12,
                new Color(1f, 0.92f, 0.52f, 1f));
            PlaceCentered(retryBtn.GetComponent<RectTransform>(), -124f, -124f);
            _retryButtonText = retryBtn.GetComponentInChildren<Text>();

            Button hubBtn = PixelUIHelper.CreateStoneButton(
                _endPanel.transform,
                btnNormalSprite,
                btnHoverSprite,
                btnPressedSprite,
                Loc.Get("pause.hub"),
                () => LoadSceneClean("HubLobby"),
                new Vector2(230f, 48f),
                12,
                Color.white);
            PlaceCentered(hubBtn.GetComponent<RectTransform>(), 124f, -124f);
            _endHubButtonText = hubBtn.GetComponentInChildren<Text>();

            _endRoot.SetActive(false);
        }

        private void Update()
        {
            if (!IsEndScreenOpen)
            {
                PlayerController player = PlayerController.Instance;
                DungeonGenerator gen = DungeonGenerator.Instance;

                // Always prioritize RunVictory over Death (e.g. if boss minion hit simultaneously)
                if (gen != null && gen.RunVictory)
                {
                    ShowEndOverlay(true);
                    return;
                }

                if (player != null && player.IsDead)
                {
                    ShowEndOverlay(false);
                    return;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !IsEndScreenOpen)
            {
                bool otherOpen = (PerkSelectionUI.Instance != null && PerkSelectionUI.Instance.IsOpen)
                    || (HubUpgradeUI.Instance != null && HubUpgradeUI.Instance.IsOpen)
                    || (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen)
                    || (HeroSelectUI.Instance != null && HeroSelectUI.Instance.IsOpen);
                if (!otherOpen && ModalManager.TryConsumeEscape())
                {
                    if (IsPaused) ResumeGame();
                    else PauseGame();
                }
            }
        }

        public void PauseGame()
        {
            if (IsPaused || IsEndScreenOpen) return;
            IsPaused = true;
            RefreshLocalizedLabels();
            RefreshPerksAndBuild();
            if (_pauseRoot != null) _pauseRoot.SetActive(true);
            ModalManager.PushModal("Pause", true);
        }

        public void ResumeGame()
        {
            if (!IsPaused) return;
            IsPaused = false;
            if (_pauseRoot != null) _pauseRoot.SetActive(false);
            ModalManager.PopModal("Pause");
        }

        private void ShowEndOverlay(bool victory)
        {
            IsEndScreenOpen = true;
            _endIsVictory = victory;

            ModalManager.CloseAllTransientModals();
            if (IsPaused)
            {
                IsPaused = false;
                if (_pauseRoot != null) _pauseRoot.SetActive(false);
                ModalManager.PopModal("Pause");
            }

            DungeonGenerator gen = DungeonGenerator.Instance;
            PlayerController player = PlayerController.Instance;
            int floorReached = gen != null ? gen.CurrentFloor : 1;
            int maxFloors = gen != null ? gen.maxFloors : 3;
            int runKills = player != null ? player.RunKills : Mathf.Max(0, MetaProgression.TotalKills - _startTotalKills);
            int runCoins = player != null ? player.RunCoins : Mathf.Max(0, MetaProgression.TotalCoins - _startTotalCoins);

            if (victory)
            {
                _endTitleText.text = Loc.Get("end.victory_title");
                _endTitleText.color = new Color(1f, 0.88f, 0.34f, 1f);
                _endSubtitleText.text = Loc.Get("end.victory_sub");
                _retryButtonText.text = Loc.Get("end.play_again");
            }
            else
            {
                _endTitleText.text = Loc.Get("end.defeat_title");
                _endTitleText.color = new Color(1f, 0.34f, 0.38f, 1f);
                _endSubtitleText.text = Loc.Get("end.defeat_sub");
                _retryButtonText.text = Loc.Get("end.retry");
            }

            _endStatsText.text = Loc.Format(
                "end.stats",
                floorReached,
                maxFloors,
                runKills,
                MetaProgression.TotalKills,
                runCoins,
                MetaProgression.TotalCoins);

            if (_endRoot != null) _endRoot.SetActive(true);
            ModalManager.PushModal("EndScreen", true);
        }

        private void OnRetryOrPlayAgain()
        {
            ModalManager.CleanupPoolsBeforeSceneLoad();
            if (_endIsVictory)
            {
                SceneManager.LoadScene("DungeonRun");
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        private void LoadSceneClean(string sceneName)
        {
            ModalManager.CleanupPoolsBeforeSceneLoad();
            SceneManager.LoadScene(sceneName);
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
