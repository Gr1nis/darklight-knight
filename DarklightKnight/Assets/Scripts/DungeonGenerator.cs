using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DarklightKnight
{
    public class DungeonGenerator : MonoBehaviour
    {
        public const int RoomInteriorWidth = 16;
        public const int RoomInteriorHeight = 12;
        public const int RoomPitchX = 22;
        public const int RoomPitchY = 18;

        public static DungeonGenerator Instance { get; private set; }

        [Header("Progression")]
        public int maxFloors = 3;

        [Header("Tilemaps")]
        public Tilemap floorTilemap;
        public Tilemap wallTilemap;
        public CompositeCollider2D wallCompositeCollider;

        [System.Serializable]
        public sealed class BiomeArt
        {
            public Sprite[] floors;
            public Sprite wall, cap, rug, column, canopy, banner, lamp, trim, seal, chasm;
            public Sprite[] accents;
        }

        [Header("Biome art in floor order")]
        public BiomeArt[] biomes;
        private BiomeArt _biome;

        [Header("Architecture Sprites")]
        public Sprite[] floorSprites;
        public Sprite wallSprite;
        public Sprite wallTopMidSprite;
        public Sprite[] wallHoleSprites;
        public Sprite[] wallBannerSprites;
        public Sprite[] fountainBlueMidFrames;
        public Sprite[] fountainBlueBasinFrames;
        public Sprite[] fountainRedMidFrames;
        public Sprite[] fountainRedBasinFrames;
        public Sprite pillarSprite;
        public Sprite columnSprite;
        public Sprite doorOpenSprite;
        public Sprite doorClosedSprite;
        public Sprite doorLockGlowSprite;
        public Sprite gateHorizOpenSprite;
        public Sprite gateHorizLockedSprite;
        public Sprite gateVertOpenSprite;
        public Sprite gateVertLockedSprite;
        public Sprite doorFrameLeft;
        public Sprite doorFrameRight;
        public Sprite doorFrameTop;

        [Header("Prop & Event Sprites")]
        public Sprite[] chestOpenFrames;
        public Sprite[] spikeFrames;
        public Sprite[] bonfireFrames;
        public Sprite shrineAnvilSprite;
        public Sprite[] portalFrames;
        public Sprite brazierOffSprite;
        public Sprite[] brazierOnFrames;
        public Sprite skullSprite;
        public Sprite[] docIdleFrames;
        public Sprite explosiveBarrelSprite;
        public Sprite statueSprite;
        public Sprite[] mimicChestFrames;

        [Header("Enemy & Pickup Sprites")]
        public Sprite[] goblinIdleFrames;
        public Sprite[] goblinRunFrames;
        public Sprite[] impIdleFrames;
        public Sprite[] impRunFrames;
        public Sprite[] necroFrames;
        public Sprite[] shamanFrames;
        public Sprite[] mimicFrames;
        public Sprite[] knightFrames;
        public Sprite[] guardianFrames;
        public Sprite[] bossFrames;
        public Sprite bossEyesSprite;
        public Sprite enemyBulletSprite;
        public Sprite energyOrbSprite;
        public Sprite enemyEyesSprite;
        public Sprite[] coinFrames;
        public Sprite healthPotionSprite;

        [Header("Materials & Weapons")]
        public Material litSpriteMaterial;
        public Material unlitSpriteMaterial;
        public WeaponSO[] allWeapons;

        [Header("Atmosphere & Polish")]
        public Sprite shadowBlobSprite;
        public Sprite carpetRedSprite;
        public Sprite carpetBlueSprite;
        public Sprite sunSealSprite;
        public Sprite ivySprite;
        public Sprite candleSprite;
        public Sprite rubbleSprite;
        public Sprite chasmSprite;
        public Sprite lanternSprite;
        public Sprite borderSprite;
        public Sprite mossSprite;
        public Sprite crateSprite;
        public Light2D globalDarknessLight;

        public int CurrentFloor { get; private set; } = 1;
        public bool RunVictory { get; private set; }
        public RoomController CurrentRoom { get; private set; }
        public IReadOnlyList<RoomController> Rooms => _rooms;

        // Layout 7 is reserved for the final arena. Keep the draw pool across floors.
        private readonly int[] _combatLayouts = { 0, 1, 2, 3, 4, 5, 6 };
        private int _layoutsLeft;

        private int DrawCombatLayout()
        {
            if (_layoutsLeft == 0) _layoutsLeft = _combatLayouts.Length;
            int index = Random.Range(0, _layoutsLeft);
            int layout = _combatLayouts[index];
            _layoutsLeft--;
            _combatLayouts[index] = _combatLayouts[_layoutsLeft];
            _combatLayouts[_layoutsLeft] = layout;
            return layout;
        }

        private readonly List<RoomController> _rooms = new List<RoomController>();
        private readonly Dictionary<Vector2Int, RoomController> _roomByCoord = new Dictionary<Vector2Int, RoomController>();
        private readonly Dictionary<Vector2Int, List<Vector2Int>> _connections = new Dictionary<Vector2Int, List<Vector2Int>>();
        private readonly Dictionary<Sprite, Tile> _tileCache = new Dictionary<Sprite, Tile>();
        private static readonly List<Vector2Int> EmptyCoordList = new List<Vector2Int>();

        private enum DungeonEventKind
        {
            Merchant,
            BloodAltar,
            Statue,
            WishingWell,
            MimicAmbush,
            ChallengeShrine
        }

        private GameObject _floorRoot;
        private float _roomCheckTimer;
        private bool _advancingFloor;
        private readonly Queue<DungeonEventKind> _floorEventQueue = new Queue<DungeonEventKind>();
        private static Sprite _wallAoSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGeneratorStatics()
        {
            _wallAoSprite = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            RuntimeVisuals.RegisterMaterials(litSpriteMaterial, unlitSpriteMaterial);
        }

        private void OnDestroy()
        {
            foreach (KeyValuePair<Sprite, Tile> kv in _tileCache)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _tileCache.Clear();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (_rooms.Count == 0)
            {
                GenerateFloor(1);
            }
        }

        private void Update()
        {
            if (RunVictory) return;

            _roomCheckTimer += Time.deltaTime;
            if (_roomCheckTimer < 0.1f) return;
            _roomCheckTimer = 0f;

            EnsureWeaponPickupShadows();

            PlayerController player = PlayerController.Instance;
            if (player == null) return;

            Vector3 pos = player.transform.position;
            RoomController matchedRoom = null;

            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomController room = _rooms[i];
                if (room == null) continue;

                if (room.InteriorBounds.Contains(pos))
                {
                    room.OnPlayerEntered();
                    matchedRoom = room;
                    break;
                }

                if (room.VisualBounds.Contains(pos))
                {
                    matchedRoom = room;
                }
            }

            if (matchedRoom != null && matchedRoom != CurrentRoom)
            {
                CurrentRoom = matchedRoom;
                UpdateRoomActivation();
            }
        }

        public IReadOnlyList<Vector2Int> GetConnectionCoords(Vector2Int coord)
        {
            return _connections.TryGetValue(coord, out List<Vector2Int> list) ? list : EmptyCoordList;
        }

        public WeaponSO RollLoot(List<WeaponSO> candidates, bool premium)
        {
            if (candidates.Count == 0) return null;
            float chance = (premium ? 0.10f : 0.02f) + CurrentFloor * 0.02f;
            bool legendary = Random.value < chance;
            var pool = candidates.FindAll(w => (w.rarity == WeaponRarity.Legendary) == legendary);
            if (pool.Count == 0) pool = candidates;
            return pool[Random.Range(0, pool.Count)];
        }

        public WeaponSO PickHighTierWeapon(bool preferTopTier, PlayerCombat combat = null)
        {
            if (allWeapons == null) return null;
            var pool = new List<WeaponSO>();
            var minimum = preferTopTier ? WeaponRarity.Epic : WeaponRarity.Rare;
            foreach (var w in allWeapons)
            {
                if (w == null || (int)w.rarity < (int)minimum) continue;
                if (combat != null && combat.weaponSlots != null &&
                    System.Array.IndexOf(combat.weaponSlots, w) >= 0) continue;
                pool.Add(w);
            }
            return RollLoot(pool, preferTopTier);
        }

        public void AdvanceFloor()
        {
            if (RunVictory || _advancingFloor) return;

            if (CurrentFloor < maxFloors)
            {
                _advancingFloor = true;
                if (PerkSelectionUI.Instance != null)
                {
                    PerkSelectionUI.Instance.Show(() =>
                    {
                        CurrentFloor++;
                        GenerateFloor(CurrentFloor);
                    });
                }
                else
                {
                    CurrentFloor++;
                    GenerateFloor(CurrentFloor);
                }
            }
            else
            {
                RunVictory = true;
                MetaProgression.RecordVictory();
                AudioManager.PlaySfx(SfxId.ChestOpen);

                BattleDecalsManager.Instance?.ClearFloorDecals();
            Projectile.ReturnAllActive();
                LightFlash.ReturnAllActive();
                PixelVFXManager.ReturnAllActive();
                EnergyOrbPickup.DestroyAllActive();
                CoinPickup.DestroyAllActive();
                HealthPotionPickup.DestroyAllActive();

                if (PlayerController.Instance != null)
                {
                    LightFlash.Spawn(
                        PlayerController.Instance.transform.position,
                        new Color(1f, 0.88f, 0.3f),
                        3.5f,
                        8.0f,
                        0.8f,
                        true,
                        RuntimeVisuals.GetCircleSprite(),
                        0.6f);
                }
            }
        }

        private System.Collections.IEnumerator ShowLightGuide()
        {
            yield return new WaitForSeconds(1.2f);
            if (CurrentRoom != null && CurrentRoom.Type == RoomType.Start)
                GameHUD.ShowToast(Loc.Get("light.guide"), Color.yellow, 4f);
        }

        public void GenerateFloor(int floorNumber)
        {
            _advancingFloor = false;
            CurrentFloor = Mathf.Clamp(floorNumber, 1, Mathf.Max(1, maxFloors));
            RunVictory = false;
            CurrentRoom = null;

            BattleDecalsManager.Instance?.ClearFloorDecals();
            Projectile.ReturnAllActive();
            LightFlash.ReturnAllActive();
            PixelVFXManager.ReturnAllActive();
            FlareBeacon.DestroyAllActive();
            EnergyOrbPickup.DestroyAllActive();
            CoinPickup.DestroyAllActive();
            HealthPotionPickup.DestroyAllActive();
            InteractableRegistry.Clear();

            AudioManager.PlayMusic(MusicTrack.Dungeon);
            if (CurrentFloor == 1)
            {
                _layoutsLeft = 0;
                MetaProgression.RecordRunStart();
                StartCoroutine(ShowLightGuide());
            }
            MetaProgression.RecordFloor(CurrentFloor);
            MetaProgression.FlushSave();

            for (int i = WeaponPickup.ActivePickups.Count - 1; i >= 0; i--)
            {
                if (WeaponPickup.ActivePickups[i] != null)
                {
                    Destroy(WeaponPickup.ActivePickups[i].gameObject);
                }
            }
            WeaponPickup.ActivePickups.Clear();

            if (_floorRoot != null)
            {
                _floorRoot.SetActive(false);
                Destroy(_floorRoot);
            }
            _floorRoot = new GameObject($"DungeonFloor_{CurrentFloor}");

            _rooms.Clear();
            _roomByCoord.Clear();
            _connections.Clear();

            if (floorTilemap != null) floorTilemap.ClearAllTiles();
            if (wallTilemap != null) wallTilemap.ClearAllTiles();

            _biome = biomes != null && CurrentFloor <= biomes.Length ? biomes[CurrentFloor - 1] : null;
            string biomeName = ApplyFloorBiomePalette(CurrentFloor);

            PrepareFloorEventQueue();

            int targetRooms = CurrentFloor == 1 ? 7 : 8;
            List<Vector2Int> coords = BuildConnectedGraph(targetRooms);
            Dictionary<Vector2Int, RoomType> types = AssignRoomTypes(coords);

            PaintTilemaps(coords);

            for (int i = 0; i < coords.Count; i++)
            {
                Vector2Int c = coords[i];
                RoomType type = types[c];
                Vector3 center = GridToWorldCenter(c);

                GameObject roomObj = new GameObject($"Room_{c.x}_{c.y}_{type}");
                roomObj.transform.SetParent(_floorRoot.transform, false);
                roomObj.transform.position = center;

                RoomController rc = roomObj.AddComponent<RoomController>();
                rc.Initialize(c, type, center, RoomInteriorWidth, RoomInteriorHeight, CurrentFloor);

                PopulateRoom(rc, c, type, center);

                _rooms.Add(rc);
                _roomByCoord[c] = rc;
            }

            if (_roomByCoord.TryGetValue(Vector2Int.zero, out RoomController startRoom))
            {
                CurrentRoom = startRoom;
                startRoom.OnPlayerEntered();
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.transform.position = Vector3.zero;
                Rigidbody2D playerRb = PlayerController.Instance.GetComponent<Rigidbody2D>();
                if (playerRb != null)
                {
                    playerRb.linearVelocity = Vector2.zero;
                }
            }

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.SnapTo(Vector3.zero);
            }

            UpdateRoomActivation();
        }

        private string ApplyFloorBiomePalette(int floorNumber)
        {
            if (globalDarknessLight == null)
            {
                Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].lightType == Light2D.LightType.Global)
                    {
                        globalDarknessLight = lights[i];
                        break;
                    }
                }
            }

            Color lightCol;
            float lightIntensity;
            Color floorTint;
            Color moteTint;
            string biomeName;

            switch (floorNumber)
            {
                case 2:
                    ColorUtility.TryParseHtmlString("#A6D7CF", out lightCol);
                    lightIntensity = 0.84f;
                    floorTint = new Color(0.84f, 0.97f, 0.90f, 1f);
                    moteTint = new Color(0.45f, 0.95f, 0.78f);
                    biomeName = "MOSSY CATACOMBS";
                    break;
                case 3:
                    ColorUtility.TryParseHtmlString("#D5AFE6", out lightCol);
                    lightIntensity = 0.80f;
                    floorTint = new Color(0.95f, 0.85f, 0.98f, 1f);
                    moteTint = new Color(1f, 0.45f, 0.75f);
                    biomeName = "OBSIDIAN VOID SANCTUM";
                    break;
                default:
                    ColorUtility.TryParseHtmlString("#B3C1EE", out lightCol);
                    lightIntensity = 0.84f;
                    floorTint = new Color(0.92f, 0.95f, 1.0f, 1f);
                    moteTint = new Color(1f, 0.9f, 0.65f);
                    biomeName = "SUNKEN CRYPT";
                    break;
            }

            if (globalDarknessLight != null)
            {
                globalDarknessLight.color = lightCol;
                globalDarknessLight.intensity = lightIntensity;
            }

            if (floorTilemap != null)
            {
                floorTilemap.color = floorTint;
            }

            DungeonAtmosphere.Instance?.SetBiomeTint(moteTint);
            return biomeName;
        }

        private void EnsureWeaponPickupShadows()
        {
            for (int i = 0; i < WeaponPickup.ActivePickups.Count; i++)
            {
                WeaponPickup pickup = WeaponPickup.ActivePickups[i];
                if (pickup == null) continue;
                if (pickup.GetComponentInChildren<BlobShadow>() == null)
                {
                    BlobShadow.Attach(pickup.transform, shadowBlobSprite, new Vector3(0f, -0.32f, 0f), new Vector3(0.75f, 0.45f, 1f), -3);
                }
            }
        }

        private List<Vector2Int> BuildConnectedGraph(int targetRooms)
        {
            List<Vector2Int> coords = new List<Vector2Int>(targetRooms) { Vector2Int.zero };
            _connections[Vector2Int.zero] = new List<Vector2Int>();

            DungeonDir[] dirs = { DungeonDir.North, DungeonDir.East, DungeonDir.South, DungeonDir.West };

            // Build a main spine first so Exit is reliably far from Start
            int spineLength = Mathf.Min(4, targetRooms);
            Vector2Int current = Vector2Int.zero;
            for (int i = 1; i < spineLength; i++)
            {
                if (TryAddRandomNeighbor(current, coords, dirs, out Vector2Int next))
                {
                    current = next;
                }
                else
                {
                    break;
                }
            }

            // Branch remaining rooms off earlier nodes so Treasure/Shrine get clean side rooms
            int guard = 0;
            while (coords.Count < targetRooms && guard < 120)
            {
                guard++;
                int maxIdx = Mathf.Max(1, coords.Count - 1);
                Vector2Int anchor = coords[Random.Range(0, maxIdx)];
                TryAddRandomNeighbor(anchor, coords, dirs, out _);
            }

            return coords;
        }

        private bool TryAddRandomNeighbor(Vector2Int origin, List<Vector2Int> coords, DungeonDir[] dirs, out Vector2Int added)
        {
            int startIdx = Random.Range(0, dirs.Length);
            for (int i = 0; i < dirs.Length; i++)
            {
                DungeonDir d = dirs[(startIdx + i) % dirs.Length];
                Vector2Int candidate = origin + d.ToVector2Int();
                if (!coords.Contains(candidate))
                {
                    coords.Add(candidate);
                    _connections[origin].Add(candidate);
                    _connections[candidate] = new List<Vector2Int> { origin };
                    added = candidate;
                    return true;
                }
            }

            added = origin;
            return false;
        }

        private Dictionary<Vector2Int, RoomType> AssignRoomTypes(List<Vector2Int> coords)
        {
            Dictionary<Vector2Int, RoomType> types = new Dictionary<Vector2Int, RoomType>
            {
                [Vector2Int.zero] = RoomType.Start
            };

            // BFS distances from Start (0,0)
            Dictionary<Vector2Int, int> dist = new Dictionary<Vector2Int, int>
            {
                [Vector2Int.zero] = 0
            };
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(Vector2Int.zero);

            Vector2Int exitCoord = Vector2Int.zero;
            int maxDist = -1;

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                int curDist = dist[cur];
                if (cur != Vector2Int.zero && curDist > maxDist)
                {
                    maxDist = curDist;
                    exitCoord = cur;
                }

                List<Vector2Int> neighbors = _connections[cur];
                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2Int n = neighbors[i];
                    if (!dist.ContainsKey(n))
                    {
                        dist[n] = curDist + 1;
                        queue.Enqueue(n);
                    }
                }
            }

            types[exitCoord] = RoomType.Exit;

            // Collect remaining candidates sorted by degree (prefer dead-end side rooms)
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int i = 0; i < coords.Count; i++)
            {
                Vector2Int c = coords[i];
                if (!types.ContainsKey(c)) candidates.Add(c);
            }

            candidates.Sort((a, b) =>
            {
                int degCmp = _connections[a].Count.CompareTo(_connections[b].Count);
                if (degCmp != 0) return degCmp;
                return dist[b].CompareTo(dist[a]);
            });

            if (candidates.Count > 0)
            {
                types[candidates[0]] = RoomType.Treasure;
                candidates.RemoveAt(0);
            }

            if (candidates.Count > 0)
            {
                types[candidates[0]] = RoomType.Shrine;
                candidates.RemoveAt(0);
            }

            // Assign 1-2 distinct Event rooms while keeping at least 2 Combat rooms
            int desiredEvents = CurrentFloor == 1 ? 1 : 2;
            int eventCount = Mathf.Min(desiredEvents, Mathf.Max(1, candidates.Count - 2));
            for (int e = 0; e < eventCount && candidates.Count > 0; e++)
            {
                types[candidates[0]] = RoomType.Event;
                candidates.RemoveAt(0);
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                types[candidates[i]] = RoomType.Combat;
            }

            return types;
        }

        private void PrepareFloorEventQueue()
        {
            _floorEventQueue.Clear();
            List<DungeonEventKind> pool = new List<DungeonEventKind>
            {
                DungeonEventKind.Merchant,
                DungeonEventKind.BloodAltar,
                DungeonEventKind.Statue,
                DungeonEventKind.WishingWell,
                DungeonEventKind.MimicAmbush,
                DungeonEventKind.ChallengeShrine
            };

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                DungeonEventKind tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            for (int i = 0; i < pool.Count; i++)
            {
                _floorEventQueue.Enqueue(pool[i]);
            }
        }

        private void PaintTilemaps(List<Vector2Int> coords)
        {
            if (floorTilemap == null || wallTilemap == null) return;

            int halfW = RoomInteriorWidth / 2;  // 8 -> [-8..+7] = 16 tiles
            int halfH = RoomInteriorHeight / 2; // 6 -> [-6..+5] = 12 tiles

            // 1. Paint all room interiors on floorTilemap
            for (int i = 0; i < coords.Count; i++)
            {
                Vector2Int c = coords[i];
                int cx = c.x * RoomPitchX;
                int cy = c.y * RoomPitchY;

                for (int x = cx - halfW; x < cx + halfW; x++)
                {
                    for (int y = cy - halfH; y < cy + halfH; y++)
                    {
                        SetFloorTile(x, y);
                    }
                }
            }

            // 2. Paint all 6-tile-long, 3-tile-wide corridor floors
            foreach (KeyValuePair<Vector2Int, List<Vector2Int>> kv in _connections)
            {
                Vector2Int a = kv.Key;
                List<Vector2Int> neighbors = kv.Value;
                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2Int b = neighbors[i];
                    if (b.x < a.x || (b.x == a.x && b.y < a.y)) continue; // Paint each edge once

                    int ax = a.x * RoomPitchX;
                    int ay = a.y * RoomPitchY;

                    if (b.x > a.x) // East corridor: x = ax+8 .. ax+13 (6 tiles), y = ay-1 .. ay+1 (3 tiles)
                    {
                        for (int x = ax + halfW; x < ax + RoomPitchX - halfW; x++)
                        {
                            for (int y = ay - 1; y <= ay + 1; y++)
                            {
                                SetFloorTile(x, y);
                            }
                        }
                    }
                    else if (b.y > a.y) // North corridor: y = ay+6 .. ay+11 (6 tiles), x = ax-1 .. ax+1 (3 tiles)
                    {
                        for (int y = ay + halfH; y < ay + RoomPitchY - halfH; y++)
                        {
                            for (int x = ax - 1; x <= ax + 1; x++)
                            {
                                SetFloorTile(x, y);
                            }
                        }
                    }
                }
            }

            // 3. Paint room & corridor walls ONLY where floorTilemap has no tile
            for (int i = 0; i < coords.Count; i++)
            {
                Vector2Int c = coords[i];
                int cx = c.x * RoomPitchX;
                int cy = c.y * RoomPitchY;

                for (int x = cx - halfW - 1; x <= cx + halfW; x++)
                {
                    TrySetWallTile(x, cy - halfH - 1);
                    TrySetWallTile(x, cy + halfH);
                    // 2-tile-tall architectural north wall cap above interior wall_mid
                    TrySetWallCapTile(x, cy + halfH + 1);
                }

                for (int y = cy - halfH; y < cy + halfH; y++)
                {
                    TrySetWallTile(cx - halfW - 1, y);
                    TrySetWallTile(cx + halfW, y);
                }
            }

            foreach (KeyValuePair<Vector2Int, List<Vector2Int>> kv in _connections)
            {
                Vector2Int a = kv.Key;
                List<Vector2Int> neighbors = kv.Value;
                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2Int b = neighbors[i];
                    if (b.x < a.x || (b.x == a.x && b.y < a.y)) continue;

                    int ax = a.x * RoomPitchX;
                    int ay = a.y * RoomPitchY;

                    if (b.x > a.x)
                    {
                        for (int x = ax + halfW; x < ax + RoomPitchX - halfW; x++)
                        {
                            TrySetWallTile(x, ay - 2);
                            TrySetWallTile(x, ay + 2);
                            TrySetWallCapTile(x, ay + 3);
                        }
                    }
                    else if (b.y > a.y)
                    {
                        for (int y = ay + halfH; y < ay + RoomPitchY - halfH; y++)
                        {
                            TrySetWallTile(ax - 2, y);
                            TrySetWallTile(ax + 2, y);
                        }
                    }
                }
            }

            wallTilemap.RefreshAllTiles();
            TilemapCollider2D tileCollider = wallTilemap.GetComponent<TilemapCollider2D>();
            if (tileCollider != null)
            {
                tileCollider.ProcessTilemapChanges();
            }
            if (wallCompositeCollider != null)
            {
                wallCompositeCollider.GenerateGeometry();
            }
        }

        private void SetFloorTile(int x, int y)
        {
            Sprite[] tiles = _biome?.floors is { Length: > 0 } ? _biome.floors : floorSprites;
            if (tiles == null || tiles.Length == 0) return;
            Sprite sprite = tiles[Random.Range(0, tiles.Length)];
            floorTilemap.SetTile(new Vector3Int(x, y, 0), GetOrCreateTile(sprite));
        }

        private void TrySetWallTile(int x, int y)
        {
            Vector3Int cell = new Vector3Int(x, y, 0);
            Sprite wall = _biome?.wall ?? wallSprite;
            if (floorTilemap.GetTile(cell) != null || wall == null) return;
            wallTilemap.SetTile(cell, GetOrCreateTile(wall));
        }

        private void TrySetWallCapTile(int x, int y)
        {
            Vector3Int cell = new Vector3Int(x, y, 0);
            if (floorTilemap.GetTile(cell) != null) return;
            Sprite capSprite = _biome?.cap ?? wallTopMidSprite ?? wallSprite;
            if (capSprite == null) return;
            wallTilemap.SetTile(cell, GetOrCreateTile(capSprite));
        }

        private Tile GetOrCreateTile(Sprite sprite)
        {
            if (sprite == null) return null;
            if (_tileCache.TryGetValue(sprite, out Tile cached) && cached != null)
            {
                return cached;
            }

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Grid;
            _tileCache[sprite] = tile;
            return tile;
        }

        private void PopulateRoom(RoomController rc, Vector2Int coord, RoomType type, Vector3 center)
        {
            List<Vector2Int> neighbors = _connections[coord];
            bool hasNorthDoor = false;

            for (int i = 0; i < neighbors.Count; i++)
            {
                Vector2Int delta = neighbors[i] - coord;
                DungeonDir dir = DeltaToDir(delta);
                if (dir == DungeonDir.North) hasNorthDoor = true;

                Vector3 doorPos = GetDoorPosition(coord, dir);

                // Flush portcullis gates on Combat, Exit, and Event rooms (zero wall overlap)
                if (type == RoomType.Combat || type == RoomType.Exit || type == RoomType.Event)
                {
                    bool isHoriz = (dir == DungeonDir.North || dir == DungeonDir.South);
                    Sprite openSpr = isHoriz
                        ? (gateHorizOpenSprite != null ? gateHorizOpenSprite : doorOpenSprite)
                        : (gateVertOpenSprite != null ? gateVertOpenSprite : doorOpenSprite);
                    Sprite lockedSpr = isHoriz
                        ? (gateHorizLockedSprite != null ? gateHorizLockedSprite : doorClosedSprite)
                        : (gateVertLockedSprite != null ? gateVertLockedSprite : doorClosedSprite);

                    DungeonDoor door = DungeonDoor.Create(
                        doorPos,
                        dir,
                        openSpr,
                        lockedSpr,
                        doorLockGlowSprite,
                        litSpriteMaterial,
                        unlitSpriteMaterial,
                        rc.transform);
                    rc.RegisterDoor(door);
                }
            }

            bool isBossRoom = (type == RoomType.Exit && CurrentFloor >= maxFloors);
            SpawnNorthWallAO(rc, center, hasNorthDoor);

            switch (type)
            {
                case RoomType.Start:
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    SpawnCarpetRunner(rc, center + new Vector3(0f, 0.6f, 0f), carpetRedSprite, 3, 5);
                    SpawnBonfire(rc, center + new Vector3(0f, 1.8f, 0f));
                    ScatterCornerSkulls(rc, center, 2);
                    break;
                }
                case RoomType.Treasure:
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    SpawnCarpetRunner(rc, center, carpetRedSprite, 3, 3);
                    TreasureChest chest = TreasureChest.Create(center, chestOpenFrames, litSpriteMaterial, rc.transform);
                    BlobShadow.Attach(chest.transform, shadowBlobSprite, new Vector3(0f, -0.34f, 0f), new Vector3(1.05f, 0.6f, 1f), -3);
                    rc.RegisterPropLight(chest.chestLight);
                    ScatterCornerSkulls(rc, center, 2);
                    break;
                }
                case RoomType.Shrine:
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, true, false);
                    SpawnCarpetRunner(rc, center, carpetBlueSprite, 3, 3);
                    ShrineAltar shrine = ShrineAltar.Create(center, shrineAnvilSprite, litSpriteMaterial, rc.transform);
                    BlobShadow.Attach(shrine.transform, shadowBlobSprite, new Vector3(0f, -0.40f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
                    rc.RegisterPropLight(shrine.altarLight);
                    break;
                }
                case RoomType.Event:
                {
                    DungeonEventKind kind = _floorEventQueue.Count > 0
                        ? _floorEventQueue.Dequeue()
                        : DungeonEventKind.Merchant;
                    bool redTheme = (kind == DungeonEventKind.BloodAltar || kind == DungeonEventKind.ChallengeShrine);
                    DecorateNorthWall(rc, center, hasNorthDoor, kind != DungeonEventKind.WishingWell, redTheme);
                    SpawnCarpetRunner(rc, center, redTheme ? carpetRedSprite : carpetBlueSprite, 3, 3);
                    PopulateEventRoom(rc, center, kind);
                    ScatterCornerSkulls(rc, center, 2);
                    break;
                }
                case RoomType.Exit:
                {
                    if (isBossRoom)
                    {
                        SpawnCarpetRunner(rc, center, carpetRedSprite, 3, 7);
                        BuildRoomBlueprint(rc, center, 7, hasNorthDoor);
                    }
                    else
                    {
                        DecorateNorthWall(rc, center, hasNorthDoor, CurrentFloor == 1, false);
                        if (CurrentFloor == 1) SpawnCarpetRunner(rc, center, carpetBlueSprite, 3, 7);
                        for (int x = -1; x <= 1; x += 2)
                        for (int y = -1; y <= 1; y += 2)
                        {
                            Vector3 corner = center + new Vector3(x * 6.5f, y * 4.5f);
                            if (CurrentFloor == 1) SpawnColumnAt(rc, corner, true, true);
                            else SpawnWallDecorSprite(rc, "GroveLantern", corner, _biome?.lamp ?? lanternSprite, 6, Color.white);
                        }
                    }
                    FloorPortal portal = FloorPortal.Create(center, portalFrames, unlitSpriteMaterial, isBossRoom, rc.transform);
                    ParticleSystem portalEmbers = DungeonAtmosphere.AttachEmbers(
                        portal.transform,
                        isBossRoom ? new Color(0.75f, 0.35f, 1f) : new Color(0.25f, 0.92f, 1f),
                        6f);
                    rc.RegisterEmberSystem(portalEmbers);
                    rc.RegisterPortal(portal);
                    rc.RegisterPropLight(portal.portalLight);
                    break;
                }
                case RoomType.Combat:
                {
                    int blueprint = DrawCombatLayout();
                    BuildRoomBlueprint(rc, center, blueprint, hasNorthDoor);
                    break;
                }
            }

            DressRoom(rc, coord, center, type);
        }

        // Derive visual variations from room coordinates without advancing the gameplay RNG.
        private void DressRoom(RoomController rc, Vector2Int coord, Vector3 center, RoomType type)
        {
            int variant = (coord.x * 7 + coord.y * 11 + CurrentFloor) & 3;
            if (type == RoomType.Exit || (type == RoomType.Combat && variant != 0))
            {
                SpawnWallDecorSprite(rc, "InlaidCompass", center, _biome?.seal ?? sunSealSprite, -3, Color.white);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float offset = (variant + side + 1) % 3;
                Vector3 ledge = center + new Vector3(side * (6.25f + offset * 0.5f), RoomInteriorHeight * 0.5f + 0.5f);
                SpawnWallDecorSprite(rc, "HangingIvy", ledge, _biome?.canopy ?? ivySprite, 4, Color.white);
                if (CurrentFloor == 2)
                    SpawnWallDecorSprite(rc, "HangingIvy", ledge - new Vector3(side * 1.0f, 0.1f), ivySprite, 4, Color.white);

                if (_biome?.accents is { Length: > 0 })
                {
                    // These are background details. Keep doorways, traps and loot unobstructed.
                    float y = type == RoomType.Start ? 0.5f : side * (2.1f + 0.4f * offset);
                    float x = type == RoomType.Start ? 4.65f : 6.35f;
                    Vector3 pos = center + new Vector3(side * x, y);
                    var detail = new GameObject("BiomeAccent");
                    detail.transform.SetParent(rc.transform, false);
                    detail.transform.position = pos;
                    var renderer = detail.AddComponent<SpriteRenderer>();
                    renderer.sprite = _biome.accents[0];
                    renderer.flipX = side > 0;
                    renderer.sortingOrder = -3;
                    renderer.sharedMaterial = litSpriteMaterial;
                    var animator = detail.AddComponent<SimpleSpriteAnimator>();
                    animator.idleFrames = _biome.accents;
                    animator.fps = CurrentFloor == 1 ? 5f : 3f;
                }

                Vector3 corner = center + new Vector3(side * (6.75f - 0.5f * offset), -5.3f + offset * 0.25f);
                SpawnWallDecorSprite(rc, "FallenStone", corner, rubbleSprite, -2, Color.white);
                if (CurrentFloor == 2 || (_biome == null && type == RoomType.Start))
                    SpawnWallDecorSprite(rc, "Moss", center + new Vector3(side * 5.2f, -3.1f), mossSprite, -2, Color.white);
                if (type == RoomType.Start)
                {
                    SpawnWallDecorSprite(rc, "Threshold", center + new Vector3(side * 4.5f, 2.6f), _biome?.trim ?? borderSprite, -3, Color.white);
                    SpawnWallDecorSprite(rc, "Threshold", center + new Vector3(side * 4.5f, -2.6f), _biome?.trim ?? borderSprite, -3, Color.white);
                }
                if (type == RoomType.Start || type == RoomType.Exit || type == RoomType.Treasure)
                {
                    for (int row = -1; row <= 1; row += 2)
                    {
                        Vector3 edge = center + new Vector3(side * (RoomInteriorWidth * 0.5f + 0.3f), row * 2.7f);
                        SpawnWallDecorSprite(rc, "CageLantern", edge, _biome?.lamp ?? lanternSprite, 6, Color.white);
                        var glow = new GameObject("LanternGlow");
                        glow.transform.SetParent(rc.transform, false);
                        glow.transform.position = edge - Vector3.right * (side * 0.5f);
                        Light2D light = glow.AddComponent<Light2D>();
                        light.lightType = Light2D.LightType.Point;
                        light.color = CurrentFloor switch
                        {
                            2 => new Color(0.69f, 1f, 0.39f),
                            3 => new Color(0.92f, 0.45f, 1f),
                            _ => new Color(0.42f, 0.86f, 1f)
                        };
                        light.intensity = 1.65f;
                        light.pointLightInnerRadius = 0.4f;
                        light.pointLightOuterRadius = 3.4f;
                        light.shadowsEnabled = false;
                        rc.RegisterPropLight(light);
                    }
                }
                Vector3 candles = center + new Vector3(side * (type == RoomType.Start ? 2f : 5.5f), type == RoomType.Start ? 1.55f : 5.15f);
                SpawnWallDecorSprite(rc, "Votives", candles, candleSprite, 4, Color.white);
            }
        }

        private void PopulateEventRoom(RoomController rc, Vector3 center, DungeonEventKind kind)
        {
            switch (kind)
            {
                case DungeonEventKind.Merchant:
                {
                    EventMerchant merchant = EventMerchant.Create(center, rc, docIdleFrames, healthPotionSprite, energyOrbSprite, litSpriteMaterial, unlitSpriteMaterial);
                    if (merchant != null) BlobShadow.Attach(merchant.transform, shadowBlobSprite, new Vector3(0f, -0.38f, 0f), new Vector3(1.0f, 0.58f, 1f), -3);
                    SpawnCrateAt(rc, center + new Vector3(-5.2f, 3.2f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(5.2f, 3.2f, 0f), false);
                    break;
                }
                case DungeonEventKind.BloodAltar:
                {
                    EventBloodAltar altar = EventBloodAltar.Create(center, rc, shrineAnvilSprite != null ? shrineAnvilSprite : statueSprite, litSpriteMaterial);
                    if (altar != null) BlobShadow.Attach(altar.transform, shadowBlobSprite, new Vector3(0f, -0.40f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
                    SpawnBrazierAt(rc, center + new Vector3(-4.2f, 3.0f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(4.2f, 3.0f, 0f));
                    break;
                }
                case DungeonEventKind.Statue:
                {
                    EventStatue statue = EventStatue.Create(center, rc, statueSprite != null ? statueSprite : columnSprite, litSpriteMaterial);
                    if (statue != null) BlobShadow.Attach(statue.transform, shadowBlobSprite, new Vector3(0f, -0.42f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
                    break;
                }
                case DungeonEventKind.WishingWell:
                {
                    EventWishingWell well = EventWishingWell.Create(center, rc, fountainBlueBasinFrames, litSpriteMaterial);
                    if (well != null) BlobShadow.Attach(well.transform, shadowBlobSprite, new Vector3(0f, -0.38f, 0f), new Vector3(1.1f, 0.62f, 1f), -3);
                    break;
                }
                case DungeonEventKind.MimicAmbush:
                {
                    EventMimicAmbush mimic = EventMimicAmbush.Create(center, rc, mimicChestFrames, chestOpenFrames, litSpriteMaterial);
                    if (mimic != null) BlobShadow.Attach(mimic.transform, shadowBlobSprite, new Vector3(0f, -0.34f, 0f), new Vector3(1.05f, 0.6f, 1f), -3);
                    SpawnCrateAt(rc, center + new Vector3(-4.5f, 3.1f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(4.5f, -3.1f, 0f), false);
                    break;
                }
                case DungeonEventKind.ChallengeShrine:
                {
                    EventChallengeShrine challenge = EventChallengeShrine.Create(center, rc, statueSprite != null ? statueSprite : shrineAnvilSprite, litSpriteMaterial);
                    if (challenge != null) BlobShadow.Attach(challenge.transform, shadowBlobSprite, new Vector3(0f, -0.42f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
                    SpawnBrazierAt(rc, center + new Vector3(-5.2f, 3.2f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(5.2f, -3.2f, 0f));
                    break;
                }
            }
        }

        private static Sprite GetWallAoStripSprite()
        {
            if (_wallAoSprite != null) return _wallAoSprite;

            const int w = 4;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                // y = h - 1 is top edge (under wall), y = 0 is bottom fade
                float t = (float)y / (h - 1);
                float alpha = t * t;
                Color c = new Color(1f, 1f, 1f, alpha);
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _wallAoSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return _wallAoSprite;
        }

        private void SpawnNorthWallAO(RoomController rc, Vector3 center, bool hasNorthDoor)
        {
            Sprite aoSprite = GetWallAoStripSprite();
            float aoY = center.y + RoomInteriorHeight * 0.5f - 0.30f;
            const float aoHeight = 0.60f;
            Color aoColor = new Color(0.02f, 0.02f, 0.06f, 0.36f);
            Material mat = unlitSpriteMaterial != null ? unlitSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();

            if (hasNorthDoor)
            {
                CreateWallAoSegment(rc.transform, "NorthWallAO_L", new Vector3(center.x - 4.5f, aoY, 0f), 7f, aoHeight, aoSprite, mat, aoColor);
                CreateWallAoSegment(rc.transform, "NorthWallAO_R", new Vector3(center.x + 5.0f, aoY, 0f), 6f, aoHeight, aoSprite, mat, aoColor);
            }
            else
            {
                CreateWallAoSegment(rc.transform, "NorthWallAO", new Vector3(center.x, aoY, 0f), RoomInteriorWidth, aoHeight, aoSprite, mat, aoColor);
            }
        }

        private static void CreateWallAoSegment(
            Transform parent,
            string name,
            Vector3 pos,
            float width,
            float height,
            Sprite sprite,
            Material mat,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(
                width / (sprite.bounds.size.x > 0.001f ? sprite.bounds.size.x : 1f),
                height / (sprite.bounds.size.y > 0.001f ? sprite.bounds.size.y : 1f),
                1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.material = mat;
            sr.color = color;
            sr.sortingOrder = -4;
        }

        private void SpawnCarpetRunner(RoomController rc, Vector3 center, Sprite carpetSprite, int cols, int rows)
        {
            carpetSprite = _biome?.rug ?? carpetSprite;
            if (carpetSprite == null || cols <= 0 || rows <= 0) return;

            GameObject root = new GameObject("DungeonCarpet");
            root.transform.SetParent(rc.transform, false);
            root.transform.position = center;

            Material mat = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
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
                    sr.material = mat;
                    sr.sortingOrder = -4;
                }
            }
        }

        private void DecorateNorthWall(RoomController rc, Vector3 center, bool hasNorthDoor, bool forceFountains, bool redTheme)
        {
            float northWallY = center.y + RoomInteriorHeight * 0.5f + 0.5f;

            // Banners flanking the north wall (well clear of north doorway [-1.5..+1.5])
            if (wallBannerSprites != null && wallBannerSprites.Length > 0)
            {
                // Keep the same random draws for gameplay regardless of the active art set.
                Sprite bannerSprite = PickBannerSprite(redTheme);
                bannerSprite = _biome?.banner ?? bannerSprite;
                if (bannerSprite != null)
                {
                    SpawnWallDecorSprite(rc, "NorthBanner_L", new Vector3(center.x - 4.5f, northWallY, 0f), bannerSprite, 3, redTheme ? new Color(1f, 0.8f, 0.8f, 1f) : Color.white);
                    SpawnWallDecorSprite(rc, "NorthBanner_R", new Vector3(center.x + 4.5f, northWallY, 0f), bannerSprite, 3, redTheme ? new Color(1f, 0.8f, 0.8f, 1f) : Color.white);
                }
            }

            // Occasional wall holes / grates
            if (wallHoleSprites != null && wallHoleSprites.Length > 0)
            {
                if (!hasNorthDoor && Random.value < 0.55f)
                {
                    Sprite hole = wallHoleSprites[Random.Range(0, wallHoleSprites.Length)];
                    if (hole != null)
                    {
                        SpawnWallDecorSprite(rc, "WallHole_C", new Vector3(center.x + 0.5f, northWallY, 0f), hole, 2, Color.white);
                    }
                }
                if (Random.value < 0.45f)
                {
                    Sprite hole = wallHoleSprites[Random.Range(0, wallHoleSprites.Length)];
                    if (hole != null)
                    {
                        float hx = Random.value < 0.5f ? -6.5f : 6.5f;
                        SpawnWallDecorSprite(rc, "WallHole_Side", new Vector3(center.x + hx, northWallY, 0f), hole, 2, Color.white);
                    }
                }
            }

            // Animated glowing wall fountains
            if (forceFountains || Random.value < 0.5f)
            {
                bool useRed = redTheme || (!forceFountains && Random.value < 0.35f);
                if (forceFountains)
                {
                    SpawnWallFountain(rc, new Vector3(center.x - 3.0f, northWallY, 0f), useRed);
                    SpawnWallFountain(rc, new Vector3(center.x + 3.0f, northWallY, 0f), useRed);
                }
                else
                {
                    float fx = Random.value < 0.5f ? -3.0f : 3.0f;
                    SpawnWallFountain(rc, new Vector3(center.x + fx, northWallY, 0f), useRed);
                }
            }
        }

        private Sprite PickBannerSprite(bool redTheme)
        {
            if (wallBannerSprites == null || wallBannerSprites.Length == 0) return null;
            if (redTheme)
            {
                for (int i = 0; i < wallBannerSprites.Length; i++)
                {
                    if (wallBannerSprites[i] != null && wallBannerSprites[i].name.ToLowerInvariant().Contains("red"))
                    {
                        return wallBannerSprites[i];
                    }
                }
            }
            return wallBannerSprites[Random.Range(0, wallBannerSprites.Length)];
        }

        private void SpawnWallDecorSprite(RoomController rc, string objName, Vector3 pos, Sprite sprite, int sortingOrder, Color tint)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(objName);
            go.transform.SetParent(rc.transform, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
        }

        private void SpawnWallFountain(RoomController rc, Vector3 topWallPos, bool isRed)
        {
            Sprite[] midFrames = isRed ? fountainRedMidFrames : fountainBlueMidFrames;
            Sprite[] basinFrames = isRed ? fountainRedBasinFrames : fountainBlueBasinFrames;
            if ((midFrames == null || midFrames.Length == 0) && (basinFrames == null || basinFrames.Length == 0)) return;

            GameObject root = new GameObject(isRed ? "RedWallFountain" : "BlueWallFountain");
            root.transform.SetParent(rc.transform, false);
            root.transform.position = topWallPos;

            if (midFrames != null && midFrames.Length > 0 && midFrames[0] != null)
            {
                GameObject midObj = new GameObject("FountainMid");
                midObj.transform.SetParent(root.transform, false);
                midObj.transform.localPosition = Vector3.zero;

                SpriteRenderer midSr = midObj.AddComponent<SpriteRenderer>();
                midSr.sprite = midFrames[0];
                midSr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
                midSr.sortingOrder = 3;

                if (midFrames.Length > 1)
                {
                    SimpleSpriteAnimator anim = midObj.AddComponent<SimpleSpriteAnimator>();
                    anim.idleFrames = midFrames;
                    anim.runFrames = midFrames;
                    anim.fps = 7f;
                }
            }

            if (basinFrames != null && basinFrames.Length > 0 && basinFrames[0] != null)
            {
                GameObject basinObj = new GameObject("FountainBasin");
                basinObj.transform.SetParent(root.transform, false);
                basinObj.transform.localPosition = new Vector3(0f, -1.0f, 0f);

                SpriteRenderer basinSr = basinObj.AddComponent<SpriteRenderer>();
                basinSr.sprite = basinFrames[0];
                basinSr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
                basinSr.sortingOrder = 3;

                if (basinFrames.Length > 1)
                {
                    SimpleSpriteAnimator anim = basinObj.AddComponent<SimpleSpriteAnimator>();
                    anim.idleFrames = basinFrames;
                    anim.runFrames = basinFrames;
                    anim.fps = 7f;
                }
            }

            GameObject lightObj = new GameObject("FountainLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, -0.55f, 0f);

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = isRed ? new Color(1f, 0.24f, 0.28f) : new Color(0.24f, 0.78f, 1f);
            light2D.intensity = 1.15f;
            light2D.pointLightInnerRadius = 0.25f;
            light2D.pointLightOuterRadius = 2.6f;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false;
            rc.RegisterPropLight(light2D);
        }

        private void SpawnDoorArchFrame(RoomController rc, Vector3 doorPos, DungeonDir dir)
        {
            if (doorFrameLeft == null && doorFrameRight == null && doorFrameTop == null) return;

            GameObject archRoot = new GameObject($"DoorArch_{dir}");
            archRoot.transform.SetParent(rc.transform, false);
            archRoot.transform.position = doorPos;

            bool isHorizontalCorridor = (dir == DungeonDir.East || dir == DungeonDir.West);
            if (isHorizontalCorridor)
            {
                archRoot.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            Material mat = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();

            if (doorFrameLeft != null)
            {
                GameObject left = new GameObject("FrameLeft");
                left.transform.SetParent(archRoot.transform, false);
                left.transform.localPosition = new Vector3(-1.55f, 0f, 0f);
                SpriteRenderer sr = left.AddComponent<SpriteRenderer>();
                sr.sprite = doorFrameLeft;
                sr.material = mat;
                sr.sortingOrder = 6;
            }

            if (doorFrameRight != null)
            {
                GameObject right = new GameObject("FrameRight");
                right.transform.SetParent(archRoot.transform, false);
                right.transform.localPosition = new Vector3(1.55f, 0f, 0f);
                SpriteRenderer sr = right.AddComponent<SpriteRenderer>();
                sr.sprite = doorFrameRight;
                sr.material = mat;
                sr.sortingOrder = 6;
            }

            if (doorFrameTop != null)
            {
                GameObject top = new GameObject("FrameTop");
                top.transform.SetParent(archRoot.transform, false);
                top.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                SpriteRenderer sr = top.AddComponent<SpriteRenderer>();
                sr.sprite = doorFrameTop;
                sr.material = mat;
                sr.sortingOrder = 7;
            }
        }

        private void ScatterCornerSkulls(RoomController rc, Vector3 center, int count)
        {
            if (skullSprite == null || count <= 0) return;

            Vector3[] cornerSpots =
            {
                new Vector3(-6.4f, 4.4f, 0f),
                new Vector3(6.4f, 4.4f, 0f),
                new Vector3(-6.4f, -4.4f, 0f),
                new Vector3(6.4f, -4.4f, 0f),
                new Vector3(-5.8f, 3.9f, 0f),
                new Vector3(5.8f, -3.9f, 0f)
            };

            int placed = 0;
            int start = Random.Range(0, cornerSpots.Length);
            for (int i = 0; i < cornerSpots.Length && placed < count; i++)
            {
                Vector3 spot = center + cornerSpots[(start + i) % cornerSpots.Length];
                spot += new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.25f, 0.25f), 0f);

                GameObject skull = new GameObject($"FloorSkull_{placed + 1}");
                skull.transform.SetParent(rc.transform, false);
                skull.transform.position = spot;

                SpriteRenderer sr = skull.AddComponent<SpriteRenderer>();
                sr.sprite = skullSprite;
                sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
                sr.sortingOrder = 2;
                sr.flipX = Random.value < 0.5f;
                placed++;
            }
        }

        /// <summary>
        /// 8 handcrafted modular blueprints. All solid obstacles stay strictly outside
        /// the 3-tile central cross lanes (|x| <= 2 or |y| <= 2) so navigation is guaranteed softlock-free.
        /// </summary>
        private void BuildRoomBlueprint(RoomController rc, Vector3 center, int blueprint, bool hasNorthDoor)
        {
            switch (blueprint)
            {
                case 0: // Colonnade Hall: twin rows of tall columns + braziers + wooden crates
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    Vector3[] cols =
                    {
                        new Vector3(-5.0f, 3.0f, 0f), new Vector3(-3.0f, 3.0f, 0f),
                        new Vector3(3.0f, 3.0f, 0f),  new Vector3(5.0f, 3.0f, 0f),
                        new Vector3(-5.0f, -3.0f, 0f), new Vector3(-3.0f, -3.0f, 0f),
                        new Vector3(3.0f, -3.0f, 0f),  new Vector3(5.0f, -3.0f, 0f)
                    };
                    for (int i = 0; i < cols.Length; i++) SpawnColumnAt(rc, center + cols[i], true, i % 2 == 0);
                    SpawnBrazierAt(rc, center + new Vector3(-6.2f, 3.8f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(6.2f, -3.8f, 0f));
                    SpawnCrateAt(rc, center + new Vector3(-4.0f, 4.1f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(4.0f, 4.1f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(-4.0f, -4.1f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(4.0f, -4.1f, 0f), false);
                    ScatterCornerSkulls(rc, center, 2);
                    break;
                }
                case 1: // Sunken Chasm Arena: 4 corner/flanking ChasmPits + wide central bridges + explosive barrels
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    SpawnChasmRect(rc, center + new Vector3(-4.8f, 3.5f, 0f), new Vector2(3.0f, 2.0f));
                    SpawnChasmRect(rc, center + new Vector3(4.8f, 3.5f, 0f), new Vector2(3.0f, 2.0f));
                    SpawnChasmRect(rc, center + new Vector3(-4.8f, -3.5f, 0f), new Vector2(3.0f, 2.0f));
                    SpawnChasmRect(rc, center + new Vector3(4.8f, -3.5f, 0f), new Vector2(3.0f, 2.0f));
                    SpawnCrateAt(rc, center + new Vector3(-2.7f, 2.6f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(2.7f, 2.6f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(-2.7f, -2.6f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(2.7f, -2.6f, 0f), true);
                    SpawnBrazierAt(rc, center + new Vector3(-6.6f, 4.5f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(6.6f, -4.5f, 0f));
                    break;
                }
                case 2: // Fortress Bastion: 4 L-shaped stone cover clusters + crates & explosive barrels
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    Vector3[] stoneCover =
                    {
                        new Vector3(-3.2f, 2.8f, 0f), new Vector3(-4.2f, 2.8f, 0f), new Vector3(-3.2f, 3.8f, 0f),
                        new Vector3(3.2f, 2.8f, 0f),  new Vector3(4.2f, 2.8f, 0f),  new Vector3(3.2f, 3.8f, 0f),
                        new Vector3(-3.2f, -2.8f, 0f), new Vector3(-4.2f, -2.8f, 0f), new Vector3(-3.2f, -3.8f, 0f),
                        new Vector3(3.2f, -2.8f, 0f),  new Vector3(4.2f, -2.8f, 0f),  new Vector3(3.2f, -3.8f, 0f)
                    };
                    for (int i = 0; i < stoneCover.Length; i++) SpawnColumnAt(rc, center + stoneCover[i], false, i % 3 == 0);
                    SpawnCrateAt(rc, center + new Vector3(-4.8f, 3.9f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(4.8f, -3.9f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(4.6f, 3.8f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(-4.6f, -3.8f, 0f), true);
                    SpawnBrazierAt(rc, center + new Vector3(-6.0f, 4.2f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(6.0f, -4.2f, 0f));
                    break;
                }
                case 3: // Spike Gauntlet: patterned FloorSpikeTrap lanes + side columns + glowing wall fountains
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, true, false);
                    Vector3[] sideCols =
                    {
                        new Vector3(-5.2f, 3.0f, 0f), new Vector3(5.2f, 3.0f, 0f),
                        new Vector3(-5.2f, -3.0f, 0f), new Vector3(5.2f, -3.0f, 0f)
                    };
                    for (int i = 0; i < sideCols.Length; i++) SpawnColumnAt(rc, center + sideCols[i], true, true);
                    Vector3[] traps =
                    {
                        new Vector3(-2.6f, 1.4f, 0f), new Vector3(2.6f, 1.4f, 0f),
                        new Vector3(-2.6f, -1.4f, 0f), new Vector3(2.6f, -1.4f, 0f),
                        new Vector3(-1.4f, 0f, 0f), new Vector3(1.4f, 0f, 0f)
                    };
                    for (int i = 0; i < traps.Length; i++)
                    {
                        FloorSpikeTrap trap = FloorSpikeTrap.Create(center + traps[i], spikeFrames, litSpriteMaterial, rc.transform, i * 0.45f);
                        rc.RegisterTrap(trap);
                    }
                    SpawnCrateAt(rc, center + new Vector3(-6.2f, 3.8f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(6.2f, -3.8f, 0f), false);
                    break;
                }
                case 4: // Alcove Sanctum: indented corner stone pillars creating shadow pockets + braziers + explosive barrels
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    Vector3[] alcoves =
                    {
                        new Vector3(-5.5f, 3.5f, 0f), new Vector3(-3.8f, 3.5f, 0f),
                        new Vector3(5.5f, 3.5f, 0f),  new Vector3(3.8f, 3.5f, 0f),
                        new Vector3(-5.5f, -3.5f, 0f), new Vector3(-3.8f, -3.5f, 0f),
                        new Vector3(5.5f, -3.5f, 0f),  new Vector3(3.8f, -3.5f, 0f)
                    };
                    for (int i = 0; i < alcoves.Length; i++) SpawnColumnAt(rc, center + alcoves[i], false, i % 2 == 0);
                    SpawnBrazierAt(rc, center + new Vector3(-4.65f, 2.7f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(4.65f, -2.7f, 0f));
                    SpawnCrateAt(rc, center + new Vector3(4.65f, 2.7f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(-4.65f, -2.7f, 0f), true);
                    ScatterCornerSkulls(rc, center, 3);
                    break;
                }
                case 5: // Crossroads Chamber: center-offset 4 tall columns + outer destructible crate clusters + traps
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, false, false);
                    Vector3[] quadCols =
                    {
                        new Vector3(-3.2f, 2.8f, 0f), new Vector3(3.2f, 2.8f, 0f),
                        new Vector3(-3.2f, -2.8f, 0f), new Vector3(3.2f, -2.8f, 0f)
                    };
                    for (int i = 0; i < quadCols.Length; i++) SpawnColumnAt(rc, center + quadCols[i], true, true);
                    SpawnCrateAt(rc, center + new Vector3(-5.8f, 3.5f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(-5.8f, 2.6f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(5.8f, -3.5f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(5.8f, -2.6f, 0f), false);
                    SpawnCrateAt(rc, center + new Vector3(5.8f, 3.2f, 0f), true);
                    Vector3[] traps =
                    {
                        new Vector3(-1.5f, 1.5f, 0f), new Vector3(1.5f, -1.5f, 0f),
                        new Vector3(1.5f, 1.5f, 0f), new Vector3(-1.5f, -1.5f, 0f)
                    };
                    for (int i = 0; i < traps.Length; i++)
                    {
                        FloorSpikeTrap trap = FloorSpikeTrap.Create(center + traps[i], spikeFrames, litSpriteMaterial, rc.transform, i * 0.5f);
                        rc.RegisterTrap(trap);
                    }
                    SpawnBrazierAt(rc, center + new Vector3(-5.5f, -3.6f, 0f));
                    break;
                }
                case 6: // Ritual Crypt: skulls, twin braziers, asymmetric cover pillars + explosive barrels
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, true, true);
                    Vector3[] pillars =
                    {
                        new Vector3(-4.6f, 3.2f, 0f), new Vector3(3.6f, 3.0f, 0f),
                        new Vector3(-3.4f, -3.0f, 0f), new Vector3(4.8f, -3.2f, 0f)
                    };
                    for (int i = 0; i < pillars.Length; i++) SpawnColumnAt(rc, center + pillars[i], i % 2 == 0, true);
                    SpawnBrazierAt(rc, center + new Vector3(-5.6f, 3.6f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(5.6f, 3.6f, 0f));
                    SpawnCrateAt(rc, center + new Vector3(-5.2f, -3.5f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(3.4f, -2.8f, 0f), true);
                    SpawnCrateAt(rc, center + new Vector3(5.4f, 2.7f, 0f), true);
                    ScatterCornerSkulls(rc, center, 4);
                    break;
                }
                default: // 7: Boss Cathedral (Floor 3 Exit): 4 tall shadow columns, red banners, twin red fountains, 4 unlit braziers
                {
                    DecorateNorthWall(rc, center, hasNorthDoor, true, true);
                    Vector3[] bossCols =
                    {
                        new Vector3(-4.4f, 2.9f, 0f), new Vector3(4.4f, 2.9f, 0f),
                        new Vector3(-4.4f, -2.9f, 0f), new Vector3(4.4f, -2.9f, 0f)
                    };
                    for (int i = 0; i < bossCols.Length; i++) SpawnColumnAt(rc, center + bossCols[i], true, true);
                    SpawnBrazierAt(rc, center + new Vector3(-6.0f, 3.8f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(6.0f, 3.8f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(-6.0f, -3.8f, 0f));
                    SpawnBrazierAt(rc, center + new Vector3(6.0f, -3.8f, 0f));
                    ScatterCornerSkulls(rc, center, 4);
                    break;
                }
            }
        }

        private static void RegisterPillarShadow(RoomController room, BoxCollider2D footprint)
        {
            // A caster on the renderer takes the full sprite bounds. The tall cap can then
            // surround the player's light even while the player is outside the collider.
            var shadow = new GameObject("PillarShadow");
            shadow.transform.SetParent(footprint.transform, false);
            shadow.transform.localPosition = footprint.offset;

            // Without a renderer URP initializes a unit square in Awake. Scale it afterwards.
            var caster = shadow.AddComponent<ShadowCaster2D>();
            shadow.transform.localScale = new Vector3(footprint.size.x, footprint.size.y, 1f);
            caster.castsShadows = true;
            caster.selfShadows = false;
            room.RegisterShadowCaster(caster);
        }

        private void SpawnColumnAt(RoomController rc, Vector3 pos, bool useTallColumn, bool castShadow)
        {
            GameObject pillar = new GameObject(useTallColumn ? "Column" : "StonePillar");
            pillar.transform.SetParent(rc.transform, false);
            pillar.transform.position = pos;

            SpriteRenderer sr = pillar.AddComponent<SpriteRenderer>();
            Sprite chosen = useTallColumn && columnSprite != null
                ? columnSprite
                : (pillarSprite != null ? pillarSprite : wallSprite);
            sr.sprite = _biome?.column ?? chosen;
            sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;

            BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.92f, 0.92f);

            if (castShadow)
            {
                RegisterPillarShadow(rc, col);
            }

            BlobShadow.Attach(pillar.transform, shadowBlobSprite, new Vector3(0f, -0.45f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
        }

        private void SpawnChasmRect(RoomController rc, Vector3 centerPos, Vector2 size)
        {
            GameObject pit = new GameObject("ChasmPit");
            pit.transform.SetParent(rc.transform, false);
            pit.transform.position = centerPos;

            SpriteRenderer sr = pit.AddComponent<SpriteRenderer>();
            sr.sprite = _biome?.chasm ?? chasmSprite;
            sr.material = unlitSpriteMaterial != null ? unlitSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.color = Color.white;
            sr.sortingOrder = 1;

            BoxCollider2D col = pit.AddComponent<BoxCollider2D>();
            col.size = size;

            pit.AddComponent<ChasmPit>();
        }

        private void SpawnCrateAt(RoomController rc, Vector3 pos, bool explosiveBarrel)
        {
            Sprite sprite = explosiveBarrel
                ? explosiveBarrelSprite
                : crateSprite;
            DestructibleCrate crate = DestructibleCrate.Create(
                pos,
                sprite,
                explosiveBarrel,
                litSpriteMaterial,
                energyOrbSprite,
                coinFrames,
                rc.transform);
            if (crate != null)
            {
                BlobShadow.Attach(crate.transform, shadowBlobSprite, new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3);
            }
        }

        private void SpawnBrazierAt(RoomController rc, Vector3 pos)
        {
            GameObject go = new GameObject("Brazier");
            go.transform.SetParent(rc.transform, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;
            if (brazierOffSprite != null)
            {
                sr.sprite = brazierOffSprite;
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.45f, 0.35f, 0.28f, 1f);
            }

            LightableBrazier brazier = go.AddComponent<LightableBrazier>();
            brazier.offSprite = brazierOffSprite;
            brazier.onFrames = brazierOnFrames;
            BlobShadow.Attach(go.transform, shadowBlobSprite, new Vector3(0f, -0.36f, 0f), new Vector3(0.95f, 0.55f, 1f), -3);
            rc.RegisterBrazier(brazier);
        }

        private void SpawnBonfire(RoomController rc, Vector3 pos)
        {
            GameObject go = new GameObject("Bonfire");
            go.transform.SetParent(rc.transform, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;
            if (bonfireFrames != null && bonfireFrames.Length > 0)
            {
                sr.sprite = bonfireFrames[0];
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(1f, 0.55f, 0.15f);
            }

            if (bonfireFrames != null && bonfireFrames.Length > 1)
            {
                SimpleSpriteAnimator anim = go.AddComponent<SimpleSpriteAnimator>();
                anim.idleFrames = bonfireFrames;
                anim.runFrames = bonfireFrames;
                anim.fps = 8f;
            }

            Light2D fireLight = go.AddComponent<Light2D>();
            fireLight.lightType = Light2D.LightType.Point;
            fireLight.color = new Color(1f, 0.58f, 0.22f);
            fireLight.intensity = 2.0f;
            fireLight.pointLightInnerRadius = 0.6f;
            fireLight.pointLightOuterRadius = 4.5f;
            fireLight.falloffIntensity = 0.58f;
            fireLight.shadowsEnabled = false;

            BlobShadow.Attach(go.transform, shadowBlobSprite, new Vector3(0f, -0.34f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
            ParticleSystem bonfireEmbers = DungeonAtmosphere.AttachEmbers(go.transform, new Color(1f, 0.58f, 0.22f), 7f);
            rc.RegisterEmberSystem(bonfireEmbers);
            rc.RegisterPropLight(fireLight);
        }

        private void SpawnPillarsPattern(RoomController rc, Vector3 center, int pattern)
        {
            Vector3[] offsets;
            switch (pattern)
            {
                case 0:
                    offsets = new[]
                    {
                        new Vector3(-3.5f, 2.2f, 0f),
                        new Vector3(3.5f, 2.2f, 0f),
                        new Vector3(-3.5f, -2.2f, 0f),
                        new Vector3(3.5f, -2.2f, 0f)
                    };
                    break;
                case 1:
                    offsets = new[]
                    {
                        new Vector3(-3.8f, 0f, 0f),
                        new Vector3(3.8f, 0f, 0f)
                    };
                    break;
                case 2:
                    offsets = new[]
                    {
                        new Vector3(-2.5f, 2.4f, 0f),
                        new Vector3(2.5f, -2.4f, 0f)
                    };
                    break;
                default:
                    offsets = new[]
                    {
                        new Vector3(-4.2f, 2.5f, 0f),
                        new Vector3(4.2f, 2.5f, 0f),
                        new Vector3(0f, -2.4f, 0f)
                    };
                    break;
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject pillar = new GameObject($"Pillar_{i + 1}");
                pillar.transform.SetParent(rc.transform, false);
                pillar.transform.position = center + offsets[i];

                SpriteRenderer sr = pillar.AddComponent<SpriteRenderer>();
                sr.sprite = _biome?.column ?? pillarSprite ?? wallSprite;
                sr.material = litSpriteMaterial;
                sr.sortingOrder = 4;

                BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.95f, 0.95f);

                RegisterPillarShadow(rc, col);
                BlobShadow.Attach(pillar.transform, shadowBlobSprite, new Vector3(0f, -0.45f, 0f), new Vector3(1.15f, 0.65f, 1f), -3);
            }
        }

        private void SpawnSpikeTraps(RoomController rc, Vector3 center, int pattern)
        {
            Vector3[] trapOffsets = (pattern % 2 == 0)
                ? new[]
                {
                    new Vector3(-1.5f, 0.5f, 0f),
                    new Vector3(1.5f, -0.5f, 0f)
                }
                : new[]
                {
                    new Vector3(0f, 1.8f, 0f),
                    new Vector3(0f, -1.8f, 0f),
                    new Vector3(-2.0f, 0f, 0f)
                };

            for (int i = 0; i < trapOffsets.Length; i++)
            {
                FloorSpikeTrap trap = FloorSpikeTrap.Create(
                    center + trapOffsets[i],
                    spikeFrames,
                    litSpriteMaterial,
                    rc.transform,
                    i * 0.45f);
                rc.RegisterTrap(trap);
            }
        }

        private void SpawnBraziers(RoomController rc, Vector3 center)
        {
            Vector3[] offsets =
            {
                new Vector3(-5.5f, 3.4f, 0f),
                new Vector3(5.5f, -3.4f, 0f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject go = new GameObject($"Brazier_{i + 1}");
                go.transform.SetParent(rc.transform, false);
                go.transform.position = center + offsets[i];

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
                sr.sortingOrder = 5;
                if (brazierOffSprite != null)
                {
                    sr.sprite = brazierOffSprite;
                }
                else
                {
                    sr.sprite = RuntimeVisuals.GetCircleSprite();
                    sr.color = new Color(0.45f, 0.35f, 0.28f, 1f);
                }

                LightableBrazier brazier = go.AddComponent<LightableBrazier>();
                brazier.offSprite = brazierOffSprite;
                brazier.onFrames = brazierOnFrames;
                rc.RegisterBrazier(brazier);
            }
        }

        public EnemyAI SpawnEnemy(EnemyArchetype archetype, Vector3 position, int floorNumber, Transform parent, bool useImpVariant = false)
        {
            if (archetype == EnemyArchetype.MeleeGoblin && useImpVariant)
            {
                archetype = EnemyArchetype.VolatileImp;
            }

            string enemyName;
            switch (archetype)
            {
                case EnemyArchetype.VolatileImp: enemyName = "VolatileImp"; break;
                case EnemyArchetype.RangedNecromancer: enemyName = "Necromancer"; break;
                case EnemyArchetype.LaserShaman: enemyName = "LaserShaman"; break;
                case EnemyArchetype.ShadowMimic: enemyName = "ShadowMimic"; break;
                case EnemyArchetype.MeleeGoblin:
                default: enemyName = "Goblin"; break;
            }

            GameObject enemy = new GameObject(enemyName);
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = position;

            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            sr.material = litSpriteMaterial;
            sr.sortingOrder = 9;

            Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = enemy.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.offset = new Vector2(0f, -0.15f);

            SimpleSpriteAnimator anim = enemy.AddComponent<SimpleSpriteAnimator>();
            Sprite[] idle = null;
            Sprite[] run = null;
            float animFps = 8f;

            switch (archetype)
            {
                case EnemyArchetype.MeleeGoblin:
                    idle = goblinIdleFrames;
                    run = goblinRunFrames;
                    animFps = 8f;
                    break;
                case EnemyArchetype.VolatileImp:
                    idle = (impIdleFrames != null && impIdleFrames.Length > 0) ? impIdleFrames : goblinIdleFrames;
                    run = (impRunFrames != null && impRunFrames.Length > 0) ? impRunFrames : idle;
                    animFps = 9f;
                    break;
                case EnemyArchetype.RangedNecromancer:
                    idle = necroFrames;
                    run = necroFrames;
                    animFps = 7f;
                    break;
                case EnemyArchetype.LaserShaman:
                    idle = (shamanFrames != null && shamanFrames.Length > 0) ? shamanFrames : necroFrames;
                    run = idle;
                    animFps = 7f;
                    break;
                case EnemyArchetype.ShadowMimic:
                    idle = (mimicFrames != null && mimicFrames.Length > 0) ? mimicFrames : necroFrames;
                    run = idle;
                    animFps = 6f;
                    break;
            }

            if (idle != null && idle.Length > 0) sr.sprite = idle[0];
            anim.idleFrames = idle;
            anim.runFrames = (run != null && run.Length > 0) ? run : idle;
            anim.fps = animFps;

            GameObject eyesObj = new GameObject("TelegraphEyes");
            eyesObj.transform.SetParent(enemy.transform, false);
            eyesObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            SpriteRenderer eyesSr = eyesObj.AddComponent<SpriteRenderer>();
            if (enemyEyesSprite != null)
            {
                eyesObj.transform.localScale = Vector3.one * 0.85f;
                eyesSr.sprite = enemyEyesSprite;
                eyesSr.color = new Color(1.6f, 1.6f, 1.6f, 1f);
            }
            else
            {
                eyesObj.transform.localScale = new Vector3(0.22f, 0.1f, 1f);
                eyesSr.sprite = RuntimeVisuals.GetCircleSprite();
                eyesSr.color = new Color(1f, 0.12f, 0.18f) * 3f;
            }
            eyesSr.material = unlitSpriteMaterial != null ? unlitSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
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
            int bonusHp = (floorNumber - 1) * 3;
            switch (archetype)
            {
                case EnemyArchetype.MeleeGoblin:
                    ai.InitializeStats(10 + bonusHp, 3.1f + (floorNumber - 1) * 0.2f, 1.5f);
                    break;
                case EnemyArchetype.VolatileImp:
                    ai.InitializeStats(8 + bonusHp, 3.6f + (floorNumber - 1) * 0.15f, 1.4f);
                    break;
                case EnemyArchetype.RangedNecromancer:
                    ai.InitializeStats(12 + bonusHp, 2.15f, Mathf.Max(1.6f, 2.3f - (floorNumber - 1) * 0.2f));
                    break;
                case EnemyArchetype.LaserShaman:
                    ai.InitializeStats(13 + bonusHp, 2.0f, Mathf.Max(1.8f, 2.5f - (floorNumber - 1) * 0.15f));
                    break;
                case EnemyArchetype.ShadowMimic:
                    ai.InitializeStats(16 + bonusHp, 1.6f, 2.6f);
                    break;
            }

            ai.telegraphEyesRenderer = eyesSr;
            ai.telegraphLight = eyesLight;
            ai.enemyBulletSprite = enemyBulletSprite;
            ai.energyOrbSprite = energyOrbSprite;
            ai.coinFrames = coinFrames;
            ai.healthPotionSprite = healthPotionSprite;

            BlobShadow.Attach(enemy.transform, shadowBlobSprite, new Vector3(0f, -0.38f, 0f), new Vector3(0.95f, 0.55f, 1f), -3);

            return ai;
        }

        public BossVoidWarden SpawnBoss(Vector3 position, Bounds arenaBounds, Transform parent)
        {
            BossKind kind = CurrentFloor >= maxFloors ? BossKind.VoidWarden :
                CurrentFloor == 1 ? BossKind.CursedKnight : BossKind.ElderGuardian;
            Sprite[] bossFrames = kind == BossKind.CursedKnight ? knightFrames :
                kind == BossKind.ElderGuardian ? guardianFrames : this.bossFrames;
            GameObject bossObj = new GameObject("Boss_" + kind);
            bossObj.transform.SetParent(parent, false);
            bossObj.transform.position = position;

            SpriteRenderer sr = bossObj.AddComponent<SpriteRenderer>();
            sr.material = litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 10;
            if (bossFrames != null && bossFrames.Length > 0 && bossFrames[0] != null)
            {
                sr.sprite = bossFrames[0];
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.65f, 0.18f, 0.9f, 1f);
                bossObj.transform.localScale = Vector3.one * 1.4f;
            }

            Rigidbody2D rb = bossObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = bossObj.AddComponent<CircleCollider2D>();
            col.radius = 0.65f;

            if (kind == BossKind.VoidWarden && bossFrames != null && bossFrames.Length > 0)
            {
                SimpleSpriteAnimator anim = bossObj.AddComponent<SimpleSpriteAnimator>();
                anim.idleFrames = bossFrames;
                anim.runFrames = bossFrames;
                anim.fps = 7f;
            }

            if (kind == BossKind.VoidWarden && bossEyesSprite != null)
            {
                GameObject eyesObj = new GameObject("BossEyes");
                eyesObj.transform.SetParent(bossObj.transform, false);
                eyesObj.transform.localPosition = new Vector3(0f, 0.14f, 0f);

                SpriteRenderer eyesSr = eyesObj.AddComponent<SpriteRenderer>();
                eyesSr.sprite = bossEyesSprite;
                eyesSr.material = unlitSpriteMaterial != null ? unlitSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
                eyesSr.color = new Color(1.6f, 1.6f, 1.6f, 1f);
                eyesSr.sortingOrder = 15;
            }

            BossVoidWarden boss = bossObj.AddComponent<BossVoidWarden>();
            boss.arenaBounds = arenaBounds;
            boss.Configure(kind, bossFrames, _biome?.lamp, _biome?.canopy);
            boss.enemyBulletSprite = enemyBulletSprite;
            boss.coinFrames = coinFrames;
            boss.healthPotionSprite = healthPotionSprite;
            boss.impIdleFrames = impIdleFrames;
            boss.impRunFrames = impRunFrames;
            boss.eyesSprite = bossEyesSprite != null ? bossEyesSprite : enemyEyesSprite;
            boss.energyOrbSprite = energyOrbSprite;
            boss.litSpriteMaterial = litSpriteMaterial;
            boss.unlitSpriteMaterial = unlitSpriteMaterial;
            BlobShadow.Attach(bossObj.transform, shadowBlobSprite, new Vector3(0f, -0.68f, 0f), new Vector3(1.85f, 1.0f, 1f), -3);
            return boss;
        }

        private void UpdateRoomActivation()
        {
            Vector2Int currentCoord = CurrentRoom != null ? CurrentRoom.GridCoord : Vector2Int.zero;
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomController room = _rooms[i];
                if (room == null) continue;

                int manhattan = Mathf.Abs(room.GridCoord.x - currentCoord.x) + Mathf.Abs(room.GridCoord.y - currentCoord.y);
                room.SetRoomActive(manhattan <= 1);
            }
        }

        private static Vector3 GridToWorldCenter(Vector2Int coord)
        {
            return new Vector3(coord.x * RoomPitchX, coord.y * RoomPitchY, 0f);
        }

        private static DungeonDir DeltaToDir(Vector2Int delta)
        {
            if (delta.y > 0) return DungeonDir.North;
            if (delta.x > 0) return DungeonDir.East;
            if (delta.y < 0) return DungeonDir.South;
            return DungeonDir.West;
        }

        private static Vector3 GetDoorPosition(Vector2Int coord, DungeonDir dir)
        {
            float cx = coord.x * RoomPitchX;
            float cy = coord.y * RoomPitchY;
            float halfW = RoomInteriorWidth * 0.5f;  // 8
            float halfH = RoomInteriorHeight * 0.5f; // 6

            switch (dir)
            {
                case DungeonDir.North: return new Vector3(cx + 0.5f, cy + halfH + 0.5f, 0f);
                case DungeonDir.South: return new Vector3(cx + 0.5f, cy - halfH - 0.5f, 0f);
                case DungeonDir.East:  return new Vector3(cx + halfW + 0.5f, cy + 0.5f, 0f);
                case DungeonDir.West:  return new Vector3(cx - halfW - 0.5f, cy + 0.5f, 0f);
                default: return new Vector3(cx, cy, 0f);
            }
        }
    }
}
