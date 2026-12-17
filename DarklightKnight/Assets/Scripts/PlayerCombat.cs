using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class PlayerCombat : MonoBehaviour
    {
        private const float PickupRange = 1.6f;
        private static readonly Vector3 WeaponRestLocalPos = new Vector3(0.45f, 0f, 0f);

        [Header("Weapons (2-Slot Soul Knight System)")]
        public Transform weaponPivot;
        public SpriteRenderer weaponSpriteRenderer;
        public WeaponSO[] weaponSlots = new WeaponSO[2];
        public Material litSpriteMaterial;

        [Header("Flare Ability (RMB / Q)")]
        public Sprite flareSprite;
        public float flareCooldown = 5f;
        public float flareDuration = 5.5f;
        public float flareThrowSpeed = 10f;

        public int ActiveSlotIndex { get; private set; }
        public WeaponSO ActiveWeapon => (weaponSlots != null && ActiveSlotIndex >= 0 && ActiveSlotIndex < weaponSlots.Length)
            ? weaponSlots[ActiveSlotIndex]
            : null;
        public WeaponPickup NearbyPickup { get; private set; }
        public string NearbyInteractPrompt { get; private set; }
        public float FlareCooldownRemaining => Mathf.Max(0f, _flareCooldownTimer);

        public string ActiveWeaponName => ActiveWeapon != null
            ? $"{ActiveSlotIndex + 1}. {ActiveWeapon.weaponName} ({ActiveWeapon.energyCost:0} EN)"
            : $"{ActiveSlotIndex + 1}. Empty";

        private PlayerController _player;
        private Camera _cam;
        private IInteractable _nearbyInteractable;
        private float _fireCooldown;
        private float _flareCooldownTimer;
        private Vector2 _aimDir = Vector2.right;
        private float _meleeSwingAngle;
        private float _meleeSwingSign = 1f;
        private LineRenderer _sniperSightLine;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _cam = Camera.main;
            if (litSpriteMaterial != null)
            {
                RuntimeVisuals.RegisterMaterials(litSpriteMaterial, null);
            }
            if (weaponSlots == null || weaponSlots.Length < 2)
            {
                weaponSlots = new WeaponSO[2];
            }
            SelectSlot(0);
        }

        public void ApplyStarterSecondaryOverride()
        {
            if (_player != null && !_player.IsInHub &&
                MetaProgression.StarterSecondaryIndex >= 0 &&
                DungeonGenerator.Instance != null &&
                DungeonGenerator.Instance.allWeapons != null)
            {
                WeaponSO starterSecondary = FindStarterSecondaryWeapon(
                    DungeonGenerator.Instance.allWeapons,
                    MetaProgression.StarterSecondaryIndex);

                if (starterSecondary != null)
                {
                    if (weaponSlots == null || weaponSlots.Length < 2)
                    {
                        weaponSlots = new WeaponSO[2];
                    }
                    weaponSlots[1] = starterSecondary;
                    MetaProgression.StarterSecondaryIndex = -1;
                    ApplyActiveWeaponVisual();
                }
            }
        }

        private static WeaponSO FindStarterSecondaryWeapon(WeaponSO[] weapons, int starterIndex)
        {
            if (weapons == null || weapons.Length == 0) return null;

            string targetName;
            WeaponFireMode fallbackMode;
            switch (starterIndex)
            {
                case 1:
                    targetName = "ArcaneFireStaff";
                    fallbackMode = WeaponFireMode.ExplosiveOrb;
                    break;
                case 2:
                    targetName = "FrostVoidWand";
                    fallbackMode = WeaponFireMode.BouncingFrostOrb;
                    break;
                case 3:
                    targetName = "PlasmaKatana";
                    fallbackMode = WeaponFireMode.MeleeSlash;
                    break;
                default:
                    targetName = "FlashShotgun";
                    fallbackMode = WeaponFireMode.ShotgunSpread;
                    break;
            }

            WeaponSO modeFallback = null;
            for (int i = 0; i < weapons.Length; i++)
            {
                WeaponSO w = weapons[i];
                if (w == null) continue;

                string assetName = w.name != null ? w.name.Replace(" ", string.Empty) : string.Empty;
                string displayName = w.weaponName != null ? w.weaponName.Replace(" ", string.Empty) : string.Empty;

                if (string.Equals(assetName, targetName, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(displayName, targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return w;
                }

                if (modeFallback == null && w.fireMode == fallbackMode)
                {
                    modeFallback = w;
                }
            }

            return modeFallback;
        }

        private void Update()
        {
            bool victory = DungeonGenerator.Instance != null && DungeonGenerator.Instance.RunVictory;
            if (_player == null || _player.IsDead || _player.InputLocked || Time.timeScale <= 0.01f || victory)
            {
                NearbyPickup = null;
                NearbyInteractPrompt = null;
                _nearbyInteractable = null;
                SetSniperSightVisible(false);
                PixelCrosshair.Instance?.SetLowEnergyWarning(false);
                return;
            }

            if (_fireCooldown > 0f) _fireCooldown -= Time.deltaTime;
            if (_flareCooldownTimer > 0f) _flareCooldownTimer -= Time.deltaTime;

            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;
            if (_cam == null) _cam = Camera.main;
            if (mouse == null || _cam == null) return;

            UpdateAim(mouse);
            UpdateWeaponVisualTransform();
            UpdateWeaponSwitching(mouse, kb);
            UpdateSniperSightline();
            UpdateNearbyInteractable();

            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (_nearbyInteractable != null && _nearbyInteractable.CanInteract)
                {
                    _nearbyInteractable.Interact(_player, this);
                }
                else if (NearbyPickup != null)
                {
                    PickupOrSwapWeapon(NearbyPickup);
                }
            }

            WeaponSO active = ActiveWeapon;
            bool lowEnergy = active != null && _player.CurrentEnergy < active.energyCost;
            PixelCrosshair.Instance?.SetLowEnergyWarning(lowEnergy);

            // Fire primary weapon (LMB)
            if (mouse.leftButton.isPressed && _fireCooldown <= 0f && active != null)
            {
                FireActiveWeapon(active);
            }

            // Throw Flare Beacon (RMB or Q)
            bool flarePressed = mouse.rightButton.wasPressedThisFrame || (kb != null && kb.qKey.wasPressedThisFrame);
            if (flarePressed && _flareCooldownTimer <= 0f)
            {
                ThrowFlare();
            }
        }

        private void UpdateAim(Mouse mouse)
        {
            Vector2 mouseScreen = mouse.position.ReadValue();
            Vector3 mouseWorld = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_cam.transform.position.z));
            Vector2 dir = mouseWorld - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                _aimDir = dir.normalized;
            }
        }

        private void UpdateWeaponVisualTransform()
        {
            _meleeSwingAngle = Mathf.Lerp(_meleeSwingAngle, 0f, 1f - Mathf.Exp(-16f * Time.deltaTime));

            if (weaponPivot != null)
            {
                float angle = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg + _meleeSwingAngle;
                weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (_player != null && _player.aimFlashlight != null)
            {
                float angle = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg;
                Quaternion targetRot = Quaternion.Euler(0f, 0f, angle - 90f);
                _player.aimFlashlight.transform.rotation = Quaternion.Slerp(
                    _player.aimFlashlight.transform.rotation,
                    targetRot,
                    1f - Mathf.Exp(-18f * Time.deltaTime));
            }

            if (weaponSpriteRenderer != null)
            {
                WeaponSO active = ActiveWeapon;
                float rotOffset = active != null ? active.spriteRotationOffset : 0f;
                bool aimingLeft = _aimDir.x < 0f;

                weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, rotOffset);
                if (Mathf.Abs(rotOffset) > 45f)
                {
                    weaponSpriteRenderer.flipY = false;
                    weaponSpriteRenderer.flipX = aimingLeft;
                }
                else
                {
                    weaponSpriteRenderer.flipX = false;
                    weaponSpriteRenderer.flipY = aimingLeft;
                }

                weaponSpriteRenderer.transform.localPosition = Vector3.Lerp(
                    weaponSpriteRenderer.transform.localPosition,
                    WeaponRestLocalPos,
                    1f - Mathf.Exp(-18f * Time.deltaTime));
            }
        }

        private float _lastScrollSwitchTime = -10f;

        private void UpdateWeaponSwitching(Mouse mouse, Keyboard kb)
        {
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
                if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
                if (kb.tabKey.wasPressedThisFrame) SelectSlot(1 - ActiveSlotIndex);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.05f && Time.unscaledTime - _lastScrollSwitchTime >= 0.14f)
            {
                _lastScrollSwitchTime = Time.unscaledTime;
                SelectSlot(1 - ActiveSlotIndex);
            }
        }

        public void SelectSlot(int index)
        {
            if (weaponSlots == null || weaponSlots.Length == 0) return;
            index = Mathf.Clamp(index, 0, weaponSlots.Length - 1);
            if (weaponSlots[index] == null) return;
            ActiveSlotIndex = index;
            _meleeSwingAngle = 0f;
            ApplyActiveWeaponVisual();
        }

        private void ApplyActiveWeaponVisual()
        {
            if (weaponSpriteRenderer == null) return;
            WeaponSO active = ActiveWeapon;
            if (active != null && active.weaponSprite != null)
            {
                weaponSpriteRenderer.enabled = true;
                weaponSpriteRenderer.sprite = active.weaponSprite;
                weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, active.spriteRotationOffset);
            }
            else
            {
                weaponSpriteRenderer.enabled = false;
                weaponSpriteRenderer.sprite = null;
            }

            if (active == null || active.fireMode != WeaponFireMode.SniperSight)
            {
                SetSniperSightVisible(false);
            }
        }

        private void EnsureSniperSightLine()
        {
            if (_sniperSightLine != null) return;
            GameObject sightObj = new GameObject("SniperLaserSight");
            sightObj.transform.SetParent(transform, false);
            _sniperSightLine = sightObj.AddComponent<LineRenderer>();
            _sniperSightLine.useWorldSpace = true;
            _sniperSightLine.positionCount = 2;
            _sniperSightLine.startWidth = 0.025f;
            _sniperSightLine.endWidth = 0.025f;
            _sniperSightLine.sortingOrder = 18;
            _sniperSightLine.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            Color crimson = new Color(1f, 0.14f, 0.22f, 0.72f);
            _sniperSightLine.startColor = crimson;
            _sniperSightLine.endColor = new Color(1f, 0.14f, 0.22f, 0.35f);
            _sniperSightLine.enabled = false;
        }

        private void SetSniperSightVisible(bool visible)
        {
            if (_sniperSightLine != null)
            {
                _sniperSightLine.enabled = visible;
            }
        }

        private void UpdateSniperSightline()
        {
            WeaponSO active = ActiveWeapon;
            if (active == null || active.fireMode != WeaponFireMode.SniperSight)
            {
                SetSniperSightVisible(false);
                return;
            }

            EnsureSniperSightLine();
            Vector3 origin = GetMuzzleWorldPosition(active);
            const float maxDist = 24f;
            Vector3 endPoint = origin + (Vector3)(_aimDir * maxDist);

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, _aimDir, maxDist);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.GetComponent<PlayerController>() != null) continue;
                if (col.GetComponent<ChasmPit>() != null) continue;
                if (col.GetComponent<IDamageable>() != null) continue;

                endPoint = hits[i].point;
                break;
            }

            _sniperSightLine.SetPosition(0, origin);
            _sniperSightLine.SetPosition(1, endPoint);
            _sniperSightLine.enabled = true;
        }

        private void UpdateNearbyInteractable()
        {
            WeaponPickup closestPickup = null;
            IInteractable closestInteractable = null;
            float bestDistSq = PickupRange * PickupRange;

            for (int i = 0; i < WeaponPickup.ActivePickups.Count; i++)
            {
                WeaponPickup candidate = WeaponPickup.ActivePickups[i];
                if (candidate == null || candidate.weapon == null) continue;

                float distSq = ((Vector2)(candidate.transform.position - transform.position)).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    closestPickup = candidate;
                    closestInteractable = null;
                }
            }

            for (int i = 0; i < InteractableRegistry.Active.Count; i++)
            {
                IInteractable candidate = InteractableRegistry.Active[i];
                if (candidate == null || !candidate.CanInteract) continue;

                float distSq = ((Vector2)(candidate.Position - transform.position)).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    closestInteractable = candidate;
                    closestPickup = null;
                }
            }

            _nearbyInteractable = closestInteractable;
            NearbyPickup = closestPickup;

            if (closestInteractable != null)
            {
                NearbyInteractPrompt = closestInteractable.InteractionPrompt;
            }
            else if (closestPickup != null && closestPickup.weapon != null)
            {
                WeaponSO w = closestPickup.weapon;
                string dmgStr = w.projectileCount > 1 ? $"{w.damage}x{w.projectileCount}" : w.damage.ToString();
                NearbyInteractPrompt = Loc.Format("prompt.pickup_weapon_stats", Loc.WeaponRarityName(w.rarity) + " · " + Loc.WeaponName(w), dmgStr, Mathf.RoundToInt(w.energyCost));
            }
            else
            {
                NearbyInteractPrompt = null;
            }
        }

        private void PickupOrSwapWeapon(WeaponPickup pickup)
        {
            WeaponSO pickedWeapon = pickup.weapon;
            if (pickedWeapon == null) return;

            int otherSlot = 1 - ActiveSlotIndex;
            if (weaponSlots[ActiveSlotIndex] == null)
            {
                weaponSlots[ActiveSlotIndex] = pickedWeapon;
            }
            else if (weaponSlots[otherSlot] == null)
            {
                weaponSlots[otherSlot] = pickedWeapon;
                ActiveSlotIndex = otherSlot;
            }
            else
            {
                WeaponSO droppedWeapon = weaponSlots[ActiveSlotIndex];
                weaponSlots[ActiveSlotIndex] = pickedWeapon;
                WeaponPickup.Spawn(droppedWeapon, pickup.transform.position, litSpriteMaterial);
            }

            ApplyActiveWeaponVisual();
            Color rarityCol = WeaponSO.GetRarityColor(pickedWeapon.rarity);
            FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.78f, Loc.WeaponName(pickedWeapon), rarityCol, 18, 1.15f);
            Destroy(pickup.gameObject);
            NearbyPickup = null;
        }

        private float _lastNoManaCalloutTime = -10f;

        private Vector3 GetMuzzleWorldPosition(WeaponSO weapon)
        {
            Vector3 pivotPos = weaponPivot != null ? weaponPivot.position : transform.position;
            float aimAngle = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg;
            Vector2 localOffset = weapon.muzzleLocalOffset;
            if (_aimDir.x < 0f)
            {
                localOffset.y = -localOffset.y;
            }
            Vector2 worldOffset = Quaternion.Euler(0f, 0f, aimAngle) * localOffset;
            Vector3 desired = pivotPos + (Vector3)worldOffset;

            // Guard against wall-piercing when firing flush against a wall
            Vector2 fromPlayer = (Vector2)(desired - transform.position);
            float dist = fromPlayer.magnitude;
            if (dist > 0.05f)
            {
                RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, fromPlayer / dist, dist);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D c = hits[i].collider;
                    if (c == null || c.isTrigger || c.gameObject == gameObject) continue;
                    if (c.GetComponent<ChasmPit>() != null) continue;
                    if (c.GetComponent<IDamageable>() != null) continue;
                    return transform.position + (Vector3)((fromPlayer / dist) * Mathf.Max(0.05f, hits[i].distance - 0.10f));
                }
            }
            return desired;
        }

        private void FireActiveWeapon(WeaponSO weapon)
        {
            if (!_player.TryConsumeEnergy(weapon.energyCost))
            {
                if (Time.time - _lastNoManaCalloutTime >= 1.2f)
                {
                    _lastNoManaCalloutTime = Time.time;
                    FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, Loc.Get("vfx.no_mana"), new Color(0.45f, 0.88f, 1f), 17, 0.9f);
                }
                FireLowEnergyFallback(weapon);
                return;
            }

            int bonusDmg = _player.BonusDamage;
            float fireRateMult = _player.FireRateMultiplier;
            _fireCooldown = Mathf.Max(0.03f, weapon.fireCooldown / fireRateMult);
            Vector3 spawnPos = GetMuzzleWorldPosition(weapon);
            float aimAngle = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg;

            switch (weapon.fireMode)
            {
                case WeaponFireMode.IceFork:
                case WeaponFireMode.CinderDrum:
                case WeaponFireMode.ThornBow:
                case WeaponFireMode.OrbitCoil:
                case WeaponFireMode.Daybreak:
                case WeaponFireMode.NightTide:
                {
                    bool solar = weapon.fireMode == WeaponFireMode.Daybreak;
                    bool tide = weapon.fireMode == WeaponFireMode.NightTide;
                    int count = Mathf.Max(1, weapon.projectileCount);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = count == 1 ? 0f : (i / (count - 1f) - 0.5f) * weapon.spreadAngle;
                        Vector2 dir = Quaternion.Euler(0, 0, angle) * _aimDir;
                        // Parallel solar beams have a narrow gap and can pierce a crowd.
                        Vector3 origin = solar ? spawnPos + (Vector3)Vector2.Perpendicular(_aimDir) * ((i - 1) * 0.36f) : spawnPos;
                        SpawnWeaponProjectile(origin, solar ? _aimDir : dir, weapon.projectileSpeed, weapon, bonusDmg,
                            isHoming: weapon.fireMode == WeaponFireMode.OrbitCoil || tide,
                            explodeOnExpire: weapon.explosionRadius > 0f, isDarkExplosion: tide,
                            isPiercing: solar || weapon.fireMode == WeaponFireMode.ThornBow);
                    }
                    break;
                }
                case WeaponFireMode.SingleProjectile:
                case WeaponFireMode.ExplosiveOrb:
                case WeaponFireMode.BouncingFrostOrb:
                {
                    SpawnWeaponProjectile(spawnPos, _aimDir, weapon.projectileSpeed, weapon, bonusDmg);
                    break;
                }
                case WeaponFireMode.ShotgunSpread:
                {
                    int count = Mathf.Max(1, weapon.projectileCount);
                    for (int i = 0; i < count; i++)
                    {
                        float offsetAngle = count == 1
                            ? 0f
                            : Mathf.Lerp(-weapon.spreadAngle * 0.5f, weapon.spreadAngle * 0.5f, i / (float)(count - 1));
                        Vector2 spreadDir = Quaternion.Euler(0f, 0f, offsetAngle) * _aimDir;
                        float speed = weapon.projectileSpeed + Random.Range(-0.8f, 0.8f);
                        SpawnWeaponProjectile(spawnPos, spreadDir, speed, weapon, bonusDmg);
                    }
                    break;
                }
                case WeaponFireMode.RapidAuto:
                {
                    int count = Mathf.Max(1, weapon.projectileCount);
                    for (int i = 0; i < count; i++)
                    {
                        float jitter = weapon.spreadAngle > 0f
                            ? Random.Range(-weapon.spreadAngle * 0.5f, weapon.spreadAngle * 0.5f)
                            : 0f;
                        Vector2 shotDir = Quaternion.Euler(0f, 0f, jitter) * _aimDir;
                        SpawnWeaponProjectile(spawnPos, shotDir, weapon.projectileSpeed, weapon, bonusDmg);
                    }
                    break;
                }
                case WeaponFireMode.PiercingLaser:
                {
                    FireLaser(spawnPos, _aimDir, weapon, bonusDmg);
                    break;
                }
                case WeaponFireMode.MeleeSlash:
                {
                    FireMeleeSlash(spawnPos, aimAngle, weapon, bonusDmg);
                    break;
                }
                case WeaponFireMode.ChainLightning:
                {
                    FireChainLightning(spawnPos, weapon, bonusDmg);
                    break;
                }
                case WeaponFireMode.BouncingGrenade:
                {
                    int grenadeBounces = Mathf.Max(2, weapon.maxBounces);
                    float grenadeRadius = weapon.explosionRadius > 0f ? weapon.explosionRadius : 2.8f;
                    SpawnWeaponProjectile(
                        spawnPos,
                        _aimDir,
                        weapon.projectileSpeed,
                        weapon,
                        bonusDmg,
                        overrideBounces: grenadeBounces,
                        overrideExplosionRadius: grenadeRadius,
                        explodeOnExpire: true);
                    break;
                }
                case WeaponFireMode.TwinParallel:
                {
                    Vector3 perp = new Vector3(-_aimDir.y, _aimDir.x, 0f) * 0.18f;
                    SpawnWeaponProjectile(spawnPos + perp, _aimDir, weapon.projectileSpeed, weapon, bonusDmg);
                    SpawnWeaponProjectile(spawnPos - perp, _aimDir, weapon.projectileSpeed, weapon, bonusDmg);
                    break;
                }
                case WeaponFireMode.SniperSight:
                {
                    float sniperSpeed = Mathf.Max(22f, weapon.projectileSpeed);
                    SpawnWeaponProjectile(
                        spawnPos,
                        _aimDir,
                        sniperSpeed,
                        weapon,
                        bonusDmg,
                        isPiercing: true);
                    break;
                }
                case WeaponFireMode.Flamethrower:
                {
                    int puffCount = Mathf.Max(1, weapon.projectileCount);
                    float cone = weapon.spreadAngle > 0f ? weapon.spreadAngle : 18f;
                    float puffLifetime = weapon.projectileLifetime > 0f ? weapon.projectileLifetime : 0.48f;
                    for (int i = 0; i < puffCount; i++)
                    {
                        float jitter = Random.Range(-cone * 0.5f, cone * 0.5f);
                        Vector2 puffDir = Quaternion.Euler(0f, 0f, jitter) * _aimDir;
                        float puffSpeed = weapon.projectileSpeed * Random.Range(0.85f, 1.15f);
                        SpawnWeaponProjectile(
                            spawnPos,
                            puffDir,
                            puffSpeed,
                            weapon,
                            bonusDmg,
                            overrideLifetime: puffLifetime);
                    }
                    break;
                }
                case WeaponFireMode.HomingStar:
                {
                    int starCount = weapon.projectileCount > 1 ? weapon.projectileCount : 3;
                    float fanAngle = weapon.spreadAngle > 0f ? weapon.spreadAngle : 34f;
                    for (int i = 0; i < starCount; i++)
                    {
                        float offsetAngle = starCount == 1
                            ? 0f
                            : Mathf.Lerp(-fanAngle * 0.5f, fanAngle * 0.5f, i / (float)(starCount - 1));
                        Vector2 starDir = Quaternion.Euler(0f, 0f, offsetAngle) * _aimDir;
                        SpawnWeaponProjectile(
                            spawnPos,
                            starDir,
                            weapon.projectileSpeed,
                            weapon,
                            bonusDmg,
                            isHoming: true);
                    }
                    break;
                }
                case WeaponFireMode.VoidSingularity:
                {
                    float voidRadius = weapon.explosionRadius > 0f ? weapon.explosionRadius : 2.8f;
                    float voidSpeed = weapon.projectileSpeed > 0f ? weapon.projectileSpeed : 4.6f;
                    SpawnWeaponProjectile(
                        spawnPos,
                        _aimDir,
                        voidSpeed,
                        weapon,
                        bonusDmg,
                        overrideExplosionRadius: voidRadius,
                        isGravityWell: true,
                        explodeOnExpire: true,
                        isDarkExplosion: true);
                    break;
                }
            }

            // Eject bouncing brass shell casings for ballistic firearms
            if (IsBallisticFireMode(weapon.fireMode))
            {
                Vector2 perp = new Vector2(-_aimDir.y, _aimDir.x);
                float sideSign = _aimDir.x >= 0f ? 1f : -1f;
                Vector2 ejectDir = (perp * sideSign - _aimDir * 0.35f).normalized;
                BattleDecalsManager.Instance?.SpawnShellCasing(spawnPos, ejectDir);
            }

            // Muzzle flash, audio, pixel VFX, recoil kick, crosshair bloom, camera shake
            float sfxVolume = weapon.fireMode == WeaponFireMode.Flamethrower ? 0.55f : 1f;
            AudioManager.PlaySfx(GetFireSfx(weapon.fireMode), sfxVolume);

            if (weapon.fireMode != WeaponFireMode.MeleeSlash && weapon.fireMode != WeaponFireMode.ChainLightning)
            {
                PixelVFXManager.Play(
                    weapon.fireMode == WeaponFireMode.ShotgunSpread
                        ? PixelVFXType.MuzzleShotgun
                        : PixelVFXType.MuzzlePistol,
                    spawnPos,
                    aimAngle);
            }

            Vector3 flashPos = weapon.fireMode == WeaponFireMode.ShotgunSpread
                ? spawnPos + (Vector3)(_aimDir * 0.65f)
                : spawnPos;
            LightFlash.Spawn(
                flashPos,
                weapon.lightColor,
                weapon.muzzleFlashIntensity,
                weapon.muzzleFlashRadius,
                weapon.muzzleFlashDuration,
                true);

            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.transform.localPosition = WeaponRestLocalPos - new Vector3(weapon.recoilKick, 0f, 0f);
            }

            PixelCrosshair.Instance?.PulseRecoil(Mathf.Clamp(weapon.recoilKick * 2.5f, 0.15f, 0.7f));
            if (weapon.screenShake > 0f)
            {
                CameraFollow.Instance?.Shake(weapon.screenShake, Mathf.Max(0.05f, weapon.muzzleFlashDuration));
            }
        }

        private void FireLowEnergyFallback(WeaponSO weapon)
        {
            float fireRateMult = _player != null ? _player.FireRateMultiplier : 1f;
            _fireCooldown = Mathf.Max(0.18f, 0.38f / fireRateMult);

            Vector3 spawnPos = GetMuzzleWorldPosition(weapon);
            int bonusDmg = _player != null ? _player.BonusDamage : 0;
            int finalDamage = ComputeDamageWithCrit(1, bonusDmg);
            float spellLightMult = _player != null ? _player.SpellLightMultiplier : 1f;
            Color sparkColor = weapon != null && weapon.lightColor.a > 0.01f
                ? Color.Lerp(weapon.lightColor, new Color(0.55f, 0.92f, 1f), 0.45f)
                : new Color(0.55f, 0.92f, 1f);

            int bounces = PerkSystem.Instance != null ? PerkSystem.Instance.GetRank(PerkId.RicochetRounds) : 0;

            Projectile.Spawn(
                spawnPos,
                _aimDir,
                11.5f,
                finalDamage,
                true,
                sparkColor,
                1.8f * spellLightMult,
                1.2f,
                0.24f,
                0f,
                1.6f,
                null,
                bounces);

            AudioManager.PlaySfx(SfxId.Pistol, 0.45f);
            LightFlash.Spawn(spawnPos, sparkColor, 1.0f, 1.8f, 0.06f, true);

            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.transform.localPosition = WeaponRestLocalPos - new Vector3(0.06f, 0f, 0f);
            }

            PixelCrosshair.Instance?.PulseRecoil(0.2f);
        }

        private static SfxId GetFireSfx(WeaponFireMode fireMode)
        {
            switch (fireMode)
            {
                case WeaponFireMode.ThornBow: return SfxId.Pistol;
                case WeaponFireMode.Daybreak: return SfxId.Laser;
                case WeaponFireMode.NightTide: return SfxId.BossDrain;
                case WeaponFireMode.IceFork: return SfxId.Frost;
                case WeaponFireMode.OrbitCoil: return SfxId.Lightning;
                case WeaponFireMode.CinderDrum:
                case WeaponFireMode.ShotgunSpread: return SfxId.Shotgun;
                case WeaponFireMode.ExplosiveOrb:
                case WeaponFireMode.BouncingGrenade:
                case WeaponFireMode.Flamethrower:
                    return SfxId.Fireball;
                case WeaponFireMode.PiercingLaser:
                case WeaponFireMode.SniperSight:
                    return SfxId.Laser;
                case WeaponFireMode.RapidAuto:
                case WeaponFireMode.TwinParallel:
                    return SfxId.Smg;
                case WeaponFireMode.BouncingFrostOrb:
                case WeaponFireMode.HomingStar:
                    return SfxId.Frost;
                case WeaponFireMode.MeleeSlash: return SfxId.Katana;
                case WeaponFireMode.ChainLightning: return SfxId.Lightning;
                case WeaponFireMode.VoidSingularity: return SfxId.BossDrain;
                case WeaponFireMode.SingleProjectile:
                default:
                    return SfxId.Pistol;
            }
        }

        private static bool IsBallisticFireMode(WeaponFireMode fireMode)
        {
            switch (fireMode)
            {
                case WeaponFireMode.SingleProjectile:
                case WeaponFireMode.ShotgunSpread:
                case WeaponFireMode.RapidAuto:
                case WeaponFireMode.TwinParallel:
                case WeaponFireMode.SniperSight:
                    return true;
                default:
                    return false;
            }
        }

        private int ComputeDamageWithCrit(int baseDamage, int bonusDmg)
        {
            return ComputeDamageWithCrit(baseDamage, bonusDmg, out _);
        }

        private int ComputeDamageWithCrit(int baseDamage, int bonusDmg, out bool wasCrit, bool isMultiOrRapid = false)
        {
            wasCrit = false;
            int effectiveBonus = bonusDmg;
            if (isMultiOrRapid && bonusDmg > 0)
            {
                // Scale multi-pellet & rapid-fire weapons fairly (+25% per bonus point, avoiding 60+ DPS exploits)
                effectiveBonus = Mathf.Max(0, Mathf.RoundToInt(baseDamage * 0.25f * bonusDmg));
            }
            int total = baseDamage + effectiveBonus;
            if (_player != null && _player.CritChance > 0f && Random.value < _player.CritChance)
            {
                total = Mathf.CeilToInt(total * 1.5f);
                wasCrit = true;
            }
            return total;
        }

        private bool HasWallLineOfSight(Vector3 from, Vector3 to)
        {
            Vector2 delta = (Vector2)(to - from);
            float dist = delta.magnitude;
            if (dist <= 0.05f) return true;
            RaycastHit2D[] hits = Physics2D.RaycastAll(from, delta / dist, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger || c.gameObject == gameObject) continue;
                if (c.GetComponent<ChasmPit>() != null) continue;
                if (c.GetComponent<IDamageable>() != null) continue;
                return false;
            }
            return true;
        }

        private void SpawnWeaponProjectile(
            Vector3 spawnPos,
            Vector2 dir,
            float speed,
            WeaponSO weapon,
            int bonusDmg = 0,
            int overrideBounces = -1,
            float overrideExplosionRadius = -1f,
            float overrideLifetime = -1f,
            bool isHoming = false,
            bool isGravityWell = false,
            bool explodeOnExpire = false,
            bool isDarkExplosion = false,
            bool isPiercing = false)
        {
            float visualScale = weapon.projectileSprite != null
                ? weapon.projectileScale
                : weapon.projectileScale * 0.28f;

            int bounces = overrideBounces >= 0 ? overrideBounces : weapon.maxBounces;
            if (PerkSystem.Instance != null)
            {
                bounces += PerkSystem.Instance.GetRank(PerkId.RicochetRounds);
            }

            float explosionRadius = overrideExplosionRadius >= 0f ? overrideExplosionRadius : weapon.explosionRadius;
            float lifetime = overrideLifetime > 0f ? overrideLifetime : weapon.projectileLifetime;
            bool isMultiOrRapid = weapon.projectileCount > 1 || weapon.fireCooldown < 0.15f;
            int finalDamage = ComputeDamageWithCrit(weapon.damage, bonusDmg, out bool wasCrit, isMultiOrRapid);
            float spellLightMult = _player != null ? _player.SpellLightMultiplier : 1f;

            Projectile.Spawn(
                spawnPos,
                dir,
                speed,
                finalDamage,
                true,
                weapon.lightColor,
                weapon.lightRadius * spellLightMult,
                weapon.lightIntensity,
                visualScale,
                explosionRadius,
                lifetime,
                weapon.projectileSprite,
                bounces,
                weapon.slowDuration,
                weapon.slowMultiplier,
                isHoming,
                isGravityWell,
                explodeOnExpire,
                isDarkExplosion,
                isPiercing,
                wasCrit, weapon.ImpactEffect());
        }

        private void FireMeleeSlash(Vector3 spawnPos, float aimAngle, WeaponSO weapon, int bonusDmg)
        {
            const float slashRadius = 2.3f;
            const float slashHalfAngle = 68f;

            _meleeSwingSign = -_meleeSwingSign;
            _meleeSwingAngle = _meleeSwingSign * 78f;

            Projectile.DestroyEnemyBulletsInArc(transform.position, _aimDir, slashRadius, slashHalfAngle);

            float cosThreshold = Mathf.Cos(slashHalfAngle * Mathf.Deg2Rad);
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, slashRadius);
            HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.gameObject == gameObject) continue;

                Vector2 toObj = (Vector2)(col.transform.position - transform.position);
                if (toObj.sqrMagnitude > 0.0001f && Vector2.Dot(_aimDir, toObj.normalized) < cosThreshold)
                {
                    continue;
                }

                LightableBrazier brazier = col.GetComponent<LightableBrazier>();
                if (brazier != null && !brazier.IsLit)
                {
                    brazier.Ignite();
                }

                IDamageable damageable = col.GetComponent<IDamageable>();
                if (damageable != null && hitTargets.Add(damageable))
                {
                    if (!HasWallLineOfSight(transform.position, col.transform.position)) continue;
                    int slashDmg = ComputeDamageWithCrit(weapon.damage, bonusDmg, out bool wasCrit);
                    damageable.TakeDamage(slashDmg, _aimDir * 4.2f);
                    if (wasCrit)
                    {
                        FloatingDamageText.SpawnText(col.transform.position + Vector3.up * 0.85f, Loc.Get("vfx.crit"), new Color(1f, 0.62f, 0.16f), 19, 0.72f);
                    }
                    if (weapon.slowDuration > 0f)
                    {
                        damageable.ApplySlow(weapon.slowDuration, weapon.slowMultiplier);
                    }
                }
            }

            Color slashColor = new Color(0.35f, 0.95f, 1f);
            PixelVFXManager.Play(PixelVFXType.FrostNova, spawnPos, aimAngle, 0.55f, slashColor);
            LightFlash.Spawn(spawnPos, slashColor, 2.8f, 3.4f, 0.16f, true);
        }

        private void FireChainLightning(Vector3 origin, WeaponSO weapon, int bonusDmg)
        {
            const float firstRange = 10.5f;
            const float hopRange = 4.8f;
            const int maxExtraHops = 3;
            Color boltColor = new Color(0.4f, 0.95f, 1f);

            IDamageable firstTarget = FindBestLightningTarget(origin, _aimDir, firstRange);
            if (firstTarget == null)
            {
                Vector3 missEnd = origin + (Vector3)(_aimDir * 6.0f);
                RaycastHit2D[] wallHits = Physics2D.RaycastAll(origin, _aimDir, 6.0f);
                System.Array.Sort(wallHits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < wallHits.Length; i++)
                {
                    Collider2D col = wallHits[i].collider;
                    if (col == null || col.isTrigger) continue;
                    if (col.GetComponent<PlayerController>() != null) continue;
                    if (col.GetComponent<ChasmPit>() != null) continue;
                    missEnd = wallHits[i].point;
                    break;
                }
                StartCoroutine(ShowLightningBolt(origin, missEnd, boltColor));
                return;
            }

            HashSet<IDamageable> visited = new HashSet<IDamageable>();
            Vector3 prevPos = origin;
            IDamageable current = firstTarget;

            for (int step = 0; step <= maxExtraHops && current != null; step++)
            {
                visited.Add(current);
                Vector3 targetPos = current.Transform != null ? current.Transform.position : prevPos;
                Vector2 pushDir = ((Vector2)(targetPos - prevPos)).normalized;
                current.TakeDamage(ComputeDamageWithCrit(weapon.damage, bonusDmg), pushDir * 2.2f);
                if (weapon.slowDuration > 0f)
                {
                    current.ApplySlow(weapon.slowDuration, weapon.slowMultiplier);
                }

                StartCoroutine(ShowLightningBolt(prevPos, targetPos, boltColor));
                LightFlash.Spawn(targetPos, boltColor, 2.6f, 3.0f, 0.18f, true);

                prevPos = targetPos;
                current = FindNextLightningHop(prevPos, hopRange, visited);
            }
        }

        private IDamageable FindBestLightningTarget(Vector3 origin, Vector2 aimDir, float maxRange)
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(origin, maxRange);
            IDamageable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < cols.Length; i++)
            {
                Collider2D col = cols[i];
                if (col == null || col.gameObject == gameObject) continue;
                IDamageable dmg = col.GetComponent<IDamageable>();
                if (dmg == null) continue;

                Vector2 toTarget = (Vector2)(col.transform.position - origin);
                float dist = toTarget.magnitude;
                if (dist > maxRange || dist < 0.01f) continue;

                float dot = Vector2.Dot(aimDir, toTarget / dist);
                if (dot < 0.35f) continue;

                float perpDist = Mathf.Abs(aimDir.x * toTarget.y - aimDir.y * toTarget.x);
                float score = perpDist * 2.2f + dist * 0.65f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = dmg;
                }
            }

            return best;
        }

        private IDamageable FindNextLightningHop(Vector3 fromPos, float hopRadius, HashSet<IDamageable> visited)
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(fromPos, hopRadius);
            IDamageable best = null;
            float bestDistSq = hopRadius * hopRadius;

            for (int i = 0; i < cols.Length; i++)
            {
                Collider2D col = cols[i];
                if (col == null || col.gameObject == gameObject) continue;
                IDamageable dmg = col.GetComponent<IDamageable>();
                if (dmg == null || visited.Contains(dmg)) continue;

                float dSq = ((Vector2)(col.transform.position - fromPos)).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = dmg;
                }
            }

            return best;
        }

        private IEnumerator ShowLightningBolt(Vector3 start, Vector3 end, Color color)
        {
            GameObject boltObj = new GameObject("LightningBolt");
            LineRenderer lr = boltObj.AddComponent<LineRenderer>();
            const int segments = 6;
            lr.positionCount = segments + 1;
            lr.startWidth = 0.11f;
            lr.endWidth = 0.08f;
            lr.sortingOrder = 26;
            lr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            lr.startColor = color * 3.2f;
            lr.endColor = color * 2.8f;

            Vector2 dir = end - start;
            Vector2 perp = dir.sqrMagnitude > 0.0001f
                ? new Vector2(-dir.y, dir.x).normalized
                : Vector2.up;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(start, end, t);
                if (i > 0 && i < segments)
                {
                    p += (Vector3)(perp * Random.Range(-0.28f, 0.28f));
                }
                lr.SetPosition(i, p);
            }

            float elapsed = 0f;
            const float duration = 0.16f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                lr.startWidth = Mathf.Lerp(0.11f, 0.01f, t);
                lr.endWidth = Mathf.Lerp(0.08f, 0.01f, t);
                yield return null;
            }

            Destroy(boltObj);
        }

        private void FireLaser(Vector3 origin, Vector2 dir, WeaponSO weapon, int bonusDmg = 0)
        {
            const float maxDist = 20f;
            Color laserColor = weapon.lightColor;

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, maxDist);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            Vector3 endPoint = origin + (Vector3)(dir * maxDist);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null) continue;

                LightableBrazier brazier = hit.collider.GetComponent<LightableBrazier>();
                if (brazier != null)
                {
                    brazier.Ignite();
                    continue;
                }

                if (hit.collider.isTrigger) continue;
                if (hit.collider.GetComponent<PlayerController>() != null) continue;
                if (hit.collider.GetComponent<ChasmPit>() != null) continue;

                IDamageable damageable = hit.collider.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(ComputeDamageWithCrit(weapon.damage, bonusDmg), dir * 3f);
                    continue; // Pierces enemies, boss, and dummy!
                }

                endPoint = hit.point;
                break;
            }

            float spellLightMult = _player != null ? _player.SpellLightMultiplier : 1f;
            StartCoroutine(ShowLaserBeam(origin, endPoint, laserColor, weapon.lightRadius * spellLightMult, weapon.lightIntensity));
        }

        private IEnumerator ShowLaserBeam(Vector3 start, Vector3 end, Color color, float nodeRadius, float nodeIntensity)
        {
            GameObject beamObj = new GameObject("LaserBeam");
            LineRenderer lr = beamObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.18f;
            lr.endWidth = 0.18f;
            lr.sortingOrder = 25;
            lr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            lr.startColor = color * 3f;
            lr.endColor = color * 3f;

            float dist = Vector3.Distance(start, end);
            int nodes = Mathf.Clamp(Mathf.CeilToInt(dist / 2.2f), 2, 8);
            for (int i = 0; i <= nodes; i++)
            {
                Vector3 p = Vector3.Lerp(start, end, i / (float)nodes);
                LightFlash.Spawn(p, color, Mathf.Max(1.8f, nodeIntensity), Mathf.Max(2.8f, nodeRadius), 0.24f, true);
            }

            float elapsed = 0f;
            const float duration = 0.2f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                lr.startWidth = Mathf.Lerp(0.18f, 0.01f, t);
                lr.endWidth = Mathf.Lerp(0.18f, 0.01f, t);
                yield return null;
            }

            Destroy(beamObj);
        }

        private void ThrowFlare()
        {
            int twinRank = PerkSystem.Instance != null ? PerkSystem.Instance.GetRank(PerkId.TwinFlares) : 0;
            _flareCooldownTimer = twinRank > 0
                ? Mathf.Max(0.8f, flareCooldown * Mathf.Pow(0.65f, twinRank))
                : flareCooldown;

            AudioManager.PlaySfx(SfxId.Flare);

            int count = 1 + twinRank;
            float spread = count > 1 ? 24f : 0f;
            float glowRadius = 5.6f * (1f + 0.25f * twinRank);

            for (int i = 0; i < count; i++)
            {
                float angleOff = count == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1));
                Vector2 throwDir = Quaternion.Euler(0f, 0f, angleOff) * _aimDir;

                GameObject flare = new GameObject("FlareBeacon");
                flare.transform.position = transform.position + (Vector3)(throwDir * 0.4f);
                flare.transform.localScale = flareSprite != null ? Vector3.one : Vector3.one * 0.26f;

                SpriteRenderer sr = flare.AddComponent<SpriteRenderer>();
                sr.sprite = flareSprite != null ? flareSprite : RuntimeVisuals.GetCircleSprite();
                sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
                sr.color = flareSprite != null ? new Color(1.4f, 1.3f, 1.0f, 1f) : new Color(1f, 0.92f, 0.45f) * 2.5f;
                sr.sortingOrder = 18;

                Light2D light2D = flare.AddComponent<Light2D>();
                light2D.lightType = Light2D.LightType.Point;
                light2D.color = new Color(1f, 0.88f, 0.45f);
                light2D.intensity = 2.4f;
                light2D.pointLightInnerRadius = 1.2f;
                light2D.pointLightOuterRadius = glowRadius;
                light2D.falloffIntensity = 0.55f;
                light2D.shadowsEnabled = false;

                Rigidbody2D rb = flare.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.linearDamping = 4.5f;
                rb.linearVelocity = throwDir * flareThrowSpeed;

                // Trigger collider so player rockets/bullets/lasers NEVER collide with your own flare!
                CircleCollider2D col = flare.AddComponent<CircleCollider2D>();
                col.radius = 0.18f;
                col.isTrigger = true;

                FlareBeacon beacon = flare.AddComponent<FlareBeacon>();
                beacon.lifetime = flareDuration;
            }
        }
    }

    public class FlareBeacon : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<FlareBeacon> ActiveFlares = new System.Collections.Generic.List<FlareBeacon>();

        public bool Illuminates(Vector2 point) => _light != null && _light.isActiveAndEnabled &&
            Vector2.Distance(point, transform.position) <= _light.pointLightOuterRadius;

        public float lifetime = 5.5f;
        private Light2D _light;
        private Rigidbody2D _rb;
        private float _elapsed;
        private float _baseIntensity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveFlares.Clear();
        }

        public static void DestroyAllActive()
        {
            for (int i = ActiveFlares.Count - 1; i >= 0; i--)
            {
                if (ActiveFlares[i] != null) Destroy(ActiveFlares[i].gameObject);
            }
            ActiveFlares.Clear();
        }

        private void OnEnable()
        {
            if (!ActiveFlares.Contains(this)) ActiveFlares.Add(this);
        }

        private void OnDisable()
        {
            ActiveFlares.Remove(this);
        }

        private void Start()
        {
            _light = GetComponent<Light2D>();
            _rb = GetComponent<Rigidbody2D>();
            if (_light != null) _baseIntensity = _light.intensity;
        }

        private void FixedUpdate()
        {
            if (_rb == null || _rb.linearVelocity.sqrMagnitude < 0.04f) return;
            Vector2 vel = _rb.linearVelocity;
            float speed = vel.magnitude;
            Vector2 dir = vel / speed;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(transform.position, 0.16f, dir, speed * Time.fixedDeltaTime + 0.08f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponent<PlayerController>() != null) continue;
                if (c.GetComponent<EnemyAI>() != null || c.GetComponent<BossVoidWarden>() != null) continue;
                if (c.GetComponent<ChasmPit>() != null) continue;
                _rb.linearVelocity = Vector2.Reflect(vel, hits[i].normal) * 0.45f;
                break;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_light != null)
            {
                float flicker = Mathf.Sin(Time.time * 18f) * 0.12f;
                float fade = _elapsed > lifetime - 1.2f ? Mathf.InverseLerp(lifetime, lifetime - 1.2f, _elapsed) : 1f;
                _light.intensity = (_baseIntensity + flicker) * fade;
            }

            if (_elapsed >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
