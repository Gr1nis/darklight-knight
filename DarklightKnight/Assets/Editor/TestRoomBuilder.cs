using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarklightKnight.Editor
{
    // Legacy builder — InitializeOnLoad disabled so it never overwrites FullGameBuilder assets
    public static class TestRoomBuilder
    {
        private const string FramesDir = "Assets/Art/0x72_DungeonTilesetII/0x72_DungeonTilesetII_v1.7/frames/";
        private const string CustomArtDir = "Assets/Art/Custom/";
        private const string WeaponsDir = "Assets/Data/Weapons";
        private const string ScenePath = "Assets/Scenes/TestRoom.unity";

        [MenuItem("DarklightKnight/Legacy/Build Test Room")]
        public static void BuildTestRoom()
        {
            ConfigurePixelSprites();

            if (!Directory.Exists(WeaponsDir))
            {
                Directory.CreateDirectory(WeaponsDir);
                AssetDatabase.Refresh();
            }

            if (!Directory.Exists("Assets/Scenes"))
            {
                Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
            }

            // Create / update 6 WeaponSO assets
            WeaponSO energyPistol = CreateOrUpdateWeapon("EnergyPistol", w =>
            {
                w.weaponName = "Energy Pistol";
                w.rarityColor = HexColor("#59F2FF");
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
                w.lightColor = HexColor("#59F2FF");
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
            });

            WeaponSO flashShotgun = CreateOrUpdateWeapon("FlashShotgun", w =>
            {
                w.weaponName = "Flash Shotgun";
                w.rarityColor = HexColor("#FFD159");
                w.fireMode = WeaponFireMode.ShotgunSpread;
                w.energyCost = 3f;
                w.damage = 2;
                w.fireCooldown = 0.55f;
                w.projectileSpeed = 12.5f;
                w.projectileCount = 5;
                w.spreadAngle = 28f;
                w.projectileLifetime = 0.65f;
                w.projectileScale = 0.95f;
                w.explosionRadius = 0f;
                w.maxBounces = 0;
                w.slowDuration = 0f;
                w.slowMultiplier = 0.5f;
                w.lightColor = HexColor("#FFD159");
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
                w.muzzleLocalOffset = new Vector2(0.6f, 0f);
            });

            WeaponSO arcaneFireStaff = CreateOrUpdateWeapon("ArcaneFireStaff", w =>
            {
                w.weaponName = "Arcane Fire Staff";
                w.rarityColor = HexColor("#FF6B1F");
                w.fireMode = WeaponFireMode.ExplosiveOrb;
                w.energyCost = 4f;
                w.damage = 5;
                w.fireCooldown = 0.65f;
                w.projectileSpeed = 7.2f;
                w.projectileCount = 1;
                w.spreadAngle = 0f;
                w.projectileLifetime = 4f;
                w.projectileScale = 1.0f;
                w.explosionRadius = 2.2f;
                w.maxBounces = 0;
                w.slowDuration = 0f;
                w.slowMultiplier = 0.5f;
                w.lightColor = HexColor("#FF6B1F");
                w.lightRadius = 4.8f;
                w.lightIntensity = 2.6f;
                w.muzzleFlashIntensity = 2.2f;
                w.muzzleFlashRadius = 3.0f;
                w.muzzleFlashDuration = 0.12f;
                w.recoilKick = 0.16f;
                w.screenShake = 0.09f;
                w.weaponSprite = LoadFrame("weapon_red_magic_staff.png");
                w.projectileSprite = LoadCustomSprite("proj_fireball.png");
                w.spriteRotationOffset = -90f;
                w.muzzleLocalOffset = new Vector2(0.55f, 0f);
            });

            WeaponSO neonRailLaser = CreateOrUpdateWeapon("NeonRailLaser", w =>
            {
                w.weaponName = "Neon Rail-Laser";
                w.rarityColor = HexColor("#33FFD9");
                w.fireMode = WeaponFireMode.PiercingLaser;
                w.energyCost = 5f;
                w.damage = 6;
                w.fireCooldown = 0.75f;
                w.projectileSpeed = 0f;
                w.projectileCount = 1;
                w.spreadAngle = 0f;
                w.projectileLifetime = 0.25f;
                w.projectileScale = 1f;
                w.explosionRadius = 0f;
                w.maxBounces = 0;
                w.slowDuration = 0f;
                w.slowMultiplier = 0.5f;
                w.lightColor = HexColor("#33FFD9");
                w.lightRadius = 2.6f;
                w.lightIntensity = 2.0f;
                w.muzzleFlashIntensity = 2.4f;
                w.muzzleFlashRadius = 3.4f;
                w.muzzleFlashDuration = 0.12f;
                w.recoilKick = 0.24f;
                w.screenShake = 0.16f;
                w.weaponSprite = LoadCustomSprite("gun_neon_laser.png");
                w.projectileSprite = null;
                w.spriteRotationOffset = 0f;
                w.muzzleLocalOffset = new Vector2(0.65f, 0f);
            });

            WeaponSO plasmaSmg = CreateOrUpdateWeapon("PlasmaSMG", w =>
            {
                w.weaponName = "Plasma SMG";
                w.rarityColor = HexColor("#72D6CE");
                w.fireMode = WeaponFireMode.RapidAuto;
                w.energyCost = 1f;
                w.damage = 1;
                w.fireCooldown = 0.09f;
                w.projectileSpeed = 14f;
                w.projectileCount = 1;
                w.spreadAngle = 8f;
                w.projectileLifetime = 2.2f;
                w.projectileScale = 0.78f;
                w.explosionRadius = 0f;
                w.maxBounces = 0;
                w.slowDuration = 0f;
                w.slowMultiplier = 0.5f;
                w.lightColor = HexColor("#72D6CE");
                w.lightRadius = 2.0f;
                w.lightIntensity = 1.4f;
                w.muzzleFlashIntensity = 1.3f;
                w.muzzleFlashRadius = 2.0f;
                w.muzzleFlashDuration = 0.05f;
                w.recoilKick = 0.08f;
                w.screenShake = 0.03f;
                w.weaponSprite = LoadCustomSprite("gun_plasma_smg.png");
                w.projectileSprite = LoadCustomSprite("proj_pistol_bolt.png");
                w.spriteRotationOffset = 0f;
                w.muzzleLocalOffset = new Vector2(0.55f, 0f);
            });

            WeaponSO frostVoidWand = CreateOrUpdateWeapon("FrostVoidWand", w =>
            {
                w.weaponName = "Frost Void Wand";
                w.rarityColor = HexColor("#72D6CE");
                w.fireMode = WeaponFireMode.BouncingFrostOrb;
                w.energyCost = 3f;
                w.damage = 3;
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
                w.lightColor = HexColor("#72D6CE");
                w.lightRadius = 3.0f;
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
            });

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Material spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            if (spriteLitMat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                spriteLitMat = new Material(litShader);
                AssetDatabase.CreateAsset(spriteLitMat, "Assets/SpriteLitDefault.mat");
            }

            Material spriteUnlitMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (spriteUnlitMat == null)
            {
                Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                spriteUnlitMat = new Material(unlitShader);
                AssetDatabase.CreateAsset(spriteUnlitMat, "Assets/SpriteUnlitDefault.mat");
            }

            // 1. Camera with Post Processing (Bloom)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.05f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            CameraFollow camFollow = camObj.AddComponent<CameraFollow>();

            // 2. Global Light 2D (Deep Darkness!)
            GameObject globalLightObj = new GameObject("Global Darkness Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.16f, 0.2f, 0.38f, 1f);
            globalLight.intensity = 0.07f;

            // 3. Global Volume with Bloom so bullets & magic pop in the dark
            GameObject volObj = new GameObject("Global Volume (Bloom)");
            Volume volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.85f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.65f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            const string volumePath = "Assets/DarklightVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath) != null)
            {
                AssetDatabase.DeleteAsset(volumePath);
            }
            AssetDatabase.CreateAsset(profile, volumePath);
            volume.profile = profile;

            // 4. Dungeon Room (18 x 12) + 4 Shadow-Casting Pillars
            BuildDungeonRoom(spriteLitMat);

            // 5. Player
            GameObject playerObj = BuildPlayer(spriteLitMat, energyPistol, flashShotgun);
            camFollow.target = playerObj.transform;

            // 6. Weapon Pickups inside the Test Room
            WeaponPickup.Spawn(arcaneFireStaff, new Vector3(0f, 2.0f, 0f), spriteLitMat);
            WeaponPickup.Spawn(neonRailLaser, new Vector3(0f, -2.0f, 0f), spriteLitMat);
            WeaponPickup.Spawn(plasmaSmg, new Vector3(-1.8f, 0f, 0f), spriteLitMat);
            WeaponPickup.Spawn(frostVoidWand, new Vector3(1.8f, 0f, 0f), spriteLitMat);

            // 7. Enemies (2 Melee Goblins + 2 Ranged Necromancers in the dark corners!)
            BuildEnemy("Goblin_1", EnemyArchetype.MeleeGoblin, new Vector3(-6.2f, 3.6f, 0f), spriteLitMat, spriteUnlitMat);
            BuildEnemy("Goblin_2", EnemyArchetype.MeleeGoblin, new Vector3(6.2f, -3.4f, 0f), spriteLitMat, spriteUnlitMat);
            BuildEnemy("Necromancer_1", EnemyArchetype.RangedNecromancer, new Vector3(6.5f, 3.8f, 0f), spriteLitMat, spriteUnlitMat);
            BuildEnemy("Necromancer_2", EnemyArchetype.RangedNecromancer, new Vector3(-6.4f, -3.6f, 0f), spriteLitMat, spriteUnlitMat);

            // 8. Stage 1 Game Feel, Floating Damage Text, Crosshair & HUD
            GameObject gameFeelObj = new GameObject("GameFeelManager");
            gameFeelObj.AddComponent<GameFeelManager>();

            GameObject dmgTextObj = new GameObject("FloatingDamageText");
            dmgTextObj.AddComponent<FloatingDamageText>();

            GameObject crosshairObj = new GameObject("PixelCrosshair");
            PixelCrosshair crosshair = crosshairObj.AddComponent<PixelCrosshair>();
            crosshair.crosshairTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CustomArtDir + "ui_crosshair.png");

            GameObject hudObj = new GameObject("TestRoomHUD");
            hudObj.AddComponent<TestRoomHUD>();

            // Save Scene & add to Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DarklightKnight: Successfully built TestRoom.unity (Stage 1 Combat & GameFeel)!");
        }

        private static WeaponSO CreateOrUpdateWeapon(string assetFileName, Action<WeaponSO> configure)
        {
            string path = $"{WeaponsDir}/{assetFileName}.asset";
            WeaponSO asset = AssetDatabase.LoadAssetAtPath<WeaponSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponSO>();
                configure(asset);
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                configure(asset);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Color HexColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.cyan;
        }

        private static void ConfigurePixelSprites()
        {
            string[] needed =
            {
                "floor_1.png", "floor_2.png", "floor_3.png", "floor_4.png", "floor_5.png",
                "wall_mid.png", "wall_top_mid.png", "column.png", "crate.png",
                "knight_m_idle_anim_f0.png", "knight_m_idle_anim_f1.png", "knight_m_idle_anim_f2.png", "knight_m_idle_anim_f3.png",
                "knight_m_run_anim_f0.png", "knight_m_run_anim_f1.png", "knight_m_run_anim_f2.png", "knight_m_run_anim_f3.png",
                "goblin_idle_anim_f0.png", "goblin_idle_anim_f1.png", "goblin_idle_anim_f2.png", "goblin_idle_anim_f3.png",
                "goblin_run_anim_f0.png", "goblin_run_anim_f1.png", "goblin_run_anim_f2.png", "goblin_run_anim_f3.png",
                "necromancer_anim_f0.png", "necromancer_anim_f1.png", "necromancer_anim_f2.png", "necromancer_anim_f3.png",
                "weapon_bow.png", "weapon_red_magic_staff.png", "weapon_green_magic_staff.png", "weapon_red_gem_sword.png"
            };

            foreach (string file in needed)
            {
                ConfigureTextureAtPath(FramesDir + file);
            }

            if (Directory.Exists(CustomArtDir))
            {
                string[] customPngs = Directory.GetFiles(CustomArtDir, "*.png", SearchOption.AllDirectories);
                foreach (string rawPath in customPngs)
                {
                    string assetPath = rawPath.Replace('\\', '/');
                    ConfigureTextureAtPath(assetPath);
                }
            }
        }

        private static void ConfigureTextureAtPath(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (changed) importer.SaveAndReimport();
        }

        private static Sprite LoadFrame(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(FramesDir + name);
        }

        private static Sprite LoadCustomSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(CustomArtDir + name);
        }

        private static void BuildDungeonRoom(Material litMat)
        {
            GameObject roomRoot = new GameObject("DungeonRoom");

            Sprite[] floors = { LoadFrame("floor_1.png"), LoadFrame("floor_2.png"), LoadFrame("floor_3.png"), LoadFrame("floor_4.png"), LoadFrame("floor_5.png") };
            Sprite wallSprite = LoadFrame("wall_mid.png");
            Sprite crateSprite = LoadFrame("crate.png");

            int halfW = 9;
            int halfH = 6;
            System.Random rng = new System.Random(42);

            GameObject floorParent = new GameObject("Floor");
            floorParent.transform.SetParent(roomRoot.transform);
            GameObject wallParent = new GameObject("Walls");
            wallParent.transform.SetParent(roomRoot.transform);

            for (int x = -halfW; x <= halfW; x++)
            {
                for (int y = -halfH; y <= halfH; y++)
                {
                    bool isBorder = (x == -halfW || x == halfW || y == -halfH || y == halfH);
                    GameObject tile = new GameObject(isBorder ? $"Wall_{x}_{y}" : $"Floor_{x}_{y}");
                    tile.transform.SetParent(isBorder ? wallParent.transform : floorParent.transform);
                    tile.transform.position = new Vector3(x, y, 0f);

                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    sr.material = litMat;
                    if (isBorder)
                    {
                        sr.sprite = wallSprite;
                        sr.sortingOrder = 2;
                        tile.AddComponent<BoxCollider2D>();
                    }
                    else
                    {
                        sr.sprite = floors[rng.Next(floors.Length)];
                        sr.sortingOrder = -5;
                    }
                }
            }

            // 4 Cover Pillars with ShadowCaster2D so player's lantern casts dramatic dynamic shadows!
            Vector3[] pillarPositions =
            {
                new Vector3(-3.5f, 2.2f, 0f),
                new Vector3(3.5f, 2.2f, 0f),
                new Vector3(-3.5f, -2.2f, 0f),
                new Vector3(3.5f, -2.2f, 0f)
            };

            GameObject pillarsParent = new GameObject("CoverPillars");
            pillarsParent.transform.SetParent(roomRoot.transform);
            for (int i = 0; i < pillarPositions.Length; i++)
            {
                GameObject pillar = new GameObject($"Pillar_{i + 1}");
                pillar.transform.SetParent(pillarsParent.transform);
                pillar.transform.position = pillarPositions[i];
                pillar.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

                SpriteRenderer sr = pillar.AddComponent<SpriteRenderer>();
                sr.sprite = crateSprite != null ? crateSprite : wallSprite;
                sr.material = litMat;
                sr.sortingOrder = 4;

                BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.95f, 0.95f);

                ShadowCaster2D caster = pillar.AddComponent<ShadowCaster2D>();
                caster.castsShadows = true;
                caster.selfShadows = false;
            }
        }

        private static GameObject BuildPlayer(Material litMat, WeaponSO slot0, WeaponSO slot1)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFrame("knight_m_idle_anim_f0.png");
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
            anim.idleFrames = new[]
            {
                LoadFrame("knight_m_idle_anim_f0.png"),
                LoadFrame("knight_m_idle_anim_f1.png"),
                LoadFrame("knight_m_idle_anim_f2.png"),
                LoadFrame("knight_m_idle_anim_f3.png")
            };
            anim.runFrames = new[]
            {
                LoadFrame("knight_m_run_anim_f0.png"),
                LoadFrame("knight_m_run_anim_f1.png"),
                LoadFrame("knight_m_run_anim_f2.png"),
                LoadFrame("knight_m_run_anim_f3.png")
            };
            anim.fps = 9f;

            // Player Lantern Light2D (casts real shadows behind pillars!)
            GameObject lanternObj = new GameObject("PlayerLantern");
            lanternObj.transform.SetParent(player.transform);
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

            // Weapon Pivot
            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(player.transform);
            weaponPivot.transform.localPosition = new Vector3(0f, -0.2f, 0f);

            GameObject weaponVisual = new GameObject("WeaponSprite");
            weaponVisual.transform.SetParent(weaponPivot.transform);
            weaponVisual.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            weaponVisual.transform.localRotation = Quaternion.Euler(0f, 0f, slot0 != null ? slot0.spriteRotationOffset : 0f);
            weaponVisual.transform.localScale = Vector3.one;
            SpriteRenderer weaponSr = weaponVisual.AddComponent<SpriteRenderer>();
            weaponSr.sprite = slot0 != null && slot0.weaponSprite != null ? slot0.weaponSprite : LoadFrame("weapon_bow.png");
            weaponSr.material = litMat;
            weaponSr.sortingOrder = 12;

            PlayerController controller = player.AddComponent<PlayerController>();
            controller.playerLantern = lantern;

            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            combat.weaponPivot = weaponPivot.transform;
            combat.weaponSpriteRenderer = weaponSr;
            combat.weaponSlots = new[] { slot0, slot1 };
            combat.flareSprite = LoadCustomSprite("flare_beacon.png");
            combat.litSpriteMaterial = litMat;

            return player;
        }

        private static void BuildEnemy(string name, EnemyArchetype archetype, Vector3 position, Material litMat, Material unlitMat)
        {
            GameObject enemy = new GameObject(name);
            enemy.transform.position = position;

            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            sr.material = litMat; // Hidden in darkness until illuminated!
            sr.sortingOrder = 9;

            Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = enemy.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.offset = new Vector2(0f, -0.15f);

            SimpleSpriteAnimator anim = enemy.AddComponent<SimpleSpriteAnimator>();
            if (archetype == EnemyArchetype.MeleeGoblin)
            {
                sr.sprite = LoadFrame("goblin_idle_anim_f0.png");
                anim.idleFrames = new[]
                {
                    LoadFrame("goblin_idle_anim_f0.png"),
                    LoadFrame("goblin_idle_anim_f1.png"),
                    LoadFrame("goblin_idle_anim_f2.png"),
                    LoadFrame("goblin_idle_anim_f3.png")
                };
                anim.runFrames = new[]
                {
                    LoadFrame("goblin_run_anim_f0.png"),
                    LoadFrame("goblin_run_anim_f1.png"),
                    LoadFrame("goblin_run_anim_f2.png"),
                    LoadFrame("goblin_run_anim_f3.png")
                };
                anim.fps = 8f;
            }
            else
            {
                sr.sprite = LoadFrame("necromancer_anim_f0.png");
                anim.idleFrames = new[]
                {
                    LoadFrame("necromancer_anim_f0.png"),
                    LoadFrame("necromancer_anim_f1.png"),
                    LoadFrame("necromancer_anim_f2.png"),
                    LoadFrame("necromancer_anim_f3.png")
                };
                anim.runFrames = anim.idleFrames;
                anim.fps = 7f;
            }

            // Glowing Red Telegraph Eyes (visible in the pitch dark right before attacking!)
            GameObject eyesObj = new GameObject("TelegraphEyes");
            eyesObj.transform.SetParent(enemy.transform);
            eyesObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            Sprite customEyes = LoadCustomSprite("vfx_eyes.png");
            SpriteRenderer eyesSr = eyesObj.AddComponent<SpriteRenderer>();
            if (customEyes != null)
            {
                eyesObj.transform.localScale = Vector3.one * 0.85f;
                eyesSr.sprite = customEyes;
                eyesSr.color = new Color(1.6f, 1.6f, 1.6f, 1f);
            }
            else
            {
                eyesObj.transform.localScale = new Vector3(0.22f, 0.1f, 1f);
                eyesSr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                eyesSr.color = new Color(1f, 0.12f, 0.18f) * 3f; // Bright red glow in Bloom
            }
            eyesSr.material = unlitMat;
            eyesSr.sortingOrder = 15;
            eyesSr.enabled = false;

            Light2D eyesLight = eyesObj.AddComponent<Light2D>();
            eyesLight.lightType = Light2D.LightType.Point;
            eyesLight.color = new Color(1f, 0.15f, 0.25f);
            eyesLight.intensity = 1.6f;
            eyesLight.pointLightInnerRadius = 0.05f;
            eyesLight.pointLightOuterRadius = 1.3f;
            eyesLight.shadowsEnabled = false;
            eyesLight.enabled = false;

            EnemyAI ai = enemy.AddComponent<EnemyAI>();
            ai.archetype = archetype;
            ai.maxHp = archetype == EnemyArchetype.MeleeGoblin ? 8 : 10;
            ai.moveSpeed = archetype == EnemyArchetype.MeleeGoblin ? 3.1f : 2.1f;
            ai.attackCooldown = archetype == EnemyArchetype.MeleeGoblin ? 1.5f : 2.3f;
            ai.telegraphEyesRenderer = eyesSr;
            ai.telegraphLight = eyesLight;
            ai.enemyBulletSprite = LoadCustomSprite("proj_enemy_orb.png");
        }
    }
}
