using TMPro;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using MainScene.BattlePart.Shikaku;

namespace MainScene.BattlePart.UI
{
    /// <summary>战斗操作界面，通过 BattleManager 操作对局。</summary>
    public sealed partial class BattleHUD : MonoBehaviour
    {
        private MainSceneGameMode m_mode;
        private GameObject m_eventObject;
        private RectTransform m_safe;
        private RectTransform m_homeSafePanel;
        private RectTransform m_chapter;
        private RectTransform m_battlePanel;
        private TextMeshProUGUI m_title;
        private TextMeshProUGUI m_campaignCaption;
        private Image m_progressFill;
        private Color m_progressColor;
        private TextMeshProUGUI m_lesson;
        private TextMeshProUGUI m_message;
        private Button m_undo;
        private Button m_hint;
        private Button m_pause;
        private Button m_skip;
        private Rect m_lastSafe;
        private bool m_wasSelecting;
        private ShikakuModel m_presentedModel;
        public void Bind(MainSceneGameMode gameMode)
        {
            m_mode = gameMode;
            m_safe = Node<RectTransform>(transform, "SafeArea");
            m_homeSafePanel = Node<RectTransform>(Node<RectTransform>(transform, "Home"), "Parchment");
            m_chapter = Node<RectTransform>(m_safe, "Chapter");
            m_battlePanel = Node<RectTransform>(m_safe, "BattlePanel");
            m_title = Node<TextMeshProUGUI>(m_safe, "BattleTitle");
            m_lesson = Node<TextMeshProUGUI>(m_safe, "Lesson");
            m_message = Node<TextMeshProUGUI>(m_safe, "Message");
            m_campaignCaption = Node<TextMeshProUGUI>(m_safe, "CampaignCaption");
            m_progressFill = Node<Image>(m_safe, "Progress");
            m_progressColor = m_progressFill.color;
            m_undo = Wire(m_chapter, "Undo", () => m_mode.BattleManager.Undo());
            m_pause = Wire(m_chapter, "PauseButton", m_mode.TogglePause);
            m_hint = Wire(m_battlePanel, "Hint", HintOrOffer);
            m_skip = Wire(m_battlePanel, "Skip", () => m_mode.BattleManager.SkipTutorial());
            PrepareCombatLabels();
            if (!EventSystem.current)
            {
                m_eventObject = new GameObject("BattleEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                m_eventObject.transform.SetParent(transform, false);
                m_eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            m_mode.BattleManager.Changed += OnChanged;
            PrepareEconomyPanel();
            RefreshSafeArea();
            Refresh();
        }

        private void OnChanged(BattleChangedEvent value)
        {
            Refresh();
        }

        public void Refresh()
        {
            if (!m_mode || m_mode.BattleManager.ShikakuModel == null || !m_title)
            {
                return;
            }

            var model = m_mode.BattleManager.ShikakuModel;
            m_title.text = model.Level.title;
            m_campaignCaption.gameObject.SetActive(!m_mode.IsDailyChallenge);
            m_campaignCaption.text = ShikakuCampaign.Chapter(m_mode.CurrentLevelIndex);
            float progress = model.CoveredArea / (float)model.Level.AvailableArea;
            if (!m_showingHome && m_presentedModel == model && progress > m_targetProgress && !GamePreferences.ReducedMotion)
            {
                m_progressGlow = 1;
            }
            m_targetProgress = progress;
            if (!m_showingHome && model.Status == E_ShikakuPlayStatus.Playing && m_presentedModel != model)
            {
                m_presentedModel = model;
                m_visibleProgress = m_targetProgress;
                m_progressGlow = 0;
                m_progressFill.color = m_progressColor;
                MenuMotion.Play(m_chapter, m_chapter, -16, 1);
                MenuMotion.Play(m_battlePanel, m_battlePanel, 18, 1);
                m_mode.ShikakuController.PlayBoardEntrance();
            }
            RefreshCombatLabels(model);
            m_lesson.gameObject.SetActive(model.InLesson);
            m_lesson.text = model.InLesson ? "孔明：" + model.CurrentLesson.text : "";
            m_message.text = model.Status == E_ShikakuPlayStatus.Won ? $"布阵成功！本关 {model.Stars} 星。" : model.Status == E_ShikakuPlayStatus.Lost ? "军令用尽，可以重新布阵。" : model.Status == E_ShikakuPlayStatus.Paused ? "已暂停，点击继续布阵。" : model.LastMessage;
            if (!string.IsNullOrEmpty(m_mode.BattleManager.Progress.LastWarning))
            {
                m_message.text += "\n" + m_mode.BattleManager.Progress.LastWarning;
            }

            bool playable = model.Status == E_ShikakuPlayStatus.Playing;
            m_undo.interactable = model.CanUndo;
            m_hint.interactable = playable;
            m_pause.interactable = (playable || model.Status == E_ShikakuPlayStatus.Paused);
            m_skip.gameObject.SetActive(model.InLesson && playable);
            RefreshMenus();
        }

        private void Update()
        {
            if (!m_mode || !m_safe)
            {
                return;
            }

            if (m_lastSafe != Screen.safeArea)
            {
                RefreshSafeArea();
            }

            UpdatePresentation();
            if (m_showingHome || m_staminaAd)
            {
                RefreshStaminaCountdown();
            }
            if ((m_showingHome || (m_economyOverlay && m_economyDailyAttempts.isActiveAndEnabled)) && m_dailyAttemptsDate != DateTime.Today)
            {
                RefreshDailyAttempts();
            }
            var model = m_mode.BattleManager?.ShikakuModel;
            if (model == null)
            {
                return;
            }

            if (model.IsSelecting)
            {
                var rect = ShikakuRect.Between(new GridCell(model.StartCell.x, model.StartCell.y), new GridCell(model.EndCell.x, model.EndCell.y));
                string info = $"试划 {rect.Height} 行 × {rect.Width} 列，共 {rect.Area} 格。";
                m_message.text = info;
                m_wasSelecting = true;
            }
            else if (m_wasSelecting)
            {
                m_wasSelecting = false;
                Refresh();
            }
        }

        private void RefreshSafeArea()
        {
            m_lastSafe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            var min = new Vector2(m_lastSafe.xMin / Screen.width, m_lastSafe.yMin / Screen.height);
            var max = new Vector2(m_lastSafe.xMax / Screen.width, m_lastSafe.yMax / Screen.height);
            m_safe.anchorMin = min;
            m_safe.anchorMax = max;
            PlaceHudRect(m_homeSafePanel, min.x, min.y, max.x, max.y);
            FitCombatRow(m_combatProgressRow);
            FitCombatRow(m_combatWalletRow);
        }

        public void Unbind()
        {
            if (m_mode && m_mode.BattleManager != null)
            {
                m_mode.BattleManager.Changed -= OnChanged;
            }
            if (MainGameInstance.Instance && MainGameInstance.Instance.Economy != null)
            {
                Wallet.Changed -= RefreshWallet;
            }

            if (m_eventObject)
            {
                m_eventObject.SetActive(false);
                Destroy(m_eventObject);
                m_eventObject = null;
            }

            m_mode = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private static T Node<T>(Transform parent, string key) where T : Component
        {
            foreach (var component in parent.GetComponentsInChildren<T>(true))
            {
                if (component.name == key)
                {
                    return component;
                }
            }
            throw new InvalidOperationException($"UI Prefab 缺少节点 {key}（{typeof(T).Name}）");
        }

        private Button Wire(Transform parent, string key, UnityEngine.Events.UnityAction action, string caption = null)
        {
            var button = Node<Button>(parent, key);
            Wire(button, action, caption);
            return button;
        }

        private void Wire(Button button, UnityEngine.Events.UnityAction action, string caption = null)
        {
            if (!button.GetComponent<ButtonMotion>())
            {
                button.gameObject.AddComponent<ButtonMotion>();
            }
            if (caption != null)
            {
                button.GetComponentInChildren<TextMeshProUGUI>(true).text = caption;
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                m_mode?.Audio?.Play(E_GameSound.Click);
                action();
            });
        }
    }
}
