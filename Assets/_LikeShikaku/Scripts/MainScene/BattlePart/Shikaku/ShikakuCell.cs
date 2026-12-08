using MainScene.BattlePart.Configs;
using TMPro;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    [RequireComponent(typeof(SpriteRenderer)), RequireComponent(typeof(BoxCollider2D))]
    public class ShikakuCell : MonoBehaviour
    {
        public int Row { get; private set; }
        public int Col { get; private set; }
        private SpriteRenderer m_original;
        private SpriteRenderer m_tile;
        private SpriteRenderer m_flag;
        private TMP_Text m_orderText;
        private TMP_Text m_targetText;
        private ArmyOrder m_order;
        private string m_orderPrefix;
        private Color m_normal;
        private int m_lastRevision = -1;

        public void Init(int row, int col, Color normalColor)
        {
            Row = row;
            Col = col;
            m_normal = normalColor;
            m_lastRevision = -1;
            if (!m_original)
            {
                m_original = GetComponent<SpriteRenderer>();
            }

            if (!m_tile)
            {
                m_tile = MakeSprite("Ground", 0);
                m_flag = MakeSprite("OrderFlag", 4);
                m_orderText = MakeText("Order", 10);
                m_targetText = MakeText("Teaching", 13);
            }

            m_original.enabled = false;
            m_tile.enabled = true;
            m_flag.enabled = false;
            m_flag.transform.localRotation = Quaternion.identity;
            m_flag.color = Color.white;
            m_targetText.enabled = false;
            m_orderText.text = m_targetText.text = "";
        }

        public void Configure(ShikakuLevelData data, BattleSettings settings, Vector2 size)
        {
            var collider = GetComponent<BoxCollider2D>();
            collider.offset = Vector2.zero;
            collider.size = size;
            size *= 1 - Mathf.Clamp(settings.CellGapPercent, 0, 40) / 100f;
            m_tile.sprite = settings.groundSprite ? settings.groundSprite : m_original.sprite;
            m_tile.color = m_normal;
            Fit(m_tile, size.x, size.y);
            if (settings.boardFont)
            {
                m_orderText.font = m_targetText.font = settings.boardFont;
            }

            m_orderText.alignment = TextAlignmentOptions.Center;
            m_orderText.rectTransform.sizeDelta = new Vector2(size.x * .98f, size.y * .58f);
            m_orderText.transform.localPosition = new Vector3(0, size.y * .20f, -.03f);
            m_orderText.fontStyle = FontStyles.Bold;
            m_orderText.fontSize = 32;
            m_orderText.fontSizeMin = 6;
            m_orderText.fontSizeMax = 32;
            m_orderText.margin = Vector4.zero;
            m_orderText.color = new Color32(22, 24, 28, 255);
            m_targetText.alignment = TextAlignmentOptions.BottomLeft;
            m_targetText.rectTransform.sizeDelta = new Vector2(size.x * .92f, size.y * .42f);
            m_targetText.transform.localPosition = new Vector3(0, -size.y * .25f, -.05f);
            m_targetText.color = new Color(1, .8f, .1f);
            m_order = data.ClueAt(new GridCell(Row, Col));
            if (m_order != null)
            {
                string unit = ShikakuNames.Unit(m_order.unit);
                if (!m_orderText.font || !m_orderText.font.HasCharacter(unit[0]))
                {
                    unit = Code(m_order.unit);
                }

                m_orderPrefix = unit + " ";
                m_orderText.text = m_orderPrefix + m_order.AreaLabel();
                m_flag.color = settings.UnitColor(m_order.unit);
                m_flag.sprite = settings.Flag(m_order.unit);
                m_flag.enabled = m_flag.sprite;
                Fit(m_flag, size.x * .34f, size.y * .49f);
                m_flag.transform.localPosition = new Vector3(-size.x * .32f, -size.y * .23f, -.02f);
            }
        }

        public void Sync(ShikakuModel model, float entrance, bool reducedMotion)
        {
            var cell = new GridCell(Row, Col);
            if (m_lastRevision != model.Revision)
            {
                m_lastRevision = model.Revision;
                bool deployed = model.RegionAt(cell) >= 0;
                m_tile.enabled = !deployed;
                if (m_order != null)
                {
                    m_flag.enabled = !deployed && m_flag.sprite;
                    m_orderText.text = m_orderPrefix + m_order.AreaLabel(deployed);
                }
            }

            var lesson = model.CurrentLesson;
            bool teaching = lesson != null && lesson.guide == E_TutorialGuide.None && lesson.hasTarget && lesson.target.Equals(cell);
            if (teaching != m_targetText.enabled)
            {
                m_targetText.enabled = teaching;
                m_targetText.text = teaching ? ">" : "";
            }

            float delay = .14f * (Row + Col) / Mathf.Max(1, model.RowCount + model.ColCount - 2);
            float time = Mathf.Clamp01((entrance - delay) / .22f);
            float opacity = Mathf.Lerp(.27f, 1, 1 - (1 - time) * (1 - time));
            if (m_tile.enabled && !Mathf.Approximately(m_tile.color.a, opacity))
            {
                m_tile.color = new Color(m_normal.r, m_normal.g, m_normal.b, opacity);
            }
            if (m_flag.enabled)
            {
                m_flag.transform.localRotation = Quaternion.Euler(0, 0, reducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * 2.2f + Row + Col) * 2);
                var color = m_flag.color;
                if (!Mathf.Approximately(color.a, opacity))
                {
                    color.a = opacity;
                    m_flag.color = color;
                }
            }
            if (m_order != null && !Mathf.Approximately(m_orderText.alpha, opacity))
            {
                m_orderText.alpha = opacity;
            }
            if (teaching)
            {
                m_targetText.alpha = opacity * (reducedMotion ? 1 : .65f + .35f * Mathf.Sin(Time.unscaledTime * 4));
            }
        }

        private SpriteRenderer MakeSprite(string name, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = m_original.sortingLayerID;
            renderer.sortingOrder = m_original.sortingOrder + order;
            renderer.sharedMaterial = m_original.sharedMaterial;
            return renderer;
        }

        private TMP_Text MakeText(string name, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            var text = obj.AddComponent<TextMeshPro>();
            text.fontSize = 5;
            text.enableAutoSizing = true;
            text.fontSizeMin = .5f;
            text.fontSizeMax = 8;
            text.color = new Color(.1f, .08f, .04f);
            text.richText = false;
            text.enableWordWrapping = false;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sortingLayerID = m_original.sortingLayerID;
            renderer.sortingOrder = m_original.sortingOrder + order;
            return text;
        }

        private static void Fit(SpriteRenderer renderer, float width, float height)
        {
            if (!renderer || !renderer.sprite)
            {
                return;
            }

            var b = renderer.sprite.bounds.size;
            float scale = Mathf.Min(width / Mathf.Max(.001f, b.x), height / Mathf.Max(.001f, b.y));
            renderer.transform.localScale = Vector3.one * scale;
        }

        private static string Code(E_ArmyType type)
        {
            switch (type)
            {
                case E_ArmyType.Infantry:
                    return "I";
                case E_ArmyType.Spearman:
                    return "S";
                case E_ArmyType.Archer:
                    return "A";
                default:
                    return "C";
            }
        }
    }
}
