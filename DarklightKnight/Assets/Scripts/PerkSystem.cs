using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    public enum PerkId
    {
        BrightLantern,
        RicochetRounds,
        RapidShield,
        ShatterFlash,
        EnergyVampire,
        TwinFlares,
        ShadowDash,
        DarkVitality
    }

    public struct PerkInfo
    {
        public PerkId id;
        public string title;
        public string description;
    }

    public class PerkSystem : MonoBehaviour
    {
        public static PerkSystem Instance { get; private set; }

        [Header("Perk Icons (indexed by PerkId, length 8)")]
        public Sprite[] perkIcons = new Sprite[8];

        private readonly List<PerkId> _activePerks = new List<PerkId>();
        public List<PerkId> ActivePerks => _activePerks;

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
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public Sprite GetIcon(PerkId id)
        {
            int idx = (int)id;
            if (perkIcons == null || idx < 0 || idx >= perkIcons.Length)
            {
                return null;
            }
            return perkIcons[idx];
        }

        public static PerkInfo GetInfo(PerkId id)
        {
            switch (id)
            {
                case PerkId.BrightLantern:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Bright Lantern",
                        description = "+25% lantern radius to pierce deeper through the dark."
                    };
                case PerkId.RicochetRounds:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Ricochet Rounds",
                        description = "All player projectiles gain +1 wall bounce."
                    };
                case PerkId.RapidShield:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Rapid Shield",
                        description = "+1 Max Shield and faster shield recharge."
                    };
                case PerkId.ShatterFlash:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Shatter Flash",
                        description = "Defeated foes erupt in a damaging flash of light."
                    };
                case PerkId.EnergyVampire:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Energy Vampire",
                        description = "Slaying enemies restores bonus energy."
                    };
                case PerkId.TwinFlares:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Twin Flares",
                        description = "Throw twin flare beacons to light wide arenas."
                    };
                case PerkId.ShadowDash:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Shadow Dash",
                        description = "Faster dash cooldown with ghostly afterimages."
                    };
                case PerkId.DarkVitality:
                    return new PerkInfo
                    {
                        id = id,
                        title = "Dark Vitality",
                        description = "+2 Max HP and immediately restore 2 HP."
                    };
                default:
                    return new PerkInfo
                    {
                        id = id,
                        title = id.ToString(),
                        description = string.Empty
                    };
            }
        }

        public bool HasPerk(PerkId id)
        {
            return _activePerks.Contains(id);
        }

        public int GetRank(PerkId id)
        {
            int count = 0;
            for (int i = 0; i < _activePerks.Count; i++)
            {
                if (_activePerks[i] == id)
                {
                    count++;
                }
            }
            return count;
        }

        public PerkId[] RollThreeChoices()
        {
            PerkId[] allPerks = (PerkId[])Enum.GetValues(typeof(PerkId));
            List<PerkId> unowned = new List<PerkId>(allPerks.Length);
            List<PerkId> owned = new List<PerkId>(allPerks.Length);

            for (int i = 0; i < allPerks.Length; i++)
            {
                PerkId perk = allPerks[i];
                if (HasPerk(perk))
                {
                    owned.Add(perk);
                }
                else
                {
                    unowned.Add(perk);
                }
            }

            Shuffle(unowned);
            Shuffle(owned);

            int choiceCount = Mathf.Min(3, allPerks.Length);
            PerkId[] result = new PerkId[choiceCount];
            int filled = 0;

            for (int i = 0; i < unowned.Count && filled < choiceCount; i++)
            {
                result[filled++] = unowned[i];
            }

            for (int i = 0; i < owned.Count && filled < choiceCount; i++)
            {
                result[filled++] = owned[i];
            }

            return result;
        }

        public void ApplyPerk(PerkId id, PlayerController player, PlayerCombat combat)
        {
            _activePerks.Add(id);

            if (player != null)
            {
                switch (id)
                {
                    case PerkId.BrightLantern:
                        player.UpgradeLanternRadius(1.25f);
                        break;
                    case PerkId.RapidShield:
                        player.UpgradeMaxShield(1);
                        player.shieldRegenDelay = Mathf.Max(1.0f, player.shieldRegenDelay * 0.72f);
                        player.shieldRegenInterval = Mathf.Max(0.35f, player.shieldRegenInterval * 0.75f);
                        break;
                    case PerkId.DarkVitality:
                        player.maxHp += 2;
                        player.Heal(2);
                        break;
                }
            }

            AudioManager.PlaySfx(SfxId.PerkSelect);
        }

        public void ResetRun()
        {
            _activePerks.Clear();
        }

        private static void Shuffle(List<PerkId> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                PerkId tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
