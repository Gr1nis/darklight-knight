using UnityEngine;

namespace DarklightKnight
{
    /// <summary>
    /// Crisp localized world-space pixel label for Hub stations & landmarks.
    /// Automatically updates when language toggles between RU and EN.
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        public string locKey;
        public Color textColor = new Color(0.95f, 0.92f, 0.72f, 0.95f);
        public float yOffset = 1.05f;
        public int fontSize = 40;
        public float scale = 0.062f;

        private TextMesh _mesh;

        private void Start()
        {
            BuildLabel();
            Refresh();
        }

        private void OnEnable()
        {
            Loc.OnLanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= Refresh;
        }

        private void BuildLabel()
        {
            if (_mesh != null) return;

            GameObject go = new GameObject("WorldLabelText");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            go.transform.localScale = Vector3.one * scale;

            _mesh = go.AddComponent<TextMesh>();
            _mesh.fontSize = fontSize;
            _mesh.anchor = TextAnchor.MiddleCenter;
            _mesh.alignment = TextAlignment.Center;
            _mesh.color = textColor;

            Font pixelFont = PixelUIHelper.GetBodyFont();
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (pixelFont != null)
            {
                _mesh.font = pixelFont;
                if (mr != null && pixelFont.material != null)
                {
                    mr.sharedMaterial = pixelFont.material;
                }
            }
            if (mr != null)
            {
                mr.sortingOrder = 25;
            }
        }

        public void Refresh()
        {
            if (_mesh == null || string.IsNullOrEmpty(locKey)) return;
            _mesh.text = Loc.Get(locKey);
        }

        public static WorldLabel Attach(Transform target, string key, Color color, float yOffset = 1.05f)
        {
            if (target == null) return null;
            WorldLabel lbl = target.gameObject.AddComponent<WorldLabel>();
            lbl.locKey = key;
            lbl.textColor = color;
            lbl.yOffset = yOffset;
            return lbl;
        }
    }
}
