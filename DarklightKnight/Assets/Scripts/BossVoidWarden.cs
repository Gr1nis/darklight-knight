using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    [RequireComponent(typeof(Rigidbody2D))]
    public partial class BossVoidWarden : MonoBehaviour, IDamageable
    {
        public static BossVoidWarden ActiveBoss { get; private set; }

        [Header("Boss Identity & Stats")]
        public string bossName = "VOID WARDEN";
        public int maxHp = WardenHp;
        public Bounds arenaBounds;

        [Header("Visuals, Minions & Drops")]
        public Sprite enemyBulletSprite;
        public Sprite[] coinFrames;
        public Sprite healthPotionSprite;
        public Sprite[] impIdleFrames;
        public Sprite[] impRunFrames;
        public Sprite eyesSprite;
        public Sprite energyOrbSprite;
        public Material litSpriteMaterial;
        public Material unlitSpriteMaterial;

        public int CurrentHp { get; private set; }
        public bool IsPhase2 => _enteredPhase2 || CurrentHp <= maxHp / 2;
        public Transform Transform => transform;

        public event System.Action OnBossDied;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private SimpleSpriteAnimator _anim;
        private Light2D _auraLight;
        private PlayerController _cachedPlayer;

        private bool _hasTakenDamage;
        private bool _isDead;
        private bool _enteredPhase2;
        private bool _telegraphing;
        private float _hitFlashTimer;
        private float _slowTimer;
        private float _slowMultiplier = 1f;
        private float _lightDevourTimer;
        private float _spiralBaseAngle;
        private float _auraPulsePhase;
        private Vector2 _knockbackVel;
        private Vector3 _baseScale = Vector3.one;

        private void OnEnable()
        {
            ActiveBoss = this;
        }

        private void OnDisable()
        {
            if (ActiveBoss == this)
            {
                ActiveBoss = null;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<SimpleSpriteAnimator>();
            _baseScale = transform.localScale;
            CurrentHp = maxHp;

            EnsureAuraLight();
        }

        private void Start()
        {
            if (!_hasTakenDamage)
            {
                CurrentHp = maxHp;
            }

            if (arenaBounds.size.sqrMagnitude < 0.01f)
            {
                arenaBounds = new Bounds(transform.position, new Vector3(14f, 10f, 0f));
            }

            StartCoroutine(Reinforcements());
            StartCoroutine(Kind == BossKind.VoidWarden ? BossAIRoutine() : FloorRoutine());
        }

        private void Update()
        {
            if (_isDead) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, 1f - Mathf.Exp(-14f * Time.deltaTime));

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f)
                {
                    _slowMultiplier = 1f;
                }
            }

            if (_sr != null)
            {
                if (_hitFlashTimer > 0.06f)
                {
                    _sr.color = Color.white * 2.5f;
                }
                else if (_hitFlashTimer > 0f)
                {
                    _sr.color = new Color(1f, 0.35f, 0.35f, 1f);
                }
                else if (_slowTimer > 0f)
                {
                    _sr.color = new Color(0.55f, 0.9f, 1f, 1f);
                }
                else if (_enteredPhase2)
                {
                    _sr.color = new Color(1f, 0.78f, 0.92f, 1f);
                }
                else
                {
                    _sr.color = Color.white;
                }
            }

            if (_cachedPlayer == null) _cachedPlayer = PlayerController.Instance;
            if (_cachedPlayer != null && !_cachedPlayer.IsDead)
            {
                bool faceLeft = _cachedPlayer.transform.position.x < transform.position.x;
                if (_anim != null)
                {
                    _anim.SetFacingLeft(faceLeft);
                }
                else if (_sr != null)
                {
                    _sr.flipX = faceLeft;
                }
            }

            // Decay subtle knockback
            _rb.linearVelocity = _knockbackVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);

            // Pulse boss aura light
            UpdateAuraLight();

            if (Kind != BossKind.VoidWarden)
            {
                UpdateFloorVisuals();
                return;
            }

            // Phase 2 periodic Light Devour every 8s
            if (_enteredPhase2 && _cachedPlayer != null && !_cachedPlayer.IsDead)
            {
                _lightDevourTimer -= Time.deltaTime;
                if (_lightDevourTimer <= 0f)
                {
                    _lightDevourTimer = 8f;
                    CastLightDevour();
                }
            }
        }

        private IEnumerator BossAIRoutine()
        {
            // Initial breathing room so the player sees the boss before first volley
            yield return new WaitForSeconds(0.85f);

            while (!_isDead)
            {
                if (_cachedPlayer == null) _cachedPlayer = PlayerController.Instance;
                if (_cachedPlayer == null || _cachedPlayer.IsDead)
                {
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                // Trigger Phase 2 transition once when dropping to <= 50% HP
                if (IsPhase2 && !_enteredPhase2)
                {
                    yield return EnterPhase2Routine();
                    if (_isDead) yield break;
                }

                // Attack A: Rotating Crimson-Magenta Spiral
                yield return AttackSpiralRoutine();
                if (_isDead) yield break;

                // Clear DPS recovery window
                float recoveryA = _enteredPhase2 ? 0.44f : 0.75f;
                yield return WaitScaled(recoveryA);
                if (_isDead) yield break;

                // Check Phase 2 transition again before Blink attack
                if (IsPhase2 && !_enteredPhase2)
                {
                    yield return EnterPhase2Routine();
                    if (_isDead) yield break;
                }

                // Attack B: Shadow Blink + Aimed 5-Bullet Fan
                yield return AttackShadowBlinkFanRoutine();
                if (_isDead) yield break;

                // Clear DPS recovery window
                if (_enteredPhase2)
                {
                    yield return WaitScaled(0.35f);
                    Volley(Vector2.right, 12, 360f, _spiralBaseAngle + 15f, new Color(1f, 0.22f, 0.5f));
                }
                float recoveryB = _enteredPhase2 ? 0.46f : 0.75f;
                yield return WaitScaled(recoveryB);
            }
        }

        private IEnumerator EnterPhase2Routine()
        {
            _enteredPhase2 = true;
            _lightDevourTimer = 4.5f;

            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 1.8f);
            AudioManager.PlaySfx(SfxId.BossDrain);
            PostProcessJuice.Instance?.PulseChromatic(0.75f);
            CameraFollow.Instance?.PulseZoom(-0.7f, 0.35f);
            CameraFollow.Instance?.Shake(0.28f, 0.25f);
            LightFlash.Spawn(
                transform.position,
                new Color(0.75f, 0.12f, 1f),
                4.2f,
                6.5f,
                0.5f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.8f);

            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator AttackSpiralRoutine()
        {
            _telegraphing = true;
            if (_auraLight != null)
            {
                _auraLight.color = new Color(1f, 0.18f, 0.6f);
                _auraLight.intensity = 3.2f;
                _auraLight.pointLightOuterRadius = 3.8f;
            }

            yield return WaitScaled(0.34f);
            _telegraphing = false;
            if (_isDead) yield break;

            int bulletCount = _enteredPhase2 ? 12 : 10;
            float bulletSpeed = _enteredPhase2 ? 7.4f : 6.6f;
            float angleStep = 360f / bulletCount;
            Color bulletColor = new Color(1f, 0.16f, 0.58f);
            float visualScale = enemyBulletSprite != null ? 1.05f : 0.3f;

            for (int i = 0; i < bulletCount; i++)
            {
                if (_isDead) yield break;

                float angleDeg = _spiralBaseAngle + i * angleStep;
                float angleRad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
                Vector3 spawnPos = transform.position + (Vector3)(dir * 0.55f);

                Projectile.Spawn(
                    spawnPos,
                    dir,
                    bulletSpeed,
                    1,
                    false,
                    bulletColor,
                    2.5f,
                    1.9f,
                    visualScale,
                    customSprite: enemyBulletSprite);

                if (i % 3 == 0)
                {
                    LightFlash.Spawn(spawnPos, bulletColor, 2.0f, 2.8f, 0.12f, true);
                }

                yield return new WaitForSeconds(0.037f);
            }

            _spiralBaseAngle = (_spiralBaseAngle + 27f) % 360f;
        }

        private IEnumerator AttackShadowBlinkFanRoutine()
        {
            // Departure dark burst
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 1.35f);
            LightFlash.Spawn(
                transform.position,
                new Color(0.6f, 0.12f, 0.95f),
                3.0f,
                4.2f,
                0.28f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.55f);

            // Teleport to open quadrant inside arenaBounds (inset 2.5f, >= 3.5f from player)
            Vector3 blinkPos = PickBlinkPosition();
            transform.position = blinkPos;
            _rb.linearVelocity = Vector2.zero;
            _knockbackVel = Vector2.zero;

            // Arrival dark burst + 0.55s warning glow
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 1.45f);
            LightFlash.Spawn(
                transform.position,
                new Color(0.85f, 0.15f, 0.95f),
                3.4f,
                4.8f,
                0.35f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.6f);

            _telegraphing = true;
            if (_auraLight != null)
            {
                _auraLight.color = new Color(1f, 0.15f, 0.4f);
                _auraLight.intensity = 3.5f;
                _auraLight.pointLightOuterRadius = 4.0f;
            }

            yield return WaitScaled(0.42f);
            _telegraphing = false;
            if (_isDead || _cachedPlayer == null || _cachedPlayer.IsDead) yield break;

            // Fire 5-bullet aimed fan (6.6f speed)
            Vector2 aimDir = ((Vector2)(_cachedPlayer.transform.position - transform.position)).normalized;
            if (aimDir.sqrMagnitude < 0.0001f) aimDir = Vector2.right;

            Vector3 spawnPos = transform.position + (Vector3)(aimDir * 0.55f);
            Color fanColor = new Color(1f, 0.22f, 0.5f);
            float visualScale = enemyBulletSprite != null ? 1.08f : 0.3f;
            float[] fanAngles = _enteredPhase2
                ? new[] { -42f, -28f, -14f, 0f, 14f, 28f, 42f }
                : new[] { -24f, -12f, 0f, 12f, 24f };

            foreach (float offsetDeg in fanAngles)
            {
                Vector2 shotDir = Quaternion.Euler(0f, 0f, offsetDeg) * aimDir;
                Projectile.Spawn(
                    spawnPos,
                    shotDir,
                    7.5f,
                    1,
                    false,
                    fanColor,
                    2.6f,
                    2.0f,
                    visualScale,
                    customSprite: enemyBulletSprite);
            }

            LightFlash.Spawn(spawnPos, fanColor, 2.8f, 3.8f, 0.18f, true);
        }

        private void CastLightDevour()
        {
            PlayerController.Instance?.ApplyLanternShrink(0.45f, 3.0f);
            AudioManager.PlaySfx(SfxId.BossDrain);
            LightFlash.Spawn(
                transform.position,
                new Color(0.62f, 0.12f, 1f),
                4.0f,
                6.2f,
                0.48f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.75f);
            CameraFollow.Instance?.Shake(0.18f, 0.14f);
        }

        private Vector3 PickBlinkPosition()
        {
            Vector3 playerPos = _cachedPlayer != null ? _cachedPlayer.transform.position : arenaBounds.center;

            float minX = arenaBounds.min.x + 2.5f;
            float maxX = arenaBounds.max.x - 2.5f;
            float minY = arenaBounds.min.y + 2.5f;
            float maxY = arenaBounds.max.y - 2.5f;

            if (minX > maxX) { minX = maxX = arenaBounds.center.x; }
            if (minY > maxY) { minY = maxY = arenaBounds.center.y; }

            // Try 4 quadrant centers + random jitter first so blinks feel tactical and readable
            Vector3[] quadrants =
            {
                new Vector3(Mathf.Lerp(arenaBounds.center.x, minX, 0.75f), Mathf.Lerp(arenaBounds.center.y, maxY, 0.75f), 0f),
                new Vector3(Mathf.Lerp(arenaBounds.center.x, maxX, 0.75f), Mathf.Lerp(arenaBounds.center.y, maxY, 0.75f), 0f),
                new Vector3(Mathf.Lerp(arenaBounds.center.x, minX, 0.75f), Mathf.Lerp(arenaBounds.center.y, minY, 0.75f), 0f),
                new Vector3(Mathf.Lerp(arenaBounds.center.x, maxX, 0.75f), Mathf.Lerp(arenaBounds.center.y, minY, 0.75f), 0f)
            };

            // Shuffle quadrant order
            for (int i = quadrants.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Vector3 tmp = quadrants[i];
                quadrants[i] = quadrants[j];
                quadrants[j] = tmp;
            }

            foreach (Vector3 q in quadrants)
            {
                Vector3 candidate = new Vector3(
                    Mathf.Clamp(q.x + Random.Range(-0.8f, 0.8f), minX, maxX),
                    Mathf.Clamp(q.y + Random.Range(-0.6f, 0.6f), minY, maxY),
                    0f);

                if (Vector2.Distance(candidate, playerPos) < 3.5f) continue;
                if (Vector2.Distance(candidate, transform.position) < 2.2f) continue;

                if (!IsPositionBlocked(candidate, 0.72f))
                {
                    return candidate;
                }
            }

            // Fallback: random open point inside clamped bounds furthest from player (still checking walls/chasms!)
            Vector3 best = arenaBounds.center;
            float bestDist = -1f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 candidate = new Vector3(Random.Range(minX, maxX), Random.Range(minY, maxY), 0f);
                if (IsPositionBlocked(candidate, 0.72f)) continue;
                float d = Vector2.Distance(candidate, playerPos);
                if (d > bestDist)
                {
                    bestDist = d;
                    best = candidate;
                }
            }
            return best;
        }

        private readonly System.Collections.Generic.List<EnemyAI> _minions = new System.Collections.Generic.List<EnemyAI>();

        private bool IsPositionBlocked(Vector3 candidate, float radius)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(candidate, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D h = hits[i];
                if (h == null || h.gameObject == gameObject) continue;
                if (!h.isTrigger || h.GetComponent<ChasmPit>() != null) return true;
            }
            return false;
        }

        private IEnumerator Reinforcements()
        {
            yield return new WaitForSeconds(2.4f);
            int wave = 0;
            while (!_isDead)
            {
                var gen = DungeonGenerator.Instance;
                var player = PlayerController.Instance;
                if (gen == null || player == null || player.IsDead) yield break;
                _minions.RemoveAll(m => m == null);
                int cap = Kind == BossKind.VoidWarden ? 5 : 3;
                int count = Mathf.Min(IsPhase2 ? 3 : 2, cap - _minions.Count);
                for (int i = 0; i < count; i++)
                {
                    if (!TryMinionPosition(player, out Vector3 pos)) continue;
                    LightFlash.Spawn(pos, new Color(1f, 0.22f, 0.35f), 2.8f, 2.5f, 0.55f, false,
                        RuntimeVisuals.GetCircleSprite(), 0.45f);
                    yield return new WaitForSeconds(0.48f);
                    if (player == null || player.IsDead || gen == null) yield break;
                    if (!SafeSpawn(pos, player)) continue;
                    EnemyArchetype type = EnemyArchetype.MeleeGoblin;
                    if ((wave + i) % 2 == 1)
                        type = Kind == BossKind.CursedKnight ? EnemyArchetype.VolatileImp :
                            Kind == BossKind.ElderGuardian ? EnemyArchetype.RangedNecromancer : EnemyArchetype.LaserShaman;
                    var ally = gen.SpawnEnemy(type, pos, gen.CurrentFloor, transform.parent);
                    if (ally != null) _minions.Add(ally);
                }
                wave++;
                bool enraged = IsPhase2;
                float delay = enraged ? 5f : 8f;
                while (delay > 0f && enraged == IsPhase2)
                {
                    delay -= Time.deltaTime;
                    yield return null;
                }
            }
        }

        private bool SafeSpawn(Vector3 pos, PlayerController player)
        {
            return Vector2.Distance(pos, player.transform.position) >= 2.6f &&
                   Vector2.Distance(pos, transform.position) >= 1.65f && !IsPositionBlocked(pos, 0.55f);
        }

        private bool TryMinionPosition(PlayerController player, out Vector3 pos)
        {
            for (int i = 0; i < 20; i++)
            {
                pos = new Vector3(Random.Range(arenaBounds.min.x + 1f, arenaBounds.max.x - 1f),
                    Random.Range(arenaBounds.min.y + 1f, arenaBounds.max.y - 1f));
                if (SafeSpawn(pos, player)) return true;
            }
            pos = default;
            return false;
        }

        private IEnumerator WaitScaled(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && !_isDead)
            {
                float rate = _slowTimer > 0f ? Mathf.Clamp(_slowMultiplier, 0.45f, 1f) : 1f;
                elapsed += Time.deltaTime * rate;
                yield return null;
            }
        }

        private void EnsureAuraLight()
        {
            _auraLight = GetComponentInChildren<Light2D>();
            if (_auraLight == null)
            {
                GameObject auraObj = new GameObject("BossAuraLight");
                auraObj.transform.SetParent(transform, false);
                _auraLight = auraObj.AddComponent<Light2D>();
                _auraLight.lightType = Light2D.LightType.Point;
                _auraLight.shadowsEnabled = false;
            }

            _auraLight.color = new Color(0.75f, 0.16f, 0.95f);
            _auraLight.pointLightInnerRadius = 0.25f;
            _auraLight.pointLightOuterRadius = 2.8f;
            _auraLight.intensity = 1.6f;
        }

        private void UpdateAuraLight()
        {
            if (_auraLight == null || _telegraphing) return;

            _auraPulsePhase += Time.deltaTime * (_enteredPhase2 ? 6f : 3.5f);
            _auraLight.color = _enteredPhase2
                ? new Color(0.95f, 0.14f, 0.65f)
                : new Color(0.72f, 0.18f, 0.95f);
            _auraLight.pointLightOuterRadius = _enteredPhase2 ? 3.2f : 2.6f;
            _auraLight.intensity = (_enteredPhase2 ? 2.0f : 1.5f) + 0.4f * Mathf.Sin(_auraPulsePhase);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (_isDead) return;
            PlayerController player = collision.collider.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(1);
            }
        }

        public void ApplySlow(float duration, float multiplier)
        {
            if (_isDead || duration <= 0f) return;
            _slowTimer = Mathf.Max(_slowTimer, duration);
            _slowMultiplier = Mathf.Clamp(multiplier, 0.35f, 1f);
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            if (_isDead) return;

            var exposure = PlayerController.ExposureAt(transform.position);
            amount = PlayerController.LightDamage(amount, exposure);
            _hasTakenDamage = true;
            bool isKill = (CurrentHp - amount) <= 0;
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            if (Kind != BossKind.VoidWarden && !_enteredPhase2 && IsPhase2 && !isKill)
            {
                _enteredPhase2 = true;
                AudioManager.PlaySfx(SfxId.BossDrain, 0.8f);
                LightFlash.Spawn(transform.position, Kind == BossKind.CursedKnight ? Tide : Spore,
                    3.5f, 4f, 0.4f, true);
            }
            _hitFlashTimer = 0.12f;
            if (Kind == BossKind.VoidWarden) _knockbackVel = knockback * 0.2f; // Subtle knockback resistance
            transform.localScale = new Vector3(_baseScale.x * 1.12f, _baseScale.y * 0.9f, _baseScale.z);

            AudioManager.PlaySfx(SfxId.HitEnemy);

            FloatingDamageText.Spawn(
                transform.position + Vector3.up * 0.85f,
                amount,
                isKill ? new Color(1f, 0.85f, 0.3f) :
                    exposure == PlayerController.Exposure.Beacon ? new Color(1f, 0.82f, 0.25f) :
                    exposure == PlayerController.Exposure.Dark ? new Color(0.72f, 0.55f, 1f) : Color.white,
                isKill);

            if (CurrentHp <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            StopAllCoroutines();
            if (ActiveBoss == this)
            {
                ActiveBoss = null;
            }

            // Clean up all surviving phase-2 minions so none live after boss death!
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                if (_minions[i] != null)
                {
                    Destroy(_minions[i].gameObject);
                }
            }
            _minions.Clear();

            // Dramatic multi-burst ExplosionDark VFX + LightFlash
            PixelVFXManager.Play(PixelVFXType.ExplosionDark, transform.position, 0f, 2.0f);
            LightFlash.Spawn(
                transform.position,
                new Color(0.85f, 0.2f, 1f),
                4.8f,
                7.5f,
                0.55f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.9f);

            Vector3[] burstOffsets =
            {
                new Vector3(0.85f, 0.6f, 0f),
                new Vector3(-0.85f, 0.55f, 0f),
                new Vector3(0.75f, -0.65f, 0f),
                new Vector3(-0.75f, -0.6f, 0f)
            };
            for (int i = 0; i < burstOffsets.Length; i++)
            {
                Vector3 burstPos = transform.position + burstOffsets[i];
                PixelVFXManager.Play(PixelVFXType.ExplosionDark, burstPos, 0f, 1.35f);
                LightFlash.Spawn(burstPos, new Color(1f, 0.25f, 0.65f), 2.8f, 3.8f, 0.38f, true);
            }

            AudioManager.PlaySfx(SfxId.Explosion);
            BattleDecalsManager.Instance?.SpawnAsh(transform.position, 1.9f);
            PostProcessJuice.Instance?.PulseChromatic(0.75f);
            CameraFollow.Instance?.PulseZoom(-0.7f, 0.35f);
            MetaProgression.AddKill();
            PlayerController.Instance?.AddRunKill();
            CameraFollow.Instance?.Shake(0.35f, 0.3f);
            GameFeelManager.Instance?.TriggerHitStop(0.06f);

            OnBossDied?.Invoke();
            Destroy(gameObject);
        }
    }
}
