using UnityEngine;

namespace DarklightKnight
{
    public class HubDummy : MonoBehaviour, IDamageable
    {
        public Transform Transform => transform;

        private SpriteRenderer _sr;
        private Vector3 _basePosition;
        private float _hitFlashTimer;
        private float _slowTimer;
        private float _wobbleTimer;
        private Vector2 _wobbleDir;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _basePosition = transform.position;
        }

        private void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
            }

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
            }

            if (_sr != null)
            {
                if (_hitFlashTimer > 0.07f)
                {
                    _sr.color = new Color(2.2f, 2.2f, 2.2f, 1f);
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

            if (_wobbleTimer > 0f)
            {
                _wobbleTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_wobbleTimer / 0.14f);
                float shake = Mathf.Sin(t * Mathf.PI * 3f) * 0.09f * t;
                transform.position = _basePosition + (Vector3)(_wobbleDir * shake);
            }
            else if (transform.position != _basePosition)
            {
                transform.position = _basePosition;
            }
        }

        public void TakeDamage(int amount, Vector2 knockback)
        {
            _hitFlashTimer = 0.14f;
            _wobbleTimer = 0.14f;
            _wobbleDir = knockback.sqrMagnitude > 0.001f ? knockback.normalized : Vector2.right;

            FloatingDamageText.Spawn(
                transform.position + Vector3.up * 0.65f,
                amount,
                amount >= 5 ? new Color(1f, 0.85f, 0.3f) : Color.white,
                amount >= 5);

            AudioManager.PlaySfx(SfxId.HitEnemy);
            PixelVFXManager.Play(PixelVFXType.BulletImpact, transform.position);
        }

        public void ApplySlow(float duration, float multiplier)
        {
            if (duration <= 0f) return;
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }
    }
}
