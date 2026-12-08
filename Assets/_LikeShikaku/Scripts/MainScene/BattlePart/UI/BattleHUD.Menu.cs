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
        private string m_helpRules;
        private bool m_showingHome;
        public void ShowHome()
        {
            if (m_mode == null)
            {
                return;
            }

            m_showingHome = true;
            m_presentedModel = null;
            m_chapter.gameObject.SetActive(false);
            m_battlePanel.gameObject.SetActive(false);
            m_mode.ReturnToCampaign();
            ClearOverlay(ref m_settingsOverlay);
            ClearOverlay(ref m_confirmOverlay);
            ClearOverlay(ref m_helpOverlay);
            ClearOverlay(ref m_pauseOverlay);
            ClearOverlay(ref m_resultOverlay);
            ClearOverlay(ref m_homeOverlay);
            m_mode.BattleManager.OpenMenu();
            var content = CreateMenu("Home", null, null, out m_homeOverlay);
            var model = m_mode.BattleManager.ShikakuModel;
            bool advance = model?.Status == E_ShikakuPlayStatus.Won && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count;
            bool hasProgress = model != null && (model.CoveredArea > 0 || model.Errors > 0 || m_mode.CurrentLevelIndex > 0);
            string action = model?.Status == E_ShikakuPlayStatus.Won && !advance ? "重新布阵" : hasProgress ? "继续布阵" : "开始布阵";
            var start = Wire(content, "Start", StartPlaying, action);
            Node<TextMeshProUGUI>(start.transform, "Subtitle").text = $"第 {m_mode.CurrentLevelIndex + (advance ? 2 : 1)} 关";
            var idleMotion = content.GetComponent<HomeIdleMotion>() ?? content.gameObject.AddComponent<HomeIdleMotion>();
            idleMotion.Play(Node<RectTransform>(content, "Background"), Node<RectTransform>(start.transform, "Arrow"), Node<RectTransform>(content, "Advisor"),
                Node<RectTransform>(content, "FormationMedallion"), Node<RectTransform>(content, "HeroUnit0"),
                Node<RectTransform>(content, "HeroUnit1"), Node<RectTransform>(content, "HeroUnit2"));
            var daily = Wire(content, "Daily", () => { if (!m_rewardPending) { m_mode.StartDailyChallenge(); } });
            daily.gameObject.SetActive(!m_mode.IsPlaytesting);
            m_homeDailyAttempts = Node<TextMeshProUGUI>(daily.transform, "Subtitle");
            Wire(content, "HelpButton", ShowHelp);
            Wire(content, "SettingsButton", ShowSettings);
            Wire(content, "SidebarButton", UISideBar.Show);
            BindHomeWallet(content);
            Node<TextMeshProUGUI>(content, "Playtest").gameObject.SetActive(m_mode.IsPlaytesting);
        }

        public void StartPlaying()
        {
            var model = m_mode.BattleManager.ShikakuModel;
            if (model == null || m_rewardPending)
            {
                return;
            }

            if (model.Status == E_ShikakuPlayStatus.Lost)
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
                if (!m_mode.TryActivateCampaign(StartPlaying))
                {
                    return;
                }
                HideHome();
                m_mode.BattleManager.EnterGameplay();
            }

            Refresh();
        }

        public void HideHome()
        {
            m_showingHome = false;
            m_chapter.gameObject.SetActive(true);
            m_battlePanel.gameObject.SetActive(true);
            ClearOverlay(ref m_settingsOverlay);
            ClearOverlay(ref m_homeOverlay);
            ClearOverlay(ref m_helpOverlay);
        }

        private string ReturnHomeCaption() => !m_mode.IsDailyChallenge && Wallet.CampaignChallengeActive
            ? "退出闯关 · 体力 -1"
            : "返回主界面";

        private void LeaveBattle()
        {
            m_mode.BattleManager.ExitCampaignChallenge();
            ShowHome();
        }

        private void RefreshMenus()
        {
            if (m_showingHome || m_mode == null || m_economyOverlay)
            {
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

            float hold = model.Status == E_ShikakuPlayStatus.Won ? .72f : .42f;
            bool ready = !finished || GamePreferences.ReducedMotion || Time.unscaledTime - m_finishTime >= hold;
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

                var content = CreateMenu("Result", heading, won ? "" : "整顿旗鼓，再试一次。", out m_resultOverlay);
                RefreshResultLabels(content, model, won);
                var resultPage = (RectTransform)content;
                var resultPanel = Node<RectTransform>(resultPage, "Parchment");
                resultPage.GetComponent<Image>().color = won ? new Color32(249, 224, 161, 255) : new Color32(19, 35, 31, 161);
                Node<Image>(resultPage, "Background").gameObject.SetActive(won);
                resultPanel.anchorMin = won ? new Vector2(.075f, .12f) : new Vector2(.10f, .375f);
                resultPanel.anchorMax = won ? new Vector2(.925f, .85f) : new Vector2(.90f, .625f);
                resultPanel.GetComponent<Image>().color = won ? new Color32(255, 244, 213, 0) : new Color32(253, 246, 231, 255);
                Node<Image>(resultPanel, "HeadingBand").color = won ? new Color32(248, 215, 134, 255) : new Color32(244, 219, 203, 255);
                var advisor = Node<Image>(content, "Advisor");
                advisor.gameObject.SetActive(won);
                advisor.sprite = m_mode.BattleSettings.advisorVictory;
                var advisorLayout = advisor.GetComponent<LayoutElement>();
                advisorLayout.minHeight = advisorLayout.preferredHeight = 360;
                var stars = Node<TextMeshProUGUI>(content, "Stars");
                stars.gameObject.SetActive(won);
                if (won)
                {
                    resultPage.GetComponent<MenuMotion>().Emphasize(advisor.rectTransform);
                    var reveal = stars.GetComponent<StarReveal>();
                    if (!reveal)
                    {
                        reveal = stars.gameObject.AddComponent<StarReveal>();
                    }
                    reveal.Init(model.Stars);
                }
                var milestone = Node<TextMeshProUGUI>(content, "Milestone");
                milestone.gameObject.SetActive(won && model.Level.id == "campaign-60" && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count);
                milestone.text = "六章会试已成，继续下一章。";
                var formation = Node<TextMeshProUGUI>(content, "ResultFormation");
                formation.gameObject.SetActive(won);
                formation.text = ShikakuNames.FormationIdea(model.Level.formation) + "\n" + ShikakuRules.FormationProgress(model.Level, model.Regions);
                bool hasNext = won && !m_mode.IsDailyChallenge && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count;
                Wire(content, "Next", m_mode.NextLevel).gameObject.SetActive(hasNext);
                var retry = Wire(content, "Retry", m_mode.RestartLevel);
                var home = Wire(content, "HomeButton", LeaveBattle, ReturnHomeCaption());
                SetResultAction(retry, !won, new Color32(143, 61, 43, 255));
                SetResultAction(home, won && !hasNext, new Color32(32, 82, 62, 255));
                retry.transform.SetAsLastSibling();
                if (!won || hasNext)
                {
                    home.transform.SetAsLastSibling();
                }
            }
            else if (!finished)
            {
                ClearOverlay(ref m_resultOverlay);
            }

            if (!finished && (!m_confirmOverlay || !m_resumeAfterConfirm)
                && model.Status == E_ShikakuPlayStatus.Paused && m_pauseOverlay == null)
            {
                string detail = model.Level.title + "\n" + ShikakuRules.FormationProgress(model.Level, model.Regions);
                var content = CreateMenu("Pause", null, detail, out m_pauseOverlay);
                Wire(content, "Resume", () => m_mode.BattleManager.EnterGameplay());
                Wire(content, "Retry", ConfirmRestart);
                Wire(content, "SettingsButton", ShowSettings);
                Wire(content, "HomeButton", LeaveBattle, ReturnHomeCaption());
            }
            else if (model.Status != E_ShikakuPlayStatus.Paused)
            {
                ClearOverlay(ref m_pauseOverlay);
            }
        }

        private void ShowHelp()
        {
            ClearOverlay(ref m_helpOverlay);
            var content = CreateMenu("Help", null, null, out m_helpOverlay);
            var detail = Node<TextMeshProUGUI>(content, "Detail");
            m_helpRules ??= detail.text;
            detail.text = m_showingHome ? CampaignSummary() + "\n\n" + m_helpRules : m_helpRules;
            Wire(content, "Back", () => ClearOverlay(ref m_helpOverlay));
        }

        private static void SetResultAction(Button button, bool primary, Color activeColor)
        {
            button.image.color = primary ? activeColor : new Color32(237, 224, 198, 255);
            button.GetComponentInChildren<TextMeshProUGUI>(true).color = primary
                ? new Color32(255, 248, 230, 255) : new Color32(27, 51, 42, 255);
        }

        private Transform CreateMenu(string name, string heading, string detail, out GameObject overlay)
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
            m_safe.SetAsFirstSibling();
            page.SetAsLastSibling();
            var panel = Node<RectTransform>(page, "Parchment");
            if (name == "Home")
            {
                MenuMotion.Play(page, panel, 16, 1, title.transform, Node<RectTransform>(page, "Advisor"),
                    Node<RectTransform>(page, "Start"), Node<RectTransform>(page, "Daily"));
            }
            else if (name == "Result")
            {
                MenuMotion.Play(page, panel, 28, .96f, title.transform, Node<RectTransform>(page, "Advisor"),
                    Node<RectTransform>(page, "Next"), Node<RectTransform>(page, "Retry"));
            }
            else
            {
                MenuMotion.Play(page, panel, 22, .96f, title.transform, Node<RectTransform>(page, "Detail"));
            }
            var scroll = panel.GetComponent<ScrollRect>();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
            return page;
        }

        private void ClearOverlay(ref GameObject overlay)
        {
            if (overlay)
            {
                var closing = overlay;
                closing.GetComponent<MenuMotion>().Exit(() => closing.SetActive(false));
            }
            overlay = null;
        }
    }
}
