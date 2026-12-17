using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarklightKnight
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        public float moveSpeed = 5.4f;
        public float dashSpeed = 14.5f;
        public float dashDuration = 0.17f;
        public float dashCooldown = 0.95f;

        [Header("Soul Knight Stats")]
        public int maxHp = 6;
        public int maxShield = 5;
        public float shieldRegenDelay = 3.5f;
        public float shieldRegenInterval = 1.0f;
        public int maxEnergy = 150;
        public float passiveEnergyRegen = 0f;

        [Header("Heroes")]
        public HeroSO[] availableHeroes;

        [Header("Light")]
        public Light2D playerLantern;
        public Light2D aimFlashlight;
        public float baseLanternRadius = 4.6f;

        public HeroSO ActiveHero { get; private set; }
        public float CritChance { get; private set; }
        public float ExtraOrbEnergy { get; private set; }
        public int ExtraHeal { get; private set; }
        public float SpellLightMultiplier { get; private set; } = 1f;

        public int CurrentHp { get; private set; }
        public int CurrentShield { get; private set; }
        public float CurrentEnergy { get; private set; }
        public int RunCoins { get; private set; }
        public int RunKills { get; private set; }
        public int BonusDamage { get; private set; }
        public float FireRateMultiplier { get; private set; } = 1f;
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public bool IsInHub;
        public bool InputLocked { get; set; }
        public bool IsDead { get; private set; }
        public float DashCooldownRemaining => Mathf.Max(0f, _dashCooldownTimer);
        public bool IsDashing => _dashTimer > 0f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private SimpleSpriteAnimator _anim;

        private int _baseMaxHp;
        private int _baseMaxShield;
        private int _baseMaxEnergy;
        private float _baseInitialLanternRadius;

        private Vector2 _moveInput;
        private Vector2 _dashDir;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _dashGhostTimer;
        private float _invulnTimer;
        private float _timeSinceLastDamage;
        private float _shieldRegenTick;
        private float _hitFlashTimer;
        private float _shieldFlashTimer;
        private float _lanternShrinkCurrent = 1f;
        private float _lanternShrinkTarget = 1f;
        private float _lanternShrinkTimer;
        private float _footstepDustTimer;
        private float _seraphHaloTimer = 2.0f;

        private void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<SimpleSpriteAnimator>();

            _baseMaxHp = maxHp;
            _baseMaxShield = maxShield;
            _baseMaxEnergy = maxEnergy;
            _baseInitialLanternRadius = baseLanternRadius;

            CurrentHp = maxHp;
            CurrentShield = maxShield;
            CurrentEnergy = maxEnergy;
        }

        private void Start()
        {
            if (availableHeroes != null && availableHeroes.Length > 0)
            {
                int heroIdx = Mathf.Clamp(MetaProgression.SelectedHeroIndex, 0, availableHeroes.Length - 1);
                HeroSO hero = availableHeroes[heroIdx];
                if (hero != null)
                {
                    PlayerCombat combat = GetComponent<PlayerCombat>();
                    ApplyHero(hero, combat);
                    if (MetaProgression.StarterSecondaryIndex >= 0 && combat != null)
                    {
                        if (IsInHub)
                        {
                            foreach (var rack in FindObjectsByType<HubWeaponRack>(FindObjectsSortMode.None))
                                if (rack.starterIndex == MetaProgression.StarterSecondaryIndex)
                                    combat.weaponSlots[1] = rack.weapon;
                        }
                        else combat.ApplyStarterSecondaryOverride();
                    }
                    return;
                }
            }

            ApplyMetaUpgrades();
        }

        public void ApplyHero(HeroSO hero, PlayerCombat combat)
        {
            if (hero == null) return;

            ActiveHero = hero;

            if (_anim != null)
            {
                if (hero.idleFrames != null && hero.idleFrames.Length > 0)
                {
                    _anim.idleFrames = hero.idleFrames;
                }

                if (hero.runFrames != null && hero.runFrames.Length > 0)
                {
                    _anim.runFrames = hero.runFrames;
                }
                else if (hero.idleFrames != null && hero.idleFrames.Length > 0)
                {
                    _anim.runFrames = hero.idleFrames;
                }
            }

            if (_sr != null && hero.idleFrames != null && hero.idleFrames.Length > 0 && hero.idleFrames[0] != null)
            {
                _sr.sprite = hero.idleFrames[0];
            }

            _baseMaxHp = hero.maxHp;
            _baseMaxShield = hero.maxShield;
            _baseMaxEnergy = hero.maxEnergy;
            _baseInitialLanternRadius = hero.baseLanternRadius;
            moveSpeed = hero.moveSpeed;
            dashCooldown = hero.dashCooldown;
            shieldRegenDelay = hero.shieldRegenDelay;

            CritChance = hero.critChance;
            ExtraOrbEnergy = hero.extraOrbEnergy;
            ExtraHeal = hero.extraHeal;
            SpellLightMultiplier = hero.passive == HeroPassive.ManaConduit ? 1.25f : 1f;
            passiveEnergyRegen = 0f;
            BonusDamage = hero.bonusDamage;
            FireRateMultiplier = 1f + hero.fireRateBonus;

            if (playerLantern != null)
            {
                playerLantern.color = hero.lanternColor;
            }

            ApplyMetaUpgrades();

            if (combat != null)
            {
                if (combat.weaponSlots == null || combat.weaponSlots.Length < 2)
                {
                    combat.weaponSlots = new WeaponSO[2];
                }

                combat.weaponSlots[0] = hero.starterPrimary;
                if (!IsInHub || MetaProgression.StarterSecondaryIndex < 0) combat.weaponSlots[1] = null;
                combat.SelectSlot(0);
            }
        }

        public void AddRunCoins(int amount)
        {
            RunCoins += amount;
        }

        public void AddRunKill()
        {
            RunKills++;
        }

        public void ApplyMetaUpgrades()
        {
            int hpLevel = MetaProgression.GetUpgradeLevel(MetaUpgradeType.MaxHp);
            int shieldLevel = MetaProgression.GetUpgradeLevel(MetaUpgradeType.MaxShield);
            int lanternLevel = MetaProgression.GetUpgradeLevel(MetaUpgradeType.LanternRadius);
            int energyLevel = MetaProgression.GetUpgradeLevel(MetaUpgradeType.MaxEnergy);

            maxHp = _baseMaxHp + hpLevel;
            maxShield = _baseMaxShield + shieldLevel;
            maxEnergy = _baseMaxEnergy + energyLevel * 25;
            baseLanternRadius = _baseInitialLanternRadius * (1f + lanternLevel * 0.12f);

            CurrentHp = maxHp;
            CurrentShield = maxShield;
            CurrentEnergy = maxEnergy;
        }

        public enum Exposure { Dark, Lantern, Beacon }

        // Temporary flashes and enemy lights never count as player illumination.
        public static Exposure ExposureAt(Vector2 point)
        {
            var p = Instance;
            if (p == null || p.IsInHub) return Exposure.Lantern;
            foreach (var flare in FlareBeacon.ActiveFlares)
                if (flare != null && flare.Illuminates(point)) return Exposure.Beacon;
            var room = DungeonGenerator.Instance?.CurrentRoom;
            if (room != null && room.InBrazierLight(point)) return Exposure.Beacon;

            Vector2 delta = point - (Vector2)p.transform.position;
            float distance = delta.magnitude;
            var beam = p.aimFlashlight;
            bool lit = p.playerLantern != null && p.playerLantern.isActiveAndEnabled &&
                distance <= p.playerLantern.pointLightOuterRadius;
            if (!lit && beam != null && beam.isActiveAndEnabled && distance <= beam.pointLightOuterRadius)
                lit = Vector2.Angle(beam.transform.up, delta) <= beam.pointLightOuterAngle * 0.5f;
            if (!lit) return Exposure.Dark;

            int hits = Physics2D.Raycast(p.transform.position, delta.normalized,
                new ContactFilter2D { useTriggers = false }, LightHits, distance);
            for (int i = 0; i < hits; i++)
            {
                var hit = LightHits[i].collider;
                if (hit.attachedRigidbody == null && !hit.TryGetComponent<HealingMushroom>(out _))
                    return Exposure.Dark;
            }
            return Exposure.Lantern;
        }

        private static readonly RaycastHit2D[] LightHits = new RaycastHit2D[16];

        public static int LightDamage(int damage, Exposure light)
        {
            if (damage <= 0 || light == Exposure.Lantern) return damage;
            int change = Mathf.Max(1, Mathf.RoundToInt(damage * 0.25f));
            return light == Exposure.Dark ? Mathf.Max(1, damage - change) : damage + change;
        }

        public void ApplyLanternShrink(float multiplier, float duration)
        {
            _lanternShrinkTarget = Mathf.Clamp(multiplier, 0.2f, 1f);
            _lanternShrinkTimer = Mathf.Max(_lanternShrinkTimer, Mathf.Max(0f, duration));
        }

        private void Update()
        {
            if (InputLocked || Time.timeScale <= 0.01f)
            {
                _moveInput = Vector2.zero;
                _dashTimer = 0f;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                _anim?.SetMoving(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (!IsInHub && kb.rKey.wasPressedThisFrame)
            {
                ModalManager.CleanupPoolsBeforeSceneLoad();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            if (IsDead || (DungeonGenerator.Instance != null && DungeonGenerator.Instance.RunVictory))
            {
                _moveInput = Vector2.zero;
                _anim?.SetMoving(false);
                return;
            }

            // Movement input (WASD / Arrow keys)
            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            _moveInput = new Vector2(x, y).normalized;

            // Dash input
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= Time.deltaTime;

            if ((kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) && _dashCooldownTimer <= 0f)
            {
                StartDash();
            }

            // Dash afterimage trail
            if (IsDashing)
            {
                _dashGhostTimer -= Time.deltaTime;
                if (_dashGhostTimer <= 0f)
                {
                    _dashGhostTimer = 0.045f;
                    if (_sr != null && _sr.sprite != null)
                    {
                        PixelVFXManager.SpawnDashGhost(_sr.sprite, transform.position, _sr.flipX, new Color(0.45f, 0.9f, 1f, 0.7f));
                    }
                }
            }

            // Footstep dust puffs while moving (not dashing)
            if (_moveInput.sqrMagnitude > 0.01f && !IsDashing)
            {
                _footstepDustTimer -= Time.deltaTime;
                if (_footstepDustTimer <= 0f)
                {
                    _footstepDustTimer = 0.22f;
                    BattleDecalsManager.Instance?.SpawnDustPuff(transform.position + Vector3.down * 0.35f);
                }
            }
            else
            {
                _footstepDustTimer = Mathf.Min(_footstepDustTimer, 0.05f);
            }

            // Squash-and-stretch smooth recovery
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, 1f - Mathf.Exp(-14f * Time.deltaTime));

            // Animate & face cursor
            if (_anim != null)
            {
                bool moving = _moveInput.sqrMagnitude > 0.01f || IsDashing;
                _anim.fps = moving ? HeroSO.RunFps : HeroSO.IdleFps;
                _anim.SetMoving(moving);
                if (Mouse.current != null && Camera.main != null)
                {
                    Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    _anim.SetFacingLeft(mouseWorld.x < transform.position.x);
                }
            }

            // Soul Knight Shield Regen (single source of truth in PerkSystem.ApplyPerk)
            _timeSinceLastDamage += Time.deltaTime;
            float effectiveShieldRegenDelay = shieldRegenDelay;

            if (_timeSinceLastDamage >= effectiveShieldRegenDelay && CurrentShield < maxShield)
            {
                _shieldRegenTick += Time.deltaTime;
                if (_shieldRegenTick >= shieldRegenInterval)
                {
                    _shieldRegenTick = 0f;
                    CurrentShield = Mathf.Min(maxShield, CurrentShield + 1);
                    AudioManager.PlaySfx(SfxId.ShieldRegen);
                    LightFlash.Spawn(transform.position, new Color(0.35f, 0.8f, 1f), 1.4f, 2.2f, 0.25f, true);
                }
            }

            // Seraph (HaloRadiance) unique passive: periodic radiant pulse revealing darkness & damaging close foes
            if (!IsInHub && ActiveHero != null && ActiveHero.passive == HeroPassive.HaloRadiance)
            {
                _seraphHaloTimer -= Time.deltaTime;
                if (_seraphHaloTimer <= 0f)
                {
                    _seraphHaloTimer = 3.5f;
                    Color haloCol = new Color(1f, 0.92f, 0.45f);
                    LightFlash.Spawn(transform.position, haloCol, 2.6f, 5.4f, 0.42f, true, RuntimeVisuals.GetCircleSprite(), 0.65f);
                    for (int i = EnemyAI.ActiveEnemies.Count - 1; i >= 0; i--)
                    {
                        EnemyAI enemy = EnemyAI.ActiveEnemies[i];
                        if (enemy == null) continue;
                        Vector2 delta = (Vector2)(enemy.transform.position - transform.position);
                        if (delta.sqrMagnitude <= 2.4f * 2.4f)
                        {
                            Vector2 push = delta.sqrMagnitude > 0.001f ? delta.normalized * 3.0f : Vector2.right;
                            enemy.TakeDamage(1, push);
                        }
                    }
                }
            }

            // No passive energy regeneration (Soul Knight economy: collect Energy Orbs, crates, or shrines;
            // low-energy fallback spark in PlayerCombat guarantees zero mana softlocks)

            // Hit & shield flash visuals
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_sr != null)
                    _sr.color = _hitFlashTimer > 0f ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white;
            }
            else if (_shieldFlashTimer > 0f)
            {
                _shieldFlashTimer -= Time.deltaTime;
                if (_sr != null)
                    _sr.color = _shieldFlashTimer > 0f ? new Color(0.55f, 0.9f, 1f, 1f) : Color.white;
            }

            // Boss Light Devour lantern shrink smooth recovery
            if (_lanternShrinkTimer > 0f)
            {
                _lanternShrinkTimer -= Time.deltaTime;
                _lanternShrinkCurrent = Mathf.Lerp(_lanternShrinkCurrent, _lanternShrinkTarget, 1f - Mathf.Exp(-7f * Time.deltaTime));
            }
            else
            {
                _lanternShrinkTarget = 1f;
                _lanternShrinkCurrent = Mathf.Lerp(_lanternShrinkCurrent, 1f, 1f - Mathf.Exp(-5f * Time.deltaTime));
            }

            // Subtle lantern pulse
            if (playerLantern != null)
            {
                float pulse = Mathf.Sin(Time.time * 4.5f) * 0.12f;
                float dashBoost = IsDashing ? 1.4f : 0f;
                playerLantern.pointLightOuterRadius = Mathf.Max(1.0f, baseLanternRadius * _lanternShrinkCurrent + pulse + dashBoost);
            }

            if (aimFlashlight != null)
            {
                aimFlashlight.pointLightOuterRadius = Mathf.Max(1.8f, (baseLanternRadius * 1.95f) * _lanternShrinkCurrent);
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || InputLocked || Time.timeScale <= 0.01f)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.fixedDeltaTime;
                _rb.linearVelocity = _dashDir * dashSpeed;
            }
            else
            {
                _rb.linearVelocity = _moveInput * (moveSpeed * MoveSpeedMultiplier);
            }
        }

        private void StartDash()
        {
            int shadowDashRank = PerkSystem.Instance != null ? PerkSystem.Instance.GetRank(PerkId.ShadowDash) : 0;

            if (_moveInput.sqrMagnitude > 0.01f)
            {
                _dashDir = _moveInput;
            }
            else if (Mouse.current != null && Camera.main != null)
            {
                Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 toAim = (Vector2)(mouseWorld - transform.position);
                _dashDir = toAim.sqrMagnitude > 0.01f ? toAim.normalized : Vector2.right;
            }
            else
            {
                _dashDir = Vector2.right;
            }

            _dashTimer = dashDuration;
            _dashCooldownTimer = shadowDashRank > 0
                ? Mathf.Max(0.28f, dashCooldown * Mathf.Pow(0.75f, shadowDashRank))
                : dashCooldown;
            _dashGhostTimer = 0f;
            _invulnTimer = dashDuration + 0.08f;

            AudioManager.PlaySfx(SfxId.Dash);
            transform.localScale = new Vector3(1.22f, 0.82f, 1f);
            PostProcessJuice.Instance?.PulseChromatic(0.28f);
            LightFlash.Spawn(transform.position, new Color(0.5f, 0.9f, 1f), 1.8f, 2.8f, 0.22f, true, RuntimeVisuals.GetCircleSprite(), 0.28f);

            if (ActiveHero != null && ActiveHero.passive == HeroPassive.IronGuard)
            {
                LightFlash.Spawn(transform.position, new Color(0.28f, 0.92f, 1f), 2.8f, 3.6f, 0.26f, true, RuntimeVisuals.GetCircleSprite(), 0.42f);
                Collider2D[] ironHits = Physics2D.OverlapCircleAll(transform.position, 2.1f);
                for (int i = 0; i < ironHits.Length; i++)
                {
                    Collider2D col = ironHits[i];
                    if (col == null || col.gameObject == gameObject) continue;
                    IDamageable damageable = col.GetComponent<IDamageable>();
                    if (damageable != null)
                    {
                        Vector2 delta = (Vector2)(col.transform.position - transform.position);
                        Vector2 kb = (delta.sqrMagnitude > 0.0001f ? delta.normalized : _dashDir) * 4.5f;
                        damageable.TakeDamage(2, kb);
                    }
                }
            }

            if (shadowDashRank > 0)
            {
                float novaRadius = 2.0f + 0.45f * (shadowDashRank - 1);
                int novaDmg = 2 + (shadowDashRank - 1);
                PixelVFXManager.Play(PixelVFXType.FrostNova, transform.position, 0f, 0.85f + 0.15f * (shadowDashRank - 1));
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, novaRadius);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D col = hits[i];
                    if (col == null || col.gameObject == gameObject) continue;
                    IDamageable damageable = col.GetComponent<IDamageable>();
                    if (damageable != null)
                    {
                        Vector2 kb = ((Vector2)(col.transform.position - transform.position)).normalized * 4.0f;
                        damageable.TakeDamage(novaDmg, kb);
                        damageable.ApplySlow(2.2f, 0.5f);
                    }
                }
            }
        }

        public bool TryConsumeEnergy(float amount)
        {
            if (amount <= 0f) return true;
            if (CurrentEnergy < amount) return false;
            CurrentEnergy -= amount;
            return true;
        }

        public void AddEnergy(float amount)
        {
            CurrentEnergy = Mathf.Min(maxEnergy, CurrentEnergy + amount);
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
        }

        public void UpgradeMaxShield(int delta)
        {
            if (delta <= 0) return;
            maxShield += delta;
            CurrentShield = Mathf.Min(maxShield, CurrentShield + delta);
        }

        public void UpgradeMaxEnergy(int delta)
        {
            if (delta <= 0) return;
            maxEnergy += delta;
            CurrentEnergy = Mathf.Min(maxEnergy, CurrentEnergy + delta);
        }

        public void UpgradeLanternRadius(float multiplier)
        {
            if (multiplier <= 0f) return;
            baseLanternRadius *= multiplier;
        }

        public void AddBonusDamage(int d)
        {
            BonusDamage += d;
        }

        public void MultiplyFireRate(float m)
        {
            FireRateMultiplier = Mathf.Clamp(FireRateMultiplier * m, 0.5f, 2.5f);
        }

        public void MultiplyMoveSpeed(float m)
        {
            MoveSpeedMultiplier = Mathf.Clamp(MoveSpeedMultiplier * m, 0.6f, 1.8f);
        }

        public bool TrySpendCoins(int cost)
        {
            if (cost <= 0) return true;
            if (MetaProgression.TotalCoins < cost) return false;
            MetaProgression.TotalCoins -= cost;
            return true;
        }

        public void TakeDirectHpCost(int hpCost)
        {
            if (IsDead || hpCost <= 0) return;
            CurrentHp = Mathf.Max(1, CurrentHp - hpCost);
            _hitFlashTimer = 0.16f;
            AudioManager.PlaySfx(SfxId.PlayerHurt);
            LightFlash.Spawn(transform.position, new Color(0.95f, 0.15f, 0.25f), 2.2f, 3.0f, 0.22f, true);
        }

        public void TakeDamage(int amount)
        {
            if (IsInHub || IsDead || _invulnTimer > 0f || amount <= 0) return;
            if (DungeonGenerator.Instance != null && DungeonGenerator.Instance.RunVictory) return;

            _timeSinceLastDamage = 0f;
            _shieldRegenTick = 0f;
            _invulnTimer = 0.45f;
            transform.localScale = new Vector3(0.88f, 1.12f, 1f);

            int prevShield = CurrentShield;
            int remaining = amount;
            bool shieldAbsorbed = false;
            if (CurrentShield > 0)
            {
                int absorbed = Mathf.Min(CurrentShield, remaining);
                CurrentShield -= absorbed;
                remaining -= absorbed;
                shieldAbsorbed = absorbed > 0;
            }

            if (shieldAbsorbed && CurrentShield > 0)
            {
                AudioManager.PlaySfx(SfxId.PlayerShield);
                _shieldFlashTimer = 0.1f;
                PixelVFXManager.Play(PixelVFXType.BulletImpact, transform.position, Random.Range(0f, 360f), 0.32f, new Color(0.55f, 0.9f, 1f));
            }
            else if (prevShield > 0 && CurrentShield == 0)
            {
                AudioManager.PlaySfx(SfxId.ShieldBreak);
                _shieldFlashTimer = 0.12f;
                PixelVFXManager.Play(PixelVFXType.ShieldBlock, transform.position, 0f, 0.55f);
                LightFlash.Spawn(transform.position, new Color(0.45f, 0.88f, 1f), 2.2f, 2.2f, 0.2f, true);
                PostProcessJuice.Instance?.PulseDamageVignette(new Color(0.2f, 0.8f, 1f), 0.20f);
                PostProcessJuice.Instance?.PulseChromatic(0.45f);
            }

            if (remaining > 0)
            {
                CurrentHp = Mathf.Max(0, CurrentHp - remaining);
                _hitFlashTimer = 0.16f;
                AudioManager.PlaySfx(SfxId.PlayerHurt);
                LightFlash.Spawn(transform.position, new Color(1f, 0.25f, 0.25f), 2.4f, 3.6f, 0.25f, true);
                PostProcessJuice.Instance?.PulseDamageVignette(new Color(0.9f, 0.12f, 0.16f), 0.26f);
                PostProcessJuice.Instance?.PulseChromatic(0.38f);
                GameHUD.Instance?.TriggerDamageFlash(false);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.72f, $"-{remaining} HP", new Color(1f, 0.30f, 0.34f), 20, 0.85f);
            }
            else if (shieldAbsorbed)
            {
                GameHUD.Instance?.TriggerDamageFlash(true);
                FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.72f, Loc.Get("vfx.shield_hit"), new Color(0.45f, 0.90f, 1f), 17, 0.75f);
            }

            CameraFollow.Instance?.Shake(0.2f, 0.16f);

            if (CurrentHp <= 0)
            {
                IsDead = true;
                _rb.linearVelocity = Vector2.zero;
                if (_sr != null) _sr.color = new Color(0.35f, 0.35f, 0.35f, 0.7f);
            }
        }
    }
}
