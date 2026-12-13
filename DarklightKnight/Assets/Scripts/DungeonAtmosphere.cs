using UnityEngine;

namespace DarklightKnight
{
    public class DungeonAtmosphere : MonoBehaviour
    {
        public static DungeonAtmosphere Instance { get; private set; }

        private ParticleSystem _ambientPs;
        private Transform _ambientTransform;
        private Color _currentTint = new Color(0.68f, 0.86f, 1f, 0.75f);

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
            RepairMissingEmberMaterials();
            SpawnAmbientMotes();
        }

        private void RepairMissingEmberMaterials()
        {
            ParticleSystemRenderer[] renderers = FindObjectsByType<ParticleSystemRenderer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Material fallback = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].sharedMaterial == null)
                {
                    if (fallback == null) fallback = RuntimeVisuals.GetUnlitSpriteMaterial();
                    renderers[i].sharedMaterial = fallback;
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (_ambientTransform == null) return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                _ambientTransform.position = new Vector3(camPos.x, camPos.y, 0f);
            }
        }

        private void SpawnAmbientMotes()
        {
            GameObject go = new GameObject("AmbientDustMotes");
            go.transform.SetParent(transform, false);
            _ambientTransform = go.transform;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.6f, 5.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.36f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startColor = BuildMoteGradient(_currentTint);
            main.gravityModifier = -0.02f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 7.5f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 14f, 0.1f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.42f;
            noise.scrollSpeed = 0.18f;
            noise.damping = true;
            noise.separateAxes = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.22f),
                    new GradientAlphaKey(0.75f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = fadeGrad;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            psr.sortingOrder = 18;

            _ambientPs = ps;
            _ambientPs.Play();
        }

        private static ParticleSystem.MinMaxGradient BuildMoteGradient(Color tint)
        {
            Color soft = new Color(tint.r * 1.15f, tint.g * 1.15f, tint.b * 1.15f, Mathf.Clamp(tint.a, 0.45f, 0.85f));
            Color bright = new Color(tint.r * 1.55f, tint.g * 1.55f, tint.b * 1.55f, Mathf.Clamp(tint.a + 0.15f, 0.65f, 1f));
            return new ParticleSystem.MinMaxGradient(soft, bright);
        }

        public void SetBiomeTint(Color moteColor)
        {
            _currentTint = moteColor;
            if (_ambientPs == null) return;

            var main = _ambientPs.main;
            main.startColor = BuildMoteGradient(moteColor);
        }

        public static ParticleSystem AttachEmbers(Transform parent, Color color, float rate = 6f, Material overrideMaterial = null)
        {
            if (parent == null) return null;

            GameObject go = new GameObject("EmberSparks");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Clamp(Mathf.CeilToInt(rate * 3f), 12, 32);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            Color hdrBase = new Color(color.r * 1.5f, color.g * 1.5f, color.b * 1.5f, 1f);
            Color hdrHot = new Color(
                Mathf.Lerp(color.r, 1f, 0.45f) * 1.85f,
                Mathf.Lerp(color.g, 1f, 0.45f) * 1.85f,
                Mathf.Lerp(color.b, 1f, 0.45f) * 1.85f,
                1f);
            main.startColor = new ParticleSystem.MinMaxGradient(hdrBase, hdrHot);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = Mathf.Max(0.5f, rate);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.24f;
            shape.rotation = new Vector3(0f, 0f, 90f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 1.1f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(0.85f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = fadeGrad;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = overrideMaterial != null ? overrideMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
            psr.sortingOrder = 18;

            ps.Play();
            return ps;
        }
    }
}
