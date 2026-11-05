using TMPro;
using MainScene.BattlePart.Shikaku;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private GameObject m_homeOverlay;
        private GameObject m_pauseOverlay;
        private GameObject m_resultOverlay;
        private GameObject m_helpOverlay;
        private bool m_showingHome;
        public void ShowHome()
        {
            if (m_mode == null)
            {
                return;
            }

            m_showingHome = true;
            m_mode.ReturnToCampaign();
            ClearOverlay(ref m_settingsOverlay);
            ClearOverlay(ref m_confirmOverlay);
            ClosePicker(false);
            ClearOverlay(ref m_pauseOverlay);
            ClearOverlay(ref m_resultOverlay);
            ClearOverlay(ref m_homeOverlay);
            m_mode.BattleManager.OpenMenu();
            var content = CreateMenu("Home", null, null, m_mode.BattleSettings.advisorPortrait, out m_homeOverlay);
            var model = m_mode.BattleManager.ShikakuModel;
            string action = model != null && (model.CoveredArea > 0 || model.Errors > 0) ? "继续布阵" : "开始布阵";
            Wire(content, "Start", StartPlaying, action);
            Wire(content, "Select", () => { HideHome(); OpenPicker(); });
            Wire(content, "Daily", () => { HideHome(); m_mode.StartDailyChallenge(); })
                .gameObject.SetActive(!m_mode.IsPlaytesting);
            Wire(content, "HelpButton", ShowHelp);
            Wire(content, "SettingsButton", ShowSettings);
            Wire(content, "SidebarButton", UISideBar.Show);
            Node<TextMeshProUGUI>(content, "Summary").text = CampaignSummary();
            Node<TextMeshProUGUI>(content, "Playtest").gameObject.SetActive(m_mode.IsPlaytesting);
        }

        public void StartPlaying()
        {
            HideHome();
            var model = m_mode.BattleManager.ShikakuModel;
            if (model == null)
            {
                return;
            }

            if (m_mode.IsDailyChallenge)
            {
                m_mode.BattleManager.EnterGameplay();
            }
            else if (model.Status == E_ShikakuPlayStatus.Lost)
            {
                m_mode.RestartLevel();
            }
            else if (model.Status == E_ShikakuPlayStatus.Won && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count)
            {
                m_mode.NextLevel();
            }
            else if (model.Status == E_ShikakuPlayStatus.Won)
            {
                m_mode.RestartLevel();
            }
            else
            {
                m_mode.BattleManager.EnterGameplay();
            }

            Refresh();
        }

        private void HideHome()
        {
            m_showingHome = false;
            ClearOverlay(ref m_settingsOverlay);
            ClearOverlay(ref m_homeOverlay);
            ClearOverlay(ref m_helpOverlay);
        }

        private void RefreshMenus()
        {
            if (m_showingHome || m_mode == null)
            {
                return;
            }

            if (m_picker)
            {
                ClearOverlay(ref m_pauseOverlay);
                ClearOverlay(ref m_resultOverlay);
                return;
            }

            var model = m_mode.BattleManager.ShikakuModel;
            if (model == null)
            {
                return;
            }

            bool finished = model.Status == E_ShikakuPlayStatus.Won || model.Status == E_ShikakuPlayStatus.Lost;
            if (m_finishModel != model)
            {
                m_finishModel = model;
                m_finishTime = -1;
            }

            if (finished && m_finishTime < 0)
            {
                m_finishTime = Time.unscaledTime;
            }

            bool ready = !finished || GamePreferences.ReducedMotion || Time.unscaledTime - m_finishTime >= .85f;
            if (finished && ready && m_resultOverlay == null)
            {
                ClearOverlay(ref m_pauseOverlay);
                bool won = model.Status == E_ShikakuPlayStatus.Won;
                string heading = won ? (model.Level.formation == E_FormationTheme.操练 ? "操练完成" : model.Level.formation + "阵 · 阵成") : "军令用尽";
                if (won && m_mode.IsDailyChallenge)
                {
                    heading = "今日推演完成";
                }

                if (won && !m_mode.IsDailyChallenge && m_mode.CurrentLevelIndex + 1 == m_mode.Campaign.Count)
                {
                    heading = "八阵告捷";
                }

                string detail = won ? $"获得 {model.Stars} 星 · 失误 {model.Errors} 次 · 提示 {model.HintsUsed} 次" : "整顿旗鼓，再试一次。";
                var content = CreateMenu("Result", heading, detail, won ? m_mode.BattleSettings.advisorVictory : m_mode.BattleSettings.advisorPortrait, out m_resultOverlay);
                var stars = Node<TextMeshProUGUI>(content, "Stars");
                stars.gameObject.SetActive(won);
                if (won)
                {
                    var reveal = stars.GetComponent<StarReveal>();
                    if (!reveal)
                    {
                        reveal = stars.gameObject.AddComponent<StarReveal>();
                    }
                    reveal.Init(model.Stars);
                }
                Node<TextMeshProUGUI>(content, "Milestone").gameObject.SetActive(won && !m_mode.IsDailyChallenge && m_mode.CurrentLevelIndex == 59);
                var formation = Node<TextMeshProUGUI>(content, "ResultFormation");
                formation.gameObject.SetActive(won);
                formation.text = ShikakuNames.FormationIdea(model.Level.formation) + "\n" + ShikakuRules.FormationProgress(model.Level, model.Regions);
                Wire(content, "Next", () =>
                {
                    ClearOverlay(ref m_resultOverlay);
                    m_mode.NextLevel();
                }).gameObject.SetActive(won && !m_mode.IsDailyChallenge && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count);
                Wire(content, "Retry", () =>
                {
                    ClearOverlay(ref m_resultOverlay);
                    m_mode.RestartLevel();
                });
                Wire(content, "HomeButton", ShowHome);
            }
            else if (!finished)
            {
                ClearOverlay(ref m_resultOverlay);
            }

            if (!finished && !m_picker && model.Status == E_ShikakuPlayStatus.Paused && m_pauseOverlay == null)
            {
                var content = CreateMenu("Pause", null, model.Level.title, null, out m_pauseOverlay);
                Wire(content, "Resume", () => m_mode.BattleManager.EnterGameplay());
                Wire(content, "Retry", ConfirmRestart);
                Wire(content, "SettingsButton", ShowSettings);
                Wire(content, "HomeButton", ShowHome);
            }
            else if (model.Status != E_ShikakuPlayStatus.Paused || m_picker)
            {
                ClearOverlay(ref m_pauseOverlay);
            }
        }

        private void ShowHelp()
        {
            ClearOverlay(ref m_helpOverlay);
            var content = CreateMenu("Help", null, null, null, out m_helpOverlay);
            Wire(content, "Back", () => ClearOverlay(ref m_helpOverlay));
        }

        private Transform CreateMenu(string name, string heading, string detail, Sprite portrait, out GameObject overlay)
        {
            var page = Node<RectTransform>(transform, name);
            overlay = page.gameObject;
            var title = Node<TextMeshProUGUI>(page, "Heading");
            if (heading != null)
            {
                title.text = heading;
            }
            if (detail != null)
            {
                Node<TextMeshProUGUI>(page, "Detail").text = detail;
            }
            if (name == "Result")
            {
                Node<Image>(page, "Advisor").sprite = portrait;
            }
            if (name == "Home")
            {
                page.GetComponentInChildren<MenuMotion>(true).SetIdleTitle(title.rectTransform, m_titlePulse);
            }
            m_safe.SetAsFirstSibling();
            page.SetAsLastSibling();
            overlay.SetActive(true);
            return page;
        }

        private void ClearOverlay(ref GameObject overlay)
        {
            if (overlay)
            {
                overlay.SetActive(false);
            }
            overlay = null;
        }
    }
}
