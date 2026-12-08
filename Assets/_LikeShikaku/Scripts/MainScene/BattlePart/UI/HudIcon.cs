using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudIcon : MaskableGraphic
    {
        public static readonly Color32 Gold = new Color32(237, 191, 99, 255);
        public static readonly Color32 Jade = new Color32(130, 215, 166, 255);
        public static readonly Color32 Amber = new Color32(232, 166, 91, 255);
        public static readonly Color32 Coral = new Color32(221, 116, 99, 255);

        public static readonly string[] Tile =
        {
            "............", ".##########.", ".#****++++#.", ".#*+++++++#.",
            ".#*+++++++#.", ".#*++++++o#.", ".#*++++++o#.", ".#*++++++o#.",
            ".#++++++oo#.", ".#ooooooo##.", ".##########.", "............"
        };

        public static readonly string[] Flag =
        {
            "..########..", "..#******##.", "..#**+++++#.", "..#*++++++#.",
            "..#*++++++#.", "..#++++++##.", "..#oooo###..", "..######....",
            "..##........", "..##........", "..##........", "..##........"
        };

        public static readonly string[] Shield =
        {
            "...######...", ".###****###.", ".#**++++++#.", ".#*++**+++#.",
            ".#*++**+++#.", ".#+++**++o#.", ".#++++++++#.", "..#+++++o#..",
            "..#++++oo#..", "...#+ooo#...", "....#oo#....", ".....##....."
        };

        public static readonly string[] Hint =
        {
            ".....##.....", "....#**#....", "....#**#....", "...#****#...",
            ".###**+*###.", "#*****+****#", "#****+*****#", ".###*+**###.",
            "...#****#...", "....#**#....", "....#**#....", ".....##....."
        };

        public static readonly string[] Bow =
        {
            "......##....", ".....#*+#...", "....##.*+#..", "...#.#..*+#.",
            "..#..#..*+#.", ".#...###o##.", ".#....##o##.", "..#..#.*+#..",
            "...#.#*+#...", "....##+#....", ".....##.....", "............"
        };

        public static readonly string[] Undo =
        {
            "............", "....##......", "...#*#......", "..#**#####..",
            ".#**+****+#.", "#+++++++*+o#", ".#++o####+o#", "..#+#....#o#",
            "...##....#+#", "........#*#.", ".......###..", "............"
        };

        public static readonly string[] Pause =
        {
            "............", "..####.####.", "..#**#.#**#.", "..#*+#.#*+#.",
            "..#*+#.#*+#.", "..#*+#.#*+#.", "..#++#.#++#.", "..#++#.#++#.",
            "..#oo#.#oo#.", "..#oo#.#oo#.", "..####.####.", "............"
        };

        public static readonly string[] Coin =
        {
            "...######...", "..#******#..", ".#**++++++#.", "#**++++++++#",
            "#*++####+++#", "#*++#..#+++#", "#+++####+++#", "#+++++++++o#",
            "#++++++++oo#", ".#++++++oo#.", "..#oooooo#..", "...######..."
        };

        public static readonly string[] Stamina =
        {
            "......####..", ".....#***#..", "....#***#...", "...#**+#....",
            "..#**+#.....", ".#**+#####..", "#**++++++#..", ".####++o#...",
            "....#+o#....", "...#+o#.....", "...#o#......", "...##......."
        };

        public static readonly string[] Video =
        {
            "............", "............", ".##########.", "#**********#",
            "#+++*++++++#", "#+++**+++++#", "#+++***++++#", "#+++**+++++#",
            "#ooo*oooooo#", ".##########.", "............", "............"
        };

        public static readonly string[] Gift =
        {
            "..###..###..", ".#**+##+**#.", ".#++o##o++#.", "..########..",
            ".#***++***#.", "#****++****#", "############", ".#+++**+++#.",
            ".#+++**+++#.", ".#+++**+++#.", ".#ooo++ooo#.", ".##########."
        };

        public static readonly string[] Guide =
        {
            "..####.####.", ".#****#***#.", "#*****#****#", "#**oo*#*oo*#",
            "#*****#****#", "#*ooo*#*ooo#", "#*****#****#", "#**oo*#*oo*#",
            "#*****#****#", "#***++#++**#", ".#####+####.", "............"
        };

        public static readonly string[] Plus =
        {
            "...######...", "..#******#..", ".#********#.", "#****##****#",
            "#****##****#", "#**######**#", "#**######**#", "#****##****#",
            "#****##****#", ".#********#.", "..#******#..", "...######..."
        };

        private string[] m_pixels;
        private Color32 m_accent;

        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        public void SetPixels(string[] pixels, Color32 accent)
        {
            if (m_pixels == pixels && m_accent.Equals(accent))
            {
                return;
            }
            m_pixels = pixels;
            m_accent = accent;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (m_pixels == null)
            {
                return;
            }

            var rect = GetPixelAdjustedRect();
            int rows = m_pixels.Length;
            int columns = m_pixels[0].Length;
            float scale = Mathf.Min(rect.width / columns, rect.height / rows);
            var origin = rect.center + new Vector2(-columns, rows) * (scale / 2);
            Color32 outline = new Color32(92, 64, 43, 255);
            Color32 light = Color.Lerp(m_accent, new Color32(255, 249, 218, 255), .52f);
            Color32 shade = Color.Lerp(m_accent, outline, .36f);

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    char pixel = m_pixels[row][col];
                    if (pixel == '.')
                    {
                        continue;
                    }

                    Color32 tint = pixel switch
                    {
                        '#' => outline,
                        '*' => light,
                        'o' => shade,
                        _ => m_accent
                    };
                    float x = origin.x + col * scale;
                    float y = origin.y - row * scale;
                    int start = mesh.currentVertCount;
                    mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(x + scale, y), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(x + scale, y - scale), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(x, y - scale), tint, Vector2.zero);
                    mesh.AddTriangle(start, start + 1, start + 2);
                    mesh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }
    }
}
