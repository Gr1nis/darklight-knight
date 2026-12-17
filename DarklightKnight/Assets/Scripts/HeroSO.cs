using UnityEngine;

namespace DarklightKnight
{
    public enum HeroPassive
    {
        IronGuard,
        EagleEye,
        ManaConduit,
        Executioner,
        AlchemicalBrew,
        HaloRadiance
    }

    [CreateAssetMenu(fileName = "NewHero", menuName = "DarklightKnight/Hero")]
    public class HeroSO : ScriptableObject
    {
        [Header("Identity")]
        public string heroName;
        public string heroTitle;
        public HeroPassive passive;
        public string passiveDescription;
        public Color accentColor = Color.cyan;

        [Header("Sprites")]
        public Sprite[] idleFrames;
        public Sprite[] runFrames;

        public const int IdleFps = 8;
        public const int RunFps = 12;

        // Stagger the lineup, but use the same poses in the hub and selection cards.
        public Sprite IdleAt(float seconds)
        {
            if (idleFrames == null || idleFrames.Length == 0) return null;
            int frame = Mathf.FloorToInt(seconds * IdleFps) + 3 * (int)passive;
            return idleFrames[frame % idleFrames.Length];
        }

        [Header("Core Stats")]
        public int maxHp = 6;
        public int maxShield = 5;
        public int maxEnergy = 150;
        public float moveSpeed = 5.4f;
        public float dashCooldown = 0.95f;
        public float shieldRegenDelay = 3.5f;

        [Header("Lantern")]
        public float baseLanternRadius = 4.6f;
        public Color lanternColor = new Color(1f, 0.9f, 0.72f);

        [Header("Passive Modifiers")]
        public float critChance = 0f;
        public int bonusDamage = 0;
        public float fireRateBonus = 0f;
        public float extraOrbEnergy = 0f;
        public int extraHeal = 0;

        [Header("Starter Loadout")]
        public WeaponSO starterPrimary;
        public WeaponSO starterSecondary;
    }
}
