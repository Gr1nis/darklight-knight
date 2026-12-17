using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class Projectile : MonoBehaviour
    {
        private static readonly Queue<Projectile> _pool = new Queue<Projectile>();
        private static readonly List<Projectile> _active = new List<Projectile>();
        private static Transform _poolRoot;

        private static readonly Collider2D[] _overlapBuffer = new Collider2D[64];
        private static readonly HashSet<IDamageable> _explodeHitSet = new HashSet<IDamageable>();
        private static readonly RaycastHit2D[] _rayBuffer = new RaycastHit2D[12];

        public static int PooledCount => _pool.Count;

        private SpriteRenderer _sr;
        private TrailRenderer _trail;
        private Light2D _light;
        private Rigidbody2D _rb;
        private CircleCollider2D _col;
        private PixelVFXType _impactEffect;
        private bool _isPlayerOwned;
        private int _damage;
        private float _explosionRadius;
        private Color _lightColor;
        private float _impactLightRadius;
        private float _lifetime;
        private int _bouncesLeft;
        private float _slowDuration;
        private float _slowMultiplier;
        private bool _isHoming;
        private bool _isGravityWell;
        private bool _explodeOnExpire;
        private bool _isDarkExplosion;
        private bool _isPiercing;
        private bool _isCrit;
        private readonly Gradient _cachedTrailGradient = new Gradient();
        private readonly GradientColorKey[] _cachedColorKeys = new GradientColorKey[2];
        private readonly GradientAlphaKey[] _cachedAlphaKeys = new GradientAlphaKey[2];
        private float _speed;
        private float _gravityTickTimer;
        private readonly HashSet<Collider2D> _piercedTargets = new HashSet<Collider2D>();
        private Vector3 _prevPos;
        private Collider2D _lastBounceCollider;
        private float _lastBounceTime;
        private bool _destroyed;
        private bool _inPool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPool()
        {
            _pool.Clear();
            _active.Clear();
            _poolRoot = null;
        }

        public static int DestroyEnemyBulletsInArc(Vector3 origin, Vector2 aimDir, float radius, float halfAngleDeg)
        {
            Vector2 dir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : Vector2.right;
            float radiusSq = radius * radius;
            float cosThreshold = Mathf.Cos(halfAngleDeg * Mathf.Deg2Rad);
            int destroyed = 0;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Projectile proj = _active[i];
                if (proj == null || proj._destroyed || proj._isPlayerOwned) continue;

                Vector2 toProj = (Vector2)(proj.transform.position - origin);
                float distSq = toProj.sqrMagnitude;
                if (distSq > radiusSq) continue;

                if (distSq > 0.0001f)
                {
                    float dot = Vector2.Dot(dir, toProj.normalized);
                    if (dot < cosThreshold) continue;
                }

                PixelVFXManager.Play(PixelVFXType.Ricochet, proj.transform.position, Random.Range(0f, 360f), 0.45f, new Color(0.4f, 0.95f, 1f));
                proj.Kill();
                destroyed++;
            }

            return destroyed;
        }

        public static void ReturnAllActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Projectile proj = _active[i];
                if (proj != null)
                {
                    proj.Kill();
                }
                else
                {
                    _active.RemoveAt(i);
                }
            }
        }

        private static Transform EnsurePoolRoot()
        {
            if (_poolRoot == null)
            {
                GameObject root = new GameObject("ProjectilePool");
                DontDestroyOnLoad(root);
                _poolRoot = root.transform;
            }
            return _poolRoot;
        }

        private static Projectile AcquireInstance()
        {
            while (_pool.Count > 0)
            {
                Projectile candidate = _pool.Dequeue();
                if (candidate != null)
                {
                    return candidate;
                }
            }

            GameObject go = new GameObject("Projectile");
            go.transform.SetParent(EnsurePoolRoot(), false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.11f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0.0f;
            trail.minVertexDistance = 0.05f;
            trail.sortingOrder = 19;
            trail.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            trail.emitting = false;

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false; // No shadows on bullets for 60+ FPS

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;

            Projectile proj = go.AddComponent<Projectile>();
            proj._sr = sr;
            proj._trail = trail;
            proj._light = light2D;
            proj._rb = rb;
            proj._col = col;
            return proj;
        }

        public static Projectile Spawn(
            Vector3 position,
            Vector2 direction,
            float speed,
            int damage,
            bool isPlayerOwned,
            Color color,
            float lightRadius,
            float lightIntensity,
            float visualScale = 0.3f,
            float explosionRadius = 0f,
            float lifetime = 3.5f,
            Sprite customSprite = null,
            int maxBounces = 0,
            float slowDuration = 0f,
            float slowMultiplier = 0.5f,
            bool isHoming = false,
            bool isGravityWell = false,
            bool explodeOnExpire = false,
            bool isDarkExplosion = false,
            bool isPiercing = false,
            bool isCrit = false, PixelVFXType impactEffect = PixelVFXType.BulletImpact)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

            Projectile proj = AcquireInstance();
            Transform root = EnsurePoolRoot();
            if (proj.transform.parent != root)
            {
                proj.transform.SetParent(root, false);
            }

            proj.gameObject.name = isPlayerOwned ? "PlayerBullet" : "EnemyBullet";
            proj.transform.position = position;
            proj.transform.localScale = Vector3.one * visualScale;
            proj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            if (proj._trail != null)
            {
                proj._trail.emitting = false;
                proj._trail.Clear();
                proj._trail.time = 0.11f;
                proj._trail.startWidth = 0.14f;
                proj._trail.endWidth = 0.0f;
                proj._trail.sortingOrder = 19;
                proj._trail.material = RuntimeVisuals.GetUnlitSpriteMaterial();

                Color hdrHead = new Color(color.r * 1.9f, color.g * 1.9f, color.b * 1.9f, 0.9f);
                Color hdrTail = new Color(color.r * 1.2f, color.g * 1.2f, color.b * 1.2f, 0f);
                proj._cachedColorKeys[0] = new GradientColorKey(hdrHead, 0f);
                proj._cachedColorKeys[1] = new GradientColorKey(hdrTail, 1f);
                proj._cachedAlphaKeys[0] = new GradientAlphaKey(0.9f, 0f);
                proj._cachedAlphaKeys[1] = new GradientAlphaKey(0f, 1f);
                proj._cachedTrailGradient.SetKeys(proj._cachedColorKeys, proj._cachedAlphaKeys);
                proj._trail.colorGradient = proj._cachedTrailGradient;
            }

            SpriteRenderer sr = proj._sr;
            if (customSprite != null)
            {
                sr.sprite = customSprite;
                sr.color = new Color(1.4f, 1.4f, 1.4f, 1f); // Subtle HDR boost preserves pixel hues while triggering Bloom
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = color * 2.5f; // HDR brightness triggers Bloom
            }
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 20;

            Light2D light2D = proj._light;
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = color;
            light2D.intensity = lightIntensity;
            light2D.pointLightInnerRadius = lightRadius * 0.15f;
            light2D.pointLightOuterRadius = lightRadius;
            light2D.falloffIntensity = 0.65f;
            light2D.shadowsEnabled = false; // No shadows on bullets for 60+ FPS

            CircleCollider2D col = proj._col;
            col.isTrigger = true;
            col.radius = customSprite != null ? 0.22f : 0.35f;

            proj._isPlayerOwned = isPlayerOwned;
            proj._damage = damage;
            proj._impactEffect = impactEffect;
            proj._explosionRadius = explosionRadius;
            proj._lightColor = color;
            proj._impactLightRadius = explosionRadius > 0f ? explosionRadius * 2.1f : lightRadius * 1.25f;
            proj._lifetime = lifetime;
            proj._bouncesLeft = Mathf.Max(0, maxBounces);
            proj._slowDuration = Mathf.Max(0f, slowDuration);
            proj._slowMultiplier = slowMultiplier;
            proj._isHoming = isHoming;
            proj._isGravityWell = isGravityWell;
            proj._explodeOnExpire = explodeOnExpire;
            proj._isDarkExplosion = isDarkExplosion;
            proj._isPiercing = isPiercing;
            proj._isCrit = isCrit;
            proj._speed = speed;
            proj._gravityTickTimer = 0.14f;
            proj._piercedTargets.Clear();
            proj._prevPos = position;
            proj._lastBounceCollider = null;
            proj._lastBounceTime = -10f;
            proj._destroyed = false;
            proj._inPool = false;

            proj.gameObject.SetActive(true);
            if (proj._trail != null)
            {
                proj._trail.Clear();
                proj._trail.emitting = true;
            }
            proj._rb.gravityScale = 0f;
            proj._rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            proj._rb.angularVelocity = 0f;
            proj._rb.linearVelocity = dir * speed;

            _active.Add(proj);
            return proj;
        }

        private void Update()
        {
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
            {
                if (_explodeOnExpire && _explosionRadius > 0f)
                {
                    Explode();
                }
                Kill();
                return;
            }

            if (_isGravityWell && _isPlayerOwned)
            {
                _gravityTickTimer -= Time.deltaTime;
                bool dealTick = _gravityTickTimer <= 0f;
                if (dealTick)
                {
                    _gravityTickTimer = 0.28f;
                }

                const float pullRadiusSq = 3.2f * 3.2f;
                for (int i = EnemyAI.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    EnemyAI enemy = EnemyAI.ActiveEnemies[i];
                    if (enemy == null) continue;

                    Vector2 toCenter = (Vector2)(transform.position - enemy.transform.position);
                    float dSq = toCenter.sqrMagnitude;
                    if (dSq > pullRadiusSq) continue;

                    if (dSq > 0.0625f)
                    {
                        // Pull safely through EnemyAI Rigidbody2D so enemies NEVER clip into walls/doors!
                        enemy.ApplyExternalPull(toCenter.normalized * 3.6f);
                    }
                    if (dealTick)
                    {
                        enemy.TakeDamage(2, Vector2.zero);
                    }
                }

                if (dealTick && BossVoidWarden.ActiveBoss != null)
                {
                    float bDistSq = ((Vector2)(transform.position - BossVoidWarden.ActiveBoss.transform.position)).sqrMagnitude;
                    if (bDistSq <= pullRadiusSq)
                    {
                        BossVoidWarden.ActiveBoss.TakeDamage(2, Vector2.zero);
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            _prevPos = transform.position;

            if (_isHoming && _isPlayerOwned && !_destroyed && _rb != null)
            {
                Transform target = FindNearestHomingTarget(transform.position, 9.5f);
                if (target != null)
                {
                    Vector2 toTarget = (Vector2)(target.position - transform.position);
                    if (toTarget.sqrMagnitude > 0.0001f)
                    {
                        Vector2 currentVel = _rb.linearVelocity;
                        float speed = currentVel.magnitude > 0.01f ? currentVel.magnitude : _speed;
                        float currentAngle = Mathf.Atan2(currentVel.y, currentVel.x) * Mathf.Rad2Deg;
                        float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                        float nextAngle = Mathf.MoveTowardsAngle(currentAngle, desiredAngle, 340f * Time.fixedDeltaTime);
                        float rad = nextAngle * Mathf.Deg2Rad;
                        Vector2 nextDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        _rb.linearVelocity = nextDir * speed;
                        transform.rotation = Quaternion.Euler(0f, 0f, nextAngle);
                    }
                }
            }
        }

        private static Transform FindNearestHomingTarget(Vector3 origin, float maxRange)
        {
            Transform best = null;
            float bestDistSq = maxRange * maxRange;

            for (int i = 0; i < EnemyAI.ActiveEnemies.Count; i++)
            {
                EnemyAI enemy = EnemyAI.ActiveEnemies[i];
                if (enemy == null) continue;

                float dSq = ((Vector2)(enemy.transform.position - origin)).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = enemy.transform;
                }
            }

            if (BossVoidWarden.ActiveBoss != null)
            {
                float dSq = ((Vector2)(BossVoidWarden.ActiveBoss.transform.position - origin)).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    best = BossVoidWarden.ActiveBoss.transform;
                }
            }

            return best;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_destroyed) return;
            if (other.GetComponent<ChasmPit>() != null) return;

            if (_isPlayerOwned)
            {
                LightableBrazier brazier = other.GetComponent<LightableBrazier>();
                if (brazier != null && !brazier.IsLit)
                {
                    brazier.Ignite();
                }
            }

            if (other.isTrigger) return;

            if (_isPlayerOwned)
            {
                if (other.GetComponent<PlayerController>() != null) return;

                IDamageable target = other.GetComponent<IDamageable>();
                if (target != null)
                {
                    if (_isPiercing)
                    {
                        if (_piercedTargets.Add(other))
                        {
                            Vector2 knockDir = _rb.linearVelocity.sqrMagnitude > 0.001f
                                ? _rb.linearVelocity.normalized
                                : (Vector2)transform.right;
                            target.TakeDamage(_damage, knockDir * 2.5f);
                            if (_isCrit)
                            {
                                FloatingDamageText.SpawnText(other.transform.position + Vector3.up * 0.85f, Loc.Get("vfx.crit"), new Color(1f, 0.62f, 0.16f), 19, 0.72f);
                            }
                            if (_slowDuration > 0f)
                            {
                                target.ApplySlow(_slowDuration, _slowMultiplier);
                            }
                            ImpactFlash(0.12f, 1.5f);
                        }
                        return;
                    }

                    if (_explosionRadius > 0f)
                    {
                        Explode();
                    }
                    else
                    {
                        Vector2 knockDir = _rb.linearVelocity.sqrMagnitude > 0.001f
                            ? _rb.linearVelocity.normalized
                            : (Vector2)transform.right;
                        target.TakeDamage(_damage, knockDir * 2.5f);
                        if (_isCrit)
                        {
                            FloatingDamageText.SpawnText(other.transform.position + Vector3.up * 0.85f, Loc.Get("vfx.crit"), new Color(1f, 0.62f, 0.16f), 19, 0.72f);
                        }
                        if (_slowDuration > 0f)
                        {
                            target.ApplySlow(_slowDuration, _slowMultiplier);
                        }
                        ImpactFlash(0.14f, 1.5f);
                    }
                    Kill();
                    return;
                }
            }
            else
            {
                // Ignore friendly fire on enemies/boss, but let enemy bullets hit/stop on crates & barrels!
                if (other.GetComponent<EnemyAI>() != null || other.GetComponent<BossVoidWarden>() != null || other.GetComponent<HealingMushroom>() != null) return;

                PlayerController player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(_damage);
                    ImpactFlash(0.15f, 1.6f);
                    Kill();
                    return;
                }

                IDamageable cover = other.GetComponent<IDamageable>();
                if (cover != null)
                {
                    cover.TakeDamage(_damage, _rb != null ? _rb.linearVelocity.normalized * 1.5f : Vector2.zero);
                    ImpactFlash(0.12f, 1.3f);
                    Kill();
                    return;
                }
            }

            // Hit wall or obstacle
            if (_bouncesLeft > 0)
            {
                if (TryRicochet(other))
                {
                    return;
                }
            }

            if (_explosionRadius > 0f)
            {
                Explode();
            }
            else
            {
                ImpactFlash(0.12f, 1.4f);
            }
            Kill();
        }

        private bool TryRicochet(Collider2D wallCollider)
        {
            if (wallCollider == _lastBounceCollider && Time.time - _lastBounceTime < 0.05f)
            {
                return true;
            }

            Vector2 vel = _rb.linearVelocity;
            float speed = vel.magnitude;
            if (speed <= 0.001f) return false;

            Vector2 dir = vel / speed;
            Vector2 normal = Vector2.zero;

            Vector2 rayOrigin = (Vector2)_prevPos - dir * 0.1f;
            float rayDist = Vector2.Distance(_prevPos, transform.position) + 0.6f;
            int hitCount = Physics2D.Raycast(rayOrigin, dir, ContactFilter2D.noFilter, _rayBuffer, rayDist);
            for (int i = 0; i < hitCount; i++)
            {
                if (_rayBuffer[i].collider == wallCollider)
                {
                    normal = _rayBuffer[i].normal;
                    break;
                }
            }

            if (normal.sqrMagnitude < 0.001f || Vector2.Dot(dir, normal) >= 0f)
            {
                Vector2 closest = wallCollider.ClosestPoint(transform.position);
                Vector2 away = (Vector2)transform.position - closest;
                if (away.sqrMagnitude > 0.0001f)
                {
                    normal = away.normalized;
                }
                else
                {
                    normal = -dir;
                }
            }

            // Guard against adjacent tile seams when already moving away from this surface normal
            if (Vector2.Dot(dir, normal) >= 0f)
            {
                return true;
            }

            Vector2 reflected = Vector2.Reflect(dir, normal).normalized;
            _rb.linearVelocity = reflected * speed;
            _bouncesLeft--;
            _lastBounceCollider = wallCollider;
            _lastBounceTime = Time.time;

            transform.position += (Vector3)(normal * 0.12f);
            _prevPos = transform.position;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(reflected.y, reflected.x) * Mathf.Rad2Deg);

            LightFlash.Spawn(transform.position, _lightColor, 1.3f, _impactLightRadius * 0.8f, 0.12f, true);
            PixelVFXManager.Play(PixelVFXType.Ricochet, transform.position, Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg, 0.55f, _lightColor);
            return true;
        }

        private void Explode()
        {
            _explodeHitSet.Clear();
            float radSq = _explosionRadius * _explosionRadius;

            if (_isPlayerOwned)
            {
                // Directly hit all active enemies & boss (immune to OverlapCircle buffer saturation!)
                for (int i = EnemyAI.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    EnemyAI enemy = EnemyAI.ActiveEnemies[i];
                    if (enemy == null) continue;
                    if (((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= radSq)
                    {
                        if (_explodeHitSet.Add(enemy))
                        {
                            Vector2 push = ((Vector2)(enemy.transform.position - transform.position)).normalized * 4f;
                            enemy.TakeDamage(_damage, push);
                            if (_slowDuration > 0f) enemy.ApplySlow(_slowDuration, _slowMultiplier);
                        }
                    }
                }

                if (BossVoidWarden.ActiveBoss != null &&
                    ((Vector2)(BossVoidWarden.ActiveBoss.transform.position - transform.position)).sqrMagnitude <= radSq)
                {
                    if (_explodeHitSet.Add(BossVoidWarden.ActiveBoss))
                    {
                        Vector2 push = ((Vector2)(BossVoidWarden.ActiveBoss.transform.position - transform.position)).normalized * 4f;
                        BossVoidWarden.ActiveBoss.TakeDamage(_damage, push);
                        if (_slowDuration > 0f) BossVoidWarden.ActiveBoss.ApplySlow(_slowDuration, _slowMultiplier);
                    }
                }
            }
            else if (PlayerController.Instance != null &&
                     ((Vector2)(PlayerController.Instance.transform.position - transform.position)).sqrMagnitude <= radSq)
            {
                PlayerController.Instance.TakeDamage(_damage);
            }

            // Also hit crates, barrels, braziers via 64-slot buffer (deduplicated)
            int count = Physics2D.OverlapCircle(transform.position, _explosionRadius, ContactFilter2D.noFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _overlapBuffer[i];
                if (hit == null) continue;

                if (_isPlayerOwned)
                {
                    LightableBrazier brazier = hit.GetComponent<LightableBrazier>();
                    if (brazier != null && !brazier.IsLit)
                    {
                        brazier.Ignite();
                    }
                }

                IDamageable target = hit.GetComponent<IDamageable>();
                if (target != null && _explodeHitSet.Add(target))
                {
                    if (!_isPlayerOwned && (hit.GetComponent<EnemyAI>() != null || hit.GetComponent<BossVoidWarden>() != null))
                        continue;

                    Vector3 targetPos = target.Transform != null ? target.Transform.position : hit.transform.position;
                    Vector2 push = (targetPos - transform.position).normalized * 4f;
                    target.TakeDamage(_damage, push);
                    if (_slowDuration > 0f)
                    {
                        target.ApplySlow(_slowDuration, _slowMultiplier);
                    }
                }
            }

            PixelVFXType explosionType = _isDarkExplosion ? PixelVFXType.ExplosionDark : PixelVFXType.ExplosionFire;
            float explosionScale = Mathf.Clamp(_explosionRadius * 0.45f, 1.0f, 1.2f);
            PixelVFXManager.Play(explosionType, transform.position, 0f, explosionScale, _lightColor);
            AudioManager.PlaySfx(SfxId.Explosion);
            LightFlash.Spawn(transform.position, _lightColor, 3.2f, _impactLightRadius, 0.35f, true, RuntimeVisuals.GetCircleSprite(), _explosionRadius * 0.7f);
            BattleDecalsManager.Instance?.SpawnScorch(transform.position, Mathf.Clamp(_explosionRadius * 0.45f, 0.7f, 1.5f));
            PostProcessJuice.Instance?.PulseChromatic(0.32f);
            CameraFollow.Instance?.Shake(0.18f, 0.14f);
            GameFeelManager.Instance?.TriggerHitStop(0.03f);
        }

        private void ImpactFlash(float duration, float intensity)
        {
            PixelVFXManager.Play(_impactEffect, transform.position, transform.eulerAngles.z, 0.55f, _lightColor);
            LightFlash.Spawn(transform.position, _lightColor, intensity, _impactLightRadius, duration, true);
        }

        private void Kill()
        {
            if (_inPool) return;
            _inPool = true;
            _destroyed = true;
            _piercedTargets.Clear();
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
            _active.Remove(this);
            gameObject.SetActive(false);
            _pool.Enqueue(this);
        }

        private void OnDestroy()
        {
            _active.Remove(this);
        }
    }
}
