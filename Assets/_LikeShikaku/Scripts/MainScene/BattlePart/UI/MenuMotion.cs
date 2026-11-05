using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    // 仅修改表现 Transform，不修改布局尺寸或输入坐标。
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuMotion : MonoBehaviour
    {
        private CanvasGroup m_group;
        private float m_started;
        private RectTransform m_idleTitle;
        private float m_titlePulse;

        public void SetIdleTitle(RectTransform title, float pulse)
        {
            m_idleTitle = title;
            m_titlePulse = pulse;
        }

        private void OnEnable()
        {
            m_group = GetComponent<CanvasGroup>();
            if (!m_group)
            {
                m_group = gameObject.AddComponent<CanvasGroup>();
            }

            m_started = Time.unscaledTime;
            m_group.alpha = GamePreferences.ReducedMotion ? 1 : 0;
        }

        private void Update()
        {
            float t = GamePreferences.ReducedMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - m_started) / .26f);
            float ease = 1 - Mathf.Pow(1 - t, 3);
            m_group.alpha = ease;
            transform.localScale = Vector3.one * Mathf.Lerp(.94f, 1, ease);
            if (m_idleTitle)
            {
                float age = Time.unscaledTime - m_started;
                float pulse = GamePreferences.ReducedMotion ? 0 : Mathf.Sin(age * 2.4f) * m_titlePulse;
                m_idleTitle.localScale = Vector3.one * (1 + pulse);
            }
        }
    }

    public sealed class ButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private bool m_pressed;
        private Button m_button;
        private void Awake()
        {
            m_button = GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData data)
        {
            m_pressed = m_button && m_button.IsInteractable();
        }

        public void OnPointerUp(PointerEventData data)
        {
            m_pressed = false;
        }

        public void OnPointerExit(PointerEventData data)
        {
            m_pressed = false;
        }

        private void OnDisable()
        {
            m_pressed = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float target = m_pressed && !GamePreferences.ReducedMotion ? .96f : 1;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, Mathf.Min(1, Time.unscaledDeltaTime * 22));
        }
    }
}
