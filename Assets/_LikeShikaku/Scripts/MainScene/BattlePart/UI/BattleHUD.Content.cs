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
        private void CreateChapterBar()
        {
            var bar = Image("Chapter", m_safe, new Color32(34, 46, 42, 245));
            Anchor(bar.rectTransform, new Vector2(0, 1), Vector2.one);
            bar.rectTransform.offsetMin = new Vector2(12, -76);
            bar.rectTransform.offsetMax = new Vector2(-12, -8);
            m_campaignCaption = Label(bar.transform, "", 24);
            Full(m_campaignCaption.rectTransform);
            m_campaignCaption.rectTransform.offsetMin = new Vector2(16, 18);
            m_campaignCaption.alignment = TextAnchor.MiddleLeft;
            m_campaignCaption.color = new Color32(239, 218, 168, 255);
            var track = Image("ProgressTrack", bar.transform, new Color32(74, 82, 68, 255));
            Anchor(track.rectTransform, Vector2.zero, new Vector2(1, 0));
            track.rectTransform.offsetMin = new Vector2(16, 9);
            track.rectTransform.offsetMax = new Vector2(-16, 15);
            m_progressFill = Image("Progress", track.transform, new Color32(218, 172, 76, 255));
            Full(m_progressFill.rectTransform);
            m_progressFill.raycastTarget = track.raycastTarget = bar.raycastTarget = false;
        }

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
            ClearOverlay(ref m_picker);
            var background = Image("LevelPicker", m_safe, new Color32(235, 220, 185, 255));
            Full(background.rectTransform);
            m_picker = background.gameObject;
            var close = Button(background.transform, "返回布阵", () => ClosePicker(true));
            Anchor((RectTransform)close.transform, Vector2.zero, new Vector2(1, 0));
            ((RectTransform)close.transform).offsetMin = new Vector2(22, 12);
            ((RectTransform)close.transform).offsetMax = new Vector2(-22, 70);
            var viewport = Rect("Viewport", background.transform);
            Full(viewport);
            viewport.offsetMin = new Vector2(0, 82);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 24, 24);
            layout.spacing = 16;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var title = Label(content, "征途 · " + ShikakuCampaign.Chapter(m_pickerChapter * 10), 34);
            title.alignment = TextAnchor.MiddleCenter;
            Height(title.gameObject, 65);
            Label(content, CampaignSummary() + "\n完成前一关解锁下一关。零失误且不使用提示可获三星。", 23);
            var chapter = Rect("Chapters", content);
            var chapterLayout = chapter.gameObject.AddComponent<HorizontalLayoutGroup>();
            chapterLayout.childControlWidth = chapterLayout.childControlHeight = true;
            chapterLayout.childForceExpandWidth = true;
            chapterLayout.childForceExpandHeight = true;
            chapterLayout.spacing = 10;
            Height(chapter.gameObject, 58);
            Button(chapter, "上一章", () =>
            {
                m_pickerChapter--;
                BuildPicker();
            }).interactable = m_pickerChapter > 0;
            Button(chapter, "下一章", () =>
            {
                m_pickerChapter++;
                BuildPicker();
            }).interactable = (m_pickerChapter + 1) * 10 < m_mode.Campaign.Count;
            for (int row = 0; row < 5; row++)
            {
                var line = Rect("LevelRow", content);
                var horizontal = line.gameObject.AddComponent<HorizontalLayoutGroup>();
                horizontal.childControlWidth = horizontal.childControlHeight = true;
                horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = true;
                horizontal.spacing = 12;
                Height(line.gameObject, 92);
                for (int column = 0; column < 2; column++)
                {
                    int index = m_pickerChapter * 10 + row * 2 + column;
                    if (index >= m_mode.Campaign.Count)
                    {
                        continue;
                    }

                    int stars = m_mode.BattleManager.CampaignProgress.Stars(m_mode.Campaign[index].id);
                    bool unlocked = m_mode.IsUnlocked(index);
                    string label = "第 " + (index + 1) + " 关\n" + (unlocked ? StarText(stars) : "待解锁");
                    var button = Button(line, label, () =>
                    {
                        ClosePicker(false);
                        m_mode.StartLevel(index);
                    });
                    button.interactable = unlocked;
                }
            }

            var space = Rect("Space", content).gameObject.AddComponent<LayoutElement>();
            space.flexibleHeight = 1;
        }

        public void ShowSettings()
        {
            ClearOverlay(ref m_settingsOverlay);
            var content = CreateMenu("Settings", "行军设置", "设置会自动保存到本机。", null, out m_settingsOverlay);
            MenuButton(content, "音效：" + (GamePreferences.Sound ? "开" : "关"), () =>
            {
                GamePreferences.SetSound(!GamePreferences.Sound);
                ShowSettings();
            });
            MenuButton(content, "音乐：" + (GamePreferences.Music ? "开" : "关"), () =>
            {
                GamePreferences.SetMusic(!GamePreferences.Music);
                ShowSettings();
            });
            MenuButton(content, "减少动画：" + (GamePreferences.ReducedMotion ? "开" : "关"), () =>
            {
                GamePreferences.SetReducedMotion(!GamePreferences.ReducedMotion);
                ShowSettings();
            });
            Label(content, "减少动画会关闭飞散粒子、旗帜摆动与弹跳，保留将令、兵种颜色和错误提示。\n\n进度仅保存在本机。每日推演按本机日期生成，与闯关分别存档。", 23);
            MenuButton(content, "返回", () => ClearOverlay(ref m_settingsOverlay));
        }

        private void ConfirmRestart()
        {
            if (m_confirmOverlay)
            {
                return;
            }

            bool resume = m_mode.BattleManager.ShikakuModel?.Status == E_ShikakuPlayStatus.Playing;
            m_mode.BattleManager.OpenMenu();
            var content = CreateMenu("Confirm", "重新布阵？", "本局布局、失误与提示记录会重置，已获得的通关星级会保留。", null, out m_confirmOverlay);
            MenuButton(content, "确认重来", () =>
            {
                ClearOverlay(ref m_confirmOverlay);
                m_mode.RestartLevel();
            });
            MenuButton(content, "继续当前布阵", () =>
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

        private void AddResultStars(Transform parent, int stars)
        {
            var text = Label(parent, StarText(stars), 52);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(172, 112, 23, 255);
            Height(text.gameObject, 76);
            text.gameObject.AddComponent<StarReveal>().Init(stars);
        }
    }

    public sealed class StarReveal : MonoBehaviour
    {
        private int m_stars;
        private float m_start;
        private Text m_text;
        public void Init(int stars)
        {
            m_stars = stars;
            m_start = Time.unscaledTime;
            m_text = GetComponent<Text>();
        }

        private void Update()
        {
            int count = GamePreferences.ReducedMotion ? m_stars : Mathf.Min(m_stars, (int)((Time.unscaledTime - m_start) / .22f));
            m_text.text = new string ('★', count) + new string ('☆', 3 - count);
        }
    }
}
