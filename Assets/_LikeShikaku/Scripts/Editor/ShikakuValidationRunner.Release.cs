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

            void Next()
            {
                SessionState.SetInt("Shikaku.ReleasePhase", phase + 1);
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

                hud.ShowHome();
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

                Click("设置", home);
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
                var solved = ShikakuSolver.Solve(model.Level, null, 1).solutions[0];
                CheckDailyHiddenOrder(mode, model, solved);
                if (JsonUtility.ToJson(mode.BattleManager.CampaignProgress.Data) != SessionState.GetString("Shikaku.CampaignBeforeDaily", ""))
                {
                    throw new Exception("每日挑战覆盖闯关进度。");
                }

                mode.RestartLevel();
                if (!mode.IsDailyChallenge || mode.BattleManager.ShikakuModel.Regions.Count != 0)
                {
                    throw new Exception("每日重试没有正确重置。");
                }

                Next();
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
                    if (caption.text != "领取奖励" || !reward.interactable) { throw new Exception("侧边栏返回状态不正确。"); }
                    game.LocalUserData.lastGetSideBarGiftTime = DateTime.Today.ToString("yyyy.MM.dd", System.Globalization.CultureInfo.InvariantCulture);
                    Simulate();
                    if (caption.text != "今日已领取" || reward.interactable) { throw new Exception("侧边栏重复领取保护未生效。"); }
                }
                finally
                {
                    game.LocalUserData.lastGetSideBarGiftTime = oldStamp;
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
                mode.BattleManager.SkipTutorial();
                var empty = Enumerable.Range(0, model.RowCount * model.ColCount)
                    .Select(index => new GridCell(index / model.ColCount, index % model.ColCount))
                    .First(cell => model.Level.ClueAt(cell) == null);
                for (int attempt = 0; attempt < model.Level.maximumErrors; attempt++)
                {
                    model.Submit(ShikakuRect.Between(empty, empty));
                }
                mode.BattleManager.Tick();
                if (model.Status != E_ShikakuPlayStatus.Lost)
                {
                    throw new Exception("继续布阵后未进入失败结算。");
                }
                Next();
                return false;
            }
            if (phase == 20)
            {
                if (Wait(.9f) || !Capture("Defeat")) { return false; }
                Click("重新布阵", hud.transform.Find("Result"));
                Next();
                return false;
            }
            if (phase == 21)
            {
                var model = mode.BattleManager.ShikakuModel;
                if (model.Status != E_ShikakuPlayStatus.Playing || model.Errors != 0)
                {
                    throw new Exception("从失败结算重开后未正确恢复对局。");
                }
            }
            return phase >= 21;
        }

        private static void CheckDailyHiddenOrder(MainSceneGameMode mode, ShikakuModel model, List<ShikakuRect> solution)
        {
            var order = model.Level.clues.Single(clue => clue.hideArea);
            var controller = mode.ShikakuController;
            var cells = controller.MapRoot.GetComponentsInChildren<ShikakuCell>();
            ShikakuCell CellAt(int row, int col) => cells.Single(cell => cell.Row == row && cell.Col == col);
            var cell = CellAt(order.cell.row, order.cell.col);
            var label = cell.transform.Find("Order").GetComponent<TMP_Text>();
            var rect = solution.Single(region => region.Contains(order.cell));
            bool HasQuestionMark() => label.text.EndsWith(" ?", StringComparison.Ordinal);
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

            foreach (var other in solution.Where(region => !region.Equals(rect)))
            {
                model.Submit(other);
            }
            mode.BattleManager.Tick();
            for (int step = 1; step <= 2; step++)
            {
                mode.BattleManager.Hint();
                if (!HasQuestionMark() || !model.LastMessage.Contains("?") || model.LastMessage.Contains(order.area + " 格") || model.HintRectangle.HasValue)
                {
                    throw new Exception($"问号将令的第 {step} 级提示泄露了答案。");
                }
            }
            mode.BattleManager.Hint();
            if (!HasQuestionMark() || !model.HintRectangle.Equals(rect))
            {
                throw new Exception("问号将令无法使用第三级矩形提示。");
            }
        }
    }
}
