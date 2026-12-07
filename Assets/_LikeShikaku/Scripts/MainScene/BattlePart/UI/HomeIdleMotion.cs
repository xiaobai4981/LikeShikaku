using UnityEngine;

namespace MainScene.BattlePart.UI
{
    internal sealed class HomeIdleMotion : MonoBehaviour
    {
        private RectTransform m_arrow;
        private RectTransform m_backdrop;
        private Vector2 m_backdropPosition;
        private Vector3 m_backdropScale;
        private Vector2 m_arrowOrigin;
        private RectTransform[] m_art;
        private Vector2[] m_artOrigins;
        private float m_age;

        public void Play(RectTransform backdrop, RectTransform arrow, params RectTransform[] art)
        {
            RestorePositions();
            m_backdrop = backdrop;
            m_backdropPosition = backdrop.anchoredPosition;
            m_backdropScale = backdrop.localScale;
            m_arrow = arrow;
            m_arrowOrigin = arrow.anchoredPosition;
            m_art = art;
            m_artOrigins = new Vector2[art.Length];
            for (int i = 0; i < art.Length; i++)
            {
                m_artOrigins[i] = art[i].anchoredPosition;
            }
        }

        private void Update()
        {
            if (m_art == null)
            {
                return;
            }
            if (GamePreferences.ReducedMotion)
            {
                RestorePositions();
                return;
            }

            m_age += Time.unscaledDeltaTime;
            float blend = Mathf.Clamp01(m_age / .35f);
            var size = m_backdrop.rect.size;
            var drift = new Vector2(Mathf.Sin(m_age * .43f) * size.x * .012f,
                Mathf.Sin(m_age * .31f) * size.y * .005f);
            m_backdrop.localScale = m_backdropScale * (1 + .034f * blend);
            m_backdrop.anchoredPosition = m_backdropPosition + drift * blend;
            for (int i = 0; i < m_art.Length; i++)
            {
                float lift = Mathf.Sin(m_age * 1.9f + i * .6f) * (i == 0 ? 9 : 5) * blend;
                m_art[i].anchoredPosition = m_artOrigins[i] + Vector2.up * lift;
            }

            float beat = (m_age - .65f) % 2.8f;
            float nudge = beat > 0 && beat < .46f ? Mathf.Sin(beat / .46f * Mathf.PI) * 14 : 0;
            m_arrow.anchoredPosition = m_arrowOrigin + Vector2.right * nudge;
        }

        private void OnDisable()
        {
            RestorePositions();
        }

        private void RestorePositions()
        {
            if (m_age == 0)
            {
                return;
            }
            m_age = 0;
            for (int i = 0; i < m_art.Length; i++)
            {
                m_art[i].anchoredPosition = m_artOrigins[i];
            }
            m_arrow.anchoredPosition = m_arrowOrigin;
            m_backdrop.anchoredPosition = m_backdropPosition;
            m_backdrop.localScale = m_backdropScale;
        }
    }
}
