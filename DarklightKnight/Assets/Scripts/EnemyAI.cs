using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public enum ElitePower { None, Barrier, Renewal, Eclipse }

    public enum EnemyArchetype
    {
        MeleeGoblin,
        RangedNecromancer,
        VolatileImp,
        LaserShaman,
        ShadowMimic
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyAI : MonoBehaviour, IDamageable
    {
        public static int AliveCount { get; private set; }
        public static readonly System.Collections.Generic.List<EnemyAI> ActiveEnemies = new System.Collections.Generic.List<EnemyAI>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEnemyStatics()
        {
            AliveCount = 0;
            ActiveEnemies.Clear();
            if (_hpBarPixelSprite != null)
            {
                if (_hpBarPixelSprite.texture != null) Destroy(_hpBarPixelSprite.texture);
                Destroy(_hpBarPixelSprite);
                _hpBarPixelSprite = null;
            }
        }

        [Header("Stats")]
        public EnemyArchetype archetype = EnemyArchetype.MeleeGoblin;
        public int maxHp = 8;
        public float moveSpeed = 2.8f;
        public float aggroRange = 14f;
        public float preferredRange = 5.5f;
        public float attackCooldown = 2.0f;
        public float telegraphDuration = 0.45f;

        [Header("Telegraph Visual (Glowing Eyes in the Dark)")]
        public SpriteRenderer telegraphEyesRenderer;
        public Light2D telegraphLight;

        [Header("Projectiles & Drops")]
        public Sprite enemyBulletSprite;
        public Sprite energyOrbSprite;
        public Sprite[] coinFrames;
        public Sprite healthPotionSprite;

        public Transform Transform => transform;

        public event System.Action<EnemyAI> OnDied;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private SimpleSpriteAnimator _anim;
        private PlayerController _cachedPlayer;
        private LineRenderer _laserLine;

        public ElitePower Power { get; private set; }
        private LineRenderer _aura;
        private float _powerTimer;
        private bool _shieldReady;
        private int _currentHp;
        private bool _hasTakenDamage;
        private float _attackTimer;
        private float _hitFlashTimer;
        private float _slowTimer;
        private float _slowMultiplier = 1f;
        private Vector2 _knockbackVel;
        private Vector2 _externalPullVel;
        private float _goblinLungeCooldown;
        private float _goblinLungeTimer;
        private Vector2 _goblinLungeDir;
        private bool _isAttacking;
        private bool _isDead;
        private bool _isPrimingExplosion;
        private bool _hasExploded;
        private float _pulsePhase;
        private Vector3 _baseScale = Vector3.one;
        private GameObject _hpBarRoot;
        private Transform _hpBarFill;
        private static Sprite _hpBarPixelSprite;

        private void OnEnable()
        {
            AliveCount++;
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
        }

        private void OnDisable()
        {
            AliveCount = Mathf.Max(0, AliveCount - 1);
            ActiveEnemies.Remove(this);
            DisableLaserLine();
        }

        public void InitializeStats(int hp, float speed, float cooldown, float scale = 1f)
        {
            maxHp = Mathf.Max(1, hp);
            _currentHp = maxHp;
            _hasTakenDamage = false;
            moveSpeed = speed;
            attackCooldown = cooldown;
            _baseScale = Vector3.one * Mathf.Max(0.2f, scale);
            transform.localScale = _baseScale;
        }

        internal static ElitePower RollElitePower(int floor)
        {
            // 50% local affinity, 25% for each other power.
            int roll = Random.Range(0, 4);
            return (ElitePower)(roll == 0 ? Mathf.Clamp(floor, 1, 3) : roll);
        }

        internal static Color EliteColor(ElitePower power)
        {
            if (power == ElitePower.Barrier) return new Color(0.25f, 0.85f, 1f);
            if (power == ElitePower.Renewal) return new Color(0.55f, 1f, 0.25f);
            return new Color(0.9f, 0.4f, 1f);
        }

        internal void Promote(ElitePower power)
        {
            if (Power != ElitePower.None || power == ElitePower.None) return;
            Power = power;
            _currentHp = maxHp = Mathf.CeilToInt(maxHp * 1.5f);
            _powerTimer = 3f;
            _shieldReady = power == ElitePower.Barrier;
            _aura = new GameObject("EliteAura").AddComponent<LineRenderer>();
            _aura.transform.SetParent(transform, false);
            _aura.useWorldSpace = false;
            _aura.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            _aura.sortingOrder = _sr.sortingOrder - 1;
            _aura.loop = true;
            _aura.positionCount = 24;
            _aura.startColor = _aura.endColor = EliteColor(power);
            for (int i = 0; i < _aura.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / _aura.positionCount;
                _aura.SetPosition(i, new Vector3(0.63f * Mathf.Cos(angle), 0.24f * Mathf.Sin(angle) - 0.34f));
            }
            UpdateAura();
        }

        private void UpdateAura()
        {
            float width = _shieldReady ? 0.1f : 0.055f;
            _aura.startWidth = _aura.endWidth = width + 0.012f * Mathf.Sin(Time.time * 5f);
        }

        private void UpdateElite(PlayerController player, float distance)
        {
            UpdateAura();
            _powerTimer -= Time.deltaTime;
            if (_powerTimer > 0f) return;
            if (Power == ElitePower.Barrier)
            {
                if (_shieldReady) return;
                _shieldReady = true;
            }
            else if (Power == ElitePower.Renewal)
            {
                EnemyAI target = null;
                foreach (var ally in ActiveEnemies)
                {
                    if (ally == null || ally == this || ally._isDead || ally._isPrimingExplosion ||
                        ally.transform.parent != transform.parent || ally._currentHp >= ally.maxHp ||
                        (ally.transform.position - transform.position).sqrMagnitude > 25f) continue;
                    if (target == null || ally._currentHp < target._currentHp) target = ally;
                }
                if (target == null)
                {
                    _powerTimer = 0.5f;
                    return;
                }
                target._currentHp = Mathf.Min(target.maxHp, target._currentHp + 3);
                target.UpdateHealthBar();
                LightFlash.Spawn(target.transform.position, EliteColor(Power), 2f, 1.6f, 0.3f, true);
            }
            else
            {
                if (distance > 4f) return;
                player.ApplyLanternShrink(0.65f, 2f);
                AudioManager.PlaySfx(SfxId.BossDrain, 0.45f);
            }
            _powerTimer = Power == ElitePower.Renewal ? 4f : 7f;
            LightFlash.Spawn(transform.position, EliteColor(Power), 2f, 1.8f, 0.3f, true);
        }

        public void ApplyExternalPull(Vector2 pullVel)
        {
            if (_isDead) return;
            _externalPullVel += pullVel;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<SimpleSpriteAnimator>();
            _baseScale = transform.localScale;
            _currentHp = maxHp;
            _pulsePhase = Random.Range(0f, Mathf.PI * 2f);
            SetTelegraphActive(false);
        }

        private void Start()
        {
            if (!_hasTakenDamage)
            {
                _currentHp = maxHp;
            }

            switch (archetype)
            {
                case EnemyArchetype.VolatileImp:
                    EnsureVolatileLight();
                    break;
                case EnemyArchetype.LaserShaman:
                    preferredRange = 6.5f;
                    break;
                case EnemyArchetype.ShadowMimic:
                    attackCooldown = 2.6f;
                    telegraphDuration = 0.5f;
                    break;
            }

            _attackTimer = Random.Range(0.7f, Mathf.Max(0.8f, attackCooldown));
        }

        private void Update()
        {
            if (_isDead) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, 1f - Mathf.Exp(-15f * Time.deltaTime));
            if (_hpBarRoot != null && _hpBarRoot.activeSelf)
            {
                // Keep HP bar immune to enemy squash-and-stretch
                Vector3 ls = transform.localScale;
                _hpBarRoot.transform.localScale = new Vector3(
                    ls.x > 0.01f ? _baseScale.x / ls.x : 1f,
                    ls.y > 0.01f ? _baseScale.y / ls.y : 1f,
                    1f);
            }

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f)
                {
                    _slowMultiplier = 1f;
                }
            }

            if (_sr != null && !_isPrimingExplosion)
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
                else
                {
                    _sr.color = Color.white;
                }
            }

            if (archetype == EnemyArchetype.VolatileImp && !_isPrimingExplosion)
            {
                UpdateVolatileImpPulseLight();
            }

            if (_isPrimingExplosion)
            {
                _rb.linearVelocity = Vector2.zero;
                _anim?.SetMoving(false);
                return;
            }

            if (_cachedPlayer == null) _cachedPlayer = PlayerController.Instance;
            PlayerController player = _cachedPlayer;
            if (player == null || player.IsDead)
            {
                _rb.linearVelocity = Vector2.zero;
                _anim?.SetMoving(false);
                return;
            }

            Vector2 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;

            if (dist > aggroRange)
            {
                _rb.linearVelocity = Vector2.zero;
                _anim?.SetMoving(false);
                return;
            }

            if (Power != ElitePower.None && Time.deltaTime > 0f) UpdateElite(player, dist);
            _anim?.SetFacingLeft(toPlayer.x < 0f);

            float slowFactor = _slowTimer > 0f ? _slowMultiplier : 1f;
            if (PlayerController.ExposureAt(transform.position) == PlayerController.Exposure.Dark)
                slowFactor *= 1.2f;
            float effectiveSpeed = moveSpeed * slowFactor;

            switch (archetype)
            {
                case EnemyArchetype.MeleeGoblin:
                    UpdateMelee(toPlayer, dist, effectiveSpeed);
                    break;
                case EnemyArchetype.RangedNecromancer:
                    UpdateRanged(toPlayer, dist, effectiveSpeed);
                    break;
                case EnemyArchetype.VolatileImp:
                    UpdateVolatileImp(toPlayer, dist, Mathf.Max(moveSpeed, 3.5f) * slowFactor);
                    break;
                case EnemyArchetype.LaserShaman:
                    UpdateLaserShaman(toPlayer, dist, effectiveSpeed);
                    break;
                case EnemyArchetype.ShadowMimic:
                    UpdateShadowMimic(toPlayer, dist, effectiveSpeed);
                    break;
            }
            _externalPullVel = Vector2.Lerp(_externalPullVel, Vector2.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        private void UpdateMelee(Vector2 toPlayer, float dist, float effectiveSpeed)
        {
            if (_goblinLungeCooldown > 0f) _goblinLungeCooldown -= Time.deltaTime;

            Vector2 desiredVel;
            if (_goblinLungeTimer > 0f)
            {
                _goblinLungeTimer -= Time.deltaTime;
                desiredVel = _goblinLungeDir * (effectiveSpeed * 2.15f);
            }
            else if (dist < 2.6f && dist > 0.85f && _goblinLungeCooldown <= 0f)
            {
                // Short GDD melee goblin lunge!
                _goblinLungeDir = toPlayer.normalized;
                _goblinLungeTimer = 0.22f;
                _goblinLungeCooldown = 2.4f;
                desiredVel = _goblinLungeDir * (effectiveSpeed * 2.15f);
                SetTelegraphActive(true);
            }
            else
            {
                desiredVel = dist > 0.65f ? toPlayer.normalized * effectiveSpeed : Vector2.zero;
            }

            _rb.linearVelocity = desiredVel + _knockbackVel + _externalPullVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);
            _anim?.SetMoving(desiredVel.sqrMagnitude > 0.05f);

            // Glow eyes faintly when very close or lunging so melee ambush feels fair and spooky
            if ((dist < 2.3f || _goblinLungeTimer > 0f) && !_isAttacking)
            {
                SetTelegraphActive(true);
            }
            else if (!_isAttacking)
            {
                SetTelegraphActive(false);
            }
        }

        private void UpdateRanged(Vector2 toPlayer, float dist, float effectiveSpeed)
        {
            Vector2 desiredVel = Vector2.zero;
            if (!_isAttacking)
            {
                if (dist > preferredRange + 1.2f)
                    desiredVel = toPlayer.normalized * effectiveSpeed;
                else if (dist < preferredRange - 1.5f)
                    desiredVel = -toPlayer.normalized * (effectiveSpeed * 0.7f);
            }

            _rb.linearVelocity = desiredVel + _knockbackVel + _externalPullVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);
            _anim?.SetMoving(desiredVel.sqrMagnitude > 0.05f);

            if (_isAttacking) return;

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                StartCoroutine(RangedAttackRoutine());
            }
        }

        private void UpdateVolatileImp(Vector2 toPlayer, float dist, float sprintSpeed)
        {
            if (dist <= 1.05f && !_isPrimingExplosion && !_hasExploded)
            {
                StartCoroutine(VolatileImpPrimeAndExplodeRoutine());
                return;
            }

            Vector2 desiredVel = toPlayer.normalized * sprintSpeed;
            _rb.linearVelocity = desiredVel + _knockbackVel + _externalPullVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);
            _anim?.SetMoving(desiredVel.sqrMagnitude > 0.05f);

            if (telegraphEyesRenderer != null)
            {
                telegraphEyesRenderer.enabled = dist < 3.2f;
            }
        }

        private void UpdateLaserShaman(Vector2 toPlayer, float dist, float effectiveSpeed)
        {
            const float shamanRange = 6.5f;
            Vector2 desiredVel = Vector2.zero;
            if (!_isAttacking)
            {
                if (dist > shamanRange + 1.2f)
                    desiredVel = toPlayer.normalized * effectiveSpeed;
                else if (dist < shamanRange - 1.5f)
                    desiredVel = -toPlayer.normalized * (effectiveSpeed * 0.7f);
            }

            _rb.linearVelocity = desiredVel + _knockbackVel + _externalPullVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);
            _anim?.SetMoving(desiredVel.sqrMagnitude > 0.05f);

            if (_isAttacking) return;

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                StartCoroutine(LaserShamanAttackRoutine());
            }
        }

        private void UpdateShadowMimic(Vector2 toPlayer, float dist, float slowCreepSpeed)
        {
            Vector2 desiredVel = (!_isAttacking && dist > 1.6f) ? toPlayer.normalized * slowCreepSpeed : Vector2.zero;
            _rb.linearVelocity = desiredVel + _knockbackVel + _externalPullVel;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 10f);
            _anim?.SetMoving(desiredVel.sqrMagnitude > 0.02f);

            if (_isAttacking) return;

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                StartCoroutine(ShadowMimicAttackRoutine());
            }
        }

        private IEnumerator RangedAttackRoutine()
        {
            _isAttacking = true;
            SetTelegraphActive(true);
            yield return new WaitForSeconds(telegraphDuration);

            if (!_isDead && _cachedPlayer != null && !_cachedPlayer.IsDead)
            {
                Vector2 dir = (_cachedPlayer.transform.position - transform.position).normalized;
                Vector3 spawnPos = transform.position + (Vector3)(dir * 0.45f);
                Color bulletColor = new Color(1f, 0.2f, 0.55f);
                float visualScale = enemyBulletSprite != null ? 1.0f : 0.28f;

                float[] angles = { -14f, 0f, 14f };
                foreach (float angle in angles)
                {
                    Vector2 shotDir = Quaternion.Euler(0f, 0f, angle) * dir;
                    Projectile.Spawn(
                        spawnPos,
                        shotDir,
                        6.2f,
                        1,
                        false,
                        bulletColor,
                        2.4f,
                        1.8f,
                        visualScale,
                        customSprite: enemyBulletSprite);
                }

                LightFlash.Spawn(spawnPos, bulletColor, 2.2f, 3.2f, 0.14f, true);
            }

            SetTelegraphActive(false);
            _attackTimer = attackCooldown + Random.Range(-0.25f, 0.35f);
            _isAttacking = false;
        }

        private IEnumerator LaserShamanAttackRoutine()
        {
            _isAttacking = true;
            SetTelegraphActive(true);

            Vector2 lockedDir = _cachedPlayer != null
                ? ((Vector2)(_cachedPlayer.transform.position - transform.position)).normalized
                : Vector2.right;
            if (lockedDir.sqrMagnitude < 0.0001f) lockedDir = Vector2.right;

            LineRenderer line = EnsureLaserLine();
            line.enabled = true;

            float elapsed = 0f;
            const float lockDuration = 0.6f;
            while (elapsed < lockDuration && !_isDead)
            {
                elapsed += Time.deltaTime;
                Vector3 startPos = transform.position + (Vector3)(lockedDir * 0.35f);
                float maxDist = 14f;
                RaycastHit2D[] rayHits = Physics2D.RaycastAll(startPos, lockedDir, maxDist);
                System.Array.Sort(rayHits, (a, b) => a.distance.CompareTo(b.distance));
                for (int r = 0; r < rayHits.Length; r++)
                {
                    Collider2D rc = rayHits[r].collider;
                    if (rc == null || rc.isTrigger) continue;
                    if (rc.GetComponent<ChasmPit>() != null) continue;
                    if (rc.GetComponent<PlayerController>() != null) continue;
                    if (rc.GetComponent<EnemyAI>() != null) continue;
                    if (rc.GetComponent<BossVoidWarden>() != null) continue;
                    maxDist = rayHits[r].distance;
                    break;
                }

                line.SetPosition(0, startPos);
                line.SetPosition(1, startPos + (Vector3)(lockedDir * maxDist));

                float t = Mathf.Clamp01(elapsed / lockDuration);
                float pulse = 0.85f + 0.35f * Mathf.Sin(elapsed * 40f);
                line.startWidth = 0.05f * pulse;
                line.endWidth = 0.05f * pulse;
                Color laserCol = new Color(1f, 0.12f, 0.2f, Mathf.Lerp(0.55f, 1f, t)) * 2.5f;
                line.startColor = laserCol;
                line.endColor = laserCol;

                yield return null;
            }

            DisableLaserLine();

            if (!_isDead && _cachedPlayer != null && !_cachedPlayer.IsDead)
            {
                Vector3 spawnPos = transform.position + (Vector3)(lockedDir * 0.45f);
                Color boltColor = new Color(1f, 0.12f, 0.22f);
                float visualScale = enemyBulletSprite != null ? 1.15f : 0.32f;

                Projectile.Spawn(
                    spawnPos,
                    lockedDir,
                    11.5f,
                    1,
                    false,
                    boltColor,
                    2.8f,
                    2.3f,
                    visualScale,
                    customSprite: enemyBulletSprite);

                LightFlash.Spawn(spawnPos, boltColor, 2.8f, 3.6f, 0.16f, true);
            }

            SetTelegraphActive(false);
            _attackTimer = attackCooldown + Random.Range(-0.2f, 0.3f);
            _isAttacking = false;
        }

        private IEnumerator ShadowMimicAttackRoutine()
        {
            _isAttacking = true;
            SetTelegraphActive(true);
            yield return new WaitForSeconds(0.5f);

            if (!_isDead && _cachedPlayer != null && !_cachedPlayer.IsDead)
            {
                Color bulletColor = new Color(0.95f, 0.2f, 1f);
                float visualScale = enemyBulletSprite != null ? 1.0f : 0.28f;

                for (int i = 0; i < 8; i++)
                {
                    float angleRad = (i * 45f) * Mathf.Deg2Rad;
                    Vector2 shotDir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
                    Vector3 spawnPos = transform.position + (Vector3)(shotDir * 0.4f);

                    Projectile.Spawn(
                        spawnPos,
                        shotDir,
                        5.2f,
                        1,
                        false,
                        bulletColor,
                        2.2f,
                        1.7f,
                        visualScale,
                        customSprite: enemyBulletSprite);
                }

                LightFlash.Spawn(transform.position, bulletColor, 2.5f, 3.4f, 0.18f, true);
            }

            SetTelegraphActive(false);
            _attackTimer = 2.6f;
            _isAttacking = false;
        }

        private IEnumerator VolatileImpPrimeAndExplodeRoutine()
        {
            _isPrimingExplosion = true;
            yield return RunVolatileWarningFlashRoutine();
            if (!_hasExploded)
            {
                TriggerVolatileExplosion();
            }
            if (!_isDead)
            {
                Die();
            }
        }

        private IEnumerator DeathFuseAndDestroyRoutine()
        {
            _isPrimingExplosion = true;
            yield return RunVolatileWarningFlashRoutine();
            if (!_hasExploded)
            {
                TriggerVolatileExplosion();
            }
            Destroy(gameObject);
        }

        private IEnumerator RunVolatileWarningFlashRoutine()
        {
            EnsureVolatileLight();
            if (telegraphEyesRenderer != null) telegraphEyesRenderer.enabled = true;

            float elapsed = 0f;
            const float warningDuration = 0.3f;
            while (elapsed < warningDuration)
            {
                elapsed += Time.deltaTime;
                bool bright = ((int)(elapsed * 26f) % 2) == 0;
                if (_sr != null)
                {
                    _sr.color = bright ? new Color(1.8f, 0.2f, 0.15f, 1f) : new Color(1f, 0.85f, 0.85f, 1f);
                }
                if (telegraphLight != null)
                {
                    telegraphLight.enabled = true;
                    telegraphLight.color = new Color(1f, 0.15f, 0.1f);
                    telegraphLight.pointLightOuterRadius = 2.1f;
                    telegraphLight.intensity = bright ? 3.4f : 1.6f;
                }
                yield return null;
            }
        }

        private void TriggerVolatileExplosion()
        {
            if (_hasExploded) return;
            _hasExploded = true;

            const float explosionRadius = 1.85f;
            PlayerController player = _cachedPlayer != null ? _cachedPlayer : PlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                if (Vector2.Distance(transform.position, player.transform.position) <= explosionRadius)
                {
                    player.TakeDamage(1);
                }
            }

            PixelVFXManager.Play(PixelVFXType.ExplosionFire, transform.position, 0f, 1.15f);
            AudioManager.PlaySfx(SfxId.Explosion);
            LightFlash.Spawn(
                transform.position,
                new Color(1f, 0.28f, 0.12f),
                3.6f,
                4.4f,
                0.32f,
                true,
                RuntimeVisuals.GetCircleSprite(),
                0.55f);
            CameraFollow.Instance?.Shake(0.16f, 0.14f);
        }

        private void EnsureVolatileLight()
        {
            if (telegraphLight == null)
            {
                GameObject lightObj = new GameObject("VolatilePulseLight");
                lightObj.transform.SetParent(transform, false);
                telegraphLight = lightObj.AddComponent<Light2D>();
                telegraphLight.lightType = Light2D.LightType.Point;
                telegraphLight.shadowsEnabled = false;
            }

            telegraphLight.color = new Color(1f, 0.16f, 0.22f);
            telegraphLight.pointLightInnerRadius = 0.1f;
            telegraphLight.pointLightOuterRadius = 1.4f;
            telegraphLight.intensity = 1.1f;
            telegraphLight.enabled = true;
        }

        private void UpdateVolatileImpPulseLight()
        {
            if (telegraphLight == null) EnsureVolatileLight();
            if (telegraphLight == null) return;

            _pulsePhase += Time.deltaTime * 6.5f;
            telegraphLight.enabled = true;
            telegraphLight.color = new Color(1f, 0.16f, 0.22f);
            telegraphLight.pointLightOuterRadius = 1.4f;
            telegraphLight.intensity = 0.85f + 0.45f * Mathf.Sin(_pulsePhase);
        }

        private LineRenderer EnsureLaserLine()
        {
            if (_laserLine == null)
            {
                GameObject lineObj = new GameObject("LaserSightline");
                lineObj.transform.SetParent(transform, false);
                _laserLine = lineObj.AddComponent<LineRenderer>();
                _laserLine.useWorldSpace = true;
                _laserLine.positionCount = 2;
                _laserLine.startWidth = 0.05f;
                _laserLine.endWidth = 0.05f;
                _laserLine.material = RuntimeVisuals.GetUnlitSpriteMaterial();
                _laserLine.sortingOrder = 16;
                _laserLine.numCapVertices = 2;
                _laserLine.enabled = false;
            }
            return _laserLine;
        }

        private void DisableLaserLine()
        {
            if (_laserLine != null)
            {
                _laserLine.enabled = false;
            }
        }

        private void SetTelegraphActive(bool active)
        {
            if (telegraphEyesRenderer != null) telegraphEyesRenderer.enabled = active;
            if (telegraphLight != null && archetype != EnemyArchetype.VolatileImp)
            {
                telegraphLight.enabled = active;
            }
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
            _slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            if (_isDead) return;

            if (_shieldReady && amount > 0)
            {
                _shieldReady = false;
                _powerTimer = 7f;
                AudioManager.PlaySfx(SfxId.ShieldBreak, 0.65f);
                LightFlash.Spawn(transform.position, EliteColor(Power), 3f, 2f, 0.24f, true);
                return;
            }
            var exposure = PlayerController.ExposureAt(transform.position);
            amount = PlayerController.LightDamage(amount, exposure);
            _hasTakenDamage = true;
            bool isKill = (_currentHp - amount) <= 0;
            _currentHp -= amount;
            _hitFlashTimer = 0.12f;
            _knockbackVel = knockback;
            transform.localScale = new Vector3(_baseScale.x * 1.18f, _baseScale.y * 0.84f, _baseScale.z);

            AudioManager.PlaySfx(SfxId.HitEnemy);

            FloatingDamageText.Spawn(
                transform.position + Vector3.up * 0.45f,
                amount,
                isKill ? new Color(1f, 0.85f, 0.3f) :
                    exposure == PlayerController.Exposure.Beacon ? new Color(1f, 0.82f, 0.25f) :
                    exposure == PlayerController.Exposure.Dark ? new Color(0.72f, 0.55f, 1f) : Color.white,
                isKill);

            UpdateHealthBar();

            if (_currentHp <= 0)
            {
                Die();
            }
        }

        private void UpdateHealthBar()
        {
            if (_currentHp <= 0 || _currentHp >= maxHp)
            {
                if (_hpBarRoot != null) _hpBarRoot.SetActive(false);
                return;
            }

            if (_hpBarRoot == null)
            {
                CreateHealthBar();
            }

            if (_hpBarRoot != null)
            {
                _hpBarRoot.SetActive(true);
                float ratio = Mathf.Clamp01(_currentHp / (float)Mathf.Max(1, maxHp));
                if (_hpBarFill != null)
                {
                    _hpBarFill.localScale = new Vector3(ratio * 0.72f, 0.075f, 1f);
                    _hpBarFill.localPosition = new Vector3((ratio - 1f) * 0.36f, 0f, 0f);
                }
            }
        }

        private void CreateHealthBar()
        {
            if (_hpBarPixelSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _hpBarPixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }

            // Use Lit material so wounded enemies NEVER glow like beacons in pitch darkness!
            Material litMat = (_sr != null && _sr.sharedMaterial != null) ? _sr.sharedMaterial : RuntimeVisuals.GetLitSpriteMaterial();
            _hpBarRoot = new GameObject("EnemyHpBar");
            _hpBarRoot.transform.SetParent(transform, false);
            _hpBarRoot.transform.localPosition = new Vector3(0f, 0.66f, 0f);

            GameObject bgObj = new GameObject("Bg");
            bgObj.transform.SetParent(_hpBarRoot.transform, false);
            bgObj.transform.localScale = new Vector3(0.78f, 0.12f, 1f);
            SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = _hpBarPixelSprite;
            bgSr.material = litMat;
            bgSr.color = new Color(0.05f, 0.06f, 0.10f, 0.90f);
            bgSr.sortingOrder = 21;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(_hpBarRoot.transform, false);
            fillObj.transform.localScale = new Vector3(0.72f, 0.075f, 1f);
            SpriteRenderer fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = _hpBarPixelSprite;
            fillSr.material = litMat;
            fillSr.color = new Color(0.95f, 0.22f, 0.30f, 1f);
            fillSr.sortingOrder = 22;
            _hpBarFill = fillObj.transform;
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            if (_hpBarRoot != null) _hpBarRoot.SetActive(false);
            DisableLaserLine();
            SetTelegraphActive(false);

            AudioManager.PlaySfx(SfxId.KillEnemy);
            PixelVFXManager.Play(PixelVFXType.EnemyDeath, transform.position, 0f, 1.1f);
            BattleDecalsManager.Instance?.SpawnAsh(transform.position, 1f);
            MetaProgression.AddKill();

            PlayerController player = _cachedPlayer != null ? _cachedPlayer : PlayerController.Instance;
            player?.AddRunKill();

            // Guaranteed 1 EnergyOrbPickup (+10 EN) + 50% chance for a 2nd EnergyOrbPickup
            Material unlitMat = RuntimeVisuals.GetUnlitSpriteMaterial();
            int orbCount = Random.value < 0.5f ? 2 : 1;
            for (int i = 0; i < orbCount; i++)
            {
                Vector3 orbOffset = (Vector3)(Random.insideUnitCircle * 0.32f);
                EnergyOrbPickup orb = EnergyOrbPickup.Spawn(transform.position + orbOffset, energyOrbSprite, unlitMat);
                if (orb != null)
                {
                    orb.energyAmount = 10f;
                }
            }

            // Drop HealthPotionPickup (14% chance if player HP < maxHp)
            if (healthPotionSprite != null && player != null && player.CurrentHp < player.maxHp && Random.value < 0.14f)
            {
                Vector3 potOffset = (Vector3)(Random.insideUnitCircle * 0.3f);
                HealthPotionPickup.Spawn(transform.position + potOffset, healthPotionSprite, 2);
            }

            // Perk hooks (properly scaled by Rank!)
            if (PerkSystem.Instance != null)
            {
                int vampRank = PerkSystem.Instance.GetRank(PerkId.EnergyVampire);
                if (vampRank > 0)
                {
                    player?.AddEnergy(15f * vampRank);
                }

                int shatterRank = PerkSystem.Instance.GetRank(PerkId.ShatterFlash);
                if (shatterRank > 0)
                {
                    Color cyanColor = new Color(0.25f, 0.95f, 1f);
                    int shardCount = 4 + (shatterRank - 1) * 2;
                    int shardDmg = 2 + (shatterRank - 1);
                    float stepDeg = 360f / shardCount;
                    for (int s = 0; s < shardCount; s++)
                    {
                        float rad = (45f + s * stepDeg) * Mathf.Deg2Rad;
                        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        Projectile.Spawn(
                            transform.position + (Vector3)(dir * 0.3f),
                            dir,
                            11f,
                            shardDmg,
                            true,
                            cyanColor,
                            2.4f,
                            2.2f,
                            0.32f);
                    }

                    LightFlash.Spawn(
                        transform.position,
                        cyanColor,
                        3.4f,
                        4.8f,
                        0.28f,
                        true,
                        RuntimeVisuals.GetCircleSprite(),
                        0.48f);
                }
            }

            LightFlash.Spawn(transform.position, new Color(0.4f, 0.85f, 1f), 2.4f, 3.8f, 0.3f, true, RuntimeVisuals.GetCircleSprite(), 0.4f);
            CameraFollow.Instance?.Shake(0.09f, 0.08f);
            GameFeelManager.Instance?.TriggerHitStop(0.024f);
            OnDied?.Invoke(this);

            if (archetype == EnemyArchetype.VolatileImp && !_hasExploded)
            {
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                StopAllCoroutines();
                if (_isPrimingExplosion)
                {
                    TriggerVolatileExplosion();
                    Destroy(gameObject);
                }
                else
                {
                    StartCoroutine(DeathFuseAndDestroyRoutine());
                }
                return;
            }

            Destroy(gameObject);
        }
    }
}
