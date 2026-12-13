using UnityEngine;

namespace DarklightKnight
{
    public interface IDamageable
    {
        void TakeDamage(int amount, Vector2 knockback);
        void ApplySlow(float duration, float multiplier);
        Transform Transform { get; }
    }
}
