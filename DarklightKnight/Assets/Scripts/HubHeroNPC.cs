using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    public class HubHeroNPC : MonoBehaviour, IInteractable
    {
        private static readonly List<HubHeroNPC> _allNpcs = new List<HubHeroNPC>();

        public HeroSO hero;
        public int heroIndex;

        private SpriteRenderer _sr;
        private TextMesh _overheadLabel;

        public Vector3 Position => transform.position;
        public bool CanInteract => hero != null && gameObject.activeSelf && MetaProgression.SelectedHeroIndex != heroIndex;
        public string InteractionPrompt => hero != null && !MetaProgression.OwnsHero(heroIndex)
            ? Loc.Format("heroes.recruit", Loc.HeroName(hero), MetaProgression.HeroPrice(heroIndex))
            : hero != null
            ? Loc.Format(
                "hub.play_hero",
                Loc.HeroName(hero),
                hero.maxHp,
                hero.maxShield,
                hero.maxEnergy,
                Loc.HeroPassiveDesc(hero.passive))
            : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _allNpcs.Clear();
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (!_allNpcs.Contains(this))
            {
                _allNpcs.Add(this);
            }
        }

        private void Start()
        {
            BuildOverheadLabel();
            RefreshAllVisibility();
        }

        private void BuildOverheadLabel()
        {
            if (_overheadLabel != null || hero == null) return;

            // Subtle glowing floor ring so standing heroes around the campfire pop visually
            GameObject ringObj = new GameObject("HeroFloorRing");
            ringObj.transform.SetParent(transform, false);
            ringObj.transform.localPosition = new Vector3(0f, -0.34f, 0f);
            ringObj.transform.localScale = new Vector3(0.95f, 0.45f, 1f);
            SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
            ringSr.sprite = RuntimeVisuals.GetCircleSprite();
            ringSr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            ringSr.color = new Color(hero.accentColor.r, hero.accentColor.g, hero.accentColor.b, 0.36f);
            ringSr.sortingOrder = -2;

            GameObject lblObj = new GameObject("HeroNameplate");
            lblObj.transform.SetParent(transform, false);
            // The lower row has space below, keeping labels clear of wings and hats.
            float labelY = transform.position.y < -1.5f ? -0.90f : 0.98f;
            lblObj.transform.localPosition = new Vector3(0f, labelY, 0f);
            lblObj.transform.localScale = Vector3.one * 0.065f;

            _overheadLabel = lblObj.AddComponent<TextMesh>();
            _overheadLabel.text = Loc.HeroName(hero);
            _overheadLabel.fontSize = 42;
            _overheadLabel.anchor = TextAnchor.MiddleCenter;
            _overheadLabel.alignment = TextAlignment.Center;
            _overheadLabel.color = Color.Lerp(hero.accentColor, Color.white, 0.38f);

            Font pixelFont = PixelUIHelper.GetBodyFont();
            MeshRenderer mr = lblObj.GetComponent<MeshRenderer>();
            if (pixelFont != null)
            {
                _overheadLabel.font = pixelFont;
                if (mr != null && pixelFont.material != null)
                {
                    mr.sharedMaterial = pixelFont.material;
                }
            }
            if (mr != null)
            {
                mr.sortingOrder = 25;
            }
        }

        private void HandleLanguageChanged()
        {
            if (_overheadLabel != null && hero != null)
            {
                _overheadLabel.text = Loc.HeroName(hero);
            }
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
            Loc.OnLanguageChanged += HandleLanguageChanged;
            if (_overheadLabel != null && hero != null)
            {
                _overheadLabel.text = Loc.HeroName(hero);
            }
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
            Loc.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            InteractableRegistry.Unregister(this);
            _allNpcs.Remove(this);
        }

        private void Update()
        {
            if (_sr == null || hero == null) return;
            Sprite next = hero.IdleAt(Time.time);
            if (next != null && _sr.sprite != next) _sr.sprite = next;
        }

        public static void RefreshAllVisibility()
        {
            int selected = MetaProgression.SelectedHeroIndex;
            for (int i = _allNpcs.Count - 1; i >= 0; i--)
            {
                HubHeroNPC npc = _allNpcs[i];
                if (npc == null)
                {
                    _allNpcs.RemoveAt(i);
                    continue;
                }

                bool shouldBeVisible = npc.heroIndex != selected;
                if (npc.gameObject.activeSelf != shouldBeVisible)
                {
                    npc.gameObject.SetActive(shouldBeVisible);
                }
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (!CanInteract || player == null) return;

            if (!MetaProgression.TryRecruit(heroIndex))
            {
                GameHUD.ShowToast(Loc.Format("toast.need_gold", MetaProgression.HeroPrice(heroIndex)));
                AudioManager.PlaySfx(SfxId.DoorLock);
                return;
            }
            MetaProgression.SelectedHeroIndex = heroIndex;

            player.ApplyHero(hero, combat);
            RefreshAllVisibility();

            LightFlash.Spawn(transform.position, hero.accentColor, 2.4f, 4.0f, 0.35f, true);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.0f, hero.accentColor);
            AudioManager.PlaySfx(SfxId.PerkSelect);
        }
    }
}
