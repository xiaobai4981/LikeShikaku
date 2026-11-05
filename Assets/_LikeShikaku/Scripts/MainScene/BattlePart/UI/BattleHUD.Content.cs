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
        private ShikakuModel m_finishModel;
        private float m_finishTime = -1;
        private float m_targetProgress;
        private float m_visibleProgress;
        private int m_pickerChapter;
        private void UpdatePresentation()
        {
            m_visibleProgress = GamePreferences.ReducedMotion ? m_targetProgress : Mathf.MoveTowards(m_visibleProgress, m_targetProgress, Time.unscaledDeltaTime * 1.6f);
            if (m_progressFill)
            {
                m_progressFill.rectTransform.anchorMax = new Vector2(m_visibleProgress, 1);
            }

            var model = m_mode.BattleManager?.ShikakuModel;
            if (model != null && !m_resultOverlay && (model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost))
            {
                RefreshMenus();
            }

            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (m_confirmOverlay)
                {
                    ClearOverlay(ref m_confirmOverlay);
                }
                else if (m_settingsOverlay)
                {
                    ClearOverlay(ref m_settingsOverlay);
                }
                else if (m_helpOverlay)
                {
                    ClearOverlay(ref m_helpOverlay);
                }
                else if (m_picker)
                {
                    ClosePicker(true);
                }
                else if (!m_showingHome && !m_resultOverlay)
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

        private void BuildPicker()
        {
            var page = Node<RectTransform>(m_safe, "LevelPicker");
            m_picker = page.gameObject;
            m_safe.SetAsLastSibling();
            page.SetAsLastSibling();
            m_picker.SetActive(true);
            Node<TextMeshProUGUI>(page, "PickerHeading").text = "征途 · " + ShikakuCampaign.Chapter(m_pickerChapter * 10);
            Node<TextMeshProUGUI>(page, "PickerSummary").text = CampaignSummary() + "\n完成前一关解锁下一关。";
            Wire(page, "Back", () => ClosePicker(true));
            Wire(page, "Previous", () => { m_pickerChapter--; BuildPicker(); }).interactable = m_pickerChapter > 0;
            Wire(page, "Following", () => { m_pickerChapter++; BuildPicker(); }).interactable = (m_pickerChapter + 1) * 10 < m_mode.Campaign.Count;
            var entries = Node<RectTransform>(page, "Entries");
            foreach (Transform child in entries)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            int first = m_pickerChapter * 10;
            for (int index = first; index < Mathf.Min(first + 10, m_mode.Campaign.Count); index++)
            {
                int levelIndex = index;
                int stars = m_mode.BattleManager.CampaignProgress.Stars(m_mode.Campaign[index].id);
                bool unlocked = m_mode.IsUnlocked(index);
                var entry = Instantiate(m_levelEntryPrefab, entries, false);
                Wire(entry, () =>
                {
                    ClosePicker(false);
                    m_mode.StartLevel(levelIndex);
                }, $"第 {index + 1} 关\n" + (unlocked ? StarText(stars) : "待解锁"));
                entry.interactable = unlocked;
            }
        }

        public void ShowSettings()
        {
            ClearOverlay(ref m_settingsOverlay);
            var content = CreateMenu("Settings", null, null, null, out m_settingsOverlay);
            Wire(content, "Sound", () =>
            {
                GamePreferences.SetSound(!GamePreferences.Sound);
                ShowSettings();
            }, "音效：" + (GamePreferences.Sound ? "开" : "关"));
            Wire(content, "Music", () =>
            {
                GamePreferences.SetMusic(!GamePreferences.Music);
                ShowSettings();
            }, "音乐：" + (GamePreferences.Music ? "开" : "关"));
            Wire(content, "Motion", () =>
            {
                GamePreferences.SetReducedMotion(!GamePreferences.ReducedMotion);
                ShowSettings();
            }, "减少动画：" + (GamePreferences.ReducedMotion ? "开" : "关"));
            Wire(content, "Back", () => ClearOverlay(ref m_settingsOverlay));
        }

        private void ConfirmRestart()
        {
            if (m_confirmOverlay)
            {
                return;
            }

            bool resume = m_mode.BattleManager.ShikakuModel?.Status == E_ShikakuPlayStatus.Playing;
            m_mode.BattleManager.OpenMenu();
            var content = CreateMenu("Confirm", null, null, null, out m_confirmOverlay);
            Wire(content, "Accept", () =>
            {
                ClearOverlay(ref m_confirmOverlay);
                m_mode.RestartLevel();
            });
            Wire(content, "Back", () =>
            {
                ClearOverlay(ref m_confirmOverlay);
                if (resume)
                {
                    m_mode.BattleManager.EnterGameplay();
                }
            });
        }

        private static string StarText(int stars)
        {
            return new string ('★', stars) + new string ('☆', 3 - stars);
        }

    }

    public sealed class StarReveal : MonoBehaviour
    {
        private int m_stars;
        private float m_start;
        private TextMeshProUGUI m_text;
        public void Init(int stars)
        {
            m_stars = stars;
            m_start = Time.unscaledTime;
            m_text = GetComponent<TextMeshProUGUI>();
        }

        private void Update()
        {
            int count = GamePreferences.ReducedMotion ? m_stars : Mathf.Min(m_stars, (int)((Time.unscaledTime - m_start) / .22f));
            m_text.text = new string ('★', count) + new string ('☆', 3 - count);
        }
    }
}
