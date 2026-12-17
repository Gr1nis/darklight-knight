using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DarklightKnight.Editor
{
    [InitializeOnLoad]
    public static class FullGameBuilder
    {
        private const string FramesDir = "Assets/Art/0x72_DungeonTilesetII/0x72_DungeonTilesetII_v1.7/frames/";
        private const string CustomArtDir = "Assets/Art/Custom/";
        private const string PixelVfxDir = "Assets/Art/PixelVFX/";
        private const string FontsDir = "Assets/Fonts/";
        private const string SfxDir = "Assets/Audio/SFX/";
        private const string MusicDir = "Assets/Audio/Music/";
        private const string WeaponsDir = "Assets/Data/Weapons";
        private const string HeroesDir = "Assets/Data/Heroes";

        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string HubLobbyScenePath = "Assets/Scenes/HubLobby.unity";
        private const string DungeonRunScenePath = "Assets/Scenes/DungeonRun.unity";
        private const string TestRoomScenePath = "Assets/Scenes/TestRoom.unity";
        private const string VolumeProfilePath = "Assets/DarklightVolumeProfile.asset";

        static FullGameBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists("Assets/Data/.audit_v1_built") &&
                    !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    BuildCompleteGame();
                }
            };
        }

        [MenuItem("DarklightKnight/Build Complete Game (All Scenes)")]
        public static void BuildCompleteGame()
        {
            showcaseSprites = null;
            ConfigureAllPixelSprites();

            if (!Directory.Exists("Assets/Scenes"))
            {
                Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
            }

            if (!Directory.Exists(WeaponsDir))
            {
                Directory.CreateDirectory(WeaponsDir);
                AssetDatabase.Refresh();
            }

            if (!Directory.Exists(HeroesDir))
            {
                Directory.CreateDirectory(HeroesDir);
                AssetDatabase.Refresh();
            }

            // Create / update ALL 14 WeaponSO assets & ALL 6 HeroSO assets
            WeaponSO[] allWeapons = CreateOrUpdateAllWeapons();
            HeroSO[] allHeroes = CreateOrUpdateAllHeroes();

            Material litMat = GetOrCreateSpriteMaterial(true);
            Material unlitMat = GetOrCreateSpriteMaterial(false);
            VolumeProfile volumeProfile = GetOrCreateVolumeProfile();

            BuildMainMenuScene(litMat, unlitMat, volumeProfile, allHeroes);
            BuildHubLobbyScene(litMat, unlitMat, volumeProfile, allWeapons, allHeroes);
            BuildDungeonRunScene(litMat, unlitMat, volumeProfile, allWeapons, allHeroes);

            // Update Build Settings: MainMenu -> HubLobby -> DungeonRun (exclude debug TestRoom.unity!)
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(HubLobbyScenePath, true),
                new EditorBuildSettingsScene(DungeonRunScenePath, true)
            };
            EditorBuildSettings.scenes = buildScenes.ToArray();

            // Leave MainMenu.unity open as active scene
            File.WriteAllText("Assets/Data/.audit_v1_built", "audit_v1");
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("DarklightKnight: Successfully built complete game (6 Heroes, 20 Weapons, HD-2D Post-Processing, Biomes, Living Hub, DungeonRun)!");
        }

        // =========================================================================
        // 0. ALL 14 WEAPON SCRIPTABLE OBJECTS
        // =========================================================================
        private static WeaponSO[] CreateOrUpdateAllWeapons()
        {
            List<WeaponSO> list = new List<WeaponSO>(20)
            {
                // 1. EnergyPistol (Common, 0 EN, 2 dmg, 0.20s CD)
                CreateOrUpdateWeapon("EnergyPistol", w =>
                {
                    w.weaponName = "Energy Pistol";
                    w.rarity = WeaponRarity.Common;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.SingleProjectile;
                    w.energyCost = 0f;
                    w.damage = 2;
                    w.fireCooldown = 0.20f;
                    w.projectileSpeed = 13.5f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 3f;
                    w.projectileScale = 0.95f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#59F2FF", Color.cyan);
                    w.lightRadius = 2.8f;
                    w.lightIntensity = 1.8f;
                    w.muzzleFlashIntensity = 1.6f;
                    w.muzzleFlashRadius = 2.4f;
                    w.muzzleFlashDuration = 0.07f;
                    w.recoilKick = 0.12f;
                    w.screenShake = 0.04f;
                    w.weaponSprite = LoadCustomSprite("gun_energy_pistol.png");
                    w.projectileSprite = LoadCustomSprite("proj_pistol_bolt.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 2. PlasmaKatana (Uncommon, 0 EN, 4 dmg, 0.34s CD, MeleeSlash)
                CreateOrUpdateWeapon("PlasmaKatana", w =>
                {
                    w.weaponName = "Plasma Katana";
                    w.rarity = WeaponRarity.Uncommon;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.MeleeSlash;
                    w.energyCost = 0f;
                    w.damage = 4;
                    w.fireCooldown = 0.34f;
                    w.projectileSpeed = 0f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 0.2f;
                    w.projectileScale = 1.15f;
                    w.explosionRadius = 2.2f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#52F59B", Color.green);
                    w.lightRadius = 3.2f;
                    w.lightIntensity = 2.0f;
                    w.muzzleFlashIntensity = 2.2f;
                    w.muzzleFlashRadius = 3.2f;
                    w.muzzleFlashDuration = 0.10f;
                    w.recoilKick = 0.10f;
                    w.screenShake = 0.08f;
                    w.weaponSprite = LoadCustomSprite("weapon_plasma_katana.png");
                    w.projectileSprite = null;
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.65f, 0f);
                }),

                // 3. PlasmaSMG (Uncommon, 2 EN, 2 dmg, 0.10s CD, RapidAuto)
                CreateOrUpdateWeapon("PlasmaSMG", w =>
                {
                    w.weaponName = "Plasma SMG";
                    w.rarity = WeaponRarity.Uncommon;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.RapidAuto;
                    w.energyCost = 2f;
                    w.damage = 2;
                    w.fireCooldown = 0.10f;
                    w.projectileSpeed = 14.5f;
                    w.projectileCount = 1;
                    w.spreadAngle = 8f;
                    w.projectileLifetime = 2.2f;
                    w.projectileScale = 0.80f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#72D6CE", Color.cyan);
                    w.lightRadius = 2.2f;
                    w.lightIntensity = 1.5f;
                    w.muzzleFlashIntensity = 1.4f;
                    w.muzzleFlashRadius = 2.2f;
                    w.muzzleFlashDuration = 0.05f;
                    w.recoilKick = 0.08f;
                    w.screenShake = 0.03f;
                    w.weaponSprite = LoadCustomSprite("gun_plasma_smg.png");
                    w.projectileSprite = LoadCustomSprite("proj_pistol_bolt.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 4. DragonFlamethrower (Rare, 2 EN, 2 dmg, 0.11s CD, Flamethrower)
                CreateOrUpdateWeapon("DragonFlamethrower", w =>
                {
                    w.weaponName = "Dragon Flamethrower";
                    w.rarity = WeaponRarity.Rare;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.Flamethrower;
                    w.energyCost = 2f;
                    w.damage = 2;
                    w.fireCooldown = 0.11f;
                    w.projectileSpeed = 8.5f;
                    w.projectileCount = 1;
                    w.spreadAngle = 18f;
                    w.projectileLifetime = 0.48f;
                    w.projectileScale = 1.10f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#FF7A24", new Color(1f, 0.48f, 0.14f));
                    w.lightRadius = 3.2f;
                    w.lightIntensity = 2.2f;
                    w.muzzleFlashIntensity = 2.0f;
                    w.muzzleFlashRadius = 3.0f;
                    w.muzzleFlashDuration = 0.08f;
                    w.recoilKick = 0.06f;
                    w.screenShake = 0.03f;
                    w.weaponSprite = LoadCustomSprite("weapon_flamethrower.png");
                    w.projectileSprite = LoadCustomSprite("proj_flame_puff.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.62f, 0f);
                }),

                // 5. TwinPulseBlasters (Uncommon, 3 EN, 2 dmg x2, 0.24s CD, TwinParallel)
                CreateOrUpdateWeapon("TwinPulseBlasters", w =>
                {
                    w.weaponName = "Twin Pulse Blasters";
                    w.rarity = WeaponRarity.Uncommon;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.TwinParallel;
                    w.energyCost = 3f;
                    w.damage = 2;
                    w.fireCooldown = 0.24f;
                    w.projectileSpeed = 14f;
                    w.projectileCount = 2;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 2.6f;
                    w.projectileScale = 0.85f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#4CE6FF", Color.cyan);
                    w.lightRadius = 2.6f;
                    w.lightIntensity = 1.7f;
                    w.muzzleFlashIntensity = 1.9f;
                    w.muzzleFlashRadius = 2.8f;
                    w.muzzleFlashDuration = 0.07f;
                    w.recoilKick = 0.13f;
                    w.screenShake = 0.05f;
                    w.weaponSprite = LoadCustomSprite("weapon_twin_blasters.png");
                    w.projectileSprite = LoadCustomSprite("proj_pistol_bolt.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 6. FlashShotgun (Common, 4 EN, 2 dmg x5, 0.55s CD, ShotgunSpread)
                CreateOrUpdateWeapon("FlashShotgun", w =>
                {
                    w.weaponName = "Flash Shotgun";
                    w.rarity = WeaponRarity.Uncommon;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.ShotgunSpread;
                    w.energyCost = 4f;
                    w.damage = 2;
                    w.fireCooldown = 0.62f;
                    w.projectileSpeed = 12.5f;
                    w.projectileCount = 4;
                    w.spreadAngle = 28f;
                    w.projectileLifetime = 0.65f;
                    w.projectileScale = 0.95f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#FFD159", Color.yellow);
                    w.lightRadius = 2.2f;
                    w.lightIntensity = 1.5f;
                    w.muzzleFlashIntensity = 3.4f;
                    w.muzzleFlashRadius = 5.8f;
                    w.muzzleFlashDuration = 0.16f;
                    w.recoilKick = 0.22f;
                    w.screenShake = 0.14f;
                    w.weaponSprite = LoadCustomSprite("gun_flash_shotgun.png");
                    w.projectileSprite = LoadCustomSprite("proj_shotgun_pellet.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.60f, 0f);
                }),

                // 7. FrostVoidWand (Rare, 5 EN, 4 dmg, 0.42s CD, BouncingFrostOrb)
                CreateOrUpdateWeapon("FrostVoidWand", w =>
                {
                    w.weaponName = "Frost Void Wand";
                    w.rarity = WeaponRarity.Rare;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.BouncingFrostOrb;
                    w.energyCost = 5f;
                    w.damage = 4;
                    w.fireCooldown = 0.42f;
                    w.projectileSpeed = 10.5f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 3.5f;
                    w.projectileScale = 1.0f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 2;
                    w.slowDuration = 2.5f;
                    w.slowMultiplier = 0.45f;
                    w.lightColor = HexColor("#68E3FF", Color.cyan);
                    w.lightRadius = 3.2f;
                    w.lightIntensity = 2.0f;
                    w.muzzleFlashIntensity = 1.8f;
                    w.muzzleFlashRadius = 2.6f;
                    w.muzzleFlashDuration = 0.09f;
                    w.recoilKick = 0.14f;
                    w.screenShake = 0.06f;
                    w.weaponSprite = LoadCustomSprite("staff_frost_void.png");
                    w.projectileSprite = LoadCustomSprite("proj_frost_orb.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 8. HomingStarWand (Epic, 5 EN, 2 dmg x3 homing, 0.48s CD, HomingStar)
                CreateOrUpdateWeapon("HomingStarWand", w =>
                {
                    w.weaponName = "Homing Star Wand";
                    w.rarity = WeaponRarity.Epic;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.HomingStar;
                    w.energyCost = 5f;
                    w.damage = 2;
                    w.fireCooldown = 0.48f;
                    w.projectileSpeed = 9.5f;
                    w.projectileCount = 3;
                    w.spreadAngle = 36f;
                    w.projectileLifetime = 3.2f;
                    w.projectileScale = 0.92f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#E066FF", Color.magenta);
                    w.lightRadius = 3.0f;
                    w.lightIntensity = 2.0f;
                    w.muzzleFlashIntensity = 2.1f;
                    w.muzzleFlashRadius = 3.0f;
                    w.muzzleFlashDuration = 0.10f;
                    w.recoilKick = 0.12f;
                    w.screenShake = 0.05f;
                    w.weaponSprite = LoadCustomSprite("weapon_star_wand.png");
                    w.projectileSprite = LoadCustomSprite("proj_star_missile.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 9. ArcaneFireStaff (Rare, 6 EN, 6 dmg explosive, 0.65s CD, ExplosiveOrb)
                CreateOrUpdateWeapon("ArcaneFireStaff", w =>
                {
                    w.weaponName = "Arcane Fire Staff";
                    w.rarity = WeaponRarity.Rare;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.ExplosiveOrb;
                    w.energyCost = 6f;
                    w.damage = 6;
                    w.fireCooldown = 0.65f;
                    w.projectileSpeed = 7.4f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 4f;
                    w.projectileScale = 1.05f;
                    w.explosionRadius = 2.3f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#FF6B1F", new Color(1f, 0.42f, 0.12f));
                    w.lightRadius = 4.8f;
                    w.lightIntensity = 2.6f;
                    w.muzzleFlashIntensity = 2.2f;
                    w.muzzleFlashRadius = 3.2f;
                    w.muzzleFlashDuration = 0.12f;
                    w.recoilKick = 0.16f;
                    w.screenShake = 0.09f;
                    w.weaponSprite = LoadFrame("weapon_red_magic_staff.png");
                    w.projectileSprite = LoadCustomSprite("proj_fireball.png");
                    w.spriteRotationOffset = -90f;
                    w.muzzleLocalOffset = new Vector2(0.55f, 0f);
                }),

                // 10. ChainLightningStaff (Epic, 6 EN, 5 dmg + 3 chain arcs, 0.58s CD, ChainLightning)
                CreateOrUpdateWeapon("ChainLightningStaff", w =>
                {
                    w.weaponName = "Chain Lightning Staff";
                    w.rarity = WeaponRarity.Epic;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.ChainLightning;
                    w.energyCost = 6f;
                    w.damage = 5;
                    w.fireCooldown = 0.58f;
                    w.projectileSpeed = 0f;
                    w.projectileCount = 3;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 0.22f;
                    w.projectileScale = 1.0f;
                    w.explosionRadius = 4.5f;
                    w.maxBounces = 3;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#7CE8FF", Color.cyan);
                    w.lightRadius = 3.8f;
                    w.lightIntensity = 2.4f;
                    w.muzzleFlashIntensity = 2.8f;
                    w.muzzleFlashRadius = 4.2f;
                    w.muzzleFlashDuration = 0.12f;
                    w.recoilKick = 0.15f;
                    w.screenShake = 0.10f;
                    w.weaponSprite = LoadCustomSprite("weapon_chain_lightning.png");
                    w.projectileSprite = null;
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.60f, 0f);
                }),

                // 11. NeonRailLaser (Epic, 7 EN, 7 dmg piercing laser, 0.72s CD, PiercingLaser)
                CreateOrUpdateWeapon("NeonRailLaser", w =>
                {
                    w.weaponName = "Neon Rail-Laser";
                    w.rarity = WeaponRarity.Epic;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.PiercingLaser;
                    w.energyCost = 7f;
                    w.damage = 7;
                    w.fireCooldown = 0.72f;
                    w.projectileSpeed = 0f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 0.25f;
                    w.projectileScale = 1f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#33FFD9", Color.cyan);
                    w.lightRadius = 2.8f;
                    w.lightIntensity = 2.2f;
                    w.muzzleFlashIntensity = 2.6f;
                    w.muzzleFlashRadius = 3.6f;
                    w.muzzleFlashDuration = 0.12f;
                    w.recoilKick = 0.24f;
                    w.screenShake = 0.16f;
                    w.weaponSprite = LoadCustomSprite("gun_neon_laser.png");
                    w.projectileSprite = null;
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.65f, 0f);
                }),

                // 12. ShadowSniper (Epic, 7 EN, 9 dmg piercing crit + laser sight, 0.78s CD, SniperSight)
                CreateOrUpdateWeapon("ShadowSniper", w =>
                {
                    w.weaponName = "Shadow Sniper";
                    w.rarity = WeaponRarity.Epic;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.SniperSight;
                    w.energyCost = 7f;
                    w.damage = 9;
                    w.fireCooldown = 0.78f;
                    w.projectileSpeed = 24f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 2.0f;
                    w.projectileScale = 1.1f;
                    w.explosionRadius = 0f;
                    w.maxBounces = 0;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#FF3D6E", Color.red);
                    w.lightRadius = 3.0f;
                    w.lightIntensity = 2.2f;
                    w.muzzleFlashIntensity = 3.0f;
                    w.muzzleFlashRadius = 4.2f;
                    w.muzzleFlashDuration = 0.12f;
                    w.recoilKick = 0.28f;
                    w.screenShake = 0.18f;
                    w.weaponSprite = LoadCustomSprite("weapon_sniper_rail.png");
                    w.projectileSprite = LoadCustomSprite("proj_pistol_bolt.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.72f, 0f);
                }),

                // 13. SunburstLauncher (Legendary, 8 EN, 8 dmg bouncing AoE grenade, 0.85s CD, BouncingGrenade)
                CreateOrUpdateWeapon("SunburstLauncher", w =>
                {
                    w.weaponName = "Sunburst Launcher";
                    w.rarity = WeaponRarity.Epic;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.BouncingGrenade;
                    w.energyCost = 7f;
                    w.damage = 9;
                    w.fireCooldown = 0.72f;
                    w.projectileSpeed = 9.0f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 2.2f;
                    w.projectileScale = 1.15f;
                    w.explosionRadius = 2.8f;
                    w.maxBounces = 2;
                    w.slowDuration = 0f;
                    w.slowMultiplier = 0.5f;
                    w.lightColor = HexColor("#FFBE33", new Color(1f, 0.75f, 0.2f));
                    w.lightRadius = 4.5f;
                    w.lightIntensity = 2.6f;
                    w.muzzleFlashIntensity = 3.2f;
                    w.muzzleFlashRadius = 4.6f;
                    w.muzzleFlashDuration = 0.14f;
                    w.recoilKick = 0.26f;
                    w.screenShake = 0.18f;
                    w.weaponSprite = LoadCustomSprite("weapon_grenade_launcher.png");
                    w.projectileSprite = LoadCustomSprite("proj_solar_grenade.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.65f, 0f);
                }),

                // 14. VoidGravityCannon (Legendary, 10 EN, 7 dmg gravity pull + dark explosion, 1.05s CD, VoidSingularity)
                CreateOrUpdateWeapon("VoidGravityCannon", w =>
                {
                    w.weaponName = "Void Gravity Cannon";
                    w.rarity = WeaponRarity.Legendary;
                    w.rarityColor = WeaponSO.GetRarityColor(w.rarity);
                    w.fireMode = WeaponFireMode.VoidSingularity;
                    w.energyCost = 8f;
                    w.damage = 10;
                    w.fireCooldown = 0.85f;
                    w.projectileSpeed = 4.6f;
                    w.projectileCount = 1;
                    w.spreadAngle = 0f;
                    w.projectileLifetime = 2.6f;
                    w.projectileScale = 1.25f;
                    w.explosionRadius = 3.4f;
                    w.maxBounces = 0;
                    w.slowDuration = 2.0f;
                    w.slowMultiplier = 0.35f;
                    w.lightColor = HexColor("#A84DFF", new Color(0.66f, 0.3f, 1f));
                    w.lightRadius = 5.0f;
                    w.lightIntensity = 2.8f;
                    w.muzzleFlashIntensity = 3.4f;
                    w.muzzleFlashRadius = 4.8f;
                    w.muzzleFlashDuration = 0.16f;
                    w.recoilKick = 0.30f;
                    w.screenShake = 0.22f;
                    w.weaponSprite = LoadCustomSprite("weapon_void_cannon.png");
                    w.projectileSprite = LoadCustomSprite("proj_void_singularity.png");
                    w.spriteRotationOffset = 0f;
                    w.muzzleLocalOffset = new Vector2(0.68f, 0f);
                })
            };

            AssetDatabase.SaveAssets();
            foreach (string key in new[] { "IceFork", "CinderDrum", "ThornBow", "OrbitCoil", "Daybreak", "NightTide" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/{key}.asset");
                if (asset != null) list.Add(asset);
            }
            return list.ToArray();
        }

        private static WeaponSO CreateOrUpdateWeapon(string assetName, Action<WeaponSO> configure)
        {
            string path = $"{WeaponsDir}/{assetName}.asset";
            WeaponSO asset = AssetDatabase.LoadAssetAtPath<WeaponSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // =========================================================================
        // 0B. ALL 6 PLAYABLE HERO SCRIPTABLE OBJECTS
        // =========================================================================
        private static HeroSO[] CreateOrUpdateAllHeroes()
        {
            WeaponSO energyPistol = LoadWeapon("EnergyPistol");

            List<HeroSO> heroes = new List<HeroSO>(6)
            {
                CreateOrUpdateHero("Hero_Knight", h =>
                {
                    h.heroName = "Knight";
                    h.heroTitle = "Iron Vanguard";
                    h.passive = HeroPassive.IronGuard;
                    h.passiveDescription = "Dash Shockwave";
                    h.accentColor = HexColor("#59D6FF", Color.cyan);
                    h.maxHp = 6;
                    h.maxShield = 6;
                    h.maxEnergy = 150;
                    h.moveSpeed = 5.4f;
                    h.dashCooldown = 0.95f;
                    h.shieldRegenDelay = 3.5f;
                    h.baseLanternRadius = 4.6f;
                    h.lanternColor = new Color(1f, 0.9f, 0.72f);
                    h.critChance = 0f;
                    h.bonusDamage = 0;
                    h.fireRateBonus = 0f;
                    h.extraOrbEnergy = 0f;
                    h.extraHeal = 0;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                }),
                CreateOrUpdateHero("Hero_Ranger", h =>
                {
                    h.heroName = "Ranger";
                    h.heroTitle = "Shadow Marksman";
                    h.passive = HeroPassive.EagleEye;
                    h.passiveDescription = "22% Crit & Fast Dash";
                    h.accentColor = HexColor("#52F59B", Color.green);
                    h.maxHp = 5;
                    h.maxShield = 4;
                    h.maxEnergy = 165;
                    h.moveSpeed = 6.2f;
                    h.dashCooldown = 0.76f;
                    h.shieldRegenDelay = 3.5f;
                    h.baseLanternRadius = 5.2f;
                    h.lanternColor = new Color(0.88f, 1f, 0.82f);
                    h.critChance = 0.22f;
                    h.bonusDamage = 0;
                    h.fireRateBonus = 0f;
                    h.extraOrbEnergy = 0f;
                    h.extraHeal = 0;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                }),
                CreateOrUpdateHero("Hero_Pyromancer", h =>
                {
                    h.heroName = "Pyromancer";
                    h.heroTitle = "Arcane Conduit";
                    h.passive = HeroPassive.ManaConduit;
                    h.passiveDescription = "+5 Orb Mana & Bright Spells";
                    h.accentColor = HexColor("#FF7A3D", new Color(1f, 0.48f, 0.24f));
                    h.maxHp = 5;
                    h.maxShield = 5;
                    h.maxEnergy = 230;
                    h.moveSpeed = 5.1f;
                    h.dashCooldown = 0.95f;
                    h.shieldRegenDelay = 3.5f;
                    h.baseLanternRadius = 5.0f;
                    h.lanternColor = new Color(1f, 0.78f, 0.52f);
                    h.critChance = 0f;
                    h.bonusDamage = 0;
                    h.fireRateBonus = 0f;
                    h.extraOrbEnergy = 5f;
                    h.extraHeal = 0;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                }),
                CreateOrUpdateHero("Hero_Assassin", h =>
                {
                    h.heroName = "Assassin";
                    h.heroTitle = "Night Executioner";
                    h.passive = HeroPassive.Executioner;
                    h.passiveDescription = "+1 Damage & +15% Attack Speed";
                    h.accentColor = HexColor("#C76BFF", Color.magenta);
                    h.maxHp = 6;
                    h.maxShield = 5;
                    h.maxEnergy = 140;
                    h.moveSpeed = 6.5f;
                    h.dashCooldown = 0.88f;
                    h.shieldRegenDelay = 3.5f;
                    h.baseLanternRadius = 4.4f;
                    h.lanternColor = new Color(0.84f, 0.72f, 1f);
                    h.critChance = 0f;
                    h.bonusDamage = 1;
                    h.fireRateBonus = 0.15f;
                    h.extraOrbEnergy = 0f;
                    h.extraHeal = 0;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                }),
                CreateOrUpdateHero("Hero_Alchemist", h =>
                {
                    h.heroName = "Alchemist";
                    h.heroTitle = "Plague Brewer";
                    h.passive = HeroPassive.AlchemicalBrew;
                    h.passiveDescription = "+1 Bonus Heal & Wide Lantern";
                    h.accentColor = HexColor("#7AE86B", Color.green);
                    h.maxHp = 8;
                    h.maxShield = 5;
                    h.maxEnergy = 180;
                    h.moveSpeed = 5.0f;
                    h.dashCooldown = 0.95f;
                    h.shieldRegenDelay = 3.5f;
                    h.baseLanternRadius = 5.6f;
                    h.lanternColor = new Color(0.86f, 1f, 0.68f);
                    h.critChance = 0f;
                    h.bonusDamage = 0;
                    h.fireRateBonus = 0f;
                    h.extraOrbEnergy = 0f;
                    h.extraHeal = 1;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                }),
                CreateOrUpdateHero("Hero_Seraph", h =>
                {
                    h.heroName = "Seraph";
                    h.heroTitle = "Radiant Guardian";
                    h.passive = HeroPassive.HaloRadiance;
                    h.passiveDescription = "Fast Shield & Golden Halo";
                    h.accentColor = HexColor("#FFD966", Color.yellow);
                    h.maxHp = 6;
                    h.maxShield = 7;
                    h.maxEnergy = 175;
                    h.moveSpeed = 5.5f;
                    h.dashCooldown = 0.92f;
                    h.shieldRegenDelay = 2.7f;
                    h.baseLanternRadius = 6.0f;
                    h.lanternColor = new Color(1f, 0.95f, 0.72f);
                    h.critChance = 0f;
                    h.bonusDamage = 0;
                    h.fireRateBonus = 0f;
                    h.extraOrbEnergy = 0f;
                    h.extraHeal = 0;
                    h.starterPrimary = energyPistol;
                    h.starterSecondary = null;
                })
            };

            AssetDatabase.SaveAssets();
            return heroes.ToArray();
        }

        private static HeroSO CreateOrUpdateHero(string assetName, Action<HeroSO> configure)
        {
            string path = $"{HeroesDir}/{assetName}.asset";
            HeroSO asset = AssetDatabase.LoadAssetAtPath<HeroSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HeroSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure?.Invoke(asset);
            string hero = assetName.Substring("Hero_".Length);
            string atlas = $"Assets/Art/Heroes/{hero}.png";
            var sprites = new Dictionary<string, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(atlas))
                if (obj is Sprite sprite) sprites.Add(sprite.name, sprite);

            // Import order is not guaranteed. Each atlas stores two idle rows and one run row.
            Sprite[] Sequence(string clip, int count)
            {
                var frames = new Sprite[count];
                for (int i = 0; i < count; i++)
                {
                    string key = $"{hero}_{clip}_{i:00}";
                    if (!sprites.TryGetValue(key, out frames[i]))
                        throw new InvalidOperationException($"Missing sprite {key} in {atlas}");
                }
                return frames;
            }

            asset.idleFrames = Sequence("Idle", 16);
            asset.runFrames = Sequence("Run", 8);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static HeroSO[] LoadAllHeroesFromDisk()
        {
            string[] names =
            {
                "Hero_Knight",
                "Hero_Ranger",
                "Hero_Pyromancer",
                "Hero_Assassin",
                "Hero_Alchemist",
                "Hero_Seraph"
            };
            List<HeroSO> loaded = new List<HeroSO>(6);
            for (int i = 0; i < names.Length; i++)
            {
                HeroSO h = AssetDatabase.LoadAssetAtPath<HeroSO>($"{HeroesDir}/{names[i]}.asset");
                if (h != null) loaded.Add(h);
            }
            return loaded.ToArray();
        }

        private static WeaponSO LoadWeapon(string weaponAssetName)
        {
            return AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/{weaponAssetName}.asset");
        }

        // =========================================================================
        // 1. LIVING MAIN MENU DIORAMA SCENE
        // =========================================================================
        private static void BuildMainMenuScene(Material litMat, Material unlitMat, VolumeProfile volumeProfile, HeroSO[] allHeroes)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            allHeroes = LoadAllHeroesFromDisk();

            CreateCamera(5.6f, false);
            CreateGlobalDarknessLight(0.54f, HexColor("#9CACDB", new Color(0.13f, 0.17f, 0.34f, 1f)));
            CreateGlobalVolume(volumeProfile);

            // Stone dungeon hall Tilemap (floor_1..5, 2-tile north wall wall_top_mid + wall_mid)
            BuildDioramaTilemap(litMat, 22, 12);

            GameObject propsRoot = new GameObject("MenuDioramaProps");
            Sprite shadowBlob = LoadCustomSprite("shadow_blob.png");
            Sprite carpetRed = LoadCustomSprite("prop_carpet_red.png");

            // Crimson carpet runner down the central hall
            CreateCarpetRunner(propsRoot.transform, "MenuCarpetRunner", new Vector3(0f, -0.5f, 0f), carpetRed, 3, 7, litMat);

            // Red/Blue wall banners on the 2-tile north wall (y = 3)
            Sprite bannerRed = LoadFrame("wall_banner_red.png");
            Sprite bannerBlue = LoadFrame("wall_banner_blue.png");
            CreateDecoSprite(propsRoot.transform, "Banner_Left", bannerRed, new Vector3(-5.5f, 3.0f, 0f), litMat, 3);
            CreateDecoSprite(propsRoot.transform, "Banner_MidLeft", bannerBlue, new Vector3(-2.5f, 3.0f, 0f), litMat, 3);
            CreateDecoSprite(propsRoot.transform, "Banner_MidRight", bannerBlue, new Vector3(2.5f, 3.0f, 0f), litMat, 3);
            CreateDecoSprite(propsRoot.transform, "Banner_Right", bannerRed, new Vector3(5.5f, 3.0f, 0f), litMat, 3);

            // Animated glowing blue wall fountains on north wall
            CreateAnimatedWallFountain(propsRoot.transform, "Fountain_Left", new Vector3(-4.0f, 3.0f, 0f), litMat, unlitMat, true);
            CreateAnimatedWallFountain(propsRoot.transform, "Fountain_Right", new Vector3(4.0f, 3.0f, 0f), litMat, unlitMat, true);

            // 4 tall column.png pillars with ShadowCaster2D + grounded BlobShadow
            Sprite colSprite = LoadFrame("column.png");
            Vector3[] colPositions =
            {
                new Vector3(-4.5f, 0.8f, 0f),
                new Vector3(4.5f, 0.8f, 0f),
                new Vector3(-4.5f, -2.6f, 0f),
                new Vector3(4.5f, -2.6f, 0f)
            };
            for (int i = 0; i < colPositions.Length; i++)
            {
                GameObject colObj = CreateDecoSprite(propsRoot.transform, $"Pillar_{i}", colSprite, colPositions[i], litMat, 6);
                ShadowCaster2D sc = colObj.AddComponent<ShadowCaster2D>();
                sc.castsShadows = true;
                sc.selfShadows = false;
                BlobShadow.Attach(colObj.transform, shadowBlob, new Vector3(0f, -0.45f, 0f), new Vector3(1.15f, 0.65f, 1f), -3, unlitMat);
            }

            // Central roaring campfire with warm flickering Light2D + grounded shadow + rising embers
            GameObject menuFire = CreateAnimatedBonfire("MenuCampfire", new Vector3(0f, 0.35f, 0f), unlitMat, 6.2f, 2.5f, true, shadowBlob);
            DungeonAtmosphere.AttachEmbers(menuFire.transform, new Color(1f, 0.62f, 0.24f), 8f, unlitMat);

            // Idling Knight hero beside fire with warm lantern + grounded BlobShadow
            GameObject knightObj = new GameObject("MenuKnight");
            knightObj.transform.SetParent(propsRoot.transform, false);
            knightObj.transform.position = new Vector3(-1.35f, 0.55f, 0f);
            SpriteRenderer knightSr = knightObj.AddComponent<SpriteRenderer>();
            Sprite[] knightIdle = allHeroes[0].idleFrames;
            knightSr.sprite = knightIdle.Length > 0 ? knightIdle[0] : null;
            knightSr.material = litMat;
            knightSr.sortingOrder = 10;
            SimpleSpriteAnimator knightAnim = knightObj.AddComponent<SimpleSpriteAnimator>();
            knightAnim.idleFrames = knightIdle;
            knightAnim.runFrames = allHeroes[0].runFrames;
            knightAnim.fps = HeroSO.IdleFps;
            AddPointLight(knightObj.transform, "KnightLantern", new Color(1f, 0.88f, 0.64f), 1.4f, 0.4f, 3.6f, true);
            BlobShadow.Attach(knightObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3, unlitMat);

            // 2 pairs of glowing red vfx_eyes.png peering from the dark side hallways
            Sprite eyesSprite = LoadCustomSprite("vfx_eyes.png");
            CreatePeeringEyes(propsRoot.transform, "DarkEyes_West", eyesSprite, new Vector3(-7.8f, -0.6f, 0f), unlitMat);
            CreatePeeringEyes(propsRoot.transform, "DarkEyes_East", eyesSprite, new Vector3(7.8f, 0.2f, 0f), unlitMat);

            // Atmosphere dust motes + PostProcessJuice + AudioManager + MainMenuController + EventSystem
            new GameObject("DungeonAtmosphere").AddComponent<DungeonAtmosphere>();
            new GameObject("PostProcessJuice").AddComponent<PostProcessJuice>();
            CreateAudioManager();

            GameObject menuObj = new GameObject("MainMenuController");
            MainMenuController menu = menuObj.AddComponent<MainMenuController>();
            menu.titleLogoSprite = LoadCustomSprite("ui_title_logo.png");
            menu.stoneFrameSprite = LoadCustomSprite("ui_stone_frame.png");
            menu.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            menu.btnNormalSprite = LoadCustomSprite("ui_btn_normal.png");
            menu.btnHoverSprite = LoadCustomSprite("ui_btn_hover.png");
            menu.btnPressedSprite = LoadCustomSprite("ui_btn_pressed.png");
            menu.primaryFont = LoadPrimaryFont();
            menu.bodyFont = LoadBodyFont();

            CreateSettingsUI();
            CreateHeroSelectUI(allHeroes);
            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // =========================================================================
        // 2. HUB LOBBY SCENE (SANCTUARY)
        // =========================================================================
        private static void BuildHubLobbyScene(Material litMat, Material unlitMat, VolumeProfile volumeProfile, WeaponSO[] allWeapons, HeroSO[] allHeroes)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            allHeroes = LoadAllHeroesFromDisk();

            CameraFollow camFollow = CreateCamera(6.2f, true);
            CreateGlobalDarknessLight(0.83f, HexColor("#C8C5E6", new Color(0.23f, 0.22f, 0.35f, 1f)));
            CreateGlobalVolume(volumeProfile);

            // 18x14 Cozy Sanctuary Tilemap with 2-tile north wall & CompositeCollider2D
            BuildHubTilemap(litMat, 18, 14);

            // North wall banners & animated blue fountains + Soul Knight Living Room carpets
            GameObject hubDeco = new GameObject("HubArchitectureDeco");
            Sprite shadowBlob = LoadCustomSprite("shadow_blob.png");
            Sprite carpetRed = LoadCustomSprite("prop_carpet_red.png");
            Sprite carpetBlue = LoadCustomSprite("prop_carpet_blue.png");

            // Crimson runner leading from campfire north to Dungeon Portal
            CreateCarpetRunner(hubDeco.transform, "HubCarpet_Portal", new Vector3(0f, 2.2f, 0f), carpetRed, 3, 5, litMat);
            // Blue runner leading from campfire west to Armory Weapon Racks
            CreateCarpetRunner(hubDeco.transform, "HubCarpet_Armory", new Vector3(-3.0f, 0f, 0f), carpetBlue, 5, 3, litMat);
            // Blue runner leading from campfire east to Soul Forge
            CreateCarpetRunner(hubDeco.transform, "HubCarpet_Forge", new Vector3(3.0f, 0f, 0f), carpetBlue, 4, 3, litMat);

            Sprite bannerRed = LoadFrame("wall_banner_red.png");
            Sprite bannerBlue = LoadFrame("wall_banner_blue.png");
            CreateDecoSprite(hubDeco.transform, "HubBanner_1", bannerRed, new Vector3(-6f, 6.0f, 0f), litMat, 3);
            CreateDecoSprite(hubDeco.transform, "HubBanner_2", bannerBlue, new Vector3(-2.5f, 6.0f, 0f), litMat, 3);
            CreateDecoSprite(hubDeco.transform, "HubBanner_3", bannerBlue, new Vector3(2.5f, 6.0f, 0f), litMat, 3);
            CreateDecoSprite(hubDeco.transform, "HubBanner_4", bannerRed, new Vector3(6f, 6.0f, 0f), litMat, 3);
            CreateAnimatedWallFountain(hubDeco.transform, "HubFountain_Left", new Vector3(-4.2f, 6.0f, 0f), litMat, unlitMat, true);
            CreateAnimatedWallFountain(hubDeco.transform, "HubFountain_Right", new Vector3(4.2f, 6.0f, 0f), litMat, unlitMat, true);

            // Central Animated Bonfire (Light2D radius 6.5f) + grounded shadow + rising embers
            GameObject hubFire = CreateAnimatedBonfire("SanctuaryBonfire", Vector3.zero, unlitMat, 6.5f, 1.65f, false, shadowBlob);
            DungeonAtmosphere.AttachEmbers(hubFire.transform, new Color(1f, 0.62f, 0.24f), 7f, unlitMat);

            // 6 Interactive HubHeroNPCs seated around the cozy campfire (Soul Knight Living Room!)
            if (allHeroes != null && allHeroes.Length > 0)
            {
                GameObject heroesRoot = new GameObject("HubHeroRoster");
                Vector3[] heroSpots =
                {
                    new Vector3(-2.3f, 1.5f, 0f),
                    new Vector3(2.3f, 1.5f, 0f),
                    new Vector3(-2.7f, -0.3f, 0f),
                    new Vector3(2.7f, -0.3f, 0f),
                    new Vector3(-2.1f, -2.1f, 0f),
                    new Vector3(2.1f, -2.1f, 0f)
                };

                for (int i = 0; i < allHeroes.Length && i < heroSpots.Length; i++)
                {
                    HeroSO hero = allHeroes[i];
                    if (hero == null) continue;

                    GameObject npcObj = new GameObject($"HubHeroNPC_{hero.heroName}");
                    npcObj.transform.SetParent(heroesRoot.transform, false);
                    npcObj.transform.position = heroSpots[i];

                    SpriteRenderer npcSr = npcObj.AddComponent<SpriteRenderer>();
                    npcSr.sprite = (hero.idleFrames != null && hero.idleFrames.Length > 0) ? hero.idleFrames[0] : LoadFrame("knight_m_idle_anim_f0.png");
                    npcSr.material = unlitMat;
                    npcSr.sortingOrder = 9;
                    npcSr.flipX = heroSpots[i].x > 0f;

                    HubHeroNPC npc = npcObj.AddComponent<HubHeroNPC>();
                    npc.hero = hero;
                    npc.heroIndex = i;

                    BlobShadow.Attach(npcObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3, unlitMat);
                    AddPointLight(npcObj.transform, "HeroAccentLight", hero.accentColor, 0.64f, 0.2f, 2.2f, false);
                }
            }

            // North: HubDungeonPortal at (0, 4.5)
            GameObject portalObj = new GameObject("HubDungeonPortal");
            portalObj.transform.position = new Vector3(0f, 4.5f, 0f);
            SpriteRenderer portalSr = portalObj.AddComponent<SpriteRenderer>();
            Sprite[] portalFrames = LoadSpriteSequence(CustomArtDir, "portal_floor_f", 4, LoadFrame("floor_ladder.png"));
            portalSr.sprite = portalFrames.Length > 0 ? portalFrames[0] : null;
            portalSr.material = unlitMat;
            portalSr.sortingOrder = 5;
            HubDungeonPortal portal = portalObj.AddComponent<HubDungeonPortal>();
            portal.portalFrames = portalFrames;
            DungeonAtmosphere.AttachEmbers(portalObj.transform, new Color(0.25f, 0.92f, 1f), 6f, unlitMat);
            WorldLabel.Attach(portalObj.transform, "world.portal", new Color(0.45f, 0.96f, 1f, 1f), 1.15f);

            // West: 4 HubWeaponRack pedestals (FlashShotgun, PlasmaKatana, ArcaneFireStaff, FrostVoidWand)
            WeaponSO flashShotgun = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/FlashShotgun.asset");
            WeaponSO plasmaKatana = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/PlasmaKatana.asset");
            WeaponSO arcaneFireStaff = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/ArcaneFireStaff.asset");
            WeaponSO frostVoidWand = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/FrostVoidWand.asset");
            WeaponSO energyPistol = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/EnergyPistol.asset");

            GameObject firstRack = CreateHubWeaponRack("WeaponRack_Shotgun", new Vector3(-6.0f, 2.8f, 0f), flashShotgun, 0, litMat, unlitMat, shadowBlob);
            WorldLabel.Attach(firstRack.transform, "world.armory", new Color(0.75f, 0.92f, 1f, 0.95f), -0.95f);
            CreateHubWeaponRack("WeaponRack_Katana", new Vector3(-6.0f, 0.9f, 0f), plasmaKatana, 3, litMat, unlitMat, shadowBlob);
            CreateHubWeaponRack("WeaponRack_FireStaff", new Vector3(-6.0f, -1.0f, 0f), arcaneFireStaff, 1, litMat, unlitMat, shadowBlob);
            CreateHubWeaponRack("WeaponRack_FrostWand", new Vector3(-6.0f, -2.9f, 0f), frostVoidWand, 2, litMat, unlitMat, shadowBlob);

            // East: Soul Forge (HubUpgradeStation) at (5.5, 0.5)
            GameObject upgradeObj = new GameObject("HubUpgradeStation");
            upgradeObj.transform.position = new Vector3(5.5f, 0.5f, 0f);
            SpriteRenderer upSr = upgradeObj.AddComponent<SpriteRenderer>();
            upSr.sprite = LoadCustomSprite("prop_shrine_anvil.png");
            upSr.material = litMat;
            upSr.sortingOrder = 6;
            BoxCollider2D upCol = upgradeObj.AddComponent<BoxCollider2D>();
            upCol.size = new Vector2(0.9f, 0.7f);
            upgradeObj.AddComponent<HubUpgradeStation>();
            BlobShadow.Attach(upgradeObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(1.1f, 0.62f, 1f), -3, unlitMat);
            AddPointLight(upgradeObj.transform, "AnvilLight", new Color(1f, 0.82f, 0.35f), 1.8f, 0.4f, 3.4f, false);
            WorldLabel.Attach(upgradeObj.transform, "world.forge", new Color(1f, 0.88f, 0.42f, 1f), 1.05f);

            // South-West: Training Dummy (HubDummy) at (-4.0, -4.4)
            GameObject dummyObj = new GameObject("HubDummy");
            dummyObj.transform.position = new Vector3(-4.0f, -4.4f, 0f);
            SpriteRenderer dummySr = dummyObj.AddComponent<SpriteRenderer>();
            dummySr.sprite = LoadFrame("skelet_idle_anim_f0.png");
            dummySr.material = litMat;
            dummySr.sortingOrder = 9;
            BoxCollider2D dummyCol = dummyObj.AddComponent<BoxCollider2D>();
            dummyCol.size = new Vector2(0.75f, 0.9f);
            dummyObj.AddComponent<HubDummy>();
            BlobShadow.Attach(dummyObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3, unlitMat);
            AddPointLight(dummyObj.transform, "DummyLight", new Color(0.85f, 0.92f, 1f), 1.0f, 0.2f, 2.2f, false);
            WorldLabel.Attach(dummyObj.transform, "world.dummy", new Color(0.88f, 0.92f, 1f, 0.95f), 0.98f);

            // North-East: Records Board (HubStatsBoard) at (4.5, 3.8)
            GameObject statsObj = new GameObject("HubStatsBoard");
            statsObj.transform.position = new Vector3(4.5f, 3.8f, 0f);
            SpriteRenderer statsSr = statsObj.AddComponent<SpriteRenderer>();
            statsSr.sprite = LoadFrame("crate.png");
            statsSr.material = litMat;
            statsSr.sortingOrder = 6;
            BoxCollider2D statsCol = statsObj.AddComponent<BoxCollider2D>();
            statsCol.size = new Vector2(0.9f, 0.9f);
            statsObj.AddComponent<HubStatsBoard>();
            BlobShadow.Attach(statsObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(1.0f, 0.58f, 1f), -3, unlitMat);
            AddPointLight(statsObj.transform, "StatsLight", new Color(1f, 0.9f, 0.45f), 1.2f, 0.2f, 2.6f, false);
            WorldLabel.Attach(statsObj.transform, "world.records", new Color(1f, 0.92f, 0.52f, 0.95f), 1.0f);

            // Player (IsInHub = true)
            GameObject playerObj = BuildPlayer(litMat, unlitMat, energyPistol, flashShotgun, allHeroes, new Vector3(0f, -2.2f, 0f), true);
            camFollow.target = playerObj.transform;

            // HubManager + Shared Managers + Unified Pixel UI
            var hubManager = new GameObject("HubManager").AddComponent<HubManager>();
            hubManager.sunSealSprite = LoadCustomSprite("sun_seal.png");
            hubManager.ivySprite = LoadCustomSprite("ivy.png");
            hubManager.candleSprite = LoadCustomSprite("votives.png");
            hubManager.rubbleSprite = LoadCustomSprite("rubble.png");
            CreateSharedManagers(litMat);
            CreateCrosshair();
            CreateGameHUD();
            CreateHubUpgradeUI();
            CreateHeroSelectUI(allHeroes);
            CreateSettingsUI();
            CreatePauseAndEndUI();

            EditorSceneManager.SaveScene(scene, HubLobbyScenePath);
        }

        // =========================================================================
        // 3. DUNGEON RUN SCENE (3-FLOOR ROGUELIKE)
        // =========================================================================
        private static void BuildDungeonRunScene(Material litMat, Material unlitMat, VolumeProfile volumeProfile, WeaponSO[] allWeapons, HeroSO[] allHeroes)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            allHeroes = LoadAllHeroesFromDisk();

            CameraFollow camFollow = CreateCamera(6.2f, true);
            Light2D globalDarkness = CreateGlobalDarknessLight(0.095f, HexColor("#222B52", new Color(0.133f, 0.169f, 0.322f, 1f)));
            CreateGlobalVolume(volumeProfile);

            // Grid + FloorTilemap + WallTilemap + CompositeCollider2D
            CreateDungeonTilemaps(litMat, out Tilemap floorTilemap, out Tilemap wallTilemap, out CompositeCollider2D wallComposite);

            // DungeonGenerator wired with ALL 14 weapons, ALL architectural sprites, ALL 6 Event sprites, enemies & boss
            GameObject genObj = new GameObject("DungeonGenerator");
            DungeonGenerator gen = genObj.AddComponent<DungeonGenerator>();
            gen.maxFloors = 3;
            gen.floorTilemap = floorTilemap;
            gen.wallTilemap = wallTilemap;
            gen.wallCompositeCollider = wallComposite;

            // Architecture Sprites
            gen.biomes = new[] { LoadBiome("Flood"), LoadBiome("Grove"), LoadBiome("Abyss") };
            gen.floorSprites = new[]
            {
                LoadFrame("floor_1.png"),
                LoadFrame("floor_2.png"),
                LoadFrame("floor_3.png"),
                LoadFrame("floor_4.png"),
                LoadFrame("floor_5.png")
            };
            gen.wallSprite = LoadFrame("wall_mid.png");
            gen.wallTopMidSprite = LoadFrame("wall_top_mid.png");
            gen.wallHoleSprites = new[]
            {
                LoadFrame("wall_hole_1.png"),
                LoadFrame("wall_hole_2.png")
            };
            gen.wallBannerSprites = new[]
            {
                LoadFrame("wall_banner_red.png"),
                LoadFrame("wall_banner_blue.png"),
                LoadFrame("wall_banner_green.png"),
                LoadFrame("wall_banner_yellow.png")
            };
            gen.fountainBlueMidFrames = LoadFrameSequence("wall_fountain_mid_blue_anim_f", 3);
            gen.fountainBlueBasinFrames = LoadFrameSequence("wall_fountain_basin_blue_anim_f", 3);
            gen.fountainRedMidFrames = LoadFrameSequence("wall_fountain_mid_red_anim_f", 3);
            gen.fountainRedBasinFrames = LoadFrameSequence("wall_fountain_basin_red_anim_f", 3);
            gen.pillarSprite = LoadFrame("column.png");
            gen.columnSprite = LoadFrame("column.png");
            gen.doorOpenSprite = LoadFrame("doors_leaf_open.png");
            gen.doorClosedSprite = LoadFrame("doors_leaf_closed.png");
            gen.doorLockGlowSprite = LoadCustomSprite("door_lock_glow.png");
            gen.gateHorizOpenSprite = LoadCustomSprite("gate_horiz_open.png");
            gen.gateHorizLockedSprite = LoadCustomSprite("gate_horiz_locked.png");
            gen.gateVertOpenSprite = LoadCustomSprite("gate_vert_open.png");
            gen.gateVertLockedSprite = LoadCustomSprite("gate_vert_locked.png");
            gen.doorFrameLeft = LoadFrame("doors_frame_left.png");
            gen.doorFrameRight = LoadFrame("doors_frame_right.png");
            gen.doorFrameTop = LoadFrame("doors_frame_top.png");

            // Prop & Event Sprites (all 6 events + traps + braziers)
            gen.chestOpenFrames = LoadFrameSequence("chest_full_open_anim_f", 3);
            gen.spikeFrames = LoadFrameSequence("floor_spikes_anim_f", 4);
            gen.bonfireFrames = LoadSpriteSequence(CustomArtDir, "prop_bonfire_f", 4, null);
            gen.shrineAnvilSprite = LoadCustomSprite("prop_shrine_anvil.png");
            gen.portalFrames = LoadSpriteSequence(CustomArtDir, "portal_floor_f", 4, LoadFrame("floor_ladder.png"));
            gen.brazierOffSprite = LoadCustomSprite("prop_brazier_off.png");
            gen.brazierOnFrames = LoadSpriteSequence(CustomArtDir, "prop_brazier_on_f", 2, LoadCustomSprite("prop_brazier_off.png"));
            gen.skullSprite = LoadFrame("skull.png");
            gen.docIdleFrames = LoadFrameSequence("doc_idle_anim_f", 4);
            gen.explosiveBarrelSprite = LoadCustomSprite("prop_explosive_barrel.png");
            gen.statueSprite = LoadCustomSprite("prop_dungeon_statue.png");
            gen.mimicChestFrames = LoadFrameSequence("chest_mimic_open_anim_f", 3);

            // Enemy sprite sets (all 5 types + Boss)
            gen.goblinIdleFrames = LoadFrameSequence("goblin_idle_anim_f", 4);
            gen.goblinRunFrames = LoadFrameSequence("goblin_run_anim_f", 4);
            gen.impIdleFrames = LoadFrameSequence("imp_idle_anim_f", 4);
            gen.impRunFrames = LoadFrameSequence("imp_run_anim_f", 4);
            gen.necroFrames = LoadFrameSequence("necromancer_anim_f", 4);
            gen.shamanFrames = LoadSpriteSequence(CustomArtDir, "enemy_shaman_f", 4, null);
            gen.mimicFrames = LoadFrameSequence("chest_mimic_open_anim_f", 3);
            gen.knightFrames = LoadSpriteSequence(CustomArtDir, "CursedKnight_f", 8, null);
            gen.guardianFrames = LoadSpriteSequence(CustomArtDir, "ElderGuardian_f", 8, null);
            gen.bossFrames = LoadSpriteSequence(CustomArtDir, "boss_void_warden_f", 4, null);
            gen.bossEyesSprite = LoadCustomSprite("boss_void_eyes.png");

            gen.enemyBulletSprite = LoadCustomSprite("proj_enemy_orb.png");
            gen.energyOrbSprite = LoadCustomSprite("pickup_energy_orb.png");
            gen.enemyEyesSprite = LoadCustomSprite("vfx_eyes.png");
            gen.coinFrames = LoadFrameSequence("coin_anim_f", 4);
            gen.healthPotionSprite = LoadFrame("flask_red.png");

            gen.litSpriteMaterial = litMat;
            gen.unlitSpriteMaterial = unlitMat;
            gen.allWeapons = allWeapons;
            gen.shadowBlobSprite = LoadCustomSprite("shadow_blob.png");
            gen.carpetRedSprite = LoadCustomSprite("prop_carpet_red.png");
            gen.carpetBlueSprite = LoadCustomSprite("prop_carpet_blue.png");
            gen.sunSealSprite = LoadCustomSprite("sun_seal.png");
            gen.ivySprite = LoadCustomSprite("ivy.png");
            gen.candleSprite = LoadCustomSprite("votives.png");
            gen.rubbleSprite = LoadCustomSprite("rubble.png");
            gen.chasmSprite = LoadCustomSprite("chasm.png");
            gen.lanternSprite = LoadCustomSprite("cage_lantern.png");
            gen.borderSprite = LoadCustomSprite("inlaid_border.png");
            gen.mossSprite = LoadCustomSprite("floor_moss.png");
            gen.crateSprite = LoadCustomSprite("crate.png");
            gen.globalDarknessLight = globalDarkness;

            // Player
            WeaponSO energyPistol = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/EnergyPistol.asset");
            WeaponSO flashShotgun = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/FlashShotgun.asset");
            GameObject playerObj = BuildPlayer(litMat, unlitMat, energyPistol, flashShotgun, allHeroes, Vector3.zero, false);
            camFollow.target = playerObj.transform;

            // Managers & Unified Pixel UI
            CreateSharedManagers(litMat);
            CreateCrosshair();
            CreateGameHUD();
            CreateMinimapHUD();
            CreatePerkSelectionUI();
            CreateSettingsUI();
            CreatePauseAndEndUI();

            EditorSceneManager.SaveScene(scene, DungeonRunScenePath);
        }

        // =========================================================================
        // SHARED MANAGERS & UI BUILDERS
        // =========================================================================
        private static void CreateSharedManagers(Material litMat)
        {
            CreateAudioManager();
            CreatePixelVFXManager();
            CreatePerkSystem();
            new GameObject("GameFeelManager").AddComponent<GameFeelManager>();
            new GameObject("FloatingDamageText").AddComponent<FloatingDamageText>();
            new GameObject("PostProcessJuice").AddComponent<PostProcessJuice>();
            new GameObject("DungeonAtmosphere").AddComponent<DungeonAtmosphere>();
            CreateBattleDecalsManager(litMat);
            CreateEventSystem();
        }

        private static BattleDecalsManager CreateBattleDecalsManager(Material litMat)
        {
            GameObject go = new GameObject("BattleDecalsManager");
            BattleDecalsManager decals = go.AddComponent<BattleDecalsManager>();
            decals.scorchSprite = LoadCustomSprite("decal_scorch.png");
            decals.ashSprite = LoadCustomSprite("decal_ash.png");
            decals.shellCasingSprite = LoadCustomSprite("decal_shell_casing.png");
            decals.dustPuffSprite = LoadCustomSprite("vfx_dust_puff.png");
            decals.litSpriteMaterial = litMat;
            return decals;
        }

        private static AudioManager CreateAudioManager()
        {
            GameObject go = new GameObject("AudioManager");
            AudioManager am = go.AddComponent<AudioManager>();

            am.sfxPistol = LoadAudio(SfxDir + "sfx_pistol.wav");
            am.sfxShotgun = LoadAudio(SfxDir + "sfx_shotgun.wav");
            am.sfxFireball = LoadAudio(SfxDir + "sfx_fireball.wav");
            am.sfxLaser = LoadAudio(SfxDir + "sfx_laser.wav");
            am.sfxSmg = LoadAudio(SfxDir + "sfx_smg.wav");
            am.sfxFrost = LoadAudio(SfxDir + "sfx_frost.wav");
            am.sfxFlare = LoadAudio(SfxDir + "sfx_flare.wav");
            am.sfxExplosion = LoadAudio(SfxDir + "sfx_explosion.wav");
            am.sfxKatana = LoadAudio(SfxDir + "sfx_katana.wav");
            am.sfxLightning = LoadAudio(SfxDir + "sfx_lightning.wav");

            am.sfxDash = LoadAudio(SfxDir + "sfx_dash.wav");
            am.sfxHitEnemy = LoadAudio(SfxDir + "sfx_hit_enemy.wav");
            am.sfxKillEnemy = LoadAudio(SfxDir + "sfx_kill_enemy.wav");
            am.sfxPlayerShield = LoadAudio(SfxDir + "sfx_player_shield.wav");
            am.sfxShieldBreak = LoadAudio(SfxDir + "sfx_shield_break.wav");
            am.sfxPlayerHurt = LoadAudio(SfxDir + "sfx_player_hurt.wav");
            am.sfxShieldRegen = LoadAudio(SfxDir + "sfx_shield_regen.wav");

            am.sfxPickupOrb = LoadAudio(SfxDir + "sfx_pickup_orb.wav");
            am.sfxPickupCoin = LoadAudio(SfxDir + "sfx_pickup_coin.wav");
            am.sfxChestOpen = LoadAudio(SfxDir + "sfx_chest_open.wav");
            am.sfxDoorLock = LoadAudio(SfxDir + "sfx_door_lock.wav");
            am.sfxDoorUnlock = LoadAudio(SfxDir + "sfx_door_unlock.wav");
            am.sfxPerkSelect = LoadAudio(SfxDir + "sfx_perk_select.wav");
            am.sfxBossDrain = LoadAudio(SfxDir + "sfx_boss_drain.wav");
            am.sfxBrazierIgnite = LoadAudio(SfxDir + "sfx_brazier_ignite.wav");
            am.sfxBuy = LoadAudio(SfxDir + "sfx_buy.wav");

            am.musicHub = LoadAudio(MusicDir + "music_hub.wav");
            am.musicDungeon = LoadAudio(MusicDir + "music_dungeon.wav");
            am.musicBoss = LoadAudio(MusicDir + "music_boss.wav");
            return am;
        }

        private static PixelVFXManager CreatePixelVFXManager()
        {
            GameObject go = new GameObject("PixelVFXManager");
            PixelVFXManager vfx = go.AddComponent<PixelVFXManager>();

            vfx.muzzlePistolFrames = LoadVfxSequence("muzzle_pistol");
            vfx.muzzleShotgunFrames = LoadVfxSequence("muzzle_shotgun");
            vfx.bulletImpactFrames = LoadVfxSequence("bullet_impact");
            vfx.ricochetFrames = LoadVfxSequence("ricochet");
            vfx.explosionFireFrames = LoadVfxSequence("explosion_fire");
            vfx.explosionDarkFrames = LoadVfxSequence("explosion_dark");
            vfx.frostNovaFrames = LoadVfxSequence("frost_nova");
            vfx.shieldBlockFrames = LoadVfxSequence("shield_block");
            vfx.enemyDeathFrames = LoadVfxSequence("enemy_death");
            vfx.collectBurstFrames = LoadVfxSequence("collect_burst");
            return vfx;
        }

        private static PerkSystem CreatePerkSystem()
        {
            GameObject go = new GameObject("PerkSystem");
            PerkSystem ps = go.AddComponent<PerkSystem>();
            ps.perkIcons = new[]
            {
                LoadCustomSprite("perk_lantern.png"),   // BrightLantern
                LoadCustomSprite("perk_ricochet.png"),  // RicochetRounds
                LoadCustomSprite("perk_shield.png"),    // RapidShield
                LoadCustomSprite("perk_shatter.png"),   // ShatterFlash
                LoadCustomSprite("perk_vampire.png"),   // EnergyVampire
                LoadCustomSprite("perk_flare.png"),     // TwinFlares
                LoadCustomSprite("perk_dash.png"),      // ShadowDash
                LoadCustomSprite("perk_vitality.png")   // DarkVitality
            };
            return ps;
        }

        private static void CreateEventSystem()
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private static void CreateCrosshair()
        {
            GameObject crosshairObj = new GameObject("PixelCrosshair");
            PixelCrosshair crosshair = crosshairObj.AddComponent<PixelCrosshair>();
            crosshair.crosshairTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CustomArtDir + "ui_crosshair.png");
        }

        private static void CreateGameHUD()
        {
            GameObject hudObj = new GameObject("GameHUD");
            GameHUD hud = hudObj.AddComponent<GameHUD>();
            hud.barBgSprite = LoadCustomSprite("ui_bar_bg.png");
            hud.slotIdleSprite = LoadCustomSprite("ui_hud_slot_idle.png");
            hud.keycapSprite = LoadCustomSprite("ui_hud_keycap.png");
            hud.bossBarFrameSprite = LoadCustomSprite("ui_boss_bar_frame.png");
            hud.plateArt = LoadCustomSprite("ui_knight_plate.png");
            hud.slotArt = LoadCustomSprite("ui_knight_slot.png");
            hud.selectedArt = LoadCustomSprite("ui_knight_selected.png");
            hud.keyArt = LoadCustomSprite("ui_knight_key.png");
            hud.hotkeyArt = LoadCustomSprite("ui_knight_hotkey.png");
            hud.trackArt = LoadCustomSprite("ui_knight_track.png");
            hud.hpArt = LoadCustomSprite("ui_knight_hp.png");
            hud.armorArt = LoadCustomSprite("ui_knight_armor.png");
            hud.manaArt = LoadCustomSprite("ui_knight_mana.png");
            hud.heartArt = LoadCustomSprite("ui_knight_heart.png");
            hud.shieldArt = LoadCustomSprite("ui_knight_shield.png");
            hud.boltArt = LoadCustomSprite("ui_knight_bolt.png");
            hud.coinArt = LoadCustomSprite("ui_knight_coin.png");
            hud.lanternArt = LoadCustomSprite("ui_knight_lantern.png");
            hud.dashArt = LoadCustomSprite("ui_knight_dash.png");
            hud.primaryFont = LoadPrimaryFont();
            hud.bodyFont = LoadBodyFont();
        }

        private static void CreateMinimapHUD()
        {
            GameObject mapObj = new GameObject("MinimapHUD");
            mapObj.AddComponent<MinimapHUD>();
        }

        private static void CreatePerkSelectionUI()
        {
            GameObject obj = new GameObject("PerkSelectionUI");
            PerkSelectionUI ui = obj.AddComponent<PerkSelectionUI>();
            ui.stoneFrameSprite = LoadCustomSprite("ui_stone_frame.png");
            ui.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            ui.perkCardSprite = LoadCustomSprite("ui_perk_card.png");
            ui.perkCardHoverSprite = LoadCustomSprite("ui_perk_card_hover.png");
            ui.primaryFont = LoadPrimaryFont();
            ui.bodyFont = LoadBodyFont();
        }

        private static void CreateHubUpgradeUI()
        {
            GameObject obj = new GameObject("HubUpgradeUI");
            HubUpgradeUI ui = obj.AddComponent<HubUpgradeUI>();
            ui.stoneFrameSprite = LoadCustomSprite("ui_stone_frame.png");
            ui.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            ui.slotFrameSprite = LoadCustomSprite("ui_hud_slot_idle.png");
            ui.btnNormalSprite = LoadCustomSprite("ui_btn_normal.png");
            ui.btnHoverSprite = LoadCustomSprite("ui_btn_hover.png");
            ui.btnPressedSprite = LoadCustomSprite("ui_btn_pressed.png");
            ui.coinSprite = LoadCustomSprite("ui_icon_coin.png");
            ui.primaryFont = LoadPrimaryFont();
            ui.bodyFont = LoadBodyFont();
        }

        private static void CreatePauseAndEndUI()
        {
            GameObject obj = new GameObject("PauseAndEndUI");
            PauseAndEndUI ui = obj.AddComponent<PauseAndEndUI>();
            ui.stoneFrameSprite = LoadCustomSprite("ui_stone_frame.png");
            ui.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            ui.slotFrameSprite = LoadCustomSprite("ui_hud_slot_idle.png");
            ui.btnNormalSprite = LoadCustomSprite("ui_btn_normal.png");
            ui.btnHoverSprite = LoadCustomSprite("ui_btn_hover.png");
            ui.btnPressedSprite = LoadCustomSprite("ui_btn_pressed.png");
            ui.primaryFont = LoadPrimaryFont();
            ui.bodyFont = LoadBodyFont();
        }

        private static void CreateSettingsUI()
        {
            GameObject obj = new GameObject("SettingsUI");
            SettingsUI ui = obj.AddComponent<SettingsUI>();
            ui.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            ui.btnNormalSprite = LoadCustomSprite("ui_btn_normal.png");
            ui.btnHoverSprite = LoadCustomSprite("ui_btn_hover.png");
            ui.btnPressedSprite = LoadCustomSprite("ui_btn_pressed.png");
            ui.barBgSprite = LoadCustomSprite("ui_bar_bg.png");
            ui.primaryFont = LoadPrimaryFont();
            ui.bodyFont = LoadBodyFont();
        }

        private static void CreateHeroSelectUI(HeroSO[] allHeroes)
        {
            GameObject obj = new GameObject("HeroSelectUI");
            HeroSelectUI ui = obj.AddComponent<HeroSelectUI>();
            ui.allHeroes = allHeroes;
            ui.modalWindowSprite = LoadCustomSprite("ui_modal_window.png");
            ui.slotIdleSprite = LoadCustomSprite("ui_hud_slot_idle.png");
            ui.slotActiveSprite = LoadCustomSprite("ui_hud_slot_active.png");
            ui.btnNormalSprite = LoadCustomSprite("ui_btn_normal.png");
            ui.btnHoverSprite = LoadCustomSprite("ui_btn_hover.png");
            ui.btnPressedSprite = LoadCustomSprite("ui_btn_pressed.png");
            ui.primaryFont = LoadPrimaryFont();
            ui.bodyFont = LoadBodyFont();
        }

        private static CameraFollow CreateCamera(float orthoSize, bool addFollow)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.backgroundColor = HexColor("#05060C", new Color(0.02f, 0.024f, 0.047f, 1f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            return addFollow ? camObj.AddComponent<CameraFollow>() : null;
        }

        private static Light2D CreateGlobalDarknessLight(float intensity, Color color)
        {
            GameObject globalLightObj = new GameObject("Global Darkness Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = color;
            globalLight.intensity = intensity;
            return globalLight;
        }

        private static void CreateGlobalVolume(VolumeProfile profile)
        {
            GameObject volObj = new GameObject("Global Volume (Bloom)");
            Volume volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static GameObject CreateAnimatedBonfire(string name, Vector3 pos, Material unlitMat, float lightRadius, float lightIntensity, bool castShadows, Sprite shadowBlob)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;

            Sprite[] frames = LoadSpriteSequence(CustomArtDir, "prop_bonfire_f", 4, null);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = frames.Length > 0 ? frames[0] : null;
            sr.material = unlitMat;
            sr.sortingOrder = 8;

            SimpleSpriteAnimator anim = obj.AddComponent<SimpleSpriteAnimator>();
            anim.idleFrames = frames;
            anim.runFrames = frames;
            anim.fps = 8f;

            AddPointLight(obj.transform, "BonfireLight", new Color(1f, 0.62f, 0.24f), lightIntensity, 0.8f, lightRadius, castShadows);
            BlobShadow.Attach(obj.transform, shadowBlob, new Vector3(0f, -0.34f, 0f), new Vector3(1.15f, 0.65f, 1f), -3, unlitMat);
            return obj;
        }

        private static void CreateCarpetRunner(Transform parent, string name, Vector3 center, Sprite carpetSprite, int cols, int rows, Material litMat)
        {
            if (carpetSprite == null || cols <= 0 || rows <= 0) return;

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            float startX = -(cols - 1) * 0.5f;
            float startY = -(rows - 1) * 0.5f;
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    GameObject tile = new GameObject($"Carpet_{x}_{y}");
                    tile.transform.SetParent(root.transform, false);
                    tile.transform.localPosition = new Vector3(startX + x, startY + y, 0f);
                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = carpetSprite;
                    sr.material = litMat;
                    sr.sortingOrder = -4;
                }
            }
        }

        private static GameObject CreateDecoSprite(Transform parent, string name, Sprite sprite, Vector3 pos, Material mat, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.material = mat;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static void CreateAnimatedWallFountain(Transform parent, string name, Vector3 pos, Material litMat, Material unlitMat, bool isBlue)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            Sprite[] midFrames = LoadFrameSequence(isBlue ? "wall_fountain_mid_blue_anim_f" : "wall_fountain_mid_red_anim_f", 3);
            Sprite[] basinFrames = LoadFrameSequence(isBlue ? "wall_fountain_basin_blue_anim_f" : "wall_fountain_basin_red_anim_f", 3);

            GameObject midObj = new GameObject("Mid");
            midObj.transform.SetParent(root.transform, false);
            midObj.transform.localPosition = Vector3.zero;
            SpriteRenderer midSr = midObj.AddComponent<SpriteRenderer>();
            midSr.sprite = midFrames.Length > 0 ? midFrames[0] : null;
            midSr.material = litMat;
            midSr.sortingOrder = 4;
            SimpleSpriteAnimator midAnim = midObj.AddComponent<SimpleSpriteAnimator>();
            midAnim.idleFrames = midFrames;
            midAnim.runFrames = midFrames;
            midAnim.fps = 6f;

            GameObject basinObj = new GameObject("Basin");
            basinObj.transform.SetParent(root.transform, false);
            basinObj.transform.localPosition = new Vector3(0f, -1.0f, 0f);
            SpriteRenderer basinSr = basinObj.AddComponent<SpriteRenderer>();
            basinSr.sprite = basinFrames.Length > 0 ? basinFrames[0] : null;
            basinSr.material = unlitMat;
            basinSr.sortingOrder = 4;
            SimpleSpriteAnimator basinAnim = basinObj.AddComponent<SimpleSpriteAnimator>();
            basinAnim.idleFrames = basinFrames;
            basinAnim.runFrames = basinFrames;
            basinAnim.fps = 6f;

            Color glowCol = isBlue ? new Color(0.26f, 0.78f, 1f) : new Color(1f, 0.24f, 0.34f);
            AddPointLight(root.transform, "FountainGlow", glowCol, 1.35f, 0.25f, 3.0f, false);
        }

        private static void CreatePeeringEyes(Transform parent, string name, Sprite eyesSprite, Vector3 pos, Material unlitMat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = eyesSprite;
            sr.color = new Color(1f, 0.22f, 0.28f, 0.95f);
            sr.material = unlitMat;
            sr.sortingOrder = 11;
            AddPointLight(go.transform, "EyesGlow", new Color(1f, 0.16f, 0.22f), 0.9f, 0.1f, 1.4f, false);
        }

        private static GameObject CreateHubWeaponRack(string name, Vector3 pos, WeaponSO weapon, int starterIndex, Material litMat, Material unlitMat, Sprite shadowBlob)
        {
            GameObject rackObj = new GameObject(name);
            rackObj.transform.position = pos;

            SpriteRenderer baseSr = rackObj.AddComponent<SpriteRenderer>();
            baseSr.sprite = LoadFrame("crate.png");
            baseSr.material = litMat;
            baseSr.sortingOrder = 4;

            HubWeaponRack rack = rackObj.AddComponent<HubWeaponRack>();
            rack.weapon = weapon;
            rack.starterIndex = starterIndex;
            rack.RefreshVisuals(unlitMat);
            BlobShadow.Attach(rackObj.transform, shadowBlob, new Vector3(0f, -0.38f, 0f), new Vector3(1.0f, 0.58f, 1f), -3, unlitMat);
            return rackObj;
        }

        private static void BuildDioramaTilemap(Material litMat, int width, int height)
        {
            GameObject gridObj = new GameObject("DioramaGrid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            GameObject floorObj = new GameObject("FloorTilemap");
            floorObj.transform.SetParent(gridObj.transform, false);
            Tilemap floorTilemap = floorObj.AddComponent<Tilemap>();
            TilemapRenderer floorRenderer = floorObj.AddComponent<TilemapRenderer>();
            floorRenderer.material = litMat;
            floorRenderer.sortingOrder = -5;

            GameObject wallObj = new GameObject("WallTilemap");
            wallObj.transform.SetParent(gridObj.transform, false);
            Tilemap wallTilemap = wallObj.AddComponent<Tilemap>();
            TilemapRenderer wallRenderer = wallObj.AddComponent<TilemapRenderer>();
            wallRenderer.material = litMat;
            wallRenderer.sortingOrder = 2;

            Tile[] floorTiles = CreateTiles(new[]
            {
                LoadFrame("floor_1.png"),
                LoadFrame("floor_2.png"),
                LoadFrame("floor_3.png"),
                LoadFrame("floor_4.png"),
                LoadFrame("floor_5.png")
            });
            Tile wallMidTile = CreateTile(LoadFrame("wall_mid.png"));
            Tile wallTopTile = CreateTile(LoadFrame("wall_top_mid.png"));
            Tile wallHole1 = CreateTile(LoadFrame("wall_hole_1.png"));
            Tile wallHole2 = CreateTile(LoadFrame("wall_hole_2.png"));

            int minX = -width / 2;
            int maxX = minX + width - 1;
            int minY = -6;
            int wallFaceY = 3;
            int wallTopY = 4;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y < wallFaceY; y++)
                {
                    int idx = Mathf.Abs(x * 11 + y * 17) % floorTiles.Length;
                    floorTilemap.SetTile(new Vector3Int(x, y, 0), floorTiles[idx]);
                }

                // 2-tile north wall: wall_mid (+ occasional cracks) on y=3, wall_top_mid on y=4
                Tile faceTile = wallMidTile;
                if (x == -7 || x == 7) faceTile = wallHole1;
                else if (x == -1 || x == 1) faceTile = wallHole2;

                wallTilemap.SetTile(new Vector3Int(x, wallFaceY, 0), faceTile);
                wallTilemap.SetTile(new Vector3Int(x, wallTopY, 0), wallTopTile);
            }
        }

        private static void BuildHubTilemap(Material litMat, int width, int height)
        {
            CreateDungeonTilemaps(litMat, out Tilemap floorTilemap, out Tilemap wallTilemap, out CompositeCollider2D wallComposite);

            Tile[] floorTiles = CreateTiles(new[]
            {
                LoadFrame("floor_1.png"),
                LoadFrame("floor_2.png"),
                LoadFrame("floor_3.png"),
                LoadFrame("floor_4.png"),
                LoadFrame("floor_5.png")
            });
            Tile wallMidTile = CreateTile(LoadFrame("wall_mid.png"));
            Tile wallTopTile = CreateTile(LoadFrame("wall_top_mid.png"));

            // Block the entire grid cell even when the visible wall cap is shorter.
            wallMidTile.colliderType = Tile.ColliderType.Grid;
            wallTopTile.colliderType = Tile.ColliderType.Grid;

            int minX = -width / 2;
            int maxX = minX + width - 1;
            int minY = -height / 2;
            int maxY = minY + height - 1;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    bool isBorder = x == minX || x == maxX || y == minY || y == maxY;
                    if (isBorder)
                    {
                        wallTilemap.SetTile(cell, wallMidTile);
                    }
                    else
                    {
                        int idx = Mathf.Abs(x * 11 + y * 17) % floorTiles.Length;
                        floorTilemap.SetTile(cell, floorTiles[idx]);
                    }
                }

                // 2-tile north wall cap row above maxY
                wallTilemap.SetTile(new Vector3Int(x, maxY + 1, 0), wallTopTile);
            }

            // The composite is manual. Flush the tile changes before baking the scene.
            wallTilemap.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
            wallComposite.GenerateGeometry();
        }

        private static Tile CreateTile(Sprite sprite)
        {
            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sprite;
            return t;
        }

        private static Tile[] CreateTiles(Sprite[] sprites)
        {
            Tile[] tiles = new Tile[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                tiles[i] = CreateTile(sprites[i]);
            }
            return tiles;
        }

        private static void CreateDungeonTilemaps(
            Material litMat,
            out Tilemap floorTilemap,
            out Tilemap wallTilemap,
            out CompositeCollider2D wallComposite)
        {
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            GameObject floorObj = new GameObject("FloorTilemap");
            floorObj.transform.SetParent(gridObj.transform, false);
            floorTilemap = floorObj.AddComponent<Tilemap>();
            TilemapRenderer floorRenderer = floorObj.AddComponent<TilemapRenderer>();
            floorRenderer.material = litMat;
            floorRenderer.sortingOrder = -5;

            GameObject wallObj = new GameObject("WallTilemap");
            wallObj.transform.SetParent(gridObj.transform, false);
            wallTilemap = wallObj.AddComponent<Tilemap>();
            TilemapRenderer wallRenderer = wallObj.AddComponent<TilemapRenderer>();
            wallRenderer.material = litMat;
            wallRenderer.sortingOrder = 2;

            Rigidbody2D wallRb = wallObj.AddComponent<Rigidbody2D>();
            wallRb.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D wallTileCollider = wallObj.AddComponent<TilemapCollider2D>();
            wallTileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            wallComposite = wallObj.AddComponent<CompositeCollider2D>();
            wallComposite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallComposite.generationType = CompositeCollider2D.GenerationType.Manual;
        }

        private static GameObject BuildPlayer(Material litMat, Material unlitMat, WeaponSO slot0, WeaponSO slot1, HeroSO[] allHeroes, Vector3 spawnPos, bool isInHub)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = spawnPos;

            SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = allHeroes[0].idleFrames[0];
            sr.material = litMat;
            sr.sortingOrder = 10;

            Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = player.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.offset = new Vector2(0f, -0.25f);

            SimpleSpriteAnimator anim = player.AddComponent<SimpleSpriteAnimator>();
            anim.idleFrames = allHeroes[0].idleFrames;
            anim.runFrames = allHeroes[0].runFrames;
            anim.fps = HeroSO.IdleFps;

            GameObject lanternObj = new GameObject("PlayerLantern");
            lanternObj.transform.SetParent(player.transform, false);
            lanternObj.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            Light2D lantern = lanternObj.AddComponent<Light2D>();
            lantern.lightType = Light2D.LightType.Point;
            lantern.color = new Color(1f, 0.9f, 0.72f);
            lantern.intensity = 1.65f;
            lantern.pointLightInnerRadius = 1.0f;
            lantern.pointLightOuterRadius = 4.6f;
            lantern.falloffIntensity = 0.6f;
            lantern.shadowsEnabled = true;
            lantern.shadowIntensity = 0.88f;

            // Directional Aim Flashlight cone (rotates toward aim direction in PlayerController)
            GameObject flashlightObj = new GameObject("AimFlashlight");
            flashlightObj.transform.SetParent(player.transform, false);
            flashlightObj.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            Light2D aimFlashlight = flashlightObj.AddComponent<Light2D>();
            aimFlashlight.lightType = Light2D.LightType.Point;
            aimFlashlight.pointLightInnerAngle = 32f;
            aimFlashlight.pointLightOuterAngle = 64f;
            aimFlashlight.pointLightInnerRadius = 0.8f;
            aimFlashlight.pointLightOuterRadius = 8.6f;
            aimFlashlight.intensity = 1.45f;
            aimFlashlight.color = HexColor("#FFF0D0", new Color(1f, 0.94f, 0.82f));
            aimFlashlight.falloffIntensity = 0.55f;
            aimFlashlight.shadowsEnabled = true;
            aimFlashlight.shadowIntensity = 0.88f;

            // Grounded BlobShadow beneath Player
            BlobShadow.Attach(player.transform, LoadCustomSprite("shadow_blob.png"), new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3, unlitMat);

            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(player.transform, false);
            weaponPivot.transform.localPosition = new Vector3(0f, -0.2f, 0f);

            GameObject weaponVisual = new GameObject("WeaponSprite");
            weaponVisual.transform.SetParent(weaponPivot.transform, false);
            weaponVisual.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            weaponVisual.transform.localRotation = Quaternion.Euler(0f, 0f, slot0 != null ? slot0.spriteRotationOffset : 0f);
            weaponVisual.transform.localScale = Vector3.one;
            SpriteRenderer weaponSr = weaponVisual.AddComponent<SpriteRenderer>();
            weaponSr.sprite = slot0 != null && slot0.weaponSprite != null ? slot0.weaponSprite : LoadFrame("weapon_bow.png");
            weaponSr.material = litMat;
            weaponSr.sortingOrder = 12;

            PlayerController controller = player.AddComponent<PlayerController>();
            controller.availableHeroes = allHeroes;
            controller.passiveEnergyRegen = 0f;
            controller.playerLantern = lantern;
            controller.aimFlashlight = aimFlashlight;
            controller.IsInHub = isInHub;

            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            combat.weaponPivot = weaponPivot.transform;
            combat.weaponSpriteRenderer = weaponSr;
            combat.weaponSlots = new[] { slot0, slot1 };
            combat.flareSprite = LoadCustomSprite("flare_beacon.png");
            combat.litSpriteMaterial = litMat;

            return player;
        }

        private static void AddPointLight(Transform parent, string name, Color color, float intensity, float innerR, float outerR, bool shadows)
        {
            GameObject lightObj = new GameObject(name);
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = Vector3.zero;
            Light2D l = lightObj.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightInnerRadius = innerR;
            l.pointLightOuterRadius = outerR;
            l.falloffIntensity = 0.6f;
            l.shadowsEnabled = shadows;
            if (shadows) l.shadowIntensity = 0.86f;
        }

        // =========================================================================
        // ASSET IMPORT & LOADING
        // =========================================================================
        private static void ConfigureAllPixelSprites()
        {
            string[] neededFrames =
            {
                "floor_1.png", "floor_2.png", "floor_3.png", "floor_4.png", "floor_5.png",
                "wall_mid.png", "wall_top_mid.png", "wall_hole_1.png", "wall_hole_2.png",
                "wall_banner_red.png", "wall_banner_blue.png", "wall_banner_green.png", "wall_banner_yellow.png",
                "wall_fountain_mid_blue_anim_f0.png", "wall_fountain_mid_blue_anim_f1.png", "wall_fountain_mid_blue_anim_f2.png",
                "wall_fountain_basin_blue_anim_f0.png", "wall_fountain_basin_blue_anim_f1.png", "wall_fountain_basin_blue_anim_f2.png",
                "wall_fountain_mid_red_anim_f0.png", "wall_fountain_mid_red_anim_f1.png", "wall_fountain_mid_red_anim_f2.png",
                "wall_fountain_basin_red_anim_f0.png", "wall_fountain_basin_red_anim_f1.png", "wall_fountain_basin_red_anim_f2.png",
                "column.png", "crate.png", "skull.png",
                "doors_leaf_open.png", "doors_leaf_closed.png",
                "doors_frame_left.png", "doors_frame_right.png", "doors_frame_top.png",
                "chest_full_open_anim_f0.png", "chest_full_open_anim_f1.png", "chest_full_open_anim_f2.png",
                "chest_mimic_open_anim_f0.png", "chest_mimic_open_anim_f1.png", "chest_mimic_open_anim_f2.png",
                "floor_spikes_anim_f0.png", "floor_spikes_anim_f1.png", "floor_spikes_anim_f2.png", "floor_spikes_anim_f3.png",
                "floor_ladder.png", "floor_stairs.png",
                "coin_anim_f0.png", "coin_anim_f1.png", "coin_anim_f2.png", "coin_anim_f3.png",
                "flask_red.png", "ui_heart_full.png", "ui_heart_half.png", "ui_heart_empty.png",
                "doc_idle_anim_f0.png", "doc_idle_anim_f1.png", "doc_idle_anim_f2.png", "doc_idle_anim_f3.png",
                "doc_run_anim_f0.png", "doc_run_anim_f1.png", "doc_run_anim_f2.png", "doc_run_anim_f3.png",
                "knight_m_idle_anim_f0.png", "knight_m_idle_anim_f1.png", "knight_m_idle_anim_f2.png", "knight_m_idle_anim_f3.png",
                "knight_m_run_anim_f0.png", "knight_m_run_anim_f1.png", "knight_m_run_anim_f2.png", "knight_m_run_anim_f3.png",
                "elf_m_idle_anim_f0.png", "elf_m_idle_anim_f1.png", "elf_m_idle_anim_f2.png", "elf_m_idle_anim_f3.png",
                "elf_m_run_anim_f0.png", "elf_m_run_anim_f1.png", "elf_m_run_anim_f2.png", "elf_m_run_anim_f3.png",
                "wizzard_m_idle_anim_f0.png", "wizzard_m_idle_anim_f1.png", "wizzard_m_idle_anim_f2.png", "wizzard_m_idle_anim_f3.png",
                "wizzard_m_run_anim_f0.png", "wizzard_m_run_anim_f1.png", "wizzard_m_run_anim_f2.png", "wizzard_m_run_anim_f3.png",
                "lizard_m_idle_anim_f0.png", "lizard_m_idle_anim_f1.png", "lizard_m_idle_anim_f2.png", "lizard_m_idle_anim_f3.png",
                "lizard_m_run_anim_f0.png", "lizard_m_run_anim_f1.png", "lizard_m_run_anim_f2.png", "lizard_m_run_anim_f3.png",
                "angel_idle_anim_f0.png", "angel_idle_anim_f1.png", "angel_idle_anim_f2.png", "angel_idle_anim_f3.png",
                "angel_run_anim_f0.png", "angel_run_anim_f1.png", "angel_run_anim_f2.png", "angel_run_anim_f3.png",
                "goblin_idle_anim_f0.png", "goblin_idle_anim_f1.png", "goblin_idle_anim_f2.png", "goblin_idle_anim_f3.png",
                "goblin_run_anim_f0.png", "goblin_run_anim_f1.png", "goblin_run_anim_f2.png", "goblin_run_anim_f3.png",
                "imp_idle_anim_f0.png", "imp_idle_anim_f1.png", "imp_idle_anim_f2.png", "imp_idle_anim_f3.png",
                "imp_run_anim_f0.png", "imp_run_anim_f1.png", "imp_run_anim_f2.png", "imp_run_anim_f3.png",
                "necromancer_anim_f0.png", "necromancer_anim_f1.png", "necromancer_anim_f2.png", "necromancer_anim_f3.png",
                "skelet_idle_anim_f0.png", "skelet_idle_anim_f1.png", "skelet_idle_anim_f2.png", "skelet_idle_anim_f3.png",
                "weapon_bow.png", "weapon_red_magic_staff.png", "weapon_green_magic_staff.png", "weapon_red_gem_sword.png"
            };

            AssetDatabase.StartAssetEditing();
            try
            {
                // 0x72 architectural, character, prop frames at 16 PPU
                foreach (string file in neededFrames)
                {
                    ConfigureTextureAtPath(FramesDir + file, 16f, null);
                }

                // All Custom Art PNGs at 16 PPU (with exact 9-slice borders on UI kit sprites)
                ConfigureDirectoryPngs(CustomArtDir, 16f, true);

                // CRITICAL VFX FIX: All PixelVFX PNGs at 64 PPU (NOT 16 PPU!)
                ConfigureDirectoryPngs(PixelVfxDir, 64f, false);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
        }

        private static void ConfigureDirectoryPngs(string dir, float ppu, bool applyUiNineSlices)
        {
            if (!Directory.Exists(dir)) return;
            string[] pngs = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories);
            foreach (string rawPath in pngs)
            {
                string normPath = rawPath.Replace('\\', '/');
                Vector4? border = applyUiNineSlices ? GetUiNineSliceBorder(normPath) : null;
                ConfigureTextureAtPath(normPath, ppu, border);
            }
        }

        private static Vector4? GetUiNineSliceBorder(string path)
        {
            string file = Path.GetFileName(path);
            switch (file)
            {
                case "ui_knight_plate.png":
                    return new Vector4(12f, 12f, 12f, 12f);
                case "ui_knight_slot.png":
                case "ui_knight_selected.png":
                case "ui_knight_key.png":
                case "ui_knight_hotkey.png":
                    return new Vector4(9f, 9f, 9f, 9f);
                case "ui_knight_track.png":
                    return new Vector4(3f, 3f, 3f, 3f);
                case "ui_knight_hp.png":
                case "ui_knight_armor.png":
                case "ui_knight_mana.png":
                    return new Vector4(2f, 2f, 2f, 2f);
                case "ui_stone_frame.png":
                    return new Vector4(8f, 8f, 8f, 8f);
                case "ui_btn_normal.png":
                case "ui_btn_hover.png":
                case "ui_btn_pressed.png":
                case "ui_hero_badge.png":
                case "ui_modal_window.png":
                    return new Vector4(6f, 6f, 6f, 6f);
                case "ui_perk_card.png":
                case "ui_perk_card_hover.png":
                    return new Vector4(10f, 10f, 10f, 12f);
                case "ui_slot_frame.png":
                case "ui_slot_active.png":
                case "ui_hud_slot_idle.png":
                case "ui_hud_slot_active.png":
                case "ui_panel_9slice.png":
                    return new Vector4(4f, 4f, 4f, 4f);
                case "ui_hud_vitals_plate.png":
                    return new Vector4(10f, 6f, 6f, 6f);
                case "ui_boss_bar_frame.png":
                    return new Vector4(14f, 4f, 14f, 4f);
                case "ui_bar_bg.png":
                case "ui_hud_keycap.png":
                    return new Vector4(3f, 3f, 3f, 3f);
                default:
                    return null;
            }
        }

        private static void ConfigureTextureAtPath(string path, float ppu, Vector4? nineSliceBorder)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f)
            {
                importer.spritePixelsPerUnit = ppu;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            // These PNGs are individual sprites. Automatic slicing loses detached
            // details (logo, eyes, embers) and ignores the importer-level border.
            string fileName = Path.GetFileName(path);
            bool wholeSprite = nineSliceBorder.HasValue ||
                (path.StartsWith(CustomArtDir, StringComparison.Ordinal) &&
                 (fileName.StartsWith("ui_knight_", StringComparison.Ordinal) ||
                  fileName == "ui_title_logo.png" || fileName == "vfx_eyes.png" ||
                  fileName == "ui_crosshair.png" || fileName.StartsWith("prop_bonfire_f", StringComparison.Ordinal)));
            if (wholeSprite && importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (nineSliceBorder.HasValue && importer.spriteBorder != nineSliceBorder.Value)
            {
                importer.spriteBorder = nineSliceBorder.Value;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static Material GetOrCreateSpriteMaterial(bool lit)
        {
            string pkgPath = lit
                ? "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat"
                : "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
            string localPath = lit ? "Assets/SpriteLitDefault.mat" : "Assets/SpriteUnlitDefault.mat";
            string shaderName = lit
                ? "Universal Render Pipeline/2D/Sprite-Lit-Default"
                : "Universal Render Pipeline/2D/Sprite-Unlit-Default";

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(pkgPath);
            if (mat == null) mat = AssetDatabase.LoadAssetAtPath<Material>(localPath);
            if (mat == null)
            {
                Shader sh = Shader.Find(shaderName);
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, localPath);
            }
            return mat;
        }

        private static VolumeProfile GetOrCreateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            // Purge any broken {fileID: 0} component entries before re-adding proper sub-assets
            profile.components.RemoveAll(c => c == null);

            Bloom bloom = GetOrAddOverride<Bloom>(profile);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.80f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.72f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;

            Tonemapping tonemapping = GetOrAddOverride<Tonemapping>(profile);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            ColorAdjustments colorAdj = GetOrAddOverride<ColorAdjustments>(profile);
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 4f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 4f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.12f;

            Vignette vignette = GetOrAddOverride<Vignette>(profile);
            vignette.color.overrideState = true;
            vignette.color.value = HexColor("#070914", new Color(0.027f, 0.035f, 0.078f, 1f));
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.34f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.48f;

            ChromaticAberration chroma = GetOrAddOverride<ChromaticAberration>(profile);
            chroma.intensity.overrideState = true;
            chroma.intensity.value = 0.04f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing) && existing != null)
            {
                existing.active = true;
                return existing;
            }
            T comp = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(comp, profile);
            return comp;
        }

        private static Font LoadPrimaryFont() => AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "Tiny5-Regular.ttf");
        private static Font LoadBodyFont()
        {
            Font f = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "Play-Bold.ttf");
            return f != null ? f : LoadPrimaryFont();
        }
        private static DungeonGenerator.BiomeArt LoadBiome(string atlas)
        {
            Sprite Part(string key)
            {
                string name = atlas + "_" + key;
                return LoadCustomSprite(name + ".png") ?? throw new InvalidOperationException("Missing biome sprite " + name);
            }

            return new DungeonGenerator.BiomeArt
            {
                floors = new[] { Part("floor1"), Part("floor2"), Part("floor3"), Part("floor4"), Part("floor5") },
                wall = Part("wall"), cap = Part("cap"), rug = Part("rug"), column = Part("column"),
                canopy = Part("canopy"), banner = Part("banner"), lamp = Part("lamp"),
                trim = Part("trim"), seal = Part("seal"), chasm = Part("chasm"),
                accents = new[] { Part("accent0"), Part("accent1"), Part("accent2"), Part("accent3") }
            };
        }

        private static Dictionary<string, Sprite> showcaseSprites;

        private static Sprite LoadArtSprite(string directory, string file)
        {
            if (showcaseSprites == null)
            {
                showcaseSprites = new Dictionary<string, Sprite>();
                foreach (string atlas in new[] { "Vault", "Relics", "Bestiary", "Details", "Flood", "Grove", "Abyss", "CursedKnight", "ElderGuardian" })
                {
                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath($"Assets/Art/Showcase32/{atlas}.png"))
                    {
                        if (asset is Sprite sprite) showcaseSprites.Add(sprite.name, sprite);
                    }
                }
            }

            string key = Path.GetFileNameWithoutExtension(file);
            return showcaseSprites.TryGetValue(key, out Sprite replacement)
                ? replacement
                : AssetDatabase.LoadAssetAtPath<Sprite>(directory + file);
        }

        private static Sprite LoadFrame(string name) => LoadArtSprite(FramesDir, name);
        private static Sprite LoadCustomSprite(string name) => LoadArtSprite(CustomArtDir, name);
        private static AudioClip LoadAudio(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static Sprite[] LoadFrameSequence(string prefix, int count)
        {
            return LoadSpriteSequence(FramesDir, prefix, count, null);
        }

        private static Sprite[] LoadVfxSequence(string folderName)
        {
            string dir = $"{PixelVfxDir}{folderName}/";
            List<Sprite> list = new List<Sprite>(8);
            for (int i = 0; i < 16; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}f{i}.png");
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        private static Sprite[] LoadSpriteSequence(string dir, string prefix, int count, Sprite fallback)
        {
            List<Sprite> result = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite s = LoadArtSprite(dir, $"{prefix}{i}.png");
                if (s != null) result.Add(s);
            }
            if (result.Count == 0 && fallback != null)
            {
                result.Add(fallback);
            }
            return result.ToArray();
        }

        private static Color HexColor(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : fallback;
        }
    }
}
