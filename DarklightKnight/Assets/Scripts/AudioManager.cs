using UnityEngine;

namespace DarklightKnight
{
    public enum SfxId
    {
        Pistol,
        Shotgun,
        Fireball,
        Laser,
        Smg,
        Frost,
        Flare,
        Explosion,
        Dash,
        HitEnemy,
        KillEnemy,
        PlayerShield,
        PlayerHurt,
        ShieldRegen,
        PickupOrb,
        PickupCoin,
        ChestOpen,
        DoorLock,
        DoorUnlock,
        PerkSelect,
        BossDrain,
        BrazierIgnite,
        Katana,
        Lightning,
        ShieldBreak,
        Buy
    }

    public enum MusicTrack
    {
        None,
        Hub,
        Dungeon,
        Boss
    }

    public class AudioManager : MonoBehaviour
    {
        private const string SfxVolumePrefKey = "DLK_SfxVol";
        private const string MusicVolumePrefKey = "DLK_MusicVol";
        private const float DefaultSfxVolume = 0.75f;
        private const float DefaultMusicVolume = 0.42f;
        private const int SfxPoolSize = 12;
        private const float MusicCrossfadeDuration = 0.85f;

        public static AudioManager Instance { get; private set; }

        [Header("Weapon SFX")]
        public AudioClip sfxPistol;
        public AudioClip sfxShotgun;
        public AudioClip sfxFireball;
        public AudioClip sfxLaser;
        public AudioClip sfxSmg;
        public AudioClip sfxFrost;
        public AudioClip sfxFlare;
        public AudioClip sfxExplosion;
        public AudioClip sfxKatana;
        public AudioClip sfxLightning;

        [Header("Combat & Player SFX")]
        public AudioClip sfxDash;
        public AudioClip sfxHitEnemy;
        public AudioClip sfxKillEnemy;
        public AudioClip sfxPlayerShield;
        public AudioClip sfxShieldBreak;
        public AudioClip sfxPlayerHurt;
        public AudioClip sfxShieldRegen;

        [Header("World & UI SFX")]
        public AudioClip sfxPickupOrb;
        public AudioClip sfxPickupCoin;
        public AudioClip sfxChestOpen;
        public AudioClip sfxDoorLock;
        public AudioClip sfxDoorUnlock;
        public AudioClip sfxPerkSelect;
        public AudioClip sfxBossDrain;
        public AudioClip sfxBrazierIgnite;
        public AudioClip sfxBuy;

        [Header("Music Tracks")]
        public AudioClip musicHub;
        public AudioClip musicDungeon;
        public AudioClip musicBoss;

        private AudioSource[] _sfxPool;
        private int _nextSfxIndex;

        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private bool _usingSourceA = true;
        private float _fadeProgress = 1f;
        private MusicTrack _currentTrack = MusicTrack.None;

        private float _sfxVolume = DefaultSfxVolume;
        private float _musicVolume = DefaultMusicVolume;

        public MusicTrack CurrentTrack => _currentTrack;

