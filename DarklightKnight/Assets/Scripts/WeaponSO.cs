using UnityEngine;

namespace DarklightKnight
{
    public enum WeaponRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    public enum WeaponFireMode
    {
        SingleProjectile,
        ShotgunSpread,
        ExplosiveOrb,
        PiercingLaser,
        RapidAuto,
        BouncingFrostOrb,
        MeleeSlash,
        ChainLightning,
        BouncingGrenade,
        TwinParallel,
        SniperSight,
        Flamethrower,
        HomingStar,
        VoidSingularity,
        IceFork,
        CinderDrum,
        ThornBow,
        OrbitCoil,
        Daybreak,
        NightTide
    }

    [CreateAssetMenu(fileName = "NewWeapon", menuName = "DarklightKnight/Weapon")]
    public class WeaponSO : ScriptableObject
    {
        [Header("Identity")]
        public string weaponName = "New Weapon";
        public WeaponRarity rarity = WeaponRarity.Common;
        public Color rarityColor = Color.cyan;
        public WeaponFireMode fireMode = WeaponFireMode.SingleProjectile;

        public static Color GetRarityColor(WeaponRarity r)
        {
            switch (r)
            {
                case WeaponRarity.Uncommon: return new Color(0.32f, 0.92f, 0.45f);
                case WeaponRarity.Rare: return new Color(0.28f, 0.72f, 1f);
                case WeaponRarity.Epic: return new Color(0.78f, 0.35f, 1f);
                case WeaponRarity.Legendary: return new Color(1f, 0.72f, 0.18f);
                case WeaponRarity.Common:
                default:
                    return new Color(0.85f, 0.88f, 0.92f);
            }
        }

        public PixelVFXType ImpactEffect()
        {
            switch (fireMode)
            {
                case WeaponFireMode.IceFork: return PixelVFXType.FrostNova;
                case WeaponFireMode.CinderDrum: return PixelVFXType.ExplosionFire;
                case WeaponFireMode.ThornBow: return PixelVFXType.Ricochet;
                case WeaponFireMode.OrbitCoil: return PixelVFXType.ShieldBlock;
                case WeaponFireMode.Daybreak: return PixelVFXType.CollectBurst;
                case WeaponFireMode.NightTide: return PixelVFXType.ExplosionDark;
                default: return PixelVFXType.BulletImpact;
            }
        }

        [Header("Combat")]
        public float energyCost;
        public int damage = 2;
        public float fireCooldown = 0.25f;
        public float projectileSpeed = 12f;
        public int projectileCount = 1;
        public float spreadAngle = 0f;
        public float projectileLifetime = 3f;
        public float projectileScale = 1f;
        public float explosionRadius = 0f;
        public int maxBounces = 0;
        public float slowDuration = 0f;
        public float slowMultiplier = 0.5f;

        [Header("Lighting & Game Feel")]
        public Color lightColor = Color.cyan;
        public float lightRadius = 2.8f;
        public float lightIntensity = 1.8f;
        public float muzzleFlashIntensity = 1.8f;
        public float muzzleFlashRadius = 2.5f;
        public float muzzleFlashDuration = 0.08f;
        public float recoilKick = 0.14f;
        public float screenShake = 0.06f;

        [Header("Visuals")]
        public Sprite weaponSprite;
        public Sprite projectileSprite;
        [Tooltip("0 for horizontal Aseprite guns, -90 for vertical 0x72 staves")]
        public float spriteRotationOffset = 0f;
        public Vector2 muzzleLocalOffset = new Vector2(0.55f, 0f);
    }
}
