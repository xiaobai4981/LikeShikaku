using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    // 遮罩独立于面板，面板内的内容按阅读顺序出现。
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuMotion : MonoBehaviour
    {
        private const float ExitDuration = .18f;

        private CanvasGroup m_cover;
        private RectTransform m_panel;
        private RectTransform m_emphasis;
        private Vector3 m_emphasisScale;
        private CanvasGroup[] m_elements = Array.Empty<CanvasGroup>();
        private Vector2 m_position;
        private Vector3 m_scale;
        private float m_rise;
        private float m_startScale;
        private float m_time;
        private float m_duration;
        private float m_exitAlpha;
        private Action m_onExit;

        public static MenuMotion Play(RectTransform cover, RectTransform panel, float rise, float startScale,
            params Transform[] elements)
        {
            cover.gameObject.SetActive(true);
            var motion = cover.GetComponent<MenuMotion>();
            if (!motion)
            {
                motion = cover.gameObject.AddComponent<MenuMotion>();
            }

            motion.Enter(panel, rise, startScale, elements);
            return motion;
        }

        private void Enter(RectTransform panel, float rise, float startScale, Transform[] elements)
        {
            ResetVisuals();
            m_emphasis = null;
            m_cover = GetComponent<CanvasGroup>();
            m_panel = panel;
            if (panel)
            {
                m_position = panel.anchoredPosition;
                m_scale = panel.localScale;
            }

            m_rise = rise;
            m_startScale = startScale;
            m_elements = new CanvasGroup[elements.Length];
            for (int i = 0; i < elements.Length; i++)
            {
                var element = elements[i];
                if (element)
                {
                    m_elements[i] = element.GetComponent<CanvasGroup>() ?? element.gameObject.AddComponent<CanvasGroup>();
                }
            }

            m_time = 0;
            m_duration = elements.Length > 0 ? .24f + Mathf.Min(3, elements.Length - 1) * .035f : .24f;
            m_onExit = null;
            m_cover.interactable = true;
            m_cover.blocksRaycasts = true;
            enabled = !GamePreferences.ReducedMotion;
            if (enabled)
            {
                ApplyEntrance();
            }
        }

        public void Emphasize(RectTransform element)
        {
            if (!enabled)
            {
                return;
            }
            m_emphasis = element;
            m_emphasisScale = element.localScale;
            element.localScale = m_emphasisScale * .9f;
        }

        public void Exit(Action onExit)
        {
            m_onExit = onExit;
            m_cover.interactable = false;
            if (GamePreferences.ReducedMotion)
            {
                FinishExit();
                return;
            }

            m_exitAlpha = m_cover.alpha;
            m_time = 0;
            enabled = true;
        }

        private void Update()
        {
            m_time += Time.unscaledDeltaTime;
            bool reduced = GamePreferences.ReducedMotion;
            if (m_onExit != null)
            {
                float t = Mathf.Clamp01(m_time / ExitDuration);
                m_cover.alpha = m_exitAlpha * (1 - t * t);
                if (reduced || t >= 1)
                {
                    FinishExit();
                }
                return;
            }

            if (reduced || m_time >= m_duration)
            {
                ResetVisuals();
                enabled = false;
                return;
            }

            ApplyEntrance();
        }

        private void ApplyEntrance()
        {
            float t = Ease(m_time / .24f);
            if (m_panel)
            {
                m_cover.alpha = Ease(m_time / .17f);
                m_panel.anchoredPosition = m_position - Vector2.up * (m_rise * (1 - t));
                m_panel.localScale = m_scale * Mathf.Lerp(m_startScale, 1, t);
            }

            for (int i = 0; i < m_elements.Length; i++)
            {
                if (m_elements[i])
                {
                    float delay = .035f * Mathf.Min(3, m_elements.Length - 1) * i / Mathf.Max(1, m_elements.Length - 1);
                    m_elements[i].alpha = Ease((m_time - delay) / .22f);
                }
            }

            if (m_emphasis)
            {
                float age = m_time - .05f;
                float scale = age < .19f
                    ? Mathf.Lerp(.9f, 1.045f, Ease(age / .19f))
                    : Mathf.Lerp(1.045f, 1, Mathf.Clamp01((age - .19f) / .10f));
                m_emphasis.localScale = m_emphasisScale * scale;
            }
        }

        private void FinishExit()
        {
            var callback = m_onExit;
            m_onExit = null;
            enabled = false;
            callback();
        }

        private void ResetVisuals()
        {
            if (m_cover)
            {
                m_cover.alpha = 1;
            }
            if (m_panel)
            {
                m_panel.anchoredPosition = m_position;
                m_panel.localScale = m_scale;
            }
            if (m_emphasis)
            {
                m_emphasis.localScale = m_emphasisScale;
            }
            foreach (var element in m_elements)
            {
                if (element)
                {
                    element.alpha = 1;
                }
            }
        }

        private static float Ease(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
    }

    public sealed class ButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private bool m_pressed;
        private Button m_button;
        private Vector3 m_scale;
        private void Awake()
        {
            m_button = GetComponent<Button>();
            m_scale = transform.localScale;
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
            transform.localScale = m_scale;
        }

        private void Update()
        {
            float target = m_pressed && m_button.IsInteractable() && !GamePreferences.ReducedMotion ? .95f : 1;
            transform.localScale = GamePreferences.ReducedMotion ? m_scale
                : Vector3.Lerp(transform.localScale, m_scale * target, Mathf.Min(1, Time.unscaledDeltaTime * 24));
        }
    }
}