        public float SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
                PlayerPrefs.Save();
            }
        }

        public float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumePrefKey, _musicVolume);
                PlayerPrefs.Save();
                UpdateMusicVolumes();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, DefaultSfxVolume));
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, DefaultMusicVolume));

            InitializeSources();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeSources()
        {
            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }

            _musicSourceA = gameObject.AddComponent<AudioSource>();
            _musicSourceA.playOnAwake = false;
            _musicSourceA.loop = true;
            _musicSourceA.spatialBlend = 0f;
            _musicSourceA.volume = 0f;

            _musicSourceB = gameObject.AddComponent<AudioSource>();
            _musicSourceB.playOnAwake = false;
            _musicSourceB.loop = true;
            _musicSourceB.spatialBlend = 0f;
            _musicSourceB.volume = 0f;
        }

        private void Update()
        {
            if (_fadeProgress < 1f)
            {
                _fadeProgress = Mathf.Min(1f, _fadeProgress + Time.unscaledDeltaTime / MusicCrossfadeDuration);
                UpdateMusicVolumes();

                if (_fadeProgress >= 1f)
                {
                    AudioSource outgoing = _usingSourceA ? _musicSourceB : _musicSourceA;
                    if (outgoing != null && outgoing.isPlaying)
                    {
                        outgoing.Stop();
                    }
                }
            }
        }

        private float _outgoingStartVolume;
        private readonly System.Collections.Generic.Dictionary<SfxId, float> _lastSfxTime = new System.Collections.Generic.Dictionary<SfxId, float>(32);
        private const float SfxMinInterval = 0.045f;

        private void UpdateMusicVolumes()
        {
            if (_musicSourceA == null || _musicSourceB == null) return;

            AudioSource incoming = _usingSourceA ? _musicSourceA : _musicSourceB;
            AudioSource outgoing = _usingSourceA ? _musicSourceB : _musicSourceA;

            float t = Mathf.SmoothStep(0f, 1f, _fadeProgress);
            incoming.volume = incoming.clip != null ? _musicVolume * t : 0f;
            outgoing.volume = outgoing.clip != null ? _outgoingStartVolume * (1f - t) : 0f;
        }

        public static void PlaySfx(SfxId id, float volumeScale = 1f)
        {
            if (Instance == null) return;
            Instance.PlaySfxInternal(id, volumeScale);
        }

        public static void PlayMusic(MusicTrack track)
        {
            if (Instance == null) return;
            Instance.PlayMusicInternal(track);
        }

        private void PlaySfxInternal(SfxId id, float volumeScale)
        {
            if (_sfxPool == null || _sfxPool.Length == 0) return;

            float now = Time.unscaledTime;
            if (_lastSfxTime.TryGetValue(id, out float prev) && (now - prev) < SfxMinInterval)
            {
                return;
            }
            _lastSfxTime[id] = now;

            AudioClip clip = GetSfxClip(id);
            if (clip == null) return;

            float finalVolume = Mathf.Clamp01(_sfxVolume * Mathf.Max(0f, volumeScale));
            if (finalVolume <= 0.001f) return;

            AudioSource src = AcquireSfxSource();
            src.pitch = Random.Range(0.93f, 1.07f);
            src.volume = finalVolume;
            src.clip = clip;
            src.Play();
        }

        private AudioSource AcquireSfxSource()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_nextSfxIndex + i) % _sfxPool.Length;
                if (!_sfxPool[idx].isPlaying)
                {
                    _nextSfxIndex = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }

            AudioSource fallback = _sfxPool[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % _sfxPool.Length;
            return fallback;
        }

        private void PlayMusicInternal(MusicTrack track)
        {
            if (_currentTrack == track)
            {
                AudioSource active = _usingSourceA ? _musicSourceA : _musicSourceB;
                if (track == MusicTrack.None || (active != null && active.isPlaying))
                {
                    return;
                }
            }

            _currentTrack = track;
            AudioClip nextClip = GetMusicClip(track);

            AudioSource prevActive = _usingSourceA ? _musicSourceA : _musicSourceB;
            _outgoingStartVolume = prevActive != null && prevActive.isPlaying ? prevActive.volume : 0f;

            _usingSourceA = !_usingSourceA;
            AudioSource incoming = _usingSourceA ? _musicSourceA : _musicSourceB;

            if (incoming != null)
            {
                incoming.Stop();
                incoming.clip = nextClip;
                incoming.volume = 0f;
                if (nextClip != null)
                {
                    incoming.Play();
                }
            }

            _fadeProgress = 0f;
            UpdateMusicVolumes();
        }

        private AudioClip GetSfxClip(SfxId id)
        {
            switch (id)
            {
                case SfxId.Pistol: return sfxPistol;
                case SfxId.Shotgun: return sfxShotgun;
                case SfxId.Fireball: return sfxFireball;
                case SfxId.Laser: return sfxLaser;
                case SfxId.Smg: return sfxSmg;
                case SfxId.Frost: return sfxFrost;
                case SfxId.Flare: return sfxFlare;
                case SfxId.Explosion: return sfxExplosion;
                case SfxId.Dash: return sfxDash;
                case SfxId.HitEnemy: return sfxHitEnemy;
                case SfxId.KillEnemy: return sfxKillEnemy;
                case SfxId.PlayerShield: return sfxPlayerShield;
                case SfxId.PlayerHurt: return sfxPlayerHurt;
                case SfxId.ShieldRegen: return sfxShieldRegen;
                case SfxId.PickupOrb: return sfxPickupOrb;
                case SfxId.PickupCoin: return sfxPickupCoin;
                case SfxId.ChestOpen: return sfxChestOpen;
                case SfxId.DoorLock: return sfxDoorLock;
                case SfxId.DoorUnlock: return sfxDoorUnlock;
                case SfxId.PerkSelect: return sfxPerkSelect;
                case SfxId.BossDrain: return sfxBossDrain;
                case SfxId.BrazierIgnite: return sfxBrazierIgnite;
                case SfxId.Katana: return sfxKatana;
                case SfxId.Lightning: return sfxLightning;
                case SfxId.ShieldBreak: return sfxShieldBreak;
                case SfxId.Buy: return sfxBuy;
                default: return null;
            }
        }

        private AudioClip GetMusicClip(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Hub: return musicHub;
                case MusicTrack.Dungeon: return musicDungeon;
                case MusicTrack.Boss: return musicBoss;
                case MusicTrack.None:
                default:
                    return null;
            }
        }
    }
}
