using UnityEngine;

namespace DarklightKnight
{
    public enum MetaUpgradeType
    {
        MaxHp,
        MaxShield,
        LanternRadius,
        MaxEnergy
    }

    /// <summary>
    /// Cached meta-progression store with deferred PlayerPrefs.Save() (zero blocking disk writes per coin/kill).
    /// </summary>
    public static class MetaProgression
    {
        public const int MaxUpgradeLevel = 3;

        private const string KeyTotalCoins = "DLK_TotalCoins";
        private const string KeyRunsPlayed = "DLK_RunsPlayed";
        private const string KeyRunsWon = "DLK_RunsWon";
        private const string KeyBestFloor = "DLK_BestFloor";
        private const string KeyTotalKills = "DLK_TotalKills";
        private const string KeyStarterSecondary = "DLK_Rental";
        private const string KeyRoster = "DLK_Roster";
        private static readonly int[] Prices = { 0, 40, 65, 90, 120, 160 };
        private static int _roster;

        public static int HeroPrice(int index) => Prices[index];

        public static bool OwnsHero(int index)
        {
            EnsureLoaded();
            return index >= 0 && index < Prices.Length && (_roster & (1 << index)) != 0;
        }

        public static bool TryRecruit(int index)
        {
            if (index < 0 || index >= Prices.Length) return false;
            if (OwnsHero(index)) return true;
            if (TotalCoins < Prices[index]) return false;
            TotalCoins -= Prices[index];
            _roster |= 1 << index;
            PlayerPrefs.SetInt(KeyRoster, _roster);
            FlushSave();
            return true;
        }
        private const string KeySelectedHero = "DLK_HeroIdx";
        private const string KeyUpgradePrefix = "DLK_MetaUpg_";

        private static readonly int[] UpgradeCosts = { 20, 40, 70 };

        private static bool _loaded;
        private static bool _dirty;
        private static bool _quitHooked;

        private static int _totalCoins;
        private static int _runsPlayed;
        private static int _runsWon;
        private static int _bestFloor;
        private static int _totalKills;
        private static int _selectedHero;
        private static int _starterSecondary = -1;
        private static readonly int[] _upgradeLevels = new int[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            _dirty = false;
            _quitHooked = false;
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _totalCoins = Mathf.Max(0, PlayerPrefs.GetInt(KeyTotalCoins, 0));
            _runsPlayed = Mathf.Max(0, PlayerPrefs.GetInt(KeyRunsPlayed, 0));
            _runsWon = Mathf.Max(0, PlayerPrefs.GetInt(KeyRunsWon, 0));
            _bestFloor = Mathf.Max(0, PlayerPrefs.GetInt(KeyBestFloor, 0));
            _totalKills = Mathf.Max(0, PlayerPrefs.GetInt(KeyTotalKills, 0));
            _roster = PlayerPrefs.GetInt(KeyRoster, 1) | 1;
            _selectedHero = Mathf.Clamp(PlayerPrefs.GetInt(KeySelectedHero, 0), 0, 5);
            if (!OwnsHero(_selectedHero)) _selectedHero = 0;
            _starterSecondary = Mathf.Clamp(PlayerPrefs.GetInt(KeyStarterSecondary, -1), -1, 3);

            for (int i = 0; i < _upgradeLevels.Length; i++)
            {
                string key = GetUpgradeKey((MetaUpgradeType)i);
                _upgradeLevels[i] = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, MaxUpgradeLevel);
            }

            if (!_quitHooked)
            {
                _quitHooked = true;
                Application.quitting += FlushSave;
            }
        }

        public static void FlushSave()
        {
            if (!_loaded || !_dirty) return;
            _dirty = false;
            PlayerPrefs.Save();
        }

        public static int TotalCoins
        {
            get { EnsureLoaded(); return _totalCoins; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Max(0, value);
                if (_totalCoins == clamped) return;
                _totalCoins = clamped;
                PlayerPrefs.SetInt(KeyTotalCoins, _totalCoins);
                _dirty = true;
            }
        }

