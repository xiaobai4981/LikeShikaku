using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    // 参考工程的淡入淡出轮播，每页可使用图片或可编辑的 UI 组合。
    public sealed class GuideImagePlay : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private CanvasGroup[] m_pages = null;
        [SerializeField] private TextMeshProUGUI m_caption = null;
        [SerializeField] private string[] m_captions = null;
        [SerializeField, Min(.5f)] private float m_interval = 2.5f;
        [SerializeField, Min(0)] private float m_fadeDuration = .4f;

        private int m_index;
        private float m_elapsed;
        private bool m_fading;

        private void OnEnable()
        {
            m_index = 0;
            m_elapsed = 0;
            m_fading = false;
            if (m_pages == null || m_pages.Length == 0)
            {
                return;
            }
            for (int i = 0; i < m_pages.Length; i++)
            {
                if (m_pages[i])
                {
                    m_pages[i].alpha = i == 0 ? 1 : 0;
                    m_pages[i].gameObject.SetActive(i == 0);
                }
            }
            RefreshCaption();
        }

        private void Update()
        {
            if (m_pages == null || m_pages.Length < 2)
            {
                return;
            }
            m_elapsed += Time.unscaledDeltaTime;
            if (!m_fading)
            {
                if (m_elapsed >= Mathf.Max(.5f, m_interval))
                {
                    BeginNext();
                }
                return;
            }
            float t = GamePreferences.ReducedMotion || m_fadeDuration <= 0 ? 1 : Mathf.Clamp01(m_elapsed / m_fadeDuration);
            int previous = (m_index + m_pages.Length - 1) % m_pages.Length;
            if (m_pages[previous]) { m_pages[previous].alpha = 1 - t; }
            if (m_pages[m_index]) { m_pages[m_index].alpha = t; }
            if (t >= 1)
            {
                if (m_pages[previous]) { m_pages[previous].gameObject.SetActive(false); }
                m_fading = false;
                m_elapsed = 0;
                RefreshCaption();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!m_fading && m_pages != null && m_pages.Length > 1)
            {
                BeginNext();
            }
        }

        private void BeginNext()
        {
            m_index = (m_index + 1) % m_pages.Length;
            if (m_pages[m_index])
            {
                m_pages[m_index].gameObject.SetActive(true);
                m_pages[m_index].alpha = 0;
            }
            m_elapsed = 0;
            m_fading = true;
        }

        private void RefreshCaption()
        {
            if (m_caption)
            {
                string caption = m_captions != null && m_index < m_captions.Length ? m_captions[m_index] : "";
                m_caption.text = $"{m_index + 1}/{m_pages.Length}  {caption}";
            }
        }

    }
}
