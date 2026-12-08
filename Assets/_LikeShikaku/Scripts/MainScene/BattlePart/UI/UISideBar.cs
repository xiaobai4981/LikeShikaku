using System;
using Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed class UISideBar : ScreenController
    {
        public sealed class ID : ScreenID<ID, UISideBar>
        {
            public override ScreenType GetScreenType() => ScreenType.Popup;
            public override ScreenLayer GetScreenLayer() => ScreenLayer.Overlay;
            public override string GetPrefabPath() => "Assets/_LikeShikaku/Content/MainScene/BattlePart/Prefabs/UISideBar.prefab";
        }

        private RectTransform m_panel;
        private Button m_reward;
        private TextMeshProUGUI m_caption;
        private TextMeshProUGUI m_detail;
        private MenuMotion m_motion;
        private bool m_pending;

        public static void Show()
        {
            if (!ID.IsOpen())
            {
                ID.QueueOpen();
            }
        }

        protected override void OnSetup()
        {
            var root = GetRoot();
            m_panel = (RectTransform)root.Find("Parchment");
            var content = m_panel.Find("Viewport/Content");
            m_reward = content.Find("Reward").GetComponent<Button>();
            m_caption = m_reward.GetComponentInChildren<TextMeshProUGUI>();
            m_detail = content.Find("Detail").GetComponent<TextMeshProUGUI>();
            SetButtonClickHandler(m_reward, OnReward);
            SetButtonClickHandler(content, "Back", Hide);
            foreach (var button in content.GetComponentsInChildren<Button>(true))
            {
                if (!button.GetComponent<ButtonMotion>())
                {
                    button.gameObject.AddComponent<ButtonMotion>();
                }
            }
        }

        public override void OnOpen(object data)
        {
            m_pending = false;
            MainGameInstance.Instance.SidebarChanged += Refresh;
            Refresh();
            var content = m_panel.Find("Viewport/Content");
            m_motion = MenuMotion.Play(GetRoot(), m_panel, 22, .97f, content.Find("HeadingBand"),
                content.Find("Guide"), m_reward.transform);
        }

        private bool ClaimedToday()
        {
            return MainGameInstance.Instance.Economy.SidebarClaimed(DateTime.Today);
        }

        private void Refresh()
        {
            bool claimed = ClaimedToday();
            m_caption.text = claimed ? "今日已领取" : "去到侧边栏";
            if (claimed)
            {
                m_detail.text = $"今日已领取 {GameEconomy.SidebarCoins} 金币。";
            }
            m_reward.interactable = !claimed && !m_pending;
        }

        private void OnReward()
        {
            if (m_pending || ClaimedToday())
            {
                return;
            }
            var game = MainGameInstance.Instance;
            m_pending = true;
            Refresh();
            var closeToken = CloseCancellationToken;
            game.NavigateToSideBar(success =>
            {
                if (!GetRoot() || closeToken.IsCancellationRequested)
                {
                    return;
                }
                m_pending = false;
                if (!success)
                {
                    m_detail.text = "当前环境无法打开抖音侧边栏，请在抖音内重试。";
                }
                Refresh();
            });
        }

        private void Hide()
        {
            m_motion.Exit(Close);
        }

        protected override void OnClose()
        {
            if (MainGameInstance.Instance)
            {
                MainGameInstance.Instance.SidebarChanged -= Refresh;
            }
        }
    }
}