        public static int RunsPlayed
        {
            get { EnsureLoaded(); return _runsPlayed; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Max(0, value);
                if (_runsPlayed == clamped) return;
                _runsPlayed = clamped;
                PlayerPrefs.SetInt(KeyRunsPlayed, _runsPlayed);
                _dirty = true;
            }
        }

        public static int RunsWon
        {
            get { EnsureLoaded(); return _runsWon; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Max(0, value);
                if (_runsWon == clamped) return;
                _runsWon = clamped;
                PlayerPrefs.SetInt(KeyRunsWon, _runsWon);
                _dirty = true;
            }
        }

        public static int BestFloor
        {
            get { EnsureLoaded(); return _bestFloor; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Max(0, value);
                if (_bestFloor == clamped) return;
                _bestFloor = clamped;
                PlayerPrefs.SetInt(KeyBestFloor, _bestFloor);
                _dirty = true;
            }
        }

        public static int TotalKills
        {
            get { EnsureLoaded(); return _totalKills; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Max(0, value);
                if (_totalKills == clamped) return;
                _totalKills = clamped;
                PlayerPrefs.SetInt(KeyTotalKills, _totalKills);
                _dirty = true;
            }
        }

        // 0..5 hero roster index
        public static int SelectedHeroIndex
        {
            get { EnsureLoaded(); return _selectedHero; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Clamp(value, 0, 5);
                if (!OwnsHero(clamped) || _selectedHero == clamped) return;
                _selectedHero = clamped;
                PlayerPrefs.SetInt(KeySelectedHero, _selectedHero);
                _dirty = true;
                FlushSave();
            }
        }

        // -1 = Empty slot, 0 = FlashShotgun, 1 = ArcaneFireStaff, 2 = FrostVoidWand, 3 = PlasmaKatana
        public static int StarterSecondaryIndex
        {
            get { EnsureLoaded(); return _starterSecondary; }
            set
            {
                EnsureLoaded();
                int clamped = Mathf.Clamp(value, -1, 3);
                if (_starterSecondary == clamped) return;
                _starterSecondary = clamped;
                PlayerPrefs.SetInt(KeyStarterSecondary, _starterSecondary);
                _dirty = true;
                FlushSave();
            }
        }

        public static int GetUpgradeLevel(MetaUpgradeType type)
        {
            EnsureLoaded();
            int idx = (int)type;
            if (idx < 0 || idx >= _upgradeLevels.Length) return 0;
            return _upgradeLevels[idx];
        }

        public static int GetUpgradeCost(MetaUpgradeType type)
        {
            int level = GetUpgradeLevel(type);
            if (level < 0 || level >= UpgradeCosts.Length)
            {
                return 0;
            }
            return UpgradeCosts[level];
        }

        public static bool TryBuyUpgrade(MetaUpgradeType type)
        {
            EnsureLoaded();
            int level = GetUpgradeLevel(type);
            if (level >= MaxUpgradeLevel)
            {
                return false;
            }

            int cost = GetUpgradeCost(type);
            if (cost <= 0 || _totalCoins < cost)
            {
                return false;
            }

            _totalCoins -= cost;
            int idx = (int)type;
            _upgradeLevels[idx] = level + 1;
            PlayerPrefs.SetInt(KeyTotalCoins, _totalCoins);
            PlayerPrefs.SetInt(GetUpgradeKey(type), _upgradeLevels[idx]);
            _dirty = true;
            FlushSave();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            TotalCoins += amount;
        }

        public static void AddKill()
        {
            TotalKills += 1;
        }

        public static void RecordRunStart()
        {
            RunsPlayed += 1;
            FlushSave();
        }

        public static void RecordFloor(int floor)
        {
            if (floor > BestFloor)
            {
                BestFloor = floor;
            }
        }

        public static void RecordVictory()
        {
            RunsWon += 1;
            FlushSave();
        }

        private static string GetUpgradeKey(MetaUpgradeType type)
        {
            return KeyUpgradePrefix + type.ToString();
        }
    }
}
