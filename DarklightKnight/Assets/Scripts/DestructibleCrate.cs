using UnityEngine;

namespace DarklightKnight
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class DestructibleCrate : MonoBehaviour, IDamageable
    {
        public bool isExplosiveBarrel;
        public int hp = 2;
        public Sprite energyOrbSprite;
        public Sprite[] coinFrames;

        public Transform Transform => transform;

        private SpriteRenderer _sr;
        private Color _baseColor = Color.white;
        private float _hitFlashTimer;
        private bool _broken;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null)
            {
                _baseColor = _sr.color;
            }
        }

        private void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_sr != null)
                {
                    _sr.color = _hitFlashTimer > 0f
                        ? new Color(1f, 0.45f, 0.35f, 1f)
                        : _baseColor;
                }
            }
        }

        public void ApplySlow(float duration, float multiplier)
        {
            // Crates and barrels are stationary; ignore slow effects.
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            if (_broken || amount <= 0) return;

            hp -= amount;
            _hitFlashTimer = 0.1f;
            if (_sr != null)
            {
                _sr.color = new Color(1f, 0.45f, 0.35f, 1f);
            }

            Color dmgColor = isExplosiveBarrel
                ? new Color(1f, 0.62f, 0.2f)
                : new Color(0.95f, 0.85f, 0.65f);
            FloatingDamageText.Spawn(transform.position + Vector3.up * 0.45f, amount, dmgColor, hp <= 0);

            if (hp <= 0)
            {
                Break();
            }
            else
            {
                AudioManager.PlaySfx(SfxId.HitEnemy);
            }
        }

        private void Break()
        {
            if (_broken) return;
            _broken = true;

            Vector3 pos = transform.position;

            if (isExplosiveBarrel)
            {
                PixelVFXManager.Play(PixelVFXType.ExplosionFire, pos, 0f, 1.15f);
                AudioManager.PlaySfx(SfxId.Explosion);
                LightFlash.Spawn(pos, new Color(1f, 0.48f, 0.14f), 3.6f, 5.5f, 0.38f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
                CameraFollow.Instance?.Shake(0.2f, 0.14f);

                const float explosionRadius = 2.6f;
                const int explosionDamage = 6;
                Collider2D[] hits = Physics2D.OverlapCircleAll(pos, explosionRadius);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D col = hits[i];
                    if (col == null || col.gameObject == gameObject) continue;

                    IDamageable damageable = col.GetComponent<IDamageable>();
                    if (damageable != null)
                    {
                        Vector2 dir = ((Vector2)(col.transform.position - pos)).normalized;
                        if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;
                        damageable.TakeDamage(explosionDamage, dir * 5.2f);
                        continue;
                    }

                    PlayerController player = col.GetComponent<PlayerController>();
                    if (player != null)
                    {
                        player.TakeDamage(1);
                    }
                }
            }
            else
            {
                PixelVFXManager.Play(PixelVFXType.EnemyDeath, pos, 0f, 0.65f);
                AudioManager.PlaySfx(SfxId.HitEnemy);

                float roll = Random.value;
                if (roll < 0.35f)
                {
                    Material unlitMat = DungeonGenerator.Instance != null
                        ? DungeonGenerator.Instance.unlitSpriteMaterial
                        : RuntimeVisuals.GetUnlitSpriteMaterial();
                    EnergyOrbPickup orb = EnergyOrbPickup.Spawn(pos, energyOrbSprite, unlitMat);
                    if (orb != null)
                    {
                        orb.energyAmount = 10f;
                    }
                }
                else if (roll < 0.60f)
                {
                    CoinPickup.Spawn(pos, coinFrames, 1);
                }
            }

            Destroy(gameObject);
        }

        public static DestructibleCrate Create(
            Vector3 position,
            Sprite sprite,
            bool explosiveBarrel,
            Material litMat,
            Sprite energyOrbSprite,
            Sprite[] coinFrames,
            Transform parent)
        {
            GameObject go = new GameObject(explosiveBarrel ? "ExplosiveBarrel" : "DestructibleCrate");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 5;
            if (sprite == null)
            {
                sr.color = explosiveBarrel
                    ? new Color(0.92f, 0.28f, 0.16f, 1f)
                    : new Color(0.62f, 0.44f, 0.24f, 1f);
                go.transform.localScale = Vector3.one * 0.75f;
            }
            else if (explosiveBarrel)
            {
                sr.color = new Color(1f, 0.85f, 0.78f, 1f);
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.82f, 0.82f);

            DestructibleCrate crate = go.AddComponent<DestructibleCrate>();
            crate.isExplosiveBarrel = explosiveBarrel;
            crate.hp = explosiveBarrel ? 1 : 2;
            crate.energyOrbSprite = energyOrbSprite;
            crate.coinFrames = coinFrames;
            return crate;
        }
    }
}
