using System.Collections;
using UnityEngine;

namespace DarklightKnight
{
    public enum BossKind { VoidWarden, CursedKnight, ElderGuardian }

    public partial class BossVoidWarden
    {
        private const int KnightHp = 100;
        private const int GuardianHp = 150;
        private const int WardenHp = 220;

        public BossKind Kind { get; private set; }
        public string Title => Loc.Get(Kind == BossKind.CursedKnight ? "hud.knight" :
            Kind == BossKind.ElderGuardian ? "hud.guardian" : "hud.boss_name");

        private Sprite[] _poses;
        private Sprite _mushroomSprite;
        private Sprite _rootsSprite;
        private int _pose = -1;
        private static readonly Color Tide = new Color(0.25f, 0.9f, 1f);
        private static readonly Color Spore = new Color(0.68f, 1f, 0.24f);

        public void Configure(BossKind kind, Sprite[] poses, Sprite mushroom, Sprite roots)
        {
            Kind = kind;
            CurrentHp = maxHp = kind == BossKind.CursedKnight ? KnightHp :
                kind == BossKind.ElderGuardian ? GuardianHp : WardenHp;
            if (kind == BossKind.VoidWarden) return;
            _poses = poses;
            _mushroomSprite = mushroom;
            _rootsSprite = roots;
            bossName = Title;
            _rb.bodyType = RigidbodyType2D.Kinematic;
            GetComponent<CircleCollider2D>().radius = 0.92f;
        }

        private void UpdateFloorVisuals()
        {
            if (_poses != null && _poses.Length >= 8)
                _sr.sprite = _poses[_pose < 0 ? (int)(Time.time * 6f) % 4 : _pose];
            if (_auraLight != null) _auraLight.color = Kind == BossKind.CursedKnight ? Tide : Spore;
        }

        private IEnumerator FloorRoutine()
        {
            yield return new WaitForSeconds(0.75f);
            int cycle = 0;
            bool summoned = false;
            while (!_isDead)
            {
                var player = PlayerController.Instance;
                if (player == null || player.IsDead) yield break;
                if (Kind == BossKind.CursedKnight)
                {
                    yield return Charge(player);
                    if (_enteredPhase2 && cycle % 2 == 0)
                    {
                        yield return new WaitForSeconds(0.18f);
                        yield return Charge(player);
                    }
                    cycle++;
                    yield return new WaitForSeconds(0.2f);
                    yield return Slash(player);
                }
                else
                {
                    if (_enteredPhase2 && !summoned)
                    {
                        summoned = true;
                        GrowMushroom(-1);
                        GrowMushroom(1);
                    }
                    int strikes = _enteredPhase2 ? 3 : 2;
                    for (int i = 0; i < strikes; i++)
                        yield return Roots(player);
                    yield return new WaitForSeconds(0.28f);
                    yield return Windup(0.5f);
                    AudioManager.PlaySfx(SfxId.Flare, 0.75f);
                    Volley(Vector2.right, _enteredPhase2 ? 16 : 12, 360f, cycle++ * 13f, Spore);
                    if (_enteredPhase2 || cycle % 2 == 0)
                    {
                        yield return new WaitForSeconds(0.38f);
                        Vector2 aim = (player.transform.position - transform.position).normalized;
                        Volley(aim == Vector2.zero ? Vector2.up : aim, 5, 80f, -40f, Spore);
                    }
                }
                yield return new WaitForSeconds(0.14f);
                _pose = 7;
                yield return new WaitForSeconds(0.18f);
                _pose = -1;
                yield return new WaitForSeconds(_enteredPhase2 ? 0.28f : 0.55f);
            }
        }

        private IEnumerator Windup(float seconds)
        {
            _pose = 4;
            yield return new WaitForSeconds(seconds * 0.35f);
            _pose = 5;
            yield return new WaitForSeconds(seconds * 0.65f);
            _pose = 6;
        }

