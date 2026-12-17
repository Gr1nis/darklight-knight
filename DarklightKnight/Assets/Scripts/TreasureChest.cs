using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarklightKnight
{
    public class TreasureChest : MonoBehaviour, IInteractable
    {
        public Sprite[] openFrames;
        public Light2D chestLight;

        private SpriteRenderer _sr;
        private bool _opened;
        private bool _roomActive = true;

        public bool BossReward { get; set; }
        public string InteractionPrompt => Loc.Get("interact.chest");
        public Vector3 Position => transform.position;
        public bool CanInteract => !_opened;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (chestLight == null) chestLight = GetComponentInChildren<Light2D>();
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        public void SetRoomActive(bool active)
        {
            _roomActive = active;
            if (chestLight != null)
            {
                chestLight.enabled = active;
            }
        }

        public void Interact(PlayerController player, PlayerCombat combat)
        {
            if (_opened) return;
            _opened = true;

            StartCoroutine(OpenRoutine(player, combat));
        }

        private IEnumerator OpenRoutine(PlayerController player, PlayerCombat combat)
        {
            if (_sr != null && openFrames != null && openFrames.Length > 0)
            {
                for (int i = 0; i < openFrames.Length; i++)
                {
                    if (openFrames[i] != null)
                    {
                        _sr.sprite = openFrames[i];
                    }
                    if (i < openFrames.Length - 1)
                    {
                        yield return new WaitForSeconds(0.1f);
                    }
                }
            }

            int totalHeal = 1 + (PlayerController.Instance != null ? PlayerController.Instance.ExtraHeal : 0);
            if (player != null)
            {
                player.Heal(totalHeal);
            }

            Color gold = new Color(1f, 0.82f, 0.25f);
            AudioManager.PlaySfx(SfxId.ChestOpen);
            PixelVFXManager.Play(PixelVFXType.CollectBurst, transform.position, 0f, 1.3f, gold);
            LightFlash.Spawn(transform.position, gold, 2.8f, 4.2f, 0.4f, true, RuntimeVisuals.GetCircleSprite(), 0.45f);
            FloatingDamageText.SpawnText(transform.position + Vector3.up * 0.75f, $"+{totalHeal} HP", new Color(0.38f, 1f, 0.55f), 20, 1.2f);
            DungeonGenerator gen = DungeonGenerator.Instance;
            int floor = gen != null ? gen.CurrentFloor : 1;
            int stacks = BossReward ? 4 : 2;
            int value = 3 + floor;
            for (int i = 0; i < stacks; i++)
            {
                Vector2 velocity = Quaternion.Euler(0, 0, i * 360f / stacks) * Vector2.right;
                CoinPickup.SpawnScattered(transform.position, gen != null ? gen.coinFrames : null, value, velocity * 2f);
            }
            GameHUD.ShowToast(Loc.Format("toast.chest_open", totalHeal, stacks * value), gold, 2.6f);

            if (chestLight != null)
            {
                chestLight.intensity = 0.7f;
                chestLight.pointLightOuterRadius = 2.0f;
            }

            SpawnLootWeapon(combat);
        }

        private void SpawnLootWeapon(PlayerCombat combat)
        {
            DungeonGenerator gen = DungeonGenerator.Instance;
            if (gen == null || gen.allWeapons == null || gen.allWeapons.Length == 0) return;

            List<WeaponSO> candidates = new List<WeaponSO>();
            for (int i = 0; i < gen.allWeapons.Length; i++)
            {
                WeaponSO candidate = gen.allWeapons[i];
                if (candidate == null) continue;

                bool alreadyEquipped = false;
                if (combat != null && combat.weaponSlots != null)
                {
                    for (int s = 0; s < combat.weaponSlots.Length; s++)
                    {
                        if (combat.weaponSlots[s] == candidate)
                        {
                            alreadyEquipped = true;
                            break;
                        }
                    }
                }

                if (!alreadyEquipped)
                {
                    candidates.Add(candidate);
                }
            }

            WeaponSO chosen = gen.RollLoot(candidates, BossReward);
            if (chosen != null)
            {
                Vector3 dropPos = transform.position + new Vector3(0f, -1.25f, 0f);
                WeaponPickup pickup = WeaponPickup.Spawn(chosen, dropPos, gen.litSpriteMaterial);
                if (pickup != null && transform.parent != null)
                {
                    pickup.transform.SetParent(transform.parent, true);
                }
            }
        }

        public static TreasureChest Create(Vector3 position, Sprite[] openFrames, Material litMat, Transform parent)
        {
            GameObject go = new GameObject("TreasureChest");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (openFrames != null && openFrames.Length > 0)
            {
                sr.sprite = openFrames[0];
            }
            sr.material = litMat;
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.8f);

            GameObject lightObj = new GameObject("ChestLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = new Color(1f, 0.82f, 0.3f);
            light2D.intensity = 1.65f;
            light2D.pointLightInnerRadius = 0.4f;
            light2D.pointLightOuterRadius = 3.0f;
            light2D.falloffIntensity = 0.6f;
            light2D.shadowsEnabled = false;

            TreasureChest chest = go.AddComponent<TreasureChest>();
            chest.openFrames = openFrames;
            chest.chestLight = light2D;
            return chest;
        }
    }
}
