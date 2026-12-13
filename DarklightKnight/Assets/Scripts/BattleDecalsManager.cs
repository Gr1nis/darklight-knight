using System.Collections;
using UnityEngine;

namespace DarklightKnight
{
    public class BattleDecalsManager : MonoBehaviour
    {
        private const int DustPoolSize = 20;

        public static BattleDecalsManager Instance { get; private set; }

        [Header("Decal Sprites & Material")]
        public Sprite scorchSprite;
        public Sprite ashSprite;
        public Sprite shellCasingSprite;
        public Sprite dustPuffSprite;
        public Material litSpriteMaterial;

        [Header("Pool Budget")]
        public int maxPersistentDecals = 64;

        private struct DecalSlot
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public int Generation;
        }

        private DecalSlot[] _persistentPool;
        private int _ringIndex;

        private DecalSlot[] _dustPool;
        private int _dustIndex;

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
            EnsurePools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsurePools()
        {
            int cap = Mathf.Max(8, maxPersistentDecals);
            if (_persistentPool == null || _persistentPool.Length != cap)
            {
                _persistentPool = new DecalSlot[cap];
                for (int i = 0; i < cap; i++)
                {
                    _persistentPool[i] = CreateSlot("Decal_" + i);
                }
                _ringIndex = 0;
            }

            if (_dustPool == null)
            {
                _dustPool = new DecalSlot[DustPoolSize];
                for (int i = 0; i < DustPoolSize; i++)
                {
                    _dustPool[i] = CreateSlot("DustPuff_" + i);
                }
                _dustIndex = 0;
            }
        }

        private DecalSlot CreateSlot(string slotName)
        {
            GameObject go = new GameObject(slotName);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.material = ResolveMaterial();
            go.SetActive(false);

            return new DecalSlot
            {
                Go = go,
                Sr = sr,
                Generation = 0
            };
        }

        private Material ResolveMaterial()
        {
            return litSpriteMaterial != null ? litSpriteMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();
        }

        private int AcquirePersistentSlot()
        {
            EnsurePools();
            int idx = _ringIndex;
            _ringIndex = (_ringIndex + 1) % _persistentPool.Length;
            _persistentPool[idx].Generation++;
            return idx;
        }

        private int AcquireDustSlot()
        {
            EnsurePools();
            int idx = _dustIndex;
            _dustIndex = (_dustIndex + 1) % _dustPool.Length;
            _dustPool[idx].Generation++;
            return idx;
        }

        public void SpawnScorch(Vector3 pos, float scale = 1f)
        {
            int idx = AcquirePersistentSlot();
            DecalSlot slot = _persistentPool[idx];

            slot.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
            slot.Go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            slot.Go.transform.localScale = Vector3.one * Mathf.Max(0.2f, scale);

            SpriteRenderer sr = slot.Sr;
            sr.sortingOrder = -4;
            sr.material = ResolveMaterial();
            if (scorchSprite != null)
            {
                sr.sprite = scorchSprite;
                sr.color = new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.06f, 0.05f, 0.08f, 0.62f);
            }

