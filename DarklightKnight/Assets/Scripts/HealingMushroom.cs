using UnityEngine;

namespace DarklightKnight
{
    public sealed class HealingMushroom : MonoBehaviour, IDamageable
    {
        internal BossVoidWarden Owner;
        public Transform Transform => transform;
        private int _health = 4;
        private float _remaining = 3f;

        private void Update()
        {
            if (Owner == null || Owner.CurrentHp <= 0)
            {
                Destroy(gameObject);
                return;
            }
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining = 3f;
            Owner.HealFromMushroom(transform.position);
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            if (_health <= 0) return;
            _health -= amount;
            FloatingDamageText.Spawn(transform.position, amount, Color.white, _health <= 0);
            if (_health <= 0) Destroy(gameObject);
        }

        public void ApplySlow(float duration, float multiplier) { }
    }
}
