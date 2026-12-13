using UnityEngine;

namespace DarklightKnight
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class FloorSpikeTrap : MonoBehaviour
    {
        public const float CycleDuration = 2.8f;

        [Header("Sprites (f0..f3)")]
        public Sprite[] frames;

        [Header("Timings")]
        public float retractedDuration = 1.6f;
        public float warningDuration = 0.5f;
        public float activeDuration = 0.7f;

        public bool IsRoomActive { get; private set; } = true;

        private SpriteRenderer _sr;
        private BoxCollider2D _col;
        private float _timer;
        private bool _isActiveDangerous;
        private bool _wasDangerous;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<BoxCollider2D>();
            if (_col != null)
            {
                _col.isTrigger = true;
                _col.size = new Vector2(0.84f, 0.84f);
            }
            ApplyPhaseVisual(0f);
        }

        public void SetPhaseOffset(float offset)
        {
            float total = Mathf.Max(0.1f, retractedDuration + warningDuration + activeDuration);
            _timer = Mathf.Repeat(offset, total);
            ApplyPhaseVisual(_timer);
            _wasDangerous = _isActiveDangerous;
        }

        private static float _lastSpikeSnapSfxTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastSpikeSnapSfxTime = -10f;
        }

        public void SetRoomActive(bool active)
        {
            IsRoomActive = active;
            if (!active)
            {
                _isActiveDangerous = false;
                _wasDangerous = false;
                if (frames != null && frames.Length > 0 && _sr != null)
                {
                    _sr.sprite = frames[0];
                    _sr.color = Color.white;
                }
            }
            else if (_timer >= retractedDuration + warningDuration)
            {
                // Avoid unfair instant spikes upon re-entering a room
                _timer = 0f;
                ApplyPhaseVisual(0f);
                _wasDangerous = false;
            }
        }

        private void Update()
        {
            if (!IsRoomActive) return;

            float total = Mathf.Max(0.1f, retractedDuration + warningDuration + activeDuration);
            _timer = (_timer + Time.deltaTime) % total;
            ApplyPhaseVisual(_timer);

            // Detect exact moment spikes snap out (throttled globally so multi-trap rooms don't spam SFX)
            if (_isActiveDangerous && !_wasDangerous)
            {
                PlayerController p = PlayerController.Instance;
                if (p != null && Vector2.Distance(p.transform.position, transform.position) < 8.5f &&
                    Time.time - _lastSpikeSnapSfxTime >= 0.35f)
                {
                    _lastSpikeSnapSfxTime = Time.time;
                    AudioManager.PlaySfx(SfxId.Katana, 0.25f);
                }
            }
            _wasDangerous = _isActiveDangerous;

            // Direct overlap check every frame while dangerous: immune to sleeping Rigidbody2D!
            if (_isActiveDangerous)
            {
                CheckPlayerOverlapDamage();
            }
        }

        private void ApplyPhaseVisual(float t)
        {
            if (_sr == null || frames == null || frames.Length == 0) return;

            if (t < retractedDuration)
            {
                _isActiveDangerous = false;
                _sr.sprite = frames[0];
                _sr.color = Color.white;
            }
            else if (t < retractedDuration + warningDuration)
            {
                _isActiveDangerous = false;
                _sr.sprite = frames[Mathf.Min(1, frames.Length - 1)];
                float pulse = 0.5f + 0.5f * Mathf.Sin((t - retractedDuration) * 28f);
                _sr.color = Color.Lerp(new Color(1f, 0.72f, 0.26f, 1f), new Color(1f, 0.34f, 0.26f, 1f), pulse);
            }
            else
            {
                _isActiveDangerous = true;
                int activeIdx = frames.Length > 3 ? 3 : frames.Length - 1;
                _sr.sprite = frames[activeIdx];
                _sr.color = new Color(1f, 0.88f, 0.88f, 1f);
            }
        }

        private void CheckPlayerOverlapDamage()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead || player.IsDashing) return;

            Vector3 p = player.transform.position;
            Vector3 pos = transform.position;
            if (Mathf.Abs(p.x - pos.x) <= 0.48f && Mathf.Abs(p.y - pos.y) <= 0.48f)
            {
                player.TakeDamage(1);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsRoomActive || !_isActiveDangerous) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null && !player.IsDashing)
            {
                player.TakeDamage(1);
            }
        }

        public static FloorSpikeTrap Create(Vector3 position, Sprite[] spikeFrames, Material litMat, Transform parent, float phaseOffset = 0f)
        {
            GameObject go = new GameObject("FloorSpikeTrap");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = litMat;
            sr.sortingOrder = -3;
            if (spikeFrames != null && spikeFrames.Length > 0)
            {
                sr.sprite = spikeFrames[0];
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.84f, 0.84f);

            FloorSpikeTrap trap = go.AddComponent<FloorSpikeTrap>();
            trap.frames = spikeFrames;
            trap.SetPhaseOffset(phaseOffset);
            return trap;
        }
    }
}