        private IEnumerator Charge(PlayerController player)
        {
            Vector2 start = _rb.position;
            Vector2 delta = (Vector2)player.transform.position - start;
            Vector2 end = start + Vector2.ClampMagnitude(delta + delta.normalized, 8f);
            end.x = Mathf.Clamp(end.x, arenaBounds.min.x + 2f, arenaBounds.max.x - 2f);
            end.y = Mathf.Clamp(end.y, arenaBounds.min.y + 2f, arenaBounds.max.y - 2f);
            var path = DrawLine(2, Tide, 0.14f);
            path.SetPosition(0, start);
            path.SetPosition(1, end);
            AudioManager.PlaySfx(SfxId.PlayerShield, 0.65f);
            yield return Windup(_enteredPhase2 ? 0.54f : 0.68f);
            AudioManager.PlaySfx(SfxId.Dash, 0.85f);
            Destroy(path.gameObject);
            // Follow only the committed path, even if the player dodges.
            for (float elapsed = 0; elapsed < 1.8f && (_rb.position - end).sqrMagnitude > 0.001f; elapsed += Time.fixedDeltaTime)
            {
                _rb.MovePosition(Vector2.MoveTowards(_rb.position, end, 17f * _slowMultiplier * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
            _pose = 7;
        }

        private IEnumerator Slash(PlayerController player)
        {
            Vector2 center = _rb.position;
            const float radius = 2.45f;
            var ring = Ring(center, radius, Tide);
            yield return Windup(0.52f);
            AudioManager.PlaySfx(SfxId.Katana, 0.85f);
            Destroy(ring.gameObject);
            Vector2 target = (Vector2)player.transform.position - center;
            if (target.magnitude <= radius) player.TakeDamage(1);
            LightFlash.Spawn(center, Tide, radius, 4f, 0.2f, true);
            if (_enteredPhase2)
                Volley(target.sqrMagnitude > 0.001f ? target.normalized : Vector2.up, 5, 110f, -55f, Tide);
        }

        private IEnumerator Roots(PlayerController player)
        {
            Vector2 target = player.transform.position;
            const float radius = 1.35f;
            var ring = Ring(target, radius, Spore);
            AudioManager.PlaySfx(SfxId.BrazierIgnite, 0.55f);
            yield return Windup(_enteredPhase2 ? 0.58f : 0.68f);
            ring.startColor = ring.endColor = new Color(1f, 0.52f, 0.18f);
            LightFlash.Spawn(target, Spore, radius, 4f, 0.24f, true);
            StartCoroutine(PoisonPatch(player, ring, target, radius));
            yield return new WaitForSeconds(0.16f);
            _pose = 7;
        }

        private IEnumerator PoisonPatch(PlayerController player, LineRenderer ring, Vector2 target, float radius)
        {
            if (_rootsSprite != null)
            {
                var roots = new GameObject("Thorns").AddComponent<SpriteRenderer>();
                roots.transform.SetParent(ring.transform, false);
                roots.transform.position = target;
                roots.sprite = _rootsSprite;
                roots.flipY = true;
                roots.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
                roots.sortingOrder = 7;
                roots.color = new Color(1f, 1f, 0.6f, 0.9f);
            }
            for (int tick = 0; tick < 5; tick++)
            {
                if (player != null && Vector2.Distance(player.transform.position, target) <= radius)
                    player.TakeDamage(1);
                yield return new WaitForSeconds(0.35f);
            }
            Destroy(ring.gameObject);
        }

        private void Volley(Vector2 axis, int count, float spread, float offset, Color tint)
        {
            float step = spread / (spread == 360f ? count : count - 1);
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0, 0, offset + i * step) * axis;
                Projectile.Spawn(transform.position + (Vector3)dir * 0.6f, dir, _enteredPhase2 ? 6.5f : 5.8f, 1, false,
                    tint, 2.5f, 1.9f, enemyBulletSprite != null ? 1f : 0.3f, customSprite: enemyBulletSprite);
            }
        }

        private LineRenderer DrawLine(int count, Color tint, float width)
        {
            var line = new GameObject("AttackWarning").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = true;
            line.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            line.sortingOrder = 8;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = tint;
            line.positionCount = count;
            return line;
        }

        private LineRenderer Ring(Vector2 center, float radius, Color tint)
        {
            var line = DrawLine(48, tint, 0.09f);
            line.loop = true;
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * 2f * Mathf.PI / line.positionCount;
                line.SetPosition(i, center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            return line;
        }

        private void GrowMushroom(int side)
        {
            var node = new GameObject("HealingMushroom");
            node.transform.SetParent(transform.parent, false);
            node.transform.position = transform.position + new Vector3(side * 4f, 2f);
            var sr = node.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sprite = _mushroomSprite != null ? _mushroomSprite : RuntimeVisuals.GetCircleSprite();
            sr.color = Spore;
            sr.sortingOrder = 9;
            node.AddComponent<CircleCollider2D>().radius = 0.48f;
            node.AddComponent<HealingMushroom>().Owner = this;
        }

        internal void HealFromMushroom(Vector3 source)
        {
            if (_isDead || CurrentHp >= maxHp) return;
            CurrentHp++;
            LightFlash.Spawn(source, Spore, 1.6f, 3f, 0.35f, true);
            LightFlash.Spawn(transform.position, Spore, 2f, 3f, 0.35f, true);
        }
    }
}
