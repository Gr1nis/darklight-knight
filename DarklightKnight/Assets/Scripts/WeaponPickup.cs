using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class WeaponPickup : MonoBehaviour
    {
        public static readonly List<WeaponPickup> ActivePickups = new List<WeaponPickup>();

        public WeaponSO weapon;

        private SpriteRenderer _sr;
        private Light2D _light;
        private Transform _visualTransform;
        private Vector3 _baseVisualLocalPos;
        private float _bobPhase;
        private float _baseLightIntensity = 1.6f;

        private void OnEnable()
        {
            if (!ActivePickups.Contains(this))
            {
                ActivePickups.Add(this);
            }
        }

        private void OnDisable()
        {
            ActivePickups.Remove(this);
        }

        private void Awake()
        {
            CacheComponents();
            _bobPhase = transform.position.x * 1.7f + transform.position.y * 2.3f;
        }

        private void Start()
        {
            RefreshVisuals();
        }

        private void CacheComponents()
        {
            if (_sr == null)
            {
                _sr = GetComponentInChildren<SpriteRenderer>();
            }

            if (_sr != null)
            {
                _visualTransform = _sr.transform;
                _baseVisualLocalPos = _visualTransform == transform ? Vector3.zero : _visualTransform.localPosition;
            }

            if (_light == null)
            {
                _light = GetComponentInChildren<Light2D>();
            }

            if (_light != null)
            {
                _baseLightIntensity = _light.intensity;
            }
        }

        public void RefreshVisuals()
        {
            CacheComponents();
            if (weapon == null) return;

            if (_sr != null)
            {
                _sr.sprite = weapon.weaponSprite != null ? weapon.weaponSprite : RuntimeVisuals.GetCircleSprite();
                _sr.transform.localRotation = Quaternion.Euler(0f, 0f, weapon.spriteRotationOffset);
            }

            if (_light != null)
            {
                _light.color = weapon.rarityColor;
                _light.shadowsEnabled = false;
            }
        }

        private void Update()
        {
            float bobOffset = Mathf.Sin(Time.time * 2.8f + _bobPhase) * 0.08f;
            if (_visualTransform != null && _visualTransform != transform)
            {
                _visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, bobOffset, 0f);
            }

            if (_light != null)
            {
                _light.intensity = _baseLightIntensity + Mathf.Sin(Time.time * 3.6f + _bobPhase) * 0.32f;
            }
        }

        public static WeaponPickup Spawn(WeaponSO weapon, Vector3 position, Material litMat)
        {
            string label = weapon != null ? weapon.weaponName : "Weapon";
            GameObject go = new GameObject($"WeaponPickup_{label}");
            go.transform.position = position;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, weapon != null ? weapon.spriteRotationOffset : 0f);

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = weapon != null && weapon.weaponSprite != null ? weapon.weaponSprite : RuntimeVisuals.GetCircleSprite();
            sr.material = litMat != null ? litMat : RuntimeVisuals.GetUnlitSpriteMaterial();
            sr.sortingOrder = 8;

            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = weapon != null ? weapon.rarityColor : Color.cyan;
            light2D.intensity = 1.6f;
            light2D.pointLightInnerRadius = 0.35f;
            light2D.pointLightOuterRadius = 2.2f;
            light2D.falloffIntensity = 0.6f;
            light2D.shadowsEnabled = false;

            WeaponPickup pickup = go.AddComponent<WeaponPickup>();
            pickup.weapon = weapon;
            pickup.RefreshVisuals();
            return pickup;
        }
    }
}
