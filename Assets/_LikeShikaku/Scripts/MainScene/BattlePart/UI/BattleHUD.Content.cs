using TMPro;
using System;
using MainScene.BattlePart.Shikaku;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private GameObject m_settingsOverlay;
        private GameObject m_confirmOverlay;
        private bool m_resumeAfterConfirm;
        private ShikakuModel m_finishModel;
        private float m_finishTime = -1;
        private float m_targetProgress;
        private float m_visibleProgress;
        private float m_progressGlow;
        private void UpdatePresentation()
        {
            bool reduced = GamePreferences.ReducedMotion;
            m_visibleProgress = reduced ? m_targetProgress : Mathf.MoveTowards(m_visibleProgress, m_targetProgress, Time.unscaledDeltaTime * 1.6f);
            if (m_progressFill)
            {
                m_progressFill.rectTransform.anchorMax = new Vector2(m_visibleProgress, 1);
                if (m_progressGlow > 0)
                {
                    m_progressGlow = reduced ? 0 : Mathf.MoveTowards(m_progressGlow, 0, Time.unscaledDeltaTime / .48f);
                    m_progressFill.color = Color.Lerp(m_progressColor, new Color32(244, 218, 146, 255), m_progressGlow * .72f);
                }
            }

            var model = m_mode.BattleManager?.ShikakuModel;
            if (model != null && !m_resultOverlay && (model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost))
            {
                RefreshMenus();
            }

            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (m_economyOverlay)
                {
                    CloseEconomy();
                }
                else if (m_confirmOverlay)
                {
                    CancelRestart();
                }
                else if (m_settingsOverlay)
                {
                    ClearOverlay(ref m_settingsOverlay);
                }
                else if (m_helpOverlay)
                {
                    ClearOverlay(ref m_helpOverlay);
                }
                else if (!m_showingHome && !m_resultOverlay && model?.Status is E_ShikakuPlayStatus.Playing or E_ShikakuPlayStatus.Paused)
                {
                    m_mode.TogglePause();
                }
            }
        }

        private string CampaignSummary()
        {
            int stars = 0;
            int cleared = 0;
            foreach (var level in m_mode.Campaign)
            {
                int value = m_mode.BattleManager.CampaignProgress.Stars(level.id);
                stars += value;
                if (value > 0)
                {
                    cleared++;
                }
            }

            string rank = cleared >= 60 ? "八阵军师" : cleared >= 40 ? "运筹帷幄" : cleared >= 20 ? "初掌军机" : "校场新秀";
            return $"{rank} · 通关 {cleared}/{m_mode.Campaign.Count} · 星章 {stars}/{m_mode.Campaign.Count * 3}";
        }

        public void ShowSettings()
        {
            if (m_settingsOverlay)
            {
                return;
            }

            var content = CreateMenu("Settings", null, null, out m_settingsOverlay);
            WireSetting(content, "Sound", "音效", () => GamePreferences.Sound, GamePreferences.SetSound);
            WireSetting(content, "Music", "音乐", () => GamePreferences.Music, GamePreferences.SetMusic);
            WireSetting(content, "Motion", "减少动画", () => GamePreferences.ReducedMotion, GamePreferences.SetReducedMotion);
            Wire(content, "Back", () => ClearOverlay(ref m_settingsOverlay));
        }

        private void WireSetting(Transform content, string key, string label, Func<bool> read, Action<bool> write)
        {
            var button = Node<Button>(content, key);
            var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            void RefreshValue()
            {
                bool on = read();
                text.text = label + (on ? "   开" : "   关");
                button.image.color = on ? new Color32(190, 221, 195, 255) : new Color32(238, 230, 212, 255);
            }

            Wire(button, () =>
            {
                write(!read());
                RefreshValue();
            });
            RefreshValue();
        }

        private void ConfirmRestart()
        {
            if (m_confirmOverlay)
            {
                return;
            }

            m_resumeAfterConfirm = m_mode.BattleManager.ShikakuModel?.Status == E_ShikakuPlayStatus.Playing;
            var content = CreateMenu("Confirm", null, null, out m_confirmOverlay);
            m_mode.BattleManager.OpenMenu();
            Wire(content, "Accept", () =>
            {
                ClearOverlay(ref m_confirmOverlay);
                m_mode.RestartLevel();
            });
            Wire(content, "Back", CancelRestart);
        }

        private void CancelRestart()
        {
            ClearOverlay(ref m_confirmOverlay);
            if (m_resumeAfterConfirm)
            {
                m_mode.BattleManager.EnterGameplay();
            }
        }

        internal static string StarText(int stars)
        {
            return new string ('★', stars) + new string ('☆', 3 - stars);
        }

    }

    public sealed class StarReveal : MonoBehaviour
    {
        private int m_stars;
        private float m_start;
        private TextMeshProUGUI m_text;
        private int m_visible;
        public void Init(int stars)
        {
            m_stars = stars;
            m_start = Time.unscaledTime;
            m_text = GetComponent<TextMeshProUGUI>();
            m_visible = -1;
            enabled = true;
            Update();
        }

        private void Update()
        {
            float age = Time.unscaledTime - m_start;
            bool reduced = GamePreferences.ReducedMotion;
            int count = reduced ? m_stars : Mathf.Min(m_stars, (int)(age / .18f));
            if (m_visible != count)
            {
                m_visible = count;
                m_text.text = BattleHUD.StarText(count);
            }

            float beat = count > 0 ? Mathf.Clamp01((age - count * .18f) / .16f) : 1;
            m_text.rectTransform.localScale = Vector3.one * (reduced ? 1 : 1 + Mathf.Sin(beat * Mathf.PI) * .10f);
            enabled = count < m_stars || (!reduced && beat < 1);
        }
    }
}
