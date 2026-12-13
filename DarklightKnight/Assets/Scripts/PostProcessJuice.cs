using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class PostProcessJuice : MonoBehaviour
    {
        private const float BaseChromatic = 0.04f;
        private const float BaseVignetteIntensity = 0.34f;
        private static readonly Color BaseVignetteColor = new Color(0.027f, 0.035f, 0.078f, 1f);

        public static PostProcessJuice Instance { get; private set; }

        private Volume _volume;
        private VolumeProfile _runtimeProfile;
        private ChromaticAberration _chromatic;
        private Vignette _vignette;

        private float _chromaticCurrent = BaseChromatic;
        private float _vignettePulse;
        private float _vignetteIntensityBoost;
        private Color _vignettePulseColor = BaseVignetteColor;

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
        }

        private void Start()
        {
            CacheVolumeOverrides();
            ApplyDefaults();
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null)
            {
                Destroy(_runtimeProfile);
                _runtimeProfile = null;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void CacheVolumeOverrides()
        {
            if (_volume == null)
            {
                Volume[] volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
                for (int i = 0; i < volumes.Length; i++)
                {
                    if (volumes[i] != null && volumes[i].isGlobal)
                    {
                        _volume = volumes[i];
                        break;
                    }
                }

                if (_volume == null && volumes.Length > 0)
                {
                    _volume = volumes[0];
                }
            }

            if (_volume == null) return;
            VolumeProfile srcProfile = _volume.sharedProfile != null ? _volume.sharedProfile : _volume.profile;
            if (srcProfile == null) return;

            if (_runtimeProfile == null)
            {
                _runtimeProfile = Instantiate(srcProfile);
                _volume.profile = _runtimeProfile;
            }

            _runtimeProfile.TryGet(out _chromatic);
            _runtimeProfile.TryGet(out _vignette);
        }

        private void ApplyDefaults()
        {
            _chromaticCurrent = BaseChromatic;
            _vignettePulse = 0f;
            _vignetteIntensityBoost = 0f;

            if (_chromatic != null)
            {
                _chromatic.intensity.overrideState = true;
                _chromatic.intensity.value = BaseChromatic;
            }

            if (_vignette != null)
            {
                _vignette.color.overrideState = true;
                _vignette.color.value = BaseVignetteColor;
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = BaseVignetteIntensity;
            }
        }

        public void PulseChromatic(float amount = 0.45f)
        {
            if (_chromatic == null) CacheVolumeOverrides();

            _chromaticCurrent = Mathf.Clamp01(Mathf.Max(_chromaticCurrent, amount));
            if (_chromatic != null)
            {
                _chromatic.intensity.overrideState = true;
                _chromatic.intensity.value = _chromaticCurrent;
            }
        }

        public void PulseDamageVignette(Color edgeColor, float intensityBoost = 0.22f)
        {
            if (_vignette == null) CacheVolumeOverrides();

            _vignettePulseColor = edgeColor;
            _vignetteIntensityBoost = Mathf.Max(_vignetteIntensityBoost, Mathf.Max(0f, intensityBoost));
            _vignettePulse = 1f;

            if (_vignette != null)
            {
                _vignette.color.overrideState = true;
                _vignette.color.value = Color.Lerp(BaseVignetteColor, _vignettePulseColor, _vignettePulse);
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Clamp01(BaseVignetteIntensity + _vignetteIntensityBoost * _vignettePulse);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_chromatic != null && _chromaticCurrent > BaseChromatic + 0.0005f)
            {
                _chromaticCurrent = Mathf.Lerp(_chromaticCurrent, BaseChromatic, 1f - Mathf.Exp(-8.5f * dt));
                if (_chromaticCurrent <= BaseChromatic + 0.001f)
                {
                    _chromaticCurrent = BaseChromatic;
                }
                _chromatic.intensity.value = _chromaticCurrent;
            }

            if (_vignette != null && _vignettePulse > 0.0005f)
            {
                _vignettePulse = Mathf.MoveTowards(_vignettePulse, 0f, dt * 3.2f);
                if (_vignettePulse <= 0.001f)
                {
                    _vignettePulse = 0f;
                    _vignetteIntensityBoost = 0f;
                    _vignette.color.value = BaseVignetteColor;
                    _vignette.intensity.value = BaseVignetteIntensity;
                }
                else
                {
                    float eased = _vignettePulse * _vignettePulse;
                    _vignette.color.value = Color.Lerp(BaseVignetteColor, _vignettePulseColor, eased);
                    _vignette.intensity.value = Mathf.Clamp01(BaseVignetteIntensity + _vignetteIntensityBoost * eased);
                }
            }
        }
    }
}
