using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class PixelBar
    {
        public RectTransform root;
        public Image background;
        public Image fill;
        public Text label;

        public void SetFill(float normalized, string text = null)
        {
            if (fill != null)
            {
                RectTransform fillRt = fill.rectTransform;
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
            }

            if (label != null && text != null)
            {
                label.text = text;
            }
        }
    }

    public static class PixelUIHelper
    {
        public static Font PrimaryPixelFont;
        public static Font BodyPixelFont;

        private static Font _cachedBuiltinFont;
        private static readonly Color PixelShadowColor = new Color(0.047f, 0.055f, 0.086f, 0.96f); // #0C0E16

        public static void SetFonts(Font primary, Font body)
        {
            if (primary != null) PrimaryPixelFont = primary;
            if (body != null) BodyPixelFont = body;
        }

        public static Font GetBuiltinFont()
        {
            if (_cachedBuiltinFont == null)
            {
                _cachedBuiltinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return _cachedBuiltinFont;
        }

        public static Font GetPrimaryFont()
        {
            return PrimaryPixelFont != null ? PrimaryPixelFont : GetBuiltinFont();
        }

        public static Font GetBodyFont()
        {
            if (BodyPixelFont != null) return BodyPixelFont;
            if (PrimaryPixelFont != null) return PrimaryPixelFont;
            return GetBuiltinFont();
        }

        public static Canvas CreateCanvas(string name, int sortingOrder = 100, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = true;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 32f; // 16 PPU sprites render at crisp 2x integer pixel scale

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (existing != null) return;

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        public static Image CreatePanel(
            Transform parent,
            Sprite sprite9Slice,
            Vector2 size,
            Vector2 anchor,
            Vector2 pos,
            Color? tint = null)
        {
            return CreatePanel(parent, sprite9Slice, size, anchor, anchor, anchor, pos, tint);
        }

        public static Image CreatePanel(
            Transform parent,
            Sprite sprite9Slice,
            Vector2 size,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Color? tint = null)
        {
            GameObject go = new GameObject("Panel");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            if (sprite9Slice != null)
            {
                img.sprite = sprite9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = tint ?? Color.white;
            }
            else
            {
                img.color = tint ?? new Color(0.06f, 0.08f, 0.14f, 0.94f);
            }

            return img;
        }

        public static Image CreateFullscreenOverlay(Transform parent, Color color)
        {
            GameObject go = new GameObject("DimOverlay");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        public static Text CreateText(
            Transform parent,
            string text,
            int fontSize,
            Color color,
            TextAnchor align = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal,
            bool addShadow = true,
            bool usePrimaryFont = false)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.AddComponent<Text>();
            t.font = usePrimaryFont ? GetPrimaryFont() : GetBodyFont();
            t.text = text;
            // Tiny5 uses an eight-unit grid. Keep its strokes on whole pixels
            // at the reference resolution, including small keycaps and counters.
            t.fontSize = usePrimaryFont
                ? Mathf.Max(16, Mathf.CeilToInt(fontSize / 8f) * 8)
                : Mathf.Max(14, fontSize);
            // Pixel fonts look crispest un-bolded
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = usePrimaryFont ? 1f : 1.08f;
            t.raycastTarget = false;

            if (addShadow)
            {
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = PixelShadowColor;
                sh.effectDistance = new Vector2(1f, -1f);
            }

            return t;
        }

        public static Image CreateIcon(Transform parent, Sprite sprite, Vector2 size, Color? tint = null)
        {
            GameObject go = new GameObject("Icon");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Button CreateStoneButton(
            Transform parent,
            Sprite normal,
            Sprite hover,
            Sprite pressed,
            string label,
            Action onClick,
            Vector2 size,
            int fontSize = 13,
            Color? textColor = null)
        {
            GameObject go = new GameObject($"StoneBtn_{label}");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            if (normal != null)
            {
                img.sprite = normal;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.16f, 0.20f, 0.30f, 0.96f);
            }

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (normal != null && (hover != null || pressed != null))
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = new SpriteState
                {
                    highlightedSprite = hover != null ? hover : normal,
                    pressedSprite = pressed != null ? pressed : (hover != null ? hover : normal),
                    selectedSprite = hover != null ? hover : normal,
                    disabledSprite = normal
                };
                btn.spriteState = ss;
            }
            else
            {
                btn.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.82f, 0.96f, 1f, 1f);
                cb.pressedColor = new Color(0.65f, 0.85f, 0.95f, 1f);
                cb.selectedColor = new Color(0.86f, 0.96f, 1f, 1f);
                cb.disabledColor = new Color(0.45f, 0.45f, 0.50f, 0.65f);
                cb.fadeDuration = 0.05f;
                btn.colors = cb;
            }

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    AudioManager.PlaySfx(SfxId.PickupOrb, 0.30f);
                    onClick();
                });
            }

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = CreateText(
                    go.transform,
                    label,
                    fontSize,
                    textColor ?? new Color(0.95f, 0.96f, 1f, 1f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                txt.rectTransform.offsetMin = new Vector2(10f, 3f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -3f);
            }

            return btn;
        }

        public static Button CreateButton(
            Transform parent,
            Sprite sprite9Slice,
            string label,
            Action onClick,
            Vector2? size = null,
            Color? bgColor = null,
            Color? textColor = null,
            int fontSize = 14)
        {
            GameObject go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size ?? new Vector2(220f, 44f);

            Image img = go.AddComponent<Image>();
            Color baseCol = bgColor ?? (sprite9Slice != null
                ? Color.white
                : new Color(0.14f, 0.18f, 0.28f, 0.98f));

            if (sprite9Slice != null)
            {
                img.sprite = sprite9Slice;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            img.color = baseCol;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.80f, 0.96f, 1f, 1f);
            cb.pressedColor = new Color(0.60f, 0.84f, 0.95f, 1f);
            cb.selectedColor = new Color(0.86f, 0.96f, 1f, 1f);
            cb.disabledColor = new Color(0.42f, 0.44f, 0.5f, 0.7f);
            cb.fadeDuration = 0.05f;
            btn.colors = cb;

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    AudioManager.PlaySfx(SfxId.PickupOrb, 0.30f);
                    onClick();
                });
            }

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = CreateText(
                    go.transform,
                    label,
                    fontSize,
                    textColor ?? Color.white,
                    TextAnchor.MiddleCenter,
                    FontStyle.Normal,
                    true,
                    true);
                txt.rectTransform.offsetMin = new Vector2(8f, 2f);
                txt.rectTransform.offsetMax = new Vector2(-8f, -2f);
            }

            return btn;
        }

        public static PixelBar CreateBar(
            Transform parent,
            Color fillColor,
            Vector2? size = null,
            Color? bgColor = null,
            int fontSize = 16,
            Sprite barBgSprite = null)
        {
            GameObject go = new GameObject("Bar");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size ?? new Vector2(180f, 20f);

            Image bg = go.AddComponent<Image>();
            if (barBgSprite != null)
            {
                bg.sprite = barBgSprite;
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 1f;
                bg.color = bgColor ?? Color.white;
            }
            else
            {
                bg.color = bgColor ?? new Color(0.05f, 0.06f, 0.11f, 0.95f);
            }
            bg.raycastTarget = false;

            float inset = barBgSprite != null ? 4f : 2f;
            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(go.transform, false);
            RectTransform innerRt = inner.AddComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(inset, inset);
            innerRt.offsetMax = new Vector2(-inset, -inset);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(inner.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            Text lbl = CreateText(go.transform, "", fontSize, Color.white, TextAnchor.MiddleCenter,
                addShadow: false, usePrimaryFont: true);
            // Keep digits legible over both the filled and empty parts of a bar.
            Outline outline = lbl.gameObject.AddComponent<Outline>();
            outline.effectColor = PixelShadowColor;
            outline.effectDistance = new Vector2(1f, -1f);
            lbl.rectTransform.offsetMin = new Vector2(4f, 0f);
            lbl.rectTransform.offsetMax = new Vector2(-4f, 0f);

            return new PixelBar
            {
                root = rt,
                background = bg,
                fill = fillImg,
                label = lbl
            };
        }

        public static void SetModalState(bool modalOpen)
        {
            if (modalOpen) ModalManager.PushModal("LegacyModal", false);
            else ModalManager.PopModal("LegacyModal");
        }
    }
}
