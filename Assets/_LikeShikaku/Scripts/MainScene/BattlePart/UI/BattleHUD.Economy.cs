using System;
using MainScene.BattlePart.Shikaku;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainScene.BattlePart.UI
{
    public sealed partial class BattleHUD
    {
        private GameObject m_economyOverlay;
        private ShikakuModel m_economyPausedModel;
        private TextMeshProUGUI m_economyCoins;
        private TextMeshProUGUI m_economyStamina;
        private TextMeshProUGUI m_economyDailyAttempts;
        private TextMeshProUGUI m_economyStaminaCountdown;
        private HudIcon m_economyAcceptIcon;
        private Button m_staminaAd;
        private Button m_staminaContinue;
        private long? m_displayedStaminaSeconds;
        private bool m_rewardPending;
        private int m_hintExhaustedFrame = -1;

        private GameEconomy Wallet => MainGameInstance.Instance.Economy;

        private void PrepareEconomyPanel()
        {
            var template = Node<RectTransform>(transform, "Confirm");
            var page = Instantiate(template, transform, false);
            page.name = "Economy";
            var accept = Node<Button>(page, "Accept");
            var ad = Instantiate(accept, accept.transform.parent, false);
            ad.name = "WatchAd";
            ad.image.color = new Color32(38, 100, 76, 255);
            ad.transform.SetSiblingIndex(accept.transform.GetSiblingIndex() + 1);
            accept.image.color = new Color32(244, 219, 161, 255);
            accept.GetComponentInChildren<TextMeshProUGUI>(true).color = ChipText;
            m_economyAcceptIcon = AddButtonIcon(accept, HudIcon.Coin, HudIcon.Gold, 45);
            AddButtonIcon(ad, HudIcon.Video, HudIcon.Gold, 45);
            AddButtonIcon(Node<Button>(page, "Back"), HudIcon.Undo, HudIcon.Jade, 39);

            var detail = Node<TextMeshProUGUI>(page, "Detail");
            var balances = AddDetailChips(detail, "Balances");
            var plate = accept.image.sprite;
            m_economyCoins = AddChip(balances, "Coins", detail, plate, HudIcon.Coin, HudIcon.Gold, out _);
            m_economyStamina = AddChip(balances, "Stamina", detail, plate, HudIcon.Stamina, HudIcon.Jade, out _);
            m_economyDailyAttempts = AddChip(balances, "DailyAttempts", detail, plate, HudIcon.Flag, HudIcon.Jade, out _);
            m_economyStaminaCountdown = Instantiate(detail, detail.transform.parent, false);
            m_economyStaminaCountdown.name = "StaminaCountdown";
            m_economyStaminaCountdown.transform.SetSiblingIndex(detail.transform.GetSiblingIndex());
            m_economyStaminaCountdown.gameObject.SetActive(false);
            Wallet.Changed += RefreshWallet;
            RefreshWallet();
        }

        private Transform CreateEconomyMenu(string heading, bool showCoins, bool showStamina, float halfHeight, bool showDaily = false)
        {
            var panel = Node<RectTransform>(Node<RectTransform>(transform, "Economy"), "Parchment");
            panel.anchorMin = new Vector2(.075f, .5f - halfHeight);
            panel.anchorMax = new Vector2(.925f, .5f + halfHeight);
            m_economyCoins.transform.parent.gameObject.SetActive(showCoins);
            m_economyStamina.transform.parent.gameObject.SetActive(showStamina);
            m_economyDailyAttempts.transform.parent.gameObject.SetActive(showDaily);
            m_economyStaminaCountdown.gameObject.SetActive(false);
            var page = CreateMenu("Economy", heading, "", out m_economyOverlay);
            Node<Button>(page, "WatchAd").interactable = true;
            SetEconomyNotice(page, "");
            return page;
        }

        private string CoinBalance() => $"金币 {Wallet.Coins}";
        private string StaminaBalance() => $"体力 {Wallet.Stamina}/{Wallet.StaminaCapacity}";

        private void RefreshStaminaCountdown(bool force = false)
        {
            long? seconds = Wallet.SecondsUntilNextStamina;
            if (!force && seconds == m_displayedStaminaSeconds)
            {
                return;
            }

            m_displayedStaminaSeconds = seconds;
            string duration = seconds is long value ? $"{value / 60:00}:{value % 60:00}" : "";
            if (m_homeStaminaCountdown)
            {
                bool visible = seconds.HasValue;
                m_homeStaminaCountdown.gameObject.SetActive(visible);
                PlaceHudRect(m_homeStamina.rectTransform, .25f, visible ? .45f : .03f, .79f, visible ? .90f : .97f);
                if (visible)
                {
                    m_homeStaminaCountdown.text = $"+1 {duration}";
                }
            }
            if (m_staminaAd)
            {
                m_economyStaminaCountdown.gameObject.SetActive(seconds.HasValue);
                if (seconds.HasValue)
                {
                    m_economyStaminaCountdown.text = $"下次恢复 {duration}";
                }
            }
        }

        private static void SetEconomyNotice(Transform page, string notice)
        {
            var detail = Node<TextMeshProUGUI>(page, "Detail");
            detail.text = notice;
            detail.gameObject.SetActive(notice.Length > 0);
        }

        private void OfferCoins()
        {
            if (m_economyOverlay || m_rewardPending)
            {
                return;
            }

            var page = CreateEconomyMenu("领取金币", showCoins: true, showStamina: false, .148f);
            var ad = PrepareSingleReward(page, $"看广告 · 金币 +{GameEconomy.AdCoins}", () =>
            {
                Wallet.CreditCoins(GameEconomy.AdCoins);
                SetEconomyNotice(page, $"已获得 {GameEconomy.AdCoins} 金币");
            });
            ad.interactable = true;
        }

        private void HintOrOffer()
        {
            var model = m_mode.BattleManager.ShikakuModel;
            if (model == null || model.Status != E_ShikakuPlayStatus.Playing || m_economyOverlay)
            {
                return;
            }
            if (model.RemainingHints > 0)
            {
                m_mode.BattleManager.Hint();
                if (model.RemainingHints == 0)
                {
                    m_hintExhaustedFrame = Time.frameCount;
                }
                return;
            }
            // 同一帧重复送达的点击不能盖住刚显示的最后一次提示。
            if (m_hintExhaustedFrame == Time.frameCount || !model.CanAddHint)
            {
                return;
            }

            var page = CreateEconomyMenu("提示用完", showCoins: true, showStamina: true, .182f);
            m_economyPausedModel = model;
            m_mode.BattleManager.OpenMenu();
            var ad = Node<Button>(page, "WatchAd");
            var back = Wire(page, "Back", CloseEconomy, "返回");
            var coins = Wire(page, "Accept", () =>
            {
                if (m_rewardPending || !model.CanAddHint || !Wallet.TrySpendHintCoins())
                {
                    return;
                }
                model.AddHint();
                m_mode.BattleManager.Save();
                CloseEconomy();
            }, $"{GameEconomy.HintPrice} 金币 · 提示 +1");
            m_economyAcceptIcon.SetPixels(HudIcon.Coin, HudIcon.Gold);
            coins.gameObject.SetActive(true);
            coins.interactable = Wallet.Coins >= GameEconomy.HintPrice;
            Wire(ad, () => PlayShopAd(page, ad, back, coins, () =>
            {
                if (m_mode.BattleManager.ShikakuModel != model || !model.CanAddHint)
                {
                    return;
                }
                model.AddHint();
                m_mode.BattleManager.Save();
                CloseEconomy();
            }, () => Wallet.Coins >= GameEconomy.HintPrice), "看广告 · 提示 +1");
        }

        public void OfferDailyAttempt(Action retry)
        {
            if (m_economyOverlay || m_rewardPending)
            {
                return;
            }

            var page = CreateEconomyMenu("今日次数用完", showCoins: true, showStamina: false, .182f, showDaily: true);
            var back = Wire(page, "Back", CloseEconomy, "返回");
            var ad = Node<Button>(page, "WatchAd");
            bool CanBuy() => Wallet.Coins >= GameEconomy.DailyAttemptPrice || Wallet.DailyAttempts(DateTime.Today) > 0;
            void ContinueDaily()
            {
                CloseEconomy();
                retry();
            }
            var coins = Wire(page, "Accept", () =>
            {
                var date = DateTime.Today;
                if (!m_rewardPending && (Wallet.DailyAttempts(date) > 0 || Wallet.TryBuyDailyAttempt(date)))
                {
                    ContinueDaily();
                }
            }, $"{GameEconomy.DailyAttemptPrice} 金币 · 挑战 +1");
            m_economyAcceptIcon.SetPixels(HudIcon.Coin, HudIcon.Gold);
            coins.gameObject.SetActive(true);
            coins.interactable = CanBuy();
            Wire(ad, () => PlayShopAd(page, ad, back, coins, () =>
            {
                Wallet.CreditDailyAdAttempt(DateTime.Today);
                ContinueDaily();
            }, CanBuy), "看广告 · 挑战 +1");
        }

        public void OfferStamina(Action continueLevel = null)
        {
            if (m_economyOverlay || m_rewardPending)
            {
                return;
            }

            var page = CreateEconomyMenu(continueLevel == null ? "补充体力" : "体力用完",
                showCoins: false, showStamina: true, continueLevel == null ? .16f : .183f);
            void ContinueWithStamina()
            {
                if (m_rewardPending || Wallet.Stamina == 0)
                {
                    return;
                }
                CloseEconomy();
                continueLevel();
            }

            m_staminaAd = PrepareSingleReward(page, "看广告 · 体力 +1", () =>
            {
                bool awarded = Wallet.RestoreOneStamina();
                if (continueLevel != null)
                {
                    ContinueWithStamina();
                }
                else if (awarded && Wallet.Stamina < Wallet.StaminaCapacity)
                {
                    SetEconomyNotice(page, "已获得 1 点体力");
                }
            });
            if (continueLevel != null)
            {
                m_staminaContinue = Wire(page, "Accept", ContinueWithStamina, "继续闯关");
                m_economyAcceptIcon.SetPixels(HudIcon.Stamina, HudIcon.Jade);
            }
            RefreshStaminaOffer();
            RefreshStaminaCountdown(force: true);
        }

        private void RefreshStaminaOffer()
        {
            if (!m_staminaAd || !m_economyOverlay)
            {
                return;
            }
            bool full = Wallet.Stamina >= Wallet.StaminaCapacity;
            m_staminaAd.interactable = !m_rewardPending && !full;
            if (m_staminaContinue)
            {
                bool canContinue = Wallet.Stamina > 0;
                m_staminaContinue.gameObject.SetActive(canContinue);
                m_staminaContinue.interactable = !m_rewardPending;
                Node<TextMeshProUGUI>(m_economyOverlay.transform, "Heading").text = canContinue ? "体力已恢复" : "体力用完";
            }
            if (full)
            {
                SetEconomyNotice(m_economyOverlay.transform, "体力已满");
            }
        }

        private Button PrepareSingleReward(Transform page, string caption, Action reward)
        {
            Node<Button>(page, "Accept").gameObject.SetActive(false);
            var back = Wire(page, "Back", CloseEconomy, "返回");
            var ad = Node<Button>(page, "WatchAd");
            Wire(ad, () =>
            {
                if (ad.interactable)
                {
                    PlayShopAd(page, ad, back, null, reward);
                }
            }, caption);
            return ad;
        }

        private void PlayShopAd(Transform page, Button ad, Button back, Button coins, Action reward, Func<bool> canBuy = null)
        {
            if (m_rewardPending)
            {
                return;
            }
            ad.interactable = back.interactable = false;
            if (coins)
            {
                coins.interactable = false;
            }
            WatchReward(ended =>
            {
                if (!m_mode || !m_economyOverlay)
                {
                    return;
                }
                ad.interactable = back.interactable = true;
                if (coins)
                {
                    coins.interactable = canBuy();
                }
                if (ended)
                {
                    reward();
                }
                else
                {
                    SetEconomyNotice(page, "广告未完成，请重试。");
                }
                RefreshStaminaOffer();
            });
        }

        private void WatchReward(Action<bool> completed)
        {
            m_rewardPending = true;
            MainGameInstance.Instance.ShowRewarded(ended =>
            {
                m_rewardPending = false;
                completed(ended);
            });
        }

        private void CloseEconomy()
        {
            if (m_rewardPending)
            {
                return;
            }
            ClearOverlay(ref m_economyOverlay);
            m_staminaAd = null;
            m_staminaContinue = null;
            var model = m_economyPausedModel;
            m_economyPausedModel = null;
            if (model != null && model == m_mode.BattleManager.ShikakuModel)
            {
                m_mode.BattleManager.EnterGameplay();
            }
        }
    }
}
