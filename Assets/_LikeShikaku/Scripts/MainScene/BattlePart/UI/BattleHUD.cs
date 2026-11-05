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
        [SerializeField] private Button m_levelEntryPrefab;
        [SerializeField] private float m_titlePulse = .022f;
        private MainSceneGameMode m_mode;
        private GameObject m_canvasObject;
        private GameObject m_picker;
        private GameObject m_eventObject;
        private RectTransform m_safe;
        private RectTransform m_extraActions;
        private TextMeshProUGUI m_title;
        private TextMeshProUGUI m_campaignCaption;
        private Image m_progressFill;
        private TextMeshProUGUI m_status;
        private TextMeshProUGUI m_formation;
        private readonly TextMeshProUGUI[] m_armyLegend = new TextMeshProUGUI[4];
        private TextMeshProUGUI m_lesson;
        private TextMeshProUGUI m_message;
        private Button m_undo;
        private Button m_hint;
        private Button m_pause;
        private Button m_next;
        private Button m_skip;
        private Rect m_lastSafe;
        private bool m_pickerShouldResume;
        private bool m_wasSelecting;
        private readonly Color m_ink = new Color32(48, 41, 30, 255);
        public void Bind(MainSceneGameMode gameMode)
        {
            m_mode = gameMode;
            m_canvasObject = gameObject;
            m_safe = Node<RectTransform>(transform, "SafeArea");
            m_title = Node<TextMeshProUGUI>(m_safe, "BattleTitle");
            m_status = Node<TextMeshProUGUI>(m_safe, "Status");
            m_formation = Node<TextMeshProUGUI>(m_safe, "Formation");
            m_lesson = Node<TextMeshProUGUI>(m_safe, "Lesson");
            m_message = Node<TextMeshProUGUI>(m_safe, "Message");
            m_campaignCaption = Node<TextMeshProUGUI>(m_safe, "CampaignCaption");
            m_progressFill = Node<Image>(m_safe, "Progress");
            m_extraActions = Node<RectTransform>(m_safe, "TeachingActions");
            for (int i = 0; i < m_armyLegend.Length; i++)
            {
                m_armyLegend[i] = Node<TextMeshProUGUI>(m_safe, "Army" + i);
            }
            var actions = Node<RectTransform>(m_safe, "Actions");
            m_undo = Wire(actions, "Undo", () => m_mode.BattleManager.Undo());
            m_hint = Wire(actions, "Hint", () => m_mode.BattleManager.Hint());
            Wire(actions, "Retry", ConfirmRestart);
            m_pause = Wire(actions, "PauseButton", m_mode.TogglePause);
            Wire(actions, "Pick", OpenPicker);
            m_skip = Wire(m_extraActions, "Skip", () => m_mode.BattleManager.SkipTutorial());
            m_next = Wire(m_extraActions, "NextBattle", m_mode.NextLevel);
            if (!EventSystem.current)
            {
                m_eventObject = new GameObject("BattleEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                m_eventObject.transform.SetParent(transform, false);
                m_eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            m_mode.BattleManager.Changed += OnChanged;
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
            m_campaignCaption.text = m_mode.IsDailyChallenge ? "每日推演 · " + System.DateTime.Now.ToString("MM月dd日") : ShikakuCampaign.Chapter(m_mode.CurrentLevelIndex) + "  ·  " + (m_mode.CurrentLevelIndex + 1) + " / " + m_mode.Campaign.Count;
            m_targetProgress = model.CoveredArea / (float)model.Level.AvailableArea;
            for (int i = 0; i < m_armyLegend.Length; i++)
            {
                m_armyLegend[i].color = m_mode.BattleSettings.UnitColor((E_ArmyType)(i + 1));
            }

            m_formation.text = ShikakuNames.FormationIdea(model.Level.formation) + "\n" + ShikakuRules.FormationProgress(model.Level, model.Regions);
            m_status.text = $"部署 {model.CoveredArea}/{model.Level.AvailableArea} 格 · 将令 {model.Regions.Count}/{model.Level.clues.Count}" + (model.Level.maximumErrors > 0 ? $" · 容错 {Math.Max(0, model.Level.maximumErrors - model.Errors)}/{model.Level.maximumErrors}" : $" · 不限错 · 失误 {model.Errors}");
            m_lesson.gameObject.SetActive(model.InLesson);
            m_lesson.text = model.InLesson ? "孔明：" + model.CurrentLesson.text : "";
            m_message.text = model.Status == E_ShikakuPlayStatus.Won ? $"布阵成功！本关 {model.Stars} 星。" : model.Status == E_ShikakuPlayStatus.Lost ? "军令用尽，本局结束。可以重试或选关。" : model.Status == E_ShikakuPlayStatus.Paused ? "已暂停，点击继续布阵。" : model.LastMessage;
            if (!string.IsNullOrEmpty(m_mode.BattleManager.Progress.LastWarning))
            {
                m_message.text += "\n" + m_mode.BattleManager.Progress.LastWarning;
            }

            bool playable = model.Status == E_ShikakuPlayStatus.Playing && !m_picker;
            m_undo.interactable = model.CanUndo && !m_picker;
            m_hint.interactable = playable;
            m_pause.interactable = !m_picker && (playable || model.Status == E_ShikakuPlayStatus.Paused);
            m_pause.GetComponentInChildren<TextMeshProUGUI>().text = model.Status == E_ShikakuPlayStatus.Paused ? "继续" : "暂停";
            m_skip.gameObject.SetActive(model.InLesson && playable);
            m_next.gameObject.SetActive(!m_mode.IsDailyChallenge && model.Status == E_ShikakuPlayStatus.Won && m_mode.CurrentLevelIndex + 1 < m_mode.Campaign.Count);
            bool extraVisible = m_skip.gameObject.activeSelf || m_next.gameObject.activeSelf;
            m_extraActions.gameObject.SetActive(extraVisible);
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

            m_safe.anchorMin = new Vector2(m_lastSafe.xMin / Screen.width, m_lastSafe.yMin / Screen.height);
            m_safe.anchorMax = new Vector2(m_lastSafe.xMax / Screen.width, m_lastSafe.yMax / Screen.height);
        }

        public void OpenPicker()
        {
            if (m_picker || m_mode.BattleManager.ShikakuModel == null)
            {
                return;
            }

            m_pickerShouldResume = m_mode.BattleManager.ShikakuModel.Status == E_ShikakuPlayStatus.Playing;
            m_mode.BattleManager.OpenMenu();
            m_pickerChapter = Mathf.Clamp(m_mode.CurrentLevelIndex / 10, 0, (m_mode.Campaign.Count - 1) / 10);
            BuildPicker();
            Refresh();
        }

        private void ClosePicker(bool resume)
        {
            if (m_picker)
            {
                m_picker.SetActive(false);
                m_picker = null;
            }

            if (resume && m_pickerShouldResume)
            {
                m_mode.BattleManager.EnterGameplay();
            }

            Refresh();
        }

        public void Unbind()
        {
            if (m_mode && m_mode.BattleManager != null)
            {
                m_mode.BattleManager.Changed -= OnChanged;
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
