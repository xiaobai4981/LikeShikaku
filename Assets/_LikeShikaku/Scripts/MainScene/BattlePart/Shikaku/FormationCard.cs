using MainScene.BattlePart.UI;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    // A whole region is drawn as one card. The grid keeps its original input colliders.
    internal sealed class FormationCard : MonoBehaviour
    {
        private SpriteRenderer m_edge;
        private SpriteRenderer m_face;
        private SpriteRenderer m_unit;
        private Color m_faceColor;
        private float m_age;

        public static FormationCard Create(Transform parent, Sprite shape, SpriteRenderer reference, bool preview)
        {
            var root = new GameObject(preview ? "FormationPreview" : "FormationCard");
            root.transform.SetParent(parent, false);
            var card = root.AddComponent<FormationCard>();
            int order = preview ? 6 : 1;
            card.m_edge = card.CreateLayer("Edge", reference, order, shape);
            card.m_face = card.CreateLayer("Face", reference, order + 1, shape);
            card.m_edge.drawMode = card.m_face.drawMode = SpriteDrawMode.Sliced;
            if (!preview)
            {
                card.m_unit = card.CreateLayer("Unit", reference, order + 2, null);
            }
            card.enabled = false;
            return card;
        }

        public void Place(Vector3 center, Vector2 size, float cellSize, Color color, Sprite unit, bool animate)
        {
            transform.localPosition = center;
            m_edge.size = m_face.size = size;
            m_edge.transform.localPosition = Vector3.down * (cellSize * .037f);
            m_edge.color = Color.Lerp(color, new Color(.12f, .2f, .16f), .45f);
            m_faceColor = Color.Lerp(color, new Color(1, .98f, .91f), .23f);
            m_unit.sprite = unit;
            m_unit.enabled = unit != null;
            if (unit)
            {
                float portraitSize = Mathf.Min(cellSize * 1.30f, Mathf.Min(size.x, size.y) * .73f);
                var bounds = unit.bounds.size;
                float scale = portraitSize / Mathf.Max(bounds.x, bounds.y);
                m_unit.transform.localScale = Vector3.one * scale;
                m_unit.transform.localPosition = new Vector3((size.x - bounds.x * scale) * .38f,
                    -(size.y - bounds.y * scale) * .42f, 0);
            }

            gameObject.SetActive(true);
            m_age = 0;
            enabled = animate && !GamePreferences.ReducedMotion;
            transform.localScale = enabled ? Vector3.one * .86f : Vector3.one;
            m_face.color = enabled ? Color.Lerp(m_faceColor, Color.white, .37f) : m_faceColor;
        }

        public void Preview(Vector3 center, Vector2 size, float cellSize, Color color)
        {
            transform.localPosition = center;
            m_edge.size = size;
            m_face.size = size - Vector2.one * (cellSize * .07f);
            m_edge.color = new Color(color.r, color.g, color.b, .78f);
            var fill = Color.Lerp(color, Color.white, .57f);
            fill.a = .73f;
            m_face.color = fill;
            gameObject.SetActive(true);
        }

        private SpriteRenderer CreateLayer(string label, SpriteRenderer reference, int order, Sprite sprite)
        {
            var layer = new GameObject(label);
            layer.transform.SetParent(transform, false);
            var renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = reference.sharedMaterial;
            renderer.sortingLayerID = reference.sortingLayerID;
            renderer.sortingOrder = reference.sortingOrder + order;
            renderer.sprite = sprite;
            return renderer;
        }

        private void Update()
        {
            m_age += Time.unscaledDeltaTime;
            if (m_age >= .23f || GamePreferences.ReducedMotion)
            {
                transform.localScale = Vector3.one;
                m_face.color = m_faceColor;
                enabled = false;
                return;
            }

            float scale = m_age < .14f
                ? Mathf.Lerp(.86f, 1.025f, 1 - Mathf.Pow(1 - m_age / .14f, 3))
                : Mathf.Lerp(1.025f, 1, (m_age - .14f) / .09f);
            transform.localScale = Vector3.one * scale;
            m_face.color = Color.Lerp(m_faceColor, Color.white, (1 - m_age / .23f) * .37f);
        }
    }
}
