using UnityEngine;

namespace DarklightKnight
{
    public class BlobShadow : MonoBehaviour
    {
        private void Awake()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sharedMaterial == null)
            {
                sr.sharedMaterial = RuntimeVisuals.GetUnlitSpriteMaterial();
            }
        }

        public static GameObject Attach(
            Transform parent,
            Sprite shadowSprite,
            Vector3 localOffset,
            Vector3 scale,
            int sortingOrder = -3,
            Material overrideMaterial = null)
        {
            GameObject go = new GameObject("BlobShadow");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.localPosition = localOffset;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            sr.sharedMaterial = overrideMaterial != null ? overrideMaterial : RuntimeVisuals.GetUnlitSpriteMaterial();

            if (shadowSprite != null)
            {
                sr.sprite = shadowSprite;
                sr.color = new Color(1f, 1f, 1f, 0.78f);
            }
            else
            {
                sr.sprite = RuntimeVisuals.GetCircleSprite();
                sr.color = new Color(0.02f, 0.02f, 0.06f, 0.52f);
            }

            go.AddComponent<BlobShadow>();
            return go;
        }
    }
}