            slot.Go.SetActive(true);
        }

        public void SpawnAsh(Vector3 pos, float scale = 1f)
        {
            int idx = AcquirePersistentSlot();
            DecalSlot slot = _persistentPool[idx];

            slot.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
            slot.Go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            slot.Go.transform.localScale = Vector3.one * Mathf.Max(0.2f, scale);

            SpriteRenderer sr = slot.Sr;
            sr.sortingOrder = -4;
            sr.material = ResolveMaterial();
            if (ashSprite != null)
            {
                sr.sprite = ashSprite;
                sr.color = new Color(1f, 1f, 1f, 0.8f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.22f, 0.21f, 0.26f, 0.55f);
            }

            slot.Go.SetActive(true);
        }

        public void SpawnShellCasing(Vector3 pos, Vector2 ejectDir)
        {
            int idx = AcquirePersistentSlot();
            DecalSlot slot = _persistentPool[idx];
            int gen = slot.Generation;

            slot.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
            slot.Go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            slot.Go.transform.localScale = shellCasingSprite != null ? Vector3.one * 0.85f : new Vector3(0.14f, 0.07f, 1f);

            SpriteRenderer sr = slot.Sr;
            sr.sortingOrder = -2;
            sr.material = ResolveMaterial();
            if (shellCasingSprite != null)
            {
                sr.sprite = shellCasingSprite;
                sr.color = Color.white;
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.95f, 0.78f, 0.28f, 0.95f);
            }

            slot.Go.SetActive(true);

            Vector2 dir = ejectDir.sqrMagnitude > 0.001f
                ? ejectDir.normalized
                : Random.insideUnitCircle.normalized;
            StartCoroutine(AnimateShellCasing(idx, gen, pos, dir));
        }

        private IEnumerator AnimateShellCasing(int slotIndex, int expectedGen, Vector3 startPos, Vector2 ejectDir)
        {
            const float duration = 0.36f;
            float elapsed = 0f;
            float lateralDist = Random.Range(0.45f, 0.95f);
            float peakHeight = Random.Range(0.28f, 0.48f);
            float spinSpeed = Random.Range(420f, 760f) * (Random.value > 0.5f ? 1f : -1f);
            float angle = Random.Range(0f, 360f);

            while (elapsed < duration)
            {
                if (_persistentPool == null || _persistentPool[slotIndex].Generation != expectedGen)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Two-hop fake-2D vertical bounce curve
                float hop;
                if (t < 0.65f)
                {
                    float u = t / 0.65f;
                    hop = Mathf.Sin(u * Mathf.PI) * peakHeight;
                }
                else
                {
                    float u = (t - 0.65f) / 0.35f;
                    hop = Mathf.Sin(u * Mathf.PI) * (peakHeight * 0.32f);
                }

                float travel = 1f - Mathf.Pow(1f - t, 2f);
                Vector3 groundPos = startPos + (Vector3)(ejectDir * (lateralDist * travel));
                Transform tr = _persistentPool[slotIndex].Go.transform;
                tr.position = new Vector3(groundPos.x, groundPos.y + hop, 0f);

                angle += spinSpeed * (1f - t * 0.75f) * Time.deltaTime;
                tr.rotation = Quaternion.Euler(0f, 0f, angle);

                yield return null;
            }

            if (_persistentPool != null && _persistentPool[slotIndex].Generation == expectedGen)
            {
                Vector3 finalGround = startPos + (Vector3)(ejectDir * lateralDist);
                _persistentPool[slotIndex].Go.transform.position = new Vector3(finalGround.x, finalGround.y, 0f);
            }
        }

        public void SpawnDustPuff(Vector3 pos)
        {
            int idx = AcquireDustSlot();
            DecalSlot slot = _dustPool[idx];
            int gen = slot.Generation;

            slot.Go.transform.position = new Vector3(pos.x, pos.y, 0f);
            slot.Go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            slot.Go.transform.localScale = Vector3.one * 0.55f;

            SpriteRenderer sr = slot.Sr;
            sr.sortingOrder = -1;
            sr.material = ResolveMaterial();
            if (dustPuffSprite != null)
            {
                sr.sprite = dustPuffSprite;
                sr.color = new Color(0.92f, 0.90f, 0.86f, 0.68f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.75f, 0.74f, 0.80f, 0.45f);
            }

            slot.Go.SetActive(true);
            StartCoroutine(AnimateDustPuff(idx, gen, pos));
        }

        private IEnumerator AnimateDustPuff(int slotIndex, int expectedGen, Vector3 startPos)
        {
            const float duration = 0.28f;
            float elapsed = 0f;
            Vector3 drift = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0.22f, 0.42f), 0f);
            Color baseColor = _dustPool[slotIndex].Sr.color;

            while (elapsed < duration)
            {
                if (_dustPool == null || _dustPool[slotIndex].Generation != expectedGen)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                Transform tr = _dustPool[slotIndex].Go.transform;
                tr.position = startPos + drift * t;
                tr.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.05f, t);

                Color c = baseColor;
                c.a = baseColor.a * (1f - t);
                _dustPool[slotIndex].Sr.color = c;

                yield return null;
            }

            if (_dustPool != null && _dustPool[slotIndex].Generation == expectedGen)
            {
                _dustPool[slotIndex].Go.SetActive(false);
            }
        }

        public void ClearFloorDecals()
        {
            StopAllCoroutines();

            if (_persistentPool != null)
            {
                for (int i = 0; i < _persistentPool.Length; i++)
                {
                    _persistentPool[i].Generation++;
                    if (_persistentPool[i].Go != null)
                    {
                        _persistentPool[i].Go.SetActive(false);
                    }
                }
                _ringIndex = 0;
            }

            if (_dustPool != null)
            {
                for (int i = 0; i < _dustPool.Length; i++)
                {
                    _dustPool[i].Generation++;
                    if (_dustPool[i].Go != null)
                    {
                        _dustPool[i].Go.SetActive(false);
                    }
                }
                _dustIndex = 0;
            }
        }
    }
}
