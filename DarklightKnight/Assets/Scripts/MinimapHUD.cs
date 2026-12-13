using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DarklightKnight
{
    public class MinimapHUD : MonoBehaviour
    {
        public static MinimapHUD Instance { get; private set; }

        [Header("Pixel UI Kit")]
        public Sprite stoneFrameSprite;

        [Header("Pixel Fonts")]
        public Font primaryFont;
        public Font bodyFont;

        private const int TexW = 112;
        private const int TexH = 88;
        private const int RoomW = 18;
        private const int RoomH = 13;

        private Canvas _canvas;
        private GameObject _panelRoot;
        private Text _headerText;
        private RawImage _mapImage;
        private Texture2D _mapTex;
        private Color32[] _pixels;

        private readonly HashSet<Vector2Int> _visibleCoords = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _visitedCoords = new HashSet<Vector2Int>();

        private int _lastStateHash = int.MinValue;
        private int _lastPulseStep = -1;

        // Crisp Dungeon Palette
        private static readonly Color32 ColBg = new Color32(12, 14, 22, 235);
        private static readonly Color32 ColBorder = new Color32(34, 34, 34, 255);        // #222222
        private static readonly Color32 ColCorridor = new Color32(74, 92, 118, 255);
        private static readonly Color32 ColCleared = new Color32(56, 96, 124, 255);      // #38607c
        private static readonly Color32 ColClearedHi = new Color32(78, 122, 152, 255);
        private static readonly Color32 ColUnexploredBg = new Color32(18, 22, 34, 255);
        private static readonly Color32 ColUnexploredRim = new Color32(72, 84, 112, 255); // #485470
        private static readonly Color32 ColCurrentRimA = new Color32(255, 255, 255, 255);
        private static readonly Color32 ColCurrentRimB = new Color32(84, 238, 255, 255);
        private static readonly Color32 ColLockedRimA = new Color32(235, 48, 68, 255);
        private static readonly Color32 ColLockedRimB = new Color32(150, 26, 42, 255);
        private static readonly Color32 ColPlayerDotA = new Color32(255, 255, 255, 255);
        private static readonly Color32 ColPlayerDotB = new Color32(72, 240, 255, 255);

        private static readonly Color32 ColGlyphGold = new Color32(255, 212, 64, 255);
        private static readonly Color32 ColGlyphCyan = new Color32(74, 234, 255, 255);
        private static readonly Color32 ColGlyphAmber = new Color32(255, 178, 56, 255);
        private static readonly Color32 ColGlyphCrimson = new Color32(246, 62, 86, 255);
        private static readonly Color32 ColGlyphEmber = new Color32(255, 146, 58, 255);
        private static readonly Color32 ColGlyphDim = new Color32(94, 108, 138, 255);

        // 5x5 Pixel Glyphs (bit 4 = leftmost, row 0 = top)
        private static readonly byte[] GlyphChest =
        {
            0b11111,
            0b10001,
            0b11111,
            0b10101,
            0b11111
        };

        private static readonly byte[] GlyphAnvil =
        {
            0b11111,
            0b01110,
            0b00100,
            0b01110,
            0b11111
        };

        private static readonly byte[] GlyphQuestion =
        {
            0b01110,
            0b10001,
            0b00110,
            0b00000,
            0b00100
        };

        private static readonly byte[] GlyphSkull =
        {
            0b01110,
            0b11111,
            0b10101,
            0b01110,
            0b01010
        };

        private static readonly byte[] GlyphEmber =
        {
            0b00100,
            0b01110,
            0b11011,
            0b01110,
            0b00100
        };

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
            PixelUIHelper.SetFonts(primaryFont, bodyFont);

            _mapTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[TexW * TexH];
        }

        private void OnEnable()
        {
            Loc.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            Loc.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged()
        {
            _lastStateHash = int.MinValue;
        }

        private void Start()
        {
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_mapTex != null)
            {
                Destroy(_mapTex);
                _mapTex = null;
            }
        }

        private void BuildUI()
        {
            if (_canvas != null) return;

            _canvas = PixelUIHelper.CreateCanvas("MinimapHUD_Canvas", 15, transform);

            // Enlarged, super-readable semi-transparent dark glass minimap panel (246x216)
            Image panel = PixelUIHelper.CreatePanel(
                _canvas.transform,
                null,
                new Vector2(246f, 216f),
                new Vector2(1f, 1f),
                new Vector2(-14f, -14f),
                new Color(0.035f, 0.047f, 0.078f, 0.82f));
            panel.raycastTarget = false;
            Outline rim = panel.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.24f, 0.34f, 0.48f, 0.92f);
            rim.effectDistance = new Vector2(1f, -1f);
            _panelRoot = panel.gameObject;

            // Pixel Header: ЭТ 1/3 • БОЙ
            _headerText = PixelUIHelper.CreateText(
                panel.transform,
                "FL 1/3",
                10,
                new Color(0.88f, 0.94f, 1f, 1f),
                TextAnchor.UpperCenter,
                FontStyle.Normal,
                true,
                true);
            _headerText.rectTransform.offsetMin = new Vector2(8f, 184f);
            _headerText.rectTransform.offsetMax = new Vector2(-8f, -8f);

            // Virtual pixel buffer RawImage inside the sleek glass panel (2x integer scale: 112x88 -> 224x176)
            GameObject mapObj = new GameObject("MinimapTexture");
            mapObj.transform.SetParent(panel.transform, false);
            RectTransform mrt = mapObj.AddComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.5f, 0f);
            mrt.anchorMax = new Vector2(0.5f, 0f);
            mrt.pivot = new Vector2(0.5f, 0f);
            mrt.anchoredPosition = new Vector2(0f, 10f);
            mrt.sizeDelta = new Vector2(224f, 176f);

            _mapImage = mapObj.AddComponent<RawImage>();
            _mapImage.texture = _mapTex;
            _mapImage.color = Color.white;
            _mapImage.raycastTarget = false;
        }

        private void Update()
        {
            if (_panelRoot == null) return;

            DungeonGenerator gen = DungeonGenerator.Instance;
            bool shouldShow = gen != null
                && gen.Rooms != null
                && gen.Rooms.Count > 0
                && Time.timeScale > 0.01f;

            if (_panelRoot.activeSelf != shouldShow)
            {
                _panelRoot.SetActive(shouldShow);
            }

            if (!shouldShow) return;

            int pulseStep = Mathf.FloorToInt(Time.unscaledTime * 4f) & 1; // Smooth 4 Hz pulse
            int stateHash = ComputeStateHash(gen);

            if (stateHash != _lastStateHash || pulseStep != _lastPulseStep)
            {
                _lastStateHash = stateHash;
                _lastPulseStep = pulseStep;
                RedrawMinimap(gen, pulseStep == 0);
            }
        }

        private int ComputeStateHash(DungeonGenerator gen)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + gen.CurrentFloor;
                hash = hash * 31 + gen.maxFloors;
                hash = hash * 31 + (gen.CurrentRoom != null ? gen.CurrentRoom.GetInstanceID() : 0);

                IReadOnlyList<RoomController> rooms = gen.Rooms;
                hash = hash * 31 + rooms.Count;
                for (int i = 0; i < rooms.Count; i++)
                {
                    RoomController r = rooms[i];
                    if (r == null) continue;
                    int bits = (r.IsVisited ? 1 : 0) | (r.IsCleared ? 2 : 0) | ((int)r.Type << 2);
                    hash = hash * 31 + bits;
                }
                return hash;
            }
        }

        private void RedrawMinimap(DungeonGenerator gen, bool pulseHigh)
        {
            string roomLabel = gen.CurrentRoom != null ? Loc.RoomTypeName(gen.CurrentRoom.Type) : "";
            _headerText.text = Loc.Format("hud.minimap_floor", gen.CurrentFloor, gen.maxFloors, roomLabel);

            // Clear virtual buffer
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = ColBg;
            }

            _visibleCoords.Clear();
            _visitedCoords.Clear();

            IReadOnlyList<RoomController> rooms = gen.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomController r = rooms[i];
                if (r == null) continue;
                if (r.IsVisited)
                {
                    _visitedCoords.Add(r.GridCoord);
                    _visibleCoords.Add(r.GridCoord);

                    IReadOnlyList<Vector2Int> neighbors = gen.GetConnectionCoords(r.GridCoord);
                    for (int j = 0; j < neighbors.Count; j++)
                    {
                        _visibleCoords.Add(neighbors[j]);
                    }
                }
            }

            if (_visibleCoords.Count == 0)
            {
                _mapTex.SetPixels32(_pixels);
                _mapTex.Apply(false);
                return;
            }

            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;
            foreach (Vector2Int c in _visibleCoords)
            {
                if (c.x < minX) minX = c.x;
                if (c.x > maxX) maxX = c.x;
                if (c.y < minY) minY = c.y;
                if (c.y > maxY) maxY = c.y;
            }

            int spanX = Mathf.Max(1, maxX - minX + 1);
            int spanY = Mathf.Max(1, maxY - minY + 1);

            int stepX = spanX <= 1 ? 24 : Mathf.Clamp((TexW - RoomW - 4) / (spanX - 1), 12, 26);
            int stepY = spanY <= 1 ? 18 : Mathf.Clamp((TexH - RoomH - 4) / (spanY - 1), 10, 20);

            float gridCenterX = (minX + maxX) * 0.5f;
            float gridCenterY = (minY + maxY) * 0.5f;
            float texCenterX = TexW * 0.5f;
            float texCenterY = TexH * 0.5f;

            Vector2Int CoordToPixel(Vector2Int c)
            {
                int px = Mathf.RoundToInt(texCenterX + (c.x - gridCenterX) * stepX);
                int py = Mathf.RoundToInt(texCenterY + (c.y - gridCenterY) * stepY);
                return new Vector2Int(px, py);
            }

            // 1. Draw 2px corridor bridges between connected visible rooms
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomController r = rooms[i];
                if (r == null || !_visibleCoords.Contains(r.GridCoord)) continue;

                IReadOnlyList<Vector2Int> neighbors = gen.GetConnectionCoords(r.GridCoord);
                Vector2Int pA = CoordToPixel(r.GridCoord);
                for (int j = 0; j < neighbors.Count; j++)
                {
                    Vector2Int n = neighbors[j];
                    if (n.x < r.GridCoord.x || (n.x == r.GridCoord.x && n.y < r.GridCoord.y)) continue;
                    if (!_visibleCoords.Contains(n)) continue;
                    if (!_visitedCoords.Contains(r.GridCoord) && !_visitedCoords.Contains(n)) continue;

                    Vector2Int pB = CoordToPixel(n);
                    if (Mathf.Abs(pA.x - pB.x) >= Mathf.Abs(pA.y - pB.y))
                    {
                        int x0 = Mathf.Min(pA.x, pB.x);
                        int x1 = Mathf.Max(pA.x, pB.x);
                        FillRect(x0, pA.y - 1, x1 - x0 + 1, 3, ColCorridor);
                    }
                    else
                    {
                        int y0 = Mathf.Min(pA.y, pB.y);
                        int y1 = Mathf.Max(pA.y, pB.y);
                        FillRect(pA.x - 1, y0, 3, y1 - y0 + 1, ColCorridor);
                    }
                }
            }

            // 2. Draw beveled 14x10 pixel room boxes
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomController r = rooms[i];
                if (r == null || !_visibleCoords.Contains(r.GridCoord)) continue;

                Vector2Int center = CoordToPixel(r.GridCoord);
                int rx = center.x - RoomW / 2;
                int ry = center.y - RoomH / 2;

                bool isCurrent = r == gen.CurrentRoom;
                bool isLockedCombat = r.IsDoorsLocked || (r.IsVisited && !r.IsCleared && (r.Type == RoomType.Combat || r.Type == RoomType.Exit));

                if (r.IsVisited)
                {
                    // Dark 1px outer border (#222222)
                    DrawRectOutline(rx, ry, RoomW, RoomH, ColBorder);

                    // Fill interior
                    Color32 fillCol = isLockedCombat
                        ? new Color32(82, 34, 46, 255)
                        : ColCleared;
                    FillRect(rx + 1, ry + 1, RoomW - 2, RoomH - 2, fillCol);

                    // Subtle top bevel highlight inside cleared rooms
                    if (!isLockedCombat)
                    {
                        FillRect(rx + 1, ry + RoomH - 2, RoomW - 2, 1, ColClearedHi);
                    }

                    // Special rim for locked combat or current room
                    if (isLockedCombat)
                    {
                        DrawRectOutline(rx, ry, RoomW, RoomH, pulseHigh ? ColLockedRimA : ColLockedRimB);
                    }
                    else if (isCurrent)
                    {
                        DrawRectOutline(rx, ry, RoomW, RoomH, pulseHigh ? ColCurrentRimA : ColCurrentRimB);
                    }

                    // Draw 5x5 glyph or pulsing player dot
                    if (isCurrent)
                    {
                        // Draw room glyph slightly dimmer if special, then bright 3x3 pulsing player dot
                        DrawRoomGlyph(r.Type, center.x, center.y);
                        Color32 dotCol = pulseHigh ? ColPlayerDotA : ColPlayerDotB;
                        FillRect(center.x - 1, center.y - 1, 3, 3, dotCol);
                    }
                    else
                    {
                        DrawRoomGlyph(r.Type, center.x, center.y);
                    }
                }
                else
                {
                    // Unexplored adjacent room: dark hollow outline #485470 with dim '?'
                    FillRect(rx + 1, ry + 1, RoomW - 2, RoomH - 2, ColUnexploredBg);
                    DrawRectOutline(rx, ry, RoomW, RoomH, ColUnexploredRim);
                    DrawGlyph5x5(GlyphQuestion, center.x, center.y, ColGlyphDim);
                }
            }

            _mapTex.SetPixels32(_pixels);
            _mapTex.Apply(false);
        }

        private void DrawRoomGlyph(RoomType type, int cx, int cy)
        {
            switch (type)
            {
                case RoomType.Treasure:
                    DrawGlyph5x5(GlyphChest, cx, cy, ColGlyphGold);
                    break;
                case RoomType.Shrine:
                    DrawGlyph5x5(GlyphAnvil, cx, cy, ColGlyphCyan);
                    break;
                case RoomType.Event:
                    DrawGlyph5x5(GlyphQuestion, cx, cy, ColGlyphAmber);
                    break;
                case RoomType.Exit:
                    DrawGlyph5x5(GlyphSkull, cx, cy, ColGlyphCrimson);
                    break;
                case RoomType.Start:
                    DrawGlyph5x5(GlyphEmber, cx, cy, ColGlyphEmber);
                    break;
            }
        }

        private void DrawGlyph5x5(byte[] rows, int cx, int cy, Color32 color)
        {
            int startX = cx - 2;
            int topY = cy + 2;
            for (int r = 0; r < 5; r++)
            {
                byte bits = rows[r];
                int py = topY - r;
                for (int c = 0; c < 5; c++)
                {
                    if ((bits & (1 << (4 - c))) != 0)
                    {
                        SetPx(startX + c, py, color);
                    }
                }
            }
        }

        private void FillRect(int x, int y, int w, int h, Color32 color)
        {
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(TexW, x + w);
            int y1 = Mathf.Min(TexH, y + h);
            for (int py = y0; py < y1; py++)
            {
                int rowOffset = py * TexW;
                for (int px = x0; px < x1; px++)
                {
                    _pixels[rowOffset + px] = color;
                }
            }
        }

        private void DrawRectOutline(int x, int y, int w, int h, Color32 color)
        {
            FillRect(x, y, w, 1, color);
            FillRect(x, y + h - 1, w, 1, color);
            FillRect(x, y, 1, h, color);
            FillRect(x + w - 1, y, 1, h, color);
        }

        private void SetPx(int x, int y, Color32 color)
        {
            if (x < 0 || x >= TexW || y < 0 || y >= TexH) return;
            _pixels[y * TexW + x] = color;
        }
    }
}
