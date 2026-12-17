using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class RoomController : MonoBehaviour
    {
        public Vector2Int GridCoord { get; private set; }
        public RoomType Type { get; private set; }
        public Bounds InteriorBounds { get; private set; }
        public Bounds VisualBounds { get; private set; }
        public bool IsVisited { get; private set; }
        public bool IsCleared { get; private set; }
        public bool IsActive { get; private set; } = true;

        private readonly List<DungeonDoor> _doors = new List<DungeonDoor>();
        private readonly List<ShadowCaster2D> _shadowCasters = new List<ShadowCaster2D>();
        private readonly List<Light2D> _propLights = new List<Light2D>();
        private readonly List<FloorSpikeTrap> _traps = new List<FloorSpikeTrap>();
        private readonly List<LightableBrazier> _braziers = new List<LightableBrazier>();
        private readonly List<EnemyAI> _activeEnemies = new List<EnemyAI>();
        private readonly List<ParticleSystem> _emberSystems = new List<ParticleSystem>();
        private readonly HashSet<LightableBrazier> _braziersWithEmbers = new HashSet<LightableBrazier>();

        private FloorPortal _portal;
        private BossVoidWarden _activeBoss;
        private int _floorNumber = 1;
        private bool _encounterStarted;
        private int _currentWave;
        private int _totalWaves;
        private int _aliveInWave;
        private bool _challengeActive;
        private int _challengeAliveCount;
        private System.Action _challengeOnCleared;
        private bool _mimicLocked;
        private bool _spawningWave;
        private float _watchdogTimer;

        public bool IsDoorsLocked => ((_encounterStarted && !IsCleared) || _challengeActive || _mimicLocked);

        public void Initialize(Vector2Int gridCoord, RoomType type, Vector3 worldCenter, int interiorW, int interiorH, int floorNumber)
        {
            GridCoord = gridCoord;
            Type = type;
            _floorNumber = floorNumber;

            Vector3 visualSize = new Vector3(interiorW, interiorH, 10f);
            VisualBounds = new Bounds(worldCenter, visualSize);

            // Inset by 0.65f per side from walls so rooms reveal & engage promptly upon entry
            Vector3 interiorSize = new Vector3(Mathf.Max(2f, interiorW - 1.3f), Mathf.Max(2f, interiorH - 1.3f), 10f);
            InteriorBounds = new Bounds(worldCenter, interiorSize);

            IsCleared = (type != RoomType.Combat && type != RoomType.Exit);
        }

        public void RegisterDoor(DungeonDoor door)
        {
            if (door != null && !_doors.Contains(door)) _doors.Add(door);
        }

        public void RegisterShadowCaster(ShadowCaster2D caster)
        {
            if (caster != null && !_shadowCasters.Contains(caster)) _shadowCasters.Add(caster);
        }

        public void RegisterPropLight(Light2D light2D)
        {
            if (light2D != null && !_propLights.Contains(light2D)) _propLights.Add(light2D);
        }

        public void RegisterTrap(FloorSpikeTrap trap)
        {
            if (trap != null && !_traps.Contains(trap)) _traps.Add(trap);
        }

        public bool InBrazierLight(Vector2 point)
        {
            foreach (var brazier in _braziers)
                if (brazier != null && brazier.Illuminates(point)) return true;
            return false;
        }

        public void RegisterBrazier(LightableBrazier brazier)
        {
            if (brazier != null && !_braziers.Contains(brazier)) _braziers.Add(brazier);
        }

        public void RegisterPortal(FloorPortal portal)
        {
            _portal = portal;
        }

        public void RegisterEmberSystem(ParticleSystem ps)
        {
            if (ps != null && !_emberSystems.Contains(ps)) _emberSystems.Add(ps);
        }

        private void Update()
        {
            if (!IsActive) return;

            for (int i = 0; i < _braziers.Count; i++)
            {
                LightableBrazier brazier = _braziers[i];
                if (brazier != null && brazier.IsLit && !_braziersWithEmbers.Contains(brazier))
                {
                    _braziersWithEmbers.Add(brazier);
                    ParticleSystem embers = DungeonAtmosphere.AttachEmbers(brazier.transform, new Color(1f, 0.62f, 0.22f), 5f);
                    RegisterEmberSystem(embers);
                }
            }

            // Softlock Watchdog: every 1s verify active enemies stay in-bounds and prune vanished refs
            if ((_encounterStarted && !IsCleared && _activeBoss == null) || _challengeActive)
            {
                _watchdogTimer += Time.deltaTime;
                if (_watchdogTimer >= 1.0f)
                {
                    _watchdogTimer = 0f;
                    RunRoomWatchdog();
                }
            }
        }

        private void RunRoomWatchdog()
        {
            if (_spawningWave) return;

            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyAI e = _activeEnemies[i];
                if (e == null || !e.gameObject.activeInHierarchy)
                {
                    _activeEnemies.RemoveAt(i);
                    continue;
                }

                // Clamp any enemy that somehow got pushed outside room bounds back inside safely
                Vector3 pos = e.transform.position;
                if (!VisualBounds.Contains(pos))
                {
                    e.transform.position = new Vector3(
                        Mathf.Clamp(pos.x, InteriorBounds.min.x + 0.5f, InteriorBounds.max.x - 0.5f),
                        Mathf.Clamp(pos.y, InteriorBounds.min.y + 0.5f, InteriorBounds.max.y - 0.5f),
                        0f);
                }
            }

            if (_challengeActive && _activeEnemies.Count == 0 && _challengeAliveCount > 0)
            {
                _challengeAliveCount = 0;
                FinishChallengeAmbush();
            }
            else if (_encounterStarted && !IsCleared && _activeBoss == null && _activeEnemies.Count == 0 && _aliveInWave > 0)
            {
                _aliveInWave = 0;
                if (_currentWave < _totalWaves)
                {
                    StartCoroutine(SpawnNextWaveRoutine());
                }
                else
                {
                    CompleteRoom();
                }
            }
        }

        public void StartMimicLock()
        {
            _mimicLocked = true;
            SetDoorsLocked(true);
        }

        public void EndMimicLock()
        {
            _mimicLocked = false;
            SetDoorsLocked(false);
        }

        public void SetRoomActive(bool active)
        {
            if (IsActive == active) return;
            IsActive = active;

            for (int i = 0; i < _shadowCasters.Count; i++)
            {
                if (_shadowCasters[i] != null) _shadowCasters[i].enabled = active;
            }

            for (int i = 0; i < _propLights.Count; i++)
            {
                if (_propLights[i] != null) _propLights[i].enabled = active;
            }

            for (int i = 0; i < _doors.Count; i++)
            {
                if (_doors[i] != null) _doors[i].SetRoomActive(active);
            }

            for (int i = 0; i < _traps.Count; i++)
            {
                if (_traps[i] != null) _traps[i].SetRoomActive(active);
            }

            for (int i = 0; i < _braziers.Count; i++)
            {
                if (_braziers[i] != null) _braziers[i].SetRoomActive(active);
            }

            if (_portal != null)
            {
                _portal.SetRoomActive(active);
            }

            for (int i = 0; i < _emberSystems.Count; i++)
            {
                if (_emberSystems[i] != null)
                {
                    _emberSystems[i].gameObject.SetActive(active);
                }
            }
        }

        public void OnPlayerEntered()
        {
            if (!IsVisited)
            {
                IsVisited = true;
            }

            if ((Type == RoomType.Combat || Type == RoomType.Exit) && !IsCleared && !_encounterStarted)
            {
                _encounterStarted = true;
                SetDoorsLocked(true);

                if (Type == RoomType.Exit)
                {
                    StartCoroutine(SpawnBossRoutine());
                }
                else
                {
                    _totalWaves = _floorNumber >= 2 ? 2 : 1;
                    _currentWave = 0;
                    StartCoroutine(SpawnNextWaveRoutine());
                }
            }
        }

        public void StartChallengeAmbush(System.Action onCleared)
        {
            if (_challengeActive) return;

            _challengeActive = true;
            _challengeOnCleared = onCleared;
            SetDoorsLocked(true);

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ApplyLanternShrink(0.6f, 4.0f);
            }

            StartCoroutine(SpawnChallengeAmbushRoutine());
        }

        private IEnumerator SpawnChallengeAmbushRoutine()
        {
            _spawningWave = true;
            int count = Random.Range(4, 6);
            List<Vector3> spawnPositions = PickSpawnPositions(count);

            Color telegraphColor = new Color(1f, 0.32f, 0.16f);
            for (int i = 0; i < spawnPositions.Count; i++)
            {
                LightFlash.Spawn(spawnPositions[i], telegraphColor, 2.5f, 2.2f, 0.48f, false, RuntimeVisuals.GetCircleSprite(), 0.45f);
            }

            yield return new WaitForSeconds(0.45f);
            _spawningWave = false;

            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen == null || !this || !gameObject.activeInHierarchy)
            {
                FinishChallengeAmbush();
                yield break;
            }

            _challengeAliveCount = 0;
            for (int i = 0; i < spawnPositions.Count; i++)
            {
                EnemyArchetype archetype = PickArchetypeForFloor(i, count);
                EnemyAI enemy = gen.SpawnEnemy(archetype, spawnPositions[i], _floorNumber, transform);
                if (enemy != null)
                {
                    enemy.OnDied += HandleChallengeEnemyDied;
                    _activeEnemies.Add(enemy);
                    _challengeAliveCount++;
                }
            }

            if (_challengeAliveCount == 0)
            {
                FinishChallengeAmbush();
            }
        }

        private void HandleChallengeEnemyDied(EnemyAI enemy)
        {
            if (enemy != null)
            {
                enemy.OnDied -= HandleChallengeEnemyDied;
                _activeEnemies.Remove(enemy);
            }

            if (!_challengeActive) return;

            _challengeAliveCount = Mathf.Max(0, _challengeAliveCount - 1);
            if (_challengeAliveCount <= 0)
            {
                FinishChallengeAmbush();
            }
        }

        private void FinishChallengeAmbush()
        {
            if (!_challengeActive) return;
            _challengeActive = false;
            SetDoorsLocked(false);

            LightFlash.Spawn(transform.position, new Color(0.25f, 0.95f, 1f), 2.8f, 7.8f, 0.55f, true);

            System.Action callback = _challengeOnCleared;
            _challengeOnCleared = null;
            callback?.Invoke();
        }

        private void SetDoorsLocked(bool locked)
        {
            if (_doors.Count > 0)
            {
                AudioManager.PlaySfx(locked ? SfxId.DoorLock : SfxId.DoorUnlock);
            }

            for (int i = 0; i < _doors.Count; i++)
            {
                if (_doors[i] != null)
                {
                    _doors[i].SetLocked(locked);
                }
            }
        }

        private IEnumerator SpawnBossRoutine()
        {
            AudioManager.PlayMusic(MusicTrack.Boss);


            Vector3 spawnPos = transform.position;
            LightFlash.Spawn(spawnPos, new Color(0.75f, 0.14f, 1f), 4.0f, 6.2f, 0.65f, false, RuntimeVisuals.GetCircleSprite(), 0.7f);
            yield return new WaitForSeconds(0.55f);

            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen == null || !this || !gameObject.activeInHierarchy) yield break;

            _activeBoss = gen.SpawnBoss(spawnPos, InteriorBounds, transform);
            if (_activeBoss != null)
            {
                _activeBoss.OnBossDied += HandleBossDied;
                TestRoomHUD.ShowToast(_activeBoss.Kind == BossKind.VoidWarden ?
                    Loc.Get("toast.boss_awakens") : _activeBoss.Title, 2.8f);
            }
            else
            {
                CompleteRoom();
            }
        }

        private void HandleBossDied()
        {
            bool final = _activeBoss.Kind == BossKind.VoidWarden;
            string message = final ? Loc.Get("toast.boss_vanquished") : _activeBoss.Title + Loc.Get("toast.floor_win");
            if (_activeBoss != null)
            {
                _activeBoss.OnBossDied -= HandleBossDied;
                _activeBoss = null;
            }

            AudioManager.PlayMusic(final ? MusicTrack.Hub : MusicTrack.Dungeon);
            TestRoomHUD.ShowToast(message, 3.0f);
            CompleteRoom();
        }

        private IEnumerator SpawnNextWaveRoutine()
        {
            _spawningWave = true;
            _currentWave++;
            int count = GetWaveEnemyCount(_currentWave);
            List<Vector3> spawnPositions = PickSpawnPositions(count);

            // Telegraph spawn points for 0.45s so spawns are fair and readable in the dark
            // The final slot always uses a non-exploding archetype.
            int eliteIndex = Type == RoomType.Combat && _currentWave == _totalWaves
                ? spawnPositions.Count - 1 : -1;
            ElitePower power = eliteIndex >= 0 ? EnemyAI.RollElitePower(_floorNumber) : ElitePower.None;
            for (int i = 0; i < spawnPositions.Count; i++)
            {
                Color telegraphColor = i == eliteIndex ? EnemyAI.EliteColor(power) : new Color(1f, 0.22f, 0.35f);
                LightFlash.Spawn(spawnPositions[i], telegraphColor, 2.3f, 2.1f, 0.48f, false, RuntimeVisuals.GetCircleSprite(), 0.45f);
            }

            yield return new WaitForSeconds(0.45f);
            _spawningWave = false;

            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen == null || !this || !gameObject.activeInHierarchy) yield break;

            _aliveInWave = 0;
            for (int i = 0; i < spawnPositions.Count; i++)
            {
                EnemyArchetype archetype = PickArchetypeForFloor(i, spawnPositions.Count);
                EnemyAI enemy = gen.SpawnEnemy(archetype, spawnPositions[i], _floorNumber, transform);
                if (enemy != null)
                {
                    if (i == eliteIndex)
                    {
                        enemy.Promote(power);
                    }
                    enemy.OnDied += HandleEnemyDied;
                    _activeEnemies.Add(enemy);
                    _aliveInWave++;
                }
            }

            if (_aliveInWave == 0)
            {
                CompleteRoom();
            }
        }

        private EnemyArchetype PickArchetypeForFloor(int index, int count)
        {
            if (_floorNumber <= 1)
            {
                // Floor 1: Goblin, Necromancer, VolatileImp
                if (index % 3 == 2 || (Type == RoomType.Combat && !_challengeActive && index == count - 1))
                {
                    return EnemyArchetype.RangedNecromancer;
                }
                return Random.value < 0.35f ? EnemyArchetype.VolatileImp : EnemyArchetype.MeleeGoblin;
            }

            if (_floorNumber == 2)
            {
                // Floor 2: Goblin, Necromancer, VolatileImp, + LaserShaman
                if (index == count - 1)
                {
                    return EnemyArchetype.LaserShaman;
                }

                float roll = Random.value;
                if (roll < 0.25f) return EnemyArchetype.LaserShaman;
                if (roll < 0.50f) return EnemyArchetype.VolatileImp;
                if (roll < 0.72f) return EnemyArchetype.RangedNecromancer;
                return EnemyArchetype.MeleeGoblin;
            }

            // Floor 3+: All 5 including ShadowMimic
            if (index == count - 1)
            {
                return EnemyArchetype.ShadowMimic;
            }

            float f3Roll = Random.value;
            if (f3Roll < 0.22f) return EnemyArchetype.ShadowMimic;
            if (f3Roll < 0.44f) return EnemyArchetype.LaserShaman;
            if (f3Roll < 0.66f) return EnemyArchetype.VolatileImp;
            if (f3Roll < 0.84f) return EnemyArchetype.RangedNecromancer;
            return EnemyArchetype.MeleeGoblin;
        }

        private int GetWaveEnemyCount(int wave)
        {
            if (Type == RoomType.Exit)
            {
                return Mathf.Clamp(2 + _floorNumber + (wave > 1 ? 1 : 0), 3, 5);
            }
            return Mathf.Clamp(2 + _floorNumber + (wave > 1 ? 1 : 0), 3, 5);
        }

        private List<Vector3> PickSpawnPositions(int count)
        {
            List<Vector3> chosen = new List<Vector3>(count);
            Vector3 center = transform.position;
            Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : center;

            int attempts = 0;
            while (chosen.Count < count && attempts < count * 18)
            {
                attempts++;
                float rx = Random.Range(-5.6f, 5.6f);
                float ry = Random.Range(-3.6f, 3.6f);
                Vector3 candidate = center + new Vector3(rx, ry, 0f);

                if (Vector2.Distance(candidate, playerPos) < 2.9f) continue;

                bool tooCloseToOther = false;
                for (int i = 0; i < chosen.Count; i++)
                {
                    if (Vector2.Distance(candidate, chosen[i]) < 1.5f)
                    {
                        tooCloseToOther = true;
                        break;
                    }
                }
                if (tooCloseToOther) continue;

                if (IsSpawnPointBlocked(candidate, 0.58f)) continue;

                chosen.Add(candidate);
            }

            // Safe fallback positions (checked against pillars & chasms!)
            Vector3[] fallbacks =
            {
                center + new Vector3(0f, 0f, 0f),
                center + new Vector3(-2.0f, 0f, 0f),
                center + new Vector3(2.0f, 0f, 0f),
                center + new Vector3(0f, 2.0f, 0f),
                center + new Vector3(0f, -2.0f, 0f),
                center + new Vector3(-2.2f, 1.8f, 0f),
                center + new Vector3(2.2f, -1.8f, 0f)
            };

            for (int fb = 0; fb < fallbacks.Length && chosen.Count < count; fb++)
            {
                if (!IsSpawnPointBlocked(fallbacks[fb], 0.52f))
                {
                    chosen.Add(fallbacks[fb]);
                }
            }

            while (chosen.Count < count)
            {
                chosen.Add(center);
            }

            return chosen;
        }

        private static bool IsSpawnPointBlocked(Vector3 candidate, float radius)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(candidate, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D h = hits[i];
                if (h == null) continue;
                if (!h.isTrigger || h.GetComponent<ChasmPit>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleEnemyDied(EnemyAI enemy)
        {
            if (enemy != null)
            {
                enemy.OnDied -= HandleEnemyDied;
                _activeEnemies.Remove(enemy);
            }

            if (IsCleared) return;

            _aliveInWave = Mathf.Max(0, _aliveInWave - 1);
            if (_aliveInWave <= 0)
            {
                if (_currentWave < _totalWaves)
                {
                    StartCoroutine(SpawnNextWaveRoutine());
                }
                else
                {
                    CompleteRoom();
                }
            }
        }

        private void CompleteRoom()
        {
            if (IsCleared) return;
            IsCleared = true;
            SetDoorsLocked(false);

            // Golden-cyan room-clear shockwave + audio + VFX
            LightFlash.Spawn(transform.position, new Color(1f, 0.88f, 0.45f), 2.8f, 11.5f, 0.9f, true);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.4f);
            AudioManager.PlaySfx(SfxId.ChestOpen, 0.65f);
            GameHUD.Instance?.ShowRoomClearedBanner();

            // Auto-ignite all braziers in the cleared room for warm visual confirmation
            for (int i = 0; i < _braziers.Count; i++)
            {
                if (_braziers[i] != null)
                {
                    _braziers[i].Ignite();
                }
            }

            // Keep the portal lane free for the guaranteed boss chest.
            DungeonGenerator gen = DungeonGenerator.Instance;
            bool bossReward = Type == RoomType.Exit;
            if (gen != null && (bossReward || (Type == RoomType.Combat && Random.value < 0.30f)))
            {
                Vector3 chestPos = transform.position + (bossReward ? new Vector3(2.2f, 0f) : new Vector3(0f, 0.5f));
                if (!bossReward && PlayerController.Instance != null && Vector2.Distance(chestPos, PlayerController.Instance.transform.position) < 1.15f)
                {
                    Vector2 away = ((Vector2)(chestPos - PlayerController.Instance.transform.position)).normalized;
                    if (away.sqrMagnitude < 0.01f) away = Vector2.up;
                    chestPos = transform.position + (Vector3)(away * 1.35f);
                }
                TreasureChest bonusChest = TreasureChest.Create(chestPos, gen.chestOpenFrames, gen.litSpriteMaterial, transform);
                if (bonusChest != null)
                {
                    BlobShadow.Attach(bonusChest.transform, gen.shadowBlobSprite, new Vector3(0f, -0.34f, 0f), new Vector3(1.05f, 0.6f, 1f), -3);
                    bonusChest.BossReward = bossReward;
                    RegisterPropLight(bonusChest.chestLight);
                }
            }

            MetaProgression.FlushSave();

            if (Type == RoomType.Exit && _portal != null)
            {
                _portal.SetPortalActive(true);
                LightFlash.Spawn(_portal.transform.position, new Color(0.3f, 0.95f, 1f), 3.2f, 5.5f, 0.6f, true, RuntimeVisuals.GetCircleSprite(), 0.55f);
            }
        }

        private void OnDestroy()
        {
            if (_activeBoss != null)
            {
                _activeBoss.OnBossDied -= HandleBossDied;
                _activeBoss = null;
            }

            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                if (_activeEnemies[i] != null)
                {
                    _activeEnemies[i].OnDied -= HandleEnemyDied;
                    _activeEnemies[i].OnDied -= HandleChallengeEnemyDied;
                }
            }
            _activeEnemies.Clear();
            _challengeOnCleared = null;
        }
    }
}
