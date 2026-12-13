using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DarklightKnight.Editor
{
    // Legacy builder — InitializeOnLoad disabled so it never overwrites FullGameBuilder assets
    public static class DungeonSceneBuilder
    {
        private const string FramesDir = "Assets/Art/0x72_DungeonTilesetII/0x72_DungeonTilesetII_v1.7/frames/";
        private const string CustomArtDir = "Assets/Art/Custom/";
        private const string WeaponsDir = "Assets/Data/Weapons";
        private const string DungeonScenePath = "Assets/Scenes/DungeonRun.unity";
        private const string TestRoomScenePath = "Assets/Scenes/TestRoom.unity";

        [MenuItem("DarklightKnight/Legacy/Build Dungeon Scene (Stage 2)")]
        public static void BuildDungeonScene()
        {
            ConfigurePixelSprites();

            if (!Directory.Exists("Assets/Scenes"))
            {
                Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
            }

            // Ensure all 6 WeaponSO assets exist
            WeaponSO[] allWeapons = LoadAllWeapons();
            if (allWeapons == null)
            {
                TestRoomBuilder.BuildTestRoom();
                ConfigurePixelSprites();
                allWeapons = LoadAllWeapons();
            }

            WeaponSO energyPistol = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/EnergyPistol.asset");
            WeaponSO flashShotgun = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/FlashShotgun.asset");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Material spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            if (spriteLitMat == null)
            {
                spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SpriteLitDefault.mat");
            }
            if (spriteLitMat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                spriteLitMat = new Material(litShader);
                AssetDatabase.CreateAsset(spriteLitMat, "Assets/SpriteLitDefault.mat");
            }

            Material spriteUnlitMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (spriteUnlitMat == null)
            {
                spriteUnlitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SpriteUnlitDefault.mat");
            }
            if (spriteUnlitMat == null)
            {
                Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                spriteUnlitMat = new Material(unlitShader);
                AssetDatabase.CreateAsset(spriteUnlitMat, "Assets/SpriteUnlitDefault.mat");
            }

            // 1. Main Camera with Post Processing (Bloom) & #05060C background
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = HexColor("#05060C", new Color(0.02f, 0.024f, 0.047f, 1f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            CameraFollow camFollow = camObj.AddComponent<CameraFollow>();

            // 2. Global Darkness Light 2D (intensity 0.07, #293361)
            GameObject globalLightObj = new GameObject("Global Darkness Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = HexColor("#293361", new Color(0.16f, 0.2f, 0.38f, 1f));
            globalLight.intensity = 0.07f;

            // 3. Global Volume (Bloom)
            GameObject volObj = new GameObject("Global Volume (Bloom)");
            Volume volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            const string volumePath = "Assets/DarklightVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 0.85f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 1.65f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.65f;
                AssetDatabase.CreateAsset(profile, volumePath);
            }
            volume.profile = profile;

            // 4. Grid + FloorTilemap + WallTilemap
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            GameObject floorObj = new GameObject("FloorTilemap");
            floorObj.transform.SetParent(gridObj.transform, false);
            Tilemap floorTilemap = floorObj.AddComponent<Tilemap>();
            TilemapRenderer floorRenderer = floorObj.AddComponent<TilemapRenderer>();
            floorRenderer.material = spriteLitMat;
            floorRenderer.sortingOrder = -5;

            GameObject wallObj = new GameObject("WallTilemap");
            wallObj.transform.SetParent(gridObj.transform, false);
            Tilemap wallTilemap = wallObj.AddComponent<Tilemap>();
            TilemapRenderer wallRenderer = wallObj.AddComponent<TilemapRenderer>();
            wallRenderer.material = spriteLitMat;
            wallRenderer.sortingOrder = 2;

            Rigidbody2D wallRb = wallObj.AddComponent<Rigidbody2D>();
            wallRb.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D wallTileCollider = wallObj.AddComponent<TilemapCollider2D>();
            wallTileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            CompositeCollider2D wallComposite = wallObj.AddComponent<CompositeCollider2D>();
            wallComposite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallComposite.generationType = CompositeCollider2D.GenerationType.Manual;

            // 5. DungeonGenerator
            GameObject genObj = new GameObject("DungeonGenerator");
            DungeonGenerator gen = genObj.AddComponent<DungeonGenerator>();
            gen.maxFloors = 3;
            gen.floorTilemap = floorTilemap;
            gen.wallTilemap = wallTilemap;
            gen.wallCompositeCollider = wallComposite;

            gen.floorSprites = new[]
            {
                LoadFrame("floor_1.png"),
                LoadFrame("floor_2.png"),
                LoadFrame("floor_3.png"),
                LoadFrame("floor_4.png"),
                LoadFrame("floor_5.png")
            };
            gen.wallSprite = LoadFrame("wall_mid.png");
            gen.pillarSprite = LoadFrame("crate.png");
            gen.doorOpenSprite = LoadFrame("doors_leaf_open.png");
            gen.doorClosedSprite = LoadFrame("doors_leaf_closed.png");
            gen.doorLockGlowSprite = LoadCustomSprite("door_lock_glow.png");

            gen.chestOpenFrames = new[]
            {
                LoadFrame("chest_full_open_anim_f0.png"),
                LoadFrame("chest_full_open_anim_f1.png"),
                LoadFrame("chest_full_open_anim_f2.png")
            };
            gen.spikeFrames = new[]
            {
                LoadFrame("floor_spikes_anim_f0.png"),
                LoadFrame("floor_spikes_anim_f1.png"),
                LoadFrame("floor_spikes_anim_f2.png"),
                LoadFrame("floor_spikes_anim_f3.png")
            };
            gen.bonfireFrames = LoadSpriteSequence(CustomArtDir, "prop_bonfire_f", 4, null);
            gen.shrineAnvilSprite = LoadCustomSprite("prop_shrine_anvil.png");
            gen.portalFrames = LoadSpriteSequence(CustomArtDir, "portal_floor_f", 4, LoadFrame("floor_ladder.png"));

            gen.goblinIdleFrames = new[]
            {
                LoadFrame("goblin_idle_anim_f0.png"),
                LoadFrame("goblin_idle_anim_f1.png"),
                LoadFrame("goblin_idle_anim_f2.png"),
                LoadFrame("goblin_idle_anim_f3.png")
            };
            gen.goblinRunFrames = new[]
            {
                LoadFrame("goblin_run_anim_f0.png"),
                LoadFrame("goblin_run_anim_f1.png"),
                LoadFrame("goblin_run_anim_f2.png"),
                LoadFrame("goblin_run_anim_f3.png")
            };
            gen.impIdleFrames = new[]
            {
                LoadFrame("imp_idle_anim_f0.png"),
                LoadFrame("imp_idle_anim_f1.png"),
                LoadFrame("imp_idle_anim_f2.png"),
                LoadFrame("imp_idle_anim_f3.png")
            };
            gen.impRunFrames = new[]
            {
                LoadFrame("imp_run_anim_f0.png"),
                LoadFrame("imp_run_anim_f1.png"),
                LoadFrame("imp_run_anim_f2.png"),
                LoadFrame("imp_run_anim_f3.png")
            };
            gen.necroFrames = new[]
            {
                LoadFrame("necromancer_anim_f0.png"),
                LoadFrame("necromancer_anim_f1.png"),
                LoadFrame("necromancer_anim_f2.png"),
                LoadFrame("necromancer_anim_f3.png")
            };
            gen.enemyBulletSprite = LoadCustomSprite("proj_enemy_orb.png");
            gen.energyOrbSprite = LoadCustomSprite("pickup_energy_orb.png");
            gen.enemyEyesSprite = LoadCustomSprite("vfx_eyes.png");

            gen.litSpriteMaterial = spriteLitMat;
            gen.unlitSpriteMaterial = spriteUnlitMat;
            gen.allWeapons = allWeapons;

            // 6. Player
            GameObject playerObj = BuildPlayer(spriteLitMat, energyPistol, flashShotgun);
            camFollow.target = playerObj.transform;

            // 7. Managers, Crosshair & HUD
            new GameObject("GameFeelManager").AddComponent<GameFeelManager>();
            new GameObject("FloatingDamageText").AddComponent<FloatingDamageText>();

            GameObject crosshairObj = new GameObject("PixelCrosshair");
            PixelCrosshair crosshair = crosshairObj.AddComponent<PixelCrosshair>();
            crosshair.crosshairTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CustomArtDir + "ui_crosshair.png");

            new GameObject("TestRoomHUD").AddComponent<TestRoomHUD>();
            new GameObject("MinimapHUD").AddComponent<MinimapHUD>();

            // Save Scene & update Build Settings (DungeonRun first, TestRoom second)
            EditorSceneManager.SaveScene(scene, DungeonScenePath);

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(DungeonScenePath, true)
            };
            if (File.Exists(TestRoomScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(TestRoomScenePath, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DarklightKnight: Successfully built DungeonRun.unity (Stage 2 Roguelike Dungeon)!");
        }

        private static WeaponSO[] LoadAllWeapons()
        {
            string[] names =
            {
                "EnergyPistol",
                "FlashShotgun",
                "ArcaneFireStaff",
                "NeonRailLaser",
                "PlasmaSMG",
                "FrostVoidWand"
            };

            WeaponSO[] weapons = new WeaponSO[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                WeaponSO asset = AssetDatabase.LoadAssetAtPath<WeaponSO>($"{WeaponsDir}/{names[i]}.asset");
                if (asset == null) return null;
                weapons[i] = asset;
            }
            return weapons;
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
            controller.playerLantern = lantern;

            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            combat.weaponPivot = weaponPivot.transform;
            combat.weaponSpriteRenderer = weaponSr;
            combat.weaponSlots = new[] { slot0, slot1 };
            combat.flareSprite = LoadCustomSprite("flare_beacon.png");
            combat.litSpriteMaterial = litMat;

            return player;
        }

        private static void ConfigurePixelSprites()
        {
            string[] neededFrames =
            {
                "floor_1.png", "floor_2.png", "floor_3.png", "floor_4.png", "floor_5.png",
                "wall_mid.png", "wall_top_mid.png", "column.png", "crate.png",
                "doors_leaf_open.png", "doors_leaf_closed.png",
                "doors_frame_left.png", "doors_frame_right.png", "doors_frame_top.png",
                "chest_full_open_anim_f0.png", "chest_full_open_anim_f1.png", "chest_full_open_anim_f2.png",
                "floor_spikes_anim_f0.png", "floor_spikes_anim_f1.png", "floor_spikes_anim_f2.png", "floor_spikes_anim_f3.png",
                "floor_ladder.png", "floor_stairs.png",
                "knight_m_idle_anim_f0.png", "knight_m_idle_anim_f1.png", "knight_m_idle_anim_f2.png", "knight_m_idle_anim_f3.png",
                "knight_m_run_anim_f0.png", "knight_m_run_anim_f1.png", "knight_m_run_anim_f2.png", "knight_m_run_anim_f3.png",
                "goblin_idle_anim_f0.png", "goblin_idle_anim_f1.png", "goblin_idle_anim_f2.png", "goblin_idle_anim_f3.png",
                "goblin_run_anim_f0.png", "goblin_run_anim_f1.png", "goblin_run_anim_f2.png", "goblin_run_anim_f3.png",
                "imp_idle_anim_f0.png", "imp_idle_anim_f1.png", "imp_idle_anim_f2.png", "imp_idle_anim_f3.png",
                "imp_run_anim_f0.png", "imp_run_anim_f1.png", "imp_run_anim_f2.png", "imp_run_anim_f3.png",
                "necromancer_anim_f0.png", "necromancer_anim_f1.png", "necromancer_anim_f2.png", "necromancer_anim_f3.png",
                "weapon_bow.png", "weapon_red_magic_staff.png", "weapon_green_magic_staff.png", "weapon_red_gem_sword.png"
            };

            foreach (string file in neededFrames)
            {
                ConfigureTextureAtPath(FramesDir + file);
            }

            if (Directory.Exists(CustomArtDir))
            {
                string[] customPngs = Directory.GetFiles(CustomArtDir, "*.png", SearchOption.AllDirectories);
                foreach (string rawPath in customPngs)
                {
                    ConfigureTextureAtPath(rawPath.Replace('\\', '/'));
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

        private static Sprite[] LoadSpriteSequence(string dir, string prefix, int count, Sprite fallback)
        {
            List<Sprite> result = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}{prefix}{i}.png");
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
