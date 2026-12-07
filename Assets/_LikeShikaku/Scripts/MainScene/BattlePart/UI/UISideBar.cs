using System;
using System.Globalization;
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

        private const int RewardCoins = 500;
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
            MainGameInstance.Instance.SidebarChanged += Refresh;
            Refresh();
            var content = m_panel.Find("Viewport/Content");
            m_motion = MenuMotion.Play(GetRoot(), m_panel, 22, .97f, content.Find("HeadingBand"),
                content.Find("Guide"), m_reward.transform);
        }

        private bool ClaimedToday()
        {
            var stamp = MainGameInstance.Instance.LocalUserData.lastGetSideBarGiftTime;
            return DateTime.TryParseExact(stamp, "yyyy.MM.dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var previous) && previous.Date >= DateTime.Today;
        }

        private void Refresh()
        {
            bool claimed = ClaimedToday();
            m_caption.text = claimed ? "今日已领取" : MainGameInstance.Instance.IsSideBarEnter ? "领取奖励" : "去到侧边栏";
            m_reward.interactable = !claimed && !m_pending;
        }

        private void OnReward()
        {
            if (m_pending || ClaimedToday())
            {
                return;
            }
            var game = MainGameInstance.Instance;
            if (game.IsSideBarEnter)
            {
                var data = game.LocalUserData;
                data.coin = Math.Min(data.coin, long.MaxValue - RewardCoins) + RewardCoins;
                data.lastGetSideBarGiftTime = DateTime.Today.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
                game.AddUploadQueue(data);
                m_detail.text = "已领取 500 金币。";
                Refresh();
                return;
            }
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
