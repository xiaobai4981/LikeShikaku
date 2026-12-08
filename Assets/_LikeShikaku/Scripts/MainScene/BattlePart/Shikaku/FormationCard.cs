using MainScene.BattlePart.UI;
using UnityEngine;

namespace MainScene.BattlePart.Shikaku
{
    // A whole region is drawn as one card. The grid keeps its original input colliders.
    internal sealed class FormationCard : MonoBehaviour
    {
        private const float LandingTime = .13f;
        private const float SettleTime = .33f;
        private const float LandingHighlight = .37f;
        private const float IdlePeriod = 4.2f;
        private const float IdlePulseTime = 2.1f;
        private SpriteRenderer m_edge;
        private SpriteRenderer m_face;
        private SpriteRenderer m_unit;
        private Color m_faceColor;
        private Color m_edgeColor;
        private Vector3 m_center;
        private Vector2 m_size;
        private Vector2 m_landingInset;
        private float m_idlePhase;
        private float m_idleStart;
        private bool m_idleVisible;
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
            m_center = center;
            m_size = size;
            m_landingInset = Vector2.Min(size * new Vector2(.11f, .14f), cellSize * new Vector2(.19f, .22f));
            m_edge.size = m_face.size = size;
            m_edge.transform.localPosition = Vector3.down * (cellSize * .037f);
            m_edgeColor = Color.Lerp(color, new Color(.12f, .2f, .16f), .45f);
            m_edge.color = m_edgeColor;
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
            m_idlePhase = (center.x * .61f - center.y * .87f) / cellSize;
            m_idleStart = Time.unscaledTime + (enabled ? SettleTime + .18f : 0);
            m_idleVisible = false;
            ApplyLandingPose(enabled ? 1 : 0, enabled ? 1 : 0);
            m_face.color = enabled ? Color.Lerp(m_faceColor, Color.white, LandingHighlight) : m_faceColor;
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

        public void SyncIdleMotion(float time, bool play)
        {
            if (enabled)
            {
                return;
            }

            float pulse = 0;
            if (play && time >= m_idleStart)
            {
                float phase = Mathf.Repeat(time + m_idlePhase, IdlePeriod);
                if (phase < IdlePulseTime)
                {
                    float wave = Mathf.Sin(phase / IdlePulseTime * Mathf.PI);
                    pulse = wave * wave * Mathf.Clamp01((time - m_idleStart) / .35f);
                }
            }
            if (pulse == 0 && !m_idleVisible)
            {
                return;
            }

            m_idleVisible = pulse > 0;
            ApplyScale(m_landingInset.x * pulse * .17f, m_landingInset.y * pulse * .22f);
            m_face.color = Color.Lerp(m_faceColor, Color.white, pulse * .075f);
            m_edge.color = Color.Lerp(m_edgeColor, m_faceColor, pulse * .23f);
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

        private void ApplyLandingPose(float sideways, float vertical)
        {
            float insetX = m_landingInset.x * sideways;
            float insetY = m_landingInset.y * vertical;
            // 抬起时保留在自身格子内，避免盖住相邻军阵。
            transform.localPosition = m_center + Vector3.up * (insetY * .7f);
            ApplyScale(insetX, insetY);
        }

        private void ApplyScale(float insetX, float insetY)
        {
            transform.localScale = new Vector3(1 - 2 * insetX / m_size.x, 1 - 2 * insetY / m_size.y, 1);
        }

        private void Update()
        {
            m_age += Time.unscaledDeltaTime;
            if (m_age >= SettleTime || GamePreferences.ReducedMotion)
            {
                ApplyLandingPose(0, 0);
                m_face.color = m_faceColor;
                enabled = false;
                return;
            }

            if (m_age < LandingTime)
            {
                float remaining = 1 - m_age / LandingTime;
                ApplyLandingPose(remaining * remaining, remaining * remaining * remaining);
            }
            else
            {
                float progress = (m_age - LandingTime) / (SettleTime - LandingTime);
                float rebound = Mathf.Sin(progress * Mathf.PI) * (1 - progress) * .8f;
                ApplyLandingPose(rebound * .28f, rebound);
            }
            m_face.color = Color.Lerp(m_faceColor, Color.white, (1 - m_age / SettleTime) * LandingHighlight);
        }
    }
}
