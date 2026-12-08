using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private TextMeshProUGUI m_homeCoins;
        private TextMeshProUGUI m_homeStamina;
        private TextMeshProUGUI m_homeStaminaCountdown;
        private TextMeshProUGUI m_homeDailyAttempts;
        private DateTime m_dailyAttemptsDate;

        private void BindHomeWallet(Transform home)
        {
            if (!m_homeCoins)
            {
                var help = Node<Button>(home, "HelpButton");
                var sidebar = Node<Button>(home, "SidebarButton");
                var coinAd = Instantiate(help, help.transform.parent, false);
                coinAd.name = "CoinAd";
                Wire(coinAd, OfferCoins, "广告金币");

                m_homeCoins = AddBalanceButton(help, "CoinBalance", .035f, .405f, HudIcon.Coin, HudIcon.Gold, OfferCoins);
                m_homeStamina = AddBalanceButton(help, "StaminaBalance", .421f, .789f, HudIcon.Stamina, HudIcon.Jade, () => OfferStamina());
                m_homeStaminaCountdown = Instantiate(m_homeStamina, m_homeStamina.transform.parent, false);
                m_homeStaminaCountdown.name = "StaminaCountdown";
                m_homeStaminaCountdown.color = new Color32(173, 230, 186, 255);
                m_homeStaminaCountdown.fontSizeMin = 24;
                m_homeStaminaCountdown.fontSizeMax = 32;
                PlaceHudRect(m_homeStaminaCountdown.rectTransform, .25f, .12f, .79f, .48f);

                StyleHomeUtility(help, .04f, .337f, HudIcon.Guide, new Color32(207, 183, 126, 255));
                StyleHomeUtility(coinAd, .352f, .649f, HudIcon.Video, HudIcon.Gold);
                StyleHomeUtility(sidebar, .664f, .961f, HudIcon.Gift, new Color32(213, 131, 91, 255));

                Node<TextMeshProUGUI>(home, "Summary").gameObject.SetActive(false);
                Node<Image>(home, "ProgressPlaque").gameObject.SetActive(false);
            }

            RefreshWallet();
        }

        private TextMeshProUGUI AddBalanceButton(Button template, string name, float left, float right, string[] icon,
            Color32 accent, UnityEngine.Events.UnityAction click)
        {
            var button = Instantiate(template, template.transform.parent, false);
            button.name = name;
            var rect = (RectTransform)button.transform;
            PlaceHudRect(rect, left, .842f, right, .926f);
            button.image.color = new Color32(40, 73, 59, 255);
            Wire(button, click);
            AddHomeIcon(rect, "ResourceIcon", icon, accent, .035f, .235f);
            AddHomeIcon(rect, "AddIcon", HudIcon.Plus, accent, .795f, .965f);

            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            PlaceHudRect(label.rectTransform, .25f, .03f, .79f, .97f);
            label.color = new Color32(255, 248, 222, 255);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 27;
            label.fontSizeMax = 43;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private static void StyleHomeUtility(Button button, float left, float right, string[] icon, Color32 accent)
        {
            var rect = (RectTransform)button.transform;
            PlaceHudRect(rect, left, .065f, right, .149f);
            AddHomeIcon(rect, "ActionIcon", icon, accent, .055f, .29f);

            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            PlaceHudRect(label.rectTransform, .31f, .05f, .94f, .95f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 26;
            label.fontSizeMax = 39;
        }

        private static void AddHomeIcon(RectTransform parent, string name, string[] pixels, Color32 accent, float left, float right)
        {
            var icon = AddHudIcon(parent, name, pixels, accent);
            PlaceHudRect(icon.rectTransform, left, .18f, right, .82f);
        }

        private void RefreshWallet()
        {
            if (m_homeCoins)
            {
                m_homeCoins.text = CoinBalance();
                m_homeStamina.text = StaminaBalance();
            }
            if (m_combatCoins)
            {
                m_combatCoins.text = CoinBalance();
                m_combatStamina.text = StaminaBalance();
                FitCombatRow(m_combatWalletRow);
            }
            if (m_economyCoins)
            {
                m_economyCoins.text = CoinBalance();
                m_economyStamina.text = StaminaBalance();
            }
            RefreshStaminaOffer();
            RefreshStaminaCountdown(force: true);
            RefreshDailyAttempts();
        }

        private void RefreshDailyAttempts()
        {
            m_dailyAttemptsDate = DateTime.Today;
            int attempts = Wallet.DailyAttempts(m_dailyAttemptsDate);
            if (m_homeDailyAttempts)
            {
                m_homeDailyAttempts.text = $"今日剩余 {attempts} 次";
            }
            if (m_economyDailyAttempts)
            {
                m_economyDailyAttempts.text = $"挑战 {attempts}";
            }
        }
    }
}
