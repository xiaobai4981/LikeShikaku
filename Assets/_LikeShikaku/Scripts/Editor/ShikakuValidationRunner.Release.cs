using TMPro;
using System;
using System.Linq;
using MainScene;
using MainScene.BattlePart.Input;
using MainScene.BattlePart.Shikaku;
using MainScene.BattlePart.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace LikeShikaku.Editor
{
    public static partial class ShikakuValidationRunner
    {
        private static bool CheckReleaseFlows(MainSceneGameMode mode)
        {
            var hud = mode.HUD;
            int phase = SessionState.GetInt("Shikaku.ReleasePhase", 0);
            bool Wait(float duration)
            {
                return EditorApplication.timeSinceStartup - SessionState.GetFloat("Shikaku.ReleaseTime", 0) < duration;
            }

            void Next(int? nextPhase = null)
            {
                SessionState.SetInt("Shikaku.ReleasePhase", nextPhase ?? phase + 1);
                SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
            }

            bool Capture(string name)
            {
                if (SessionState.GetInt("Shikaku.ReleaseCapturedPhase", -1) == phase)
                {
                    return true;
                }
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-" + name + ".png");
                SessionState.SetInt("Shikaku.ReleaseCapturedPhase", phase);
                SessionState.SetFloat("Shikaku.ReleaseTime", (float)EditorApplication.timeSinceStartup);
                return false;
            }

            void Click(string caption, Transform scope = null)
            {
                var button = (scope ? scope : hud.transform).GetComponentsInChildren<Button>()
                    .FirstOrDefault(x => x.gameObject.activeInHierarchy && x.GetComponentInChildren<TextMeshProUGUI>()?.text == caption);
                if (!button || !button.interactable)
                {
                    throw new Exception("菜单按钮不可用：" + caption);
                }

                Canvas.ForceUpdateCanvases();
                var position = RectTransformUtility.WorldToScreenPoint(null, button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
                if (hits.Count == 0 || (hits[0].gameObject != button.gameObject && !hits[0].gameObject.transform.IsChildOf(button.transform)))
                {
                    throw new Exception("菜单按钮被遮挡或不在可点击区域：" + caption + "；最上层：" + (hits.Count == 0 ? "无" : hits[0].gameObject.name));
                }

                button.onClick.Invoke();
            }

            void CheckIcon(Transform root, string name, string caption)
            {
                var node = root.GetComponentsInChildren<RectTransform>().FirstOrDefault(rect => rect.name == name);
                var icon = node ? node.GetComponentInChildren<HudIcon>() : null;
                var label = node ? node.GetComponentInChildren<TextMeshProUGUI>() : null;
                if (!icon || icon.raycastTarget || (icon.canvasRenderer.GetMesh()?.vertexCount ?? 0) <= 4
                    || !label || label.text != caption)
                {
                    throw new Exception("图标标签未正确显示：" + caption);
                }
            }

            if (phase == 0)
            {
                Next();
                return false;
            }

            if (phase == 1)
            {
                if (Wait(1.7f))
                {
                    return false;
                }

                if (hud.transform.Find("Result")?.gameObject.activeInHierarchy != true)
                {
                    throw new Exception("成阵后未显示结算。");
                }
                Canvas.ForceUpdateCanvases();
                var result = hud.transform.Find("Result");
                CheckIcon(result, "Errors", $"失误 {mode.BattleManager.ShikakuModel.Errors}");
                CheckIcon(result, "Hints", $"提示 {mode.BattleManager.ShikakuModel.HintsUsed}");

                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Result.png");
                Next();
                return false;
            }

            if (phase == 2)
            {
                if (Wait(.2f))
                {
                    return false;
                }

                var wallet = MainGameInstance.Instance.Economy;
                Click("退出闯关 · 体力 -1", hud.transform.Find("Result"));
                if (wallet.CampaignChallengeActive || wallet.Stamina != wallet.StaminaCapacity - 1)
                {
                    throw new Exception("通关后主动返回首页应结算一次体力。");
                }
                var advisor = hud.transform.Find("Home").GetComponentsInChildren<RectTransform>()
                    .Single(node => node.name == "Advisor");
                SessionState.SetFloat("Shikaku.HomeAdvisorY", advisor.anchoredPosition.y);
                var backdrop = (RectTransform)hud.transform.Find("Home/Background");
                SessionState.SetFloat("Shikaku.HomeBackdropX", backdrop.anchoredPosition.x);
                Next();
                return false;
            }

            if (phase == 3)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                var home = hud.transform.Find("Home");
                var advisor = home.GetComponentsInChildren<RectTransform>().Single(node => node.name == "Advisor");
                float offset = Mathf.Abs(advisor.anchoredPosition.y - SessionState.GetFloat("Shikaku.HomeAdvisorY", 0));
                if (GamePreferences.ReducedMotion ? offset > .1f : offset < .5f)
                {
                    throw new Exception("首页立绘未按减少动画设置表现。");
                }
                var backdrop = (RectTransform)home.Find("Background");
                float shift = Mathf.Abs(backdrop.anchoredPosition.x - SessionState.GetFloat("Shikaku.HomeBackdropX", 0));
                if (GamePreferences.ReducedMotion ? shift > .1f : shift < .4f)
                {
                    throw new Exception("首页背景未按减少动画设置表现。");
                }
                if (home.GetComponentsInChildren<Button>(true).Any(button => button.name == "Select")
                    || hud.transform.Find("SafeArea/LevelPicker")
                    || !home.GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.name == "Subtitle" && label.text == $"第 {mode.Campaign.Count} 关"))
                {
                    throw new Exception("首页顺序闯关入口配置不正确。");
                }

                Canvas.ForceUpdateCanvases();
                foreach (string button in new[] { "CoinBalance", "StaminaBalance", "CoinAd", "SidebarButton" })
                {
                    var icons = home.GetComponentsInChildren<Button>().Single(node => node.name == button)
                        .GetComponentsInChildren<HudIcon>();
                    if (icons.Length == 0 || icons.Any(icon => icon.raycastTarget || (icon.canvasRenderer.GetMesh()?.vertexCount ?? 0) <= 4))
                    {
                        throw new Exception("首页奖励图标缺失或遮挡按钮：" + button);
                    }
                }

                Click("广告金币", home);
                Next(30);
                return false;
            }

            if ((phase >= 30 && phase <= 34) || phase == 36 || phase == 37)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                var home = hud.transform.Find("Home");
                var page = hud.transform.Find("Economy");
                var wallet = MainGameInstance.Instance.Economy;
                var heading = page.GetComponentsInChildren<TextMeshProUGUI>(true).Single(label => label.name == "Heading");
                var detail = page.GetComponentsInChildren<TextMeshProUGUI>(true).Single(label => label.name == "Detail");
                var ad = page.GetComponentsInChildren<Button>(true).Single(button => button.name == "WatchAd");
                if (phase == 30)
                {
                    if (!page.gameObject.activeInHierarchy || heading.text != "领取金币")
                    {
                        throw new Exception("广告金币入口未打开领奖页。");
                    }
                    if (!Capture("HomeCoins"))
                    {
                        return false;
                    }
                    long coins = wallet.Coins;
                    Click($"看广告 · 金币 +{GameEconomy.AdCoins}", page);
                    if (wallet.Coins != coins || !detail.text.Contains("广告未完成"))
                    {
                        throw new Exception("金币广告未完成时的奖励或提示错误。");
                    }
                    Click("返回", page);
                }
                else if (phase == 31)
                {
                    Click($"金币 {wallet.Coins}", home);
                    if (!page.gameObject.activeInHierarchy || heading.text != "领取金币" || !ad.interactable)
                    {
                        throw new Exception("首页金币余额未打开领奖页。");
                    }
                    Click("返回", page);
                }
                else if (phase == 32)
                {
                    int originalStamina = wallet.Stamina;
                    try
                    {
                        while (wallet.Stamina < wallet.StaminaCapacity)
                        {
                            wallet.RestoreOneStamina();
                        }
                        Click($"体力 {wallet.Stamina}/{wallet.StaminaCapacity}", home);
                        if (!page.gameObject.activeInHierarchy || heading.text != "补充体力" || ad.interactable
                            || !detail.text.Contains("体力已满"))
                        {
                            throw new Exception("体力已满时应显示提示并禁止播放广告。");
                        }
                        Canvas.ForceUpdateCanvases();
                        CheckIcon(page, "Stamina", $"体力 {wallet.Stamina}/{wallet.StaminaCapacity}");
                        CheckIcon(page, "WatchAd", "看广告 · 体力 +1");
                        if (page.GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.name == "StaminaCountdown"))
                        {
                            throw new Exception("体力满时应停止显示恢复倒计时。");
                        }
                        Click("返回", page);
                    }
                    finally
                    {
                        while (wallet.Stamina > originalStamina)
                        {
                            wallet.TrySpendStamina();
                        }
                    }
                }
                else if (phase == 33)
                {
                    bool spent = wallet.Stamina == wallet.StaminaCapacity && wallet.TrySpendStamina();
                    try
                    {
                        int stamina = wallet.Stamina;
                        var homeCountdown = home.GetComponentsInChildren<TextMeshProUGUI>().Single(label => label.name == "StaminaCountdown");
                        Click($"体力 {stamina}/{wallet.StaminaCapacity}", home);
                        var countdown = page.GetComponentsInChildren<TextMeshProUGUI>().Single(label => label.name == "StaminaCountdown");
                        if (!homeCountdown.text.StartsWith("+1 ") || !countdown.text.StartsWith("下次恢复 "))
                        {
                            throw new Exception("首页或补给页未显示体力恢复倒计时。");
                        }
                        Click("看广告 · 体力 +1", page);
                        if (wallet.Stamina != stamina || !detail.text.Contains("广告未完成") || !ad.interactable)
                        {
                            throw new Exception("首页体力广告未完成时的奖励或提示错误。");
                        }
                        Click("返回", page);
                    }
                    finally
                    {
                        if (spent)
                        {
                            wallet.RestoreOneStamina();
                        }
                    }
                }
                else if (phase == 34)
                {
                    var game = MainGameInstance.Instance;
                    var data = game.LocalUserData;
                    SessionState.SetInt("Shikaku.RecoveryCheckBalance", wallet.Stamina);
                    SessionState.SetString("Shikaku.RecoveryCheckStart", data.staminaRecoveryStartedUtcMs.ToString());
                    SessionState.SetBool("Shikaku.RecoveryCheckContinued", false);
                    while (wallet.Stamina > 0)
                    {
                        wallet.TrySpendStamina();
                    }
                    hud.OfferStamina(() => SessionState.SetBool("Shikaku.RecoveryCheckContinued", true));
                    var resume = page.GetComponentsInChildren<Button>(true).Single(button => button.name == "Accept");
                    if (resume.gameObject.activeInHierarchy)
                    {
                        throw new Exception("没有体力时不能继续闯关。");
                    }
                    int minutes = new SerializedObject(game).FindProperty("m_staminaRecoveryMinutes").intValue;
                    data.staminaRecoveryStartedUtcMs = DateTimeOffset.UtcNow.AddMinutes(-Math.Max(1, minutes)).ToUnixTimeMilliseconds();
                    wallet.RefreshStamina();
                    if (wallet.Stamina != 1 || !resume.gameObject.activeInHierarchy || SessionState.GetBool("Shikaku.RecoveryCheckContinued", false))
                    {
                        throw new Exception("体力自动恢复后未开放继续闯关。");
                    }
                    Next(37);
                    return false;
                }
                else if (phase == 37)
                {
                    if (!Capture("StaminaRecovery"))
                    {
                        return false;
                    }
                    try
                    {
                        Click("继续闯关", page);
                        if (!SessionState.GetBool("Shikaku.RecoveryCheckContinued", false))
                        {
                            throw new Exception("点击继续闯关未恢复原操作。");
                        }
                    }
                    finally
                    {
                        var data = MainGameInstance.Instance.LocalUserData;
                        data.stamina = SessionState.GetInt("Shikaku.RecoveryCheckBalance", 0);
                        data.staminaRecoveryStartedUtcMs = long.Parse(SessionState.GetString("Shikaku.RecoveryCheckStart", "0"));
                        hud.ShowHome();
                    }
                    Next(36);
                    return false;
                }
                else
                {
                    Click("设置", home);
                    Next(4);
                    return false;
                }

                Next();
                return false;
            }

            if (phase == 4)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                if (hud.GetComponentsInChildren<Button>().Count(x => x.gameObject.activeInHierarchy && (x.name == "Sound" || x.name == "Music" || x.name == "Motion")) != 3)
                {
                    throw new Exception("设置选项不完整。");
                }

                foreach (string cue in new[]
                {
                    "Camp",
                    "Click",
                    "Deploy",
                    "Remove",
                    "Error",
                    "Hint",
                    "Victory",
                    "Defeat"
                }

                )
                {
                    if (!AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_LikeShikaku/Content/Campaign/Audio/" + cue + ".wav"))
                    {
                        throw new Exception("声音未随包加载：" + cue);
                    }
                }

                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Settings.png");
                Next();
                return false;
            }

            if (phase == 5)
            {
                if (Wait(.2f))
                {
                    return false;
                }

                if (!SessionState.GetBool("Shikaku.ReleaseSettingsClosed", false))
                {
                    Click("返回");
                    SessionState.SetBool("Shikaku.ReleaseSettingsClosed", true);
                    return false;
                }
                if (hud.transform.Find("Settings").gameObject.activeSelf)
                {
                    return false;
                }
                SessionState.SetString("Shikaku.CampaignBeforeDaily", JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data));
                var user = MainGameInstance.Instance.LocalUserData;
                user.dailyAttemptsDate = "";
                user.dailyAttemptsRemaining = 0;
                Click("每日推演");
                Next();
                return false;
            }

            if (phase == 6)
            {
                if (Wait(.5f) || !Capture("QuestionOrders"))
                {
                    return false;
                }

                if (!mode.IsDailyChallenge || !mode.BattleManager.ShikakuModel.Level.id.StartsWith("daily-"))
                {
                    throw new Exception("未进入每日挑战。");
                }

                var model = mode.BattleManager.ShikakuModel;
                var safeArea = hud.transform.Find("SafeArea");
                Canvas.ForceUpdateCanvases();
                CheckIcon(safeArea, "CellsLeft", $"剩余 {model.Level.AvailableArea - model.CoveredArea} 格");
                CheckIcon(safeArea, "OrdersPlaced", $"将令 {model.Regions.Count}/{model.Level.clues.Count}");
                CheckIcon(safeArea, "ErrorsLeft", $"容错 {model.Level.ErrorLimit - model.Errors}/{model.Level.ErrorLimit}");
                CheckIcon(safeArea, "Hint", $"提示 {model.RemainingHints}");
                CheckCombatRowsOnNarrowScreen(hud, (RectTransform)safeArea);

                var solved = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                CheckDailyHiddenOrder(mode, model, solved, () => Click($"提示 {model.RemainingHints}", safeArea));
                var wallet = MainGameInstance.Instance.Economy;
                if (wallet.DailyAttempts(DateTime.Today) != GameEconomy.FreeDailyAttempts - 1)
                {
                    throw new Exception("首次开始每日挑战应扣除一次挑战机会。");
                }
                wallet.CreditCoins(GameEconomy.HintPrice, false);
                Canvas.ForceUpdateCanvases();
                CheckIcon(safeArea, "CombatCoins", $"金币 {wallet.Coins}");
                CheckIcon(safeArea, "CombatStamina", $"体力 {wallet.Stamina}/{wallet.StaminaCapacity}");
                Click("提示 0", safeArea);
                if (hud.transform.Find("Economy").gameObject.activeSelf || !model.HintRectangle.HasValue
                    || model.Status != E_ShikakuPlayStatus.Playing)
                {
                    throw new Exception("最后一次提示应保持高亮，同帧重复点击不能打开补充窗口。");
                }
                Next(41);
                return false;
            }

            if (phase == 41)
            {
                if (Wait(.1f))
                {
                    return false;
                }
                if (hud.transform.Find("Economy").gameObject.activeSelf)
                {
                    throw new Exception("提示次数归零后不应自动打开补充窗口。");
                }
                Click("提示 0", hud.transform.Find("SafeArea"));
                Next(35);
                return false;
            }

            if (phase == 35)
            {
                if (Wait(.4f) || !Capture("BattleHintShop"))
                {
                    return false;
                }
                var model = mode.BattleManager.ShikakuModel;
                var shop = hud.transform.Find("Economy");
                if (!shop || !shop.gameObject.activeSelf || model.Status != E_ShikakuPlayStatus.Paused)
                {
                    throw new Exception("提示用完未显示补充提示窗口。");
                }
                var wallet = MainGameInstance.Instance.Economy;
                long beforePurchase = wallet.Coins;
                string purchase = $"{GameEconomy.HintPrice} 金币 · 提示 +1";
                Canvas.ForceUpdateCanvases();
                CheckIcon(shop, "Coins", $"金币 {wallet.Coins}");
                CheckIcon(shop, "Stamina", $"体力 {wallet.Stamina}/{wallet.StaminaCapacity}");
                CheckIcon(shop, "Accept", purchase);
                CheckIcon(shop, "WatchAd", "看广告 · 提示 +1");
                Click("看广告 · 提示 +1", shop);
                if (model.RemainingHints != 0 || wallet.Coins != beforePurchase)
                {
                    throw new Exception("未完成广告却增加了提示次数。");
                }
                Click(purchase, shop);
                if (model.RemainingHints != 1 || wallet.Coins != beforePurchase - GameEconomy.HintPrice
                    || model.Status != E_ShikakuPlayStatus.Playing)
                {
                    throw new Exception("金币购买提示次数失败。");
                }
                if (JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data) != SessionState.GetString("Shikaku.CampaignBeforeDaily", ""))
                {
                    throw new Exception("每日挑战覆盖闯关进度。");
                }

                mode.RestartLevel();
                if (!mode.IsDailyChallenge || mode.BattleManager.ShikakuModel.Regions.Count != 0 || wallet.DailyAttempts(DateTime.Today) != 1)
                {
                    throw new Exception("每日重试没有正确重置局面并扣除次数。");
                }

                Next(38);
                return false;
            }

            if (phase == 38)
            {
                var model = mode.BattleManager.ShikakuModel;
                model.Submit(ShikakuSolver.Solve(model.Level, null, 1).solutions[0][0]);
                mode.BattleManager.Tick();
                hud.ShowHome();
                Next(39);
                return false;
            }

            if (phase == 39)
            {
                if (Wait(.4f))
                {
                    return false;
                }
                var wallet = MainGameInstance.Instance.Economy;
                var home = hud.transform.Find("Home");
                Click("每日推演", home);
                if (!mode.IsDailyChallenge || mode.BattleManager.ShikakuModel.Regions.Count != 1 || wallet.DailyAttempts(DateTime.Today) != 1)
                {
                    throw new Exception("继续每日对局时应保留局面和剩余挑战次数。");
                }

                mode.RestartLevel();
                var model = mode.BattleManager.ShikakuModel;
                if (model.Regions.Count != 0 || wallet.DailyAttempts(DateTime.Today) != 0)
                {
                    throw new Exception("第三次每日挑战应耗尽免费次数。");
                }
                wallet.CreditCoins(GameEconomy.DailyAttemptPrice, false);
                mode.RestartLevel();
                if (mode.BattleManager.ShikakuModel != model || !hud.transform.Find("Economy").gameObject.activeSelf)
                {
                    throw new Exception("次数用尽时应保留原局面并显示补充窗口。");
                }
                Next(40);
                return false;
            }

            if (phase == 40)
            {
                if (Wait(.4f) || !Capture("DailyAttempts"))
                {
                    return false;
                }
                var shop = hud.transform.Find("Economy");
                var model = mode.BattleManager.ShikakuModel;
                var wallet = MainGameInstance.Instance.Economy;
                long coinsBefore = wallet.Coins;
                Canvas.ForceUpdateCanvases();
                CheckIcon(shop, "DailyAttempts", "挑战 0");
                Click("看广告 · 挑战 +1", shop);
                if (wallet.DailyAttempts(DateTime.Today) != 0 || wallet.Coins != coinsBefore || mode.BattleManager.ShikakuModel != model)
                {
                    throw new Exception("未完成广告不应增加每日挑战次数或开启新局。");
                }
                Click($"{GameEconomy.DailyAttemptPrice} 金币 · 挑战 +1", shop);
                if (mode.BattleManager.ShikakuModel == model || wallet.Coins != coinsBefore - GameEconomy.DailyAttemptPrice
                    || wallet.DailyAttempts(DateTime.Today) != 0)
                {
                    throw new Exception("金币购买应补充一次机会并用它开始新局。");
                }
                Next(7);
                return false;
            }

            if (phase == 7)
            {
                if (Wait(.4f))
                {
                    return false;
                }

                var model = mode.BattleManager.ShikakuModel;
                var solved = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                model.Submit(solved[0]);
                mode.BattleManager.Tick();
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Daily.png");
                Next();
                return false;
            }

            if (phase == 8)
            {
                if (Wait(.7f))
                {
                    return false;
                }

                var model = mode.BattleManager.ShikakuModel;
                foreach (var rect in ShikakuSolver.Solve(model.Level, model.Regions, 1).solutions[0])
                {
                    if (!model.Regions.Contains(rect))
                    {
                        model.Submit(rect);
                    }
                }

                mode.BattleManager.Tick();
                if (model.Status != E_ShikakuPlayStatus.Won)
                {
                    throw new Exception("每日挑战无法完成。");
                }

                Next();
                return false;
            }

            if (phase == 9)
            {
                if (Wait(1.7f))
                {
                    return false;
                }

                hud.ShowHome();
                if (mode.IsDailyChallenge || !mode.BattleManager.ShikakuModel.Level.id.Equals(mode.Campaign[mode.CurrentLevelIndex].id))
                {
                    throw new Exception("返回首页未恢复闯关。");
                }

                if (JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data) != SessionState.GetString("Shikaku.CampaignBeforeDaily", ""))
                {
                    throw new Exception("返回闯关时进度变化。");
                }

                if (PlayerPrefs.GetString("Shikaku.KingdomFormation.Save.v1", "") != SessionState.GetString("Shikaku.FormalSaveBefore", "") || PlayerPrefs.GetString("Shikaku.KingdomFormation.Daily.v1", "") != SessionState.GetString("Shikaku.DailySaveBefore", ""))
                {
                    throw new Exception("自动检查写入了玩家正式存档。");
                }

                Next();
                return false;
            }
            if (phase == 10)
            {
                if (Wait(.4f)) { return false; }
                Click("侧栏礼");
                Next();
                return false;
            }
            if (phase == 11)
            {
                if (Wait(.7f)) { return false; }
                var popup = Core.UI.UIManager.Instance.GetComponentsInChildren<RectTransform>()
                    .FirstOrDefault(x => x.name == "UISideBar");
                if (!popup) { throw new Exception("侧边栏礼包未打开。"); }
                var guide = popup.GetComponentInChildren<GuideImagePlay>();
                if (!guide) { throw new Exception("侧边栏缺少轮播引导。"); }
                var pages = new SerializedObject(guide).FindProperty("m_pages");
                if (pages.arraySize != 4) { throw new Exception("侧边栏轮播步骤不完整。"); }
                SessionState.SetString("Shikaku.SidebarCaption", guide.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text);
                var reward = popup.Find("Parchment/Viewport/Content/Reward").GetComponent<Button>();
                var caption = reward.GetComponentInChildren<TextMeshProUGUI>();
                var game = MainGameInstance.Instance;
                var oldStamp = game.LocalUserData.lastGetSideBarGiftTime;
                long oldCoins = game.LocalUserData.coin;
                var onShow = typeof(MainGameInstance).GetMethod("OnSidebarShow",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void Simulate(params string[] fields)
                {
                    var options = new Dictionary<string, object>();
                    for (int i = 0; i < fields.Length; i += 2) { options[fields[i]] = fields[i + 1]; }
                    onShow.Invoke(game, new object[] { options });
                }
                try
                {
                    game.LocalUserData.lastGetSideBarGiftTime = "";
                    Simulate();
                    if (caption.text != "去到侧边栏") { throw new Exception("侧边栏跳转状态不正确。"); }
                    Simulate("scene", "021036", "launch_from", "homepage", "location", "sidebar_card");
                    long expected = Math.Min(long.MaxValue - GameEconomy.SidebarCoins, oldCoins) + GameEconomy.SidebarCoins;
                    if (caption.text != "今日已领取" || reward.interactable || game.LocalUserData.coin != expected)
                    {
                        throw new Exception("从侧边栏返回未自动领取金币。");
                    }
                    Simulate("scene", "021036", "launch_from", "homepage", "location", "sidebar_card");
                    if (game.LocalUserData.coin != expected) { throw new Exception("侧边栏重复领取保护未生效。"); }
                }
                finally
                {
                    game.LocalUserData.lastGetSideBarGiftTime = oldStamp;
                    game.LocalUserData.coin = oldCoins;
                    Simulate();
                }
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Sidebar.png");
                Next();
                return false;
            }
            if (phase == 12)
            {
                if (Wait(3.2f)) { return false; }
                var guide = Core.UI.UIManager.Instance.GetComponentInChildren<GuideImagePlay>();
                if (!guide || guide.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text == SessionState.GetString("Shikaku.SidebarCaption", ""))
                {
                    throw new Exception("侧边栏图片没有自动轮播。");
                }
                ScreenCapture.CaptureScreenshot("Temp/Shikaku-Sidebar-Next.png");
                var close = Core.UI.UIManager.Instance.GetComponentsInChildren<Button>()
                    .FirstOrDefault(x => x.name == "Back" && x.GetComponentInChildren<TextMeshProUGUI>()?.text == "关闭");
                if (!close) { throw new Exception("侧边栏缺少关闭按钮。"); }
                close.onClick.Invoke();
                Next();
                return false;
            }
            if (phase == 13)
            {
                if (Wait(.35f)) { return false; }
                if (UISideBar.ID.IsOpen()) { throw new Exception("侧边栏未关闭。"); }
                Click("布阵须知");
                Next();
                return false;
            }
            if (phase == 14)
            {
                if (Wait(.4f) || !Capture("Help")) { return false; }
                Click("返回", hud.transform.Find("Help"));
                Next();
                return false;
            }
            if (phase == 15)
            {
                if (Wait(.3f)) { return false; }
                var wallet = MainGameInstance.Instance.Economy;
                if (wallet.Stamina == 0)
                {
                    wallet.RestoreOneStamina();
                }
                hud.StartPlaying();
                mode.StartLevel(mode.Campaign.TakeWhile(level => level.maximumErrors <= 0).Count());
                Next();
                return false;
            }
            if (phase == 16)
            {
                if (Wait(.4f)) { return false; }
                Click("暂停", hud.transform.Find("SafeArea"));
                Next();
                return false;
            }
            if (phase == 17)
            {
                if (Wait(.4f) || !Capture("Pause")) { return false; }
                Click("重新布阵", hud.transform.Find("Pause"));
                Next();
                return false;
            }
            if (phase == 18)
            {
                if (Wait(.4f) || !Capture("Confirm")) { return false; }
                Click("继续当前布阵", hud.transform.Find("Confirm"));
                Next();
                return false;
            }
            if (phase == 19)
            {
                if (Wait(.3f)) { return false; }
                Click("继续布阵", hud.transform.Find("Pause"));
                var model = mode.BattleManager.ShikakuModel;
                var wallet = MainGameInstance.Instance.Economy;
                int stamina = wallet.Stamina;
                mode.BattleManager.SkipTutorial();
                var empty = Enumerable.Range(0, model.RowCount * model.ColCount)
                    .Select(index => new GridCell(index / model.ColCount, index % model.ColCount))
                    .First(cell => model.Level.ClueAt(cell) == null);
                for (int attempt = 0; attempt < model.Level.ErrorLimit; attempt++)
                {
                    model.Submit(ShikakuRect.Between(empty, empty));
                    mode.BattleManager.Tick();
                    if (model.Status != E_ShikakuPlayStatus.Lost && wallet.Stamina != stamina)
                    {
                        throw new Exception("失误没有达到上限时不应扣体力。");
                    }
                }
                if (model.Status != E_ShikakuPlayStatus.Lost)
                {
                    throw new Exception("继续布阵后未进入失败结算。");
                }
                mode.BattleManager.Save();
                mode.BattleManager.ExitCampaignChallenge();
                if (wallet.CampaignChallengeActive || wallet.Stamina != stamina - 1)
                {
                    throw new Exception("失败与重复结算应共扣一次体力。");
                }
                Canvas.ForceUpdateCanvases();
                CheckIcon(hud.transform.Find("SafeArea"), "CombatStamina", $"体力 {wallet.Stamina}/{wallet.StaminaCapacity}");
                Next();
                return false;
            }
            if (phase == 20)
            {
                if (Wait(.9f) || !Capture("Defeat")) { return false; }
                var wallet = MainGameInstance.Instance.Economy;
                if (wallet.Stamina == 0)
                {
                    wallet.RestoreOneStamina();
                }
                SessionState.SetInt("Shikaku.StaminaBeforeCampaignRetry", wallet.Stamina);
                Click("重新布阵", hud.transform.Find("Result"));
                Next();
                return false;
            }
            if (phase == 21)
            {
                var model = mode.BattleManager.ShikakuModel;
                var wallet = MainGameInstance.Instance.Economy;
                if (model.Status != E_ShikakuPlayStatus.Playing || model.Errors != 0 || !wallet.CampaignChallengeActive
                    || wallet.Stamina != SessionState.GetInt("Shikaku.StaminaBeforeCampaignRetry", 0))
                {
                    throw new Exception("失败后重新开局不应再扣体力。");
                }
                mode.TogglePause();
                Next();
                return false;
            }
            if (phase == 22)
            {
                if (Wait(.4f)) { return false; }
                var wallet = MainGameInstance.Instance.Economy;
                while (wallet.Stamina > 1)
                {
                    wallet.TrySpendStamina();
                }
                Click("退出闯关 · 体力 -1", hud.transform.Find("Pause"));
                if (wallet.CampaignChallengeActive || wallet.Stamina != 0)
                {
                    throw new Exception("暂停时主动退出应扣最后一点体力。");
                }
                Next();
                return false;
            }
            if (phase == 23)
            {
                if (Wait(.4f)) { return false; }
                hud.StartPlaying();
                var wallet = MainGameInstance.Instance.Economy;
                if (!hud.transform.Find("Economy").gameObject.activeSelf || wallet.CampaignChallengeActive || wallet.Stamina != 0)
                {
                    throw new Exception("体力用完时未拦截下一次闯关。");
                }
            }
            return phase >= 23;
        }

        private static void CheckCombatRowsOnNarrowScreen(BattleHUD hud, RectTransform safeArea)
        {
            Vector2 originalMin = safeArea.anchorMin;
            Vector2 originalMax = safeArea.anchorMax;
            float margin = (originalMax.x - originalMin.x) * .1f;
            try
            {
                safeArea.anchorMin = originalMin + new Vector2(margin, 0);
                safeArea.anchorMax = originalMax - new Vector2(margin, 0);
                Canvas.ForceUpdateCanvases();
                hud.Refresh();

                var safeCorners = new Vector3[4];
                safeArea.GetWorldCorners(safeCorners);
                var chipCorners = new Vector3[4];
                foreach (var rowName in new[] { "CombatStats", "CombatWallet" })
                {
                    var row = safeArea.Find("Chapter/" + rowName);
                    foreach (RectTransform chip in row)
                    {
                        if (chip.gameObject.activeInHierarchy)
                        {
                            chip.GetWorldCorners(chipCorners);
                            if (chipCorners[0].x < safeCorners[0].x - .5f || chipCorners[2].x > safeCorners[2].x + .5f)
                            {
                                throw new Exception("战斗状态标签超出了窄屏可见区域：" + chip.name);
                            }
                        }
                    }
                }
            }
            finally
            {
                safeArea.anchorMin = originalMin;
                safeArea.anchorMax = originalMax;
                Canvas.ForceUpdateCanvases();
                hud.Refresh();
            }
        }

        private static void CheckDailyHiddenOrder(MainSceneGameMode mode, ShikakuModel model, List<ShikakuRect> solution, Action clickHint)
        {
            var hiddenOrders = model.Level.clues.FindAll(clue => clue.hideArea);
            if (model.RowCount != 10 || model.ColCount != 10 || hiddenOrders.Count != 3 || !model.Level.requireArcherSupport)
            {
                throw new Exception("新版每日挑战必须包含 10×10 棋盘、弓阵护卫和三道问号将令。");
            }
            var order = hiddenOrders[0];
            var controller = mode.ShikakuController;
            var cells = controller.MapRoot.GetComponentsInChildren<ShikakuCell>();
            ShikakuCell CellAt(int row, int col) => cells.Single(cell => cell.Row == row && cell.Col == col);
            var cell = CellAt(order.cell.row, order.cell.col);
            var label = cell.transform.Find("Order").GetComponent<TMP_Text>();
            var rect = solution.Single(region => region.Contains(order.cell));
            bool HasQuestionMark() => label.text.EndsWith(" ?", StringComparison.Ordinal);
            if (hiddenOrders.Any(hidden => !CellAt(hidden.cell.row, hidden.cell.col).transform.Find("Order")
                .GetComponent<TMP_Text>().text.EndsWith(" ?", StringComparison.Ordinal)))
            {
                throw new Exception("每日挑战的问号将令未全部显示。");
            }
            var cards = controller.MapRoot.Find("FormationCards");
            var preview = cards.Find("FormationPreview").gameObject;
            model.BeginSelection(new Vector2Int(rect.top, rect.left));
            model.UpdateSelection(new Vector2Int(rect.bottom, rect.right));
            mode.BattleManager.Tick();
            var face = preview.transform.Find("Face").GetComponent<SpriteRenderer>();
            if (!preview.activeSelf || !face.sprite || face.size.x < (rect.Width - .2f) * mode.BattleSettings.BlockSpacing)
            {
                throw new Exception("框选未显示完整预览卡片。");
            }
            model.FinishSelection();

            if (!HasQuestionMark() || !model.Submit(rect).IsValid)
            {
                throw new Exception("问号将令未隐藏格数或无法部署。");
            }
            mode.BattleManager.Tick();
            var ground = cell.transform.Find("Ground").GetComponent<SpriteRenderer>();
            var placedCard = cards.Find("FormationCard");
            if (!label.text.EndsWith(" " + order.area, StringComparison.Ordinal) || preview.activeSelf
                || ground.enabled || !placedCard.gameObject.activeSelf)
            {
                throw new Exception("问号将令部署后未显示格数或完整军阵卡片。");
            }
            var restingColor = Color.Lerp(mode.BattleSettings.UnitColor(order.unit), new Color(1, .98f, .91f), .23f);
            var cardFace = placedCard.Find("Face").GetComponent<SpriteRenderer>();
            bool lit = cardFace.color.r > restingColor.r + .001f;
            if (lit == GamePreferences.ReducedMotion)
            {
                throw new Exception("落阵高亮未按减少动画设置表现。");
            }
            var center = controller.MapRoot.InverseTransformPoint(
                (CellAt(rect.top, rect.left).transform.position + CellAt(rect.bottom, rect.right).transform.position) * .5f);
            var scale = placedCard.localScale;
            var offset = placedCard.localPosition - center;
            bool raised = offset.y > .001f && scale.x < 1 && scale.y < 1;
            bool settled = offset.sqrMagnitude < .000001f && scale == Vector3.one;
            if (GamePreferences.ReducedMotion ? !settled : !raised || offset.y + cardFace.size.y * scale.y * .5f > cardFace.size.y * .5f)
            {
                throw new Exception("军阵落位动画应在自身格子内，并遵循减少动画设置。");
            }

            if (rect.Area > 1)
            {
                var first = CellAt(rect.top, rect.left);
                var next = rect.Width > 1 ? CellAt(rect.top, rect.left + 1) : CellAt(rect.top + 1, rect.left);
                Vector3 seam = Vector3.Lerp(first.transform.position, next.transform.position, .49f);
                var resolver = new ShikakuInputTransform(controller.GameCamera, controller.MapRoot, controller.CellLayer);
                var input = resolver.Resolve(new BattleInputFrame { PressDown = true, ScreenPosition = controller.GameCamera.WorldToScreenPoint(seam) });
                if (!input.HasCell || !rect.Contains(new GridCell(input.CellPosition.x, input.CellPosition.y)))
                {
                    throw new Exception("军阵内部原格缝无法点击。");
                }
            }

            mode.BattleManager.Undo();
            if (!HasQuestionMark() || !ground.enabled || cards.Find("FormationCard").gameObject.activeSelf)
            {
                throw new Exception("撤销部署后未恢复问号和棋盘底格。");
            }

            foreach (var other in solution.Where(region => !hiddenOrders.Any(hidden => region.Contains(hidden.cell))))
            {
                model.Submit(other);
            }
            mode.BattleManager.Tick();
            for (int remaining = ShikakuModel.FreeHints; remaining > 0; remaining--)
            {
                clickHint();
                if (model.HintRectangle is not ShikakuRect hint || model.RemainingHints != remaining - 1
                    || !solution.Contains(hint) || !preview.activeSelf
                    || face.size.x < (hint.Width - .2f) * mode.BattleSettings.BlockSpacing
                    || face.size.y < (hint.Height - .2f) * mode.BattleSettings.BlockSpacing)
                {
                    throw new Exception("一次提示应扣一次机会并直接高亮完整矩形。");
                }
                var target = hiddenOrders.Single(hidden => hint.Contains(hidden.cell));
                if (!CellAt(target.cell.row, target.cell.col).transform.Find("Order").GetComponent<TMP_Text>()
                    .text.EndsWith(" ?", StringComparison.Ordinal))
                {
                    throw new Exception("高亮时应保留将令问号，部署后再显示格数。");
                }
                mode.BattleManager.Hint();
                if (!model.HintRectangle.Equals(hint) || model.RemainingHints != remaining - 1)
                {
                    throw new Exception("同一提示仍高亮时不应重复扣次数。");
                }
                if (remaining > 1)
                {
                    model.BeginSelection(new Vector2Int(hint.top, hint.left));
                    model.FinishSelection();
                    if (!model.Submit(hint).IsValid)
                    {
                        throw new Exception("高亮矩形无法实际部署。");
                    }
                    mode.BattleManager.Tick();
                }
            }
        }
    }
}
