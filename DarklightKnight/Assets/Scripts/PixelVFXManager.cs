using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    public enum PixelVFXType
    {
        MuzzlePistol,
        MuzzleShotgun,
        BulletImpact,
        Ricochet,
        ExplosionFire,
        ExplosionDark,
        FrostNova,
        ShieldBlock,
        EnemyDeath,
        CollectBurst
    }

    public class PixelVFXManager : MonoBehaviour
    {
        private const float FrameRate = 18f;
        private const float HdrBoost = 1.45f;
        private const float DefaultGhostDuration = 0.24f;

        public static PixelVFXManager Instance { get; private set; }

        private static readonly Queue<PixelVFXPlayer> _pool = new Queue<PixelVFXPlayer>();
        private static readonly List<PixelVFXPlayer> _active = new List<PixelVFXPlayer>();
        private static Transform _poolRoot;

        [Header("Pixel VFX Frame Sequences")]
        public Sprite[] muzzlePistolFrames;
        public Sprite[] muzzleShotgunFrames;
        public Sprite[] bulletImpactFrames;
        public Sprite[] ricochetFrames;
        public Sprite[] explosionFireFrames;
        public Sprite[] explosionDarkFrames;
        public Sprite[] frostNovaFrames;
        public Sprite[] shieldBlockFrames;
        public Sprite[] enemyDeathFrames;
        public Sprite[] collectBurstFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            _pool.Clear();
            _active.Clear();
            _poolRoot = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static Transform EnsurePoolRoot()
        {
            if (_poolRoot == null)
            {
                GameObject root = new GameObject("PixelVFXPool");
                DontDestroyOnLoad(root);
                _poolRoot = root.transform;
            }
            return _poolRoot;
        }

        private static PixelVFXPlayer AcquirePlayer()
        {
            while (_pool.Count > 0)
            {
                PixelVFXPlayer candidate = _pool.Dequeue();
                if (candidate != null)
                {
                    return candidate;
                }
            }

            GameObject go = new GameObject("PixelVFX");
            go.transform.SetParent(EnsurePoolRoot(), false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 22;

            PixelVFXPlayer player = go.AddComponent<PixelVFXPlayer>();
            player.Initialize(sr);
            return player;
        }

        internal static void ReleasePlayer(PixelVFXPlayer player)
        {
            if (player == null) return;
            _active.Remove(player);
            player.gameObject.SetActive(false);
            _pool.Enqueue(player);
        }

        internal static void RemoveDestroyedPlayer(PixelVFXPlayer player)
        {
            _active.Remove(player);
        }

        public static void ReturnAllActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                PixelVFXPlayer player = _active[i];
                if (player != null)
                {
                    player.ForceReturnToPool();
                }
                else
                {
                    _active.RemoveAt(i);
                }
            }
        }

        public static void Play(PixelVFXType type, Vector3 pos, float angleDeg = 0f, float scale = -1f, Color? tint = null)
        {
            if (Instance == null) return;

            Sprite[] frames = Instance.GetFrames(type);
            if (frames == null || frames.Length == 0) return;

            PixelVFXPlayer player = AcquirePlayer();
            Transform root = EnsurePoolRoot();
            if (player.transform.parent != root)
            {
                player.transform.SetParent(root, false);
            }

            float resolvedScale = scale > 0f ? scale : GetDefaultScale(type);

            Color baseColor = tint ?? Color.white;
            Color hdrColor = new Color(
                baseColor.r * HdrBoost,
                baseColor.g * HdrBoost,
                baseColor.b * HdrBoost,
                baseColor.a);

            player.PlayFrames(frames, pos, angleDeg, resolvedScale, hdrColor, FrameRate);
            _active.Add(player);
        }

        public static float GetDefaultScale(PixelVFXType type)
        {
            switch (type)
            {
                case PixelVFXType.ShieldBlock: return 0.55f;
                case PixelVFXType.BulletImpact: return 0.5f;
                case PixelVFXType.Ricochet: return 0.5f;
                case PixelVFXType.ExplosionFire: return 1.1f;
                case PixelVFXType.ExplosionDark: return 1.15f;
                case PixelVFXType.FrostNova: return 0.85f;
                case PixelVFXType.MuzzlePistol: return 0.65f;
                case PixelVFXType.MuzzleShotgun: return 0.85f;
                case PixelVFXType.EnemyDeath: return 0.95f;
                case PixelVFXType.CollectBurst: return 0.65f;
                default: return 1f;
            }
        }

        public static void SpawnDashGhost(Sprite sprite, Vector3 pos, bool flipX, Color tint)
        {
            if (sprite == null) return;

            PixelVFXPlayer player = AcquirePlayer();
            Transform root = EnsurePoolRoot();
            if (player.transform.parent != root)
            {
                player.transform.SetParent(root, false);
            }

            Color ghostColor = new Color(
                tint.r * 1.25f,
                tint.g * 1.25f,
                tint.b * 1.25f,
                tint.a);

            player.PlayGhost(sprite, pos, flipX, ghostColor, DefaultGhostDuration);
            _active.Add(player);
        }

        private Sprite[] GetFrames(PixelVFXType type)
        {
            switch (type)
            {
                case PixelVFXType.MuzzlePistol: return muzzlePistolFrames;
                case PixelVFXType.MuzzleShotgun: return muzzleShotgunFrames;
                case PixelVFXType.BulletImpact: return bulletImpactFrames;
                case PixelVFXType.Ricochet: return ricochetFrames;
                case PixelVFXType.ExplosionFire: return explosionFireFrames;
                case PixelVFXType.ExplosionDark: return explosionDarkFrames;
                case PixelVFXType.FrostNova: return frostNovaFrames;
                case PixelVFXType.ShieldBlock: return shieldBlockFrames;
                case PixelVFXType.EnemyDeath: return enemyDeathFrames;
                case PixelVFXType.CollectBurst: return collectBurstFrames;
                default: return null;
            }
        }
    }

    public class PixelVFXPlayer : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Sprite[] _frames;
        private float _frameDuration;
        private float _timer;
        private int _frameIndex;

        private bool _isGhost;
        private float _ghostDuration;
        private Color _ghostStartColor;
        private bool _inPool;

        public void Initialize(SpriteRenderer sr)
        {
            _sr = sr;
        }

        public void PlayFrames(Sprite[] frames, Vector3 pos, float angleDeg, float scale, Color color, float fps)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();

            _isGhost = false;
            _frames = frames;
            _frameDuration = 1f / Mathf.Max(1f, fps);
            _timer = 0f;
            _frameIndex = 0;
            _inPool = false;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            transform.localScale = Vector3.one * scale;

            _sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            _sr.sortingOrder = 22;
            _sr.flipX = false;
            _sr.flipY = false;
            _sr.color = color;
            _sr.sprite = _frames[0];

            gameObject.SetActive(true);
        }

        public void PlayGhost(Sprite sprite, Vector3 pos, bool flipX, Color color, float duration)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();

            _isGhost = true;
            _frames = null;
            _ghostDuration = Mathf.Max(0.05f, duration);
            _ghostStartColor = color;
            _timer = 0f;
            _inPool = false;

            transform.position = pos;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            _sr.material = RuntimeVisuals.GetUnlitSpriteMaterial();
            _sr.sortingOrder = 19;
            _sr.flipX = flipX;
            _sr.flipY = false;
            _sr.color = color;
            _sr.sprite = sprite;

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_inPool) return;

            if (_isGhost)
            {
                _timer += Time.deltaTime;
                float t = Mathf.Clamp01(_timer / _ghostDuration);
                if (_sr != null)
                {
                    Color c = _ghostStartColor;
                    c.a = _ghostStartColor.a * (1f - t);
                    _sr.color = c;
                }

                if (_timer >= _ghostDuration)
                {
                    ForceReturnToPool();
                }
                return;
            }

            if (_frames == null || _frames.Length == 0)
            {
                ForceReturnToPool();
                return;
            }

            _timer += Time.deltaTime;
            while (_timer >= _frameDuration)
            {
                _timer -= _frameDuration;
                _frameIndex++;
                if (_frameIndex >= _frames.Length)
                {
                    ForceReturnToPool();
                    return;
                }

                if (_sr != null)
                {
                    _sr.sprite = _frames[_frameIndex];
                }
            }
        }

        public void ForceReturnToPool()
        {
            if (_inPool) return;
            _inPool = true;
            _frames = null;
            PixelVFXManager.ReleasePlayer(this);
        }

        private void OnDestroy()
        {
            PixelVFXManager.RemoveDestroyedPlayer(this);
        }
    }
}
